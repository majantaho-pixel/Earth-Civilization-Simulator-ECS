#!/usr/bin/env python3
"""Fast, editor-independent validation for the Unity project structure."""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
errors = []

def fail(message):
    errors.append(message)

manifest_path = ROOT / "Packages" / "manifest.json"
version_path = ROOT / "ProjectSettings" / "ProjectVersion.txt"
if not manifest_path.is_file():
    fail("Packages/manifest.json is missing")
else:
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        dependencies = manifest.get("dependencies", {})
        for package in ("com.unity.render-pipelines.universal", "com.unity.test-framework"):
            if package not in dependencies:
                fail(f"Required package is missing: {package}")
    except (OSError, json.JSONDecodeError) as exc:
        fail(f"Invalid package manifest: {exc}")

if not version_path.is_file():
    fail("ProjectSettings/ProjectVersion.txt is missing")
else:
    version_text = version_path.read_text(encoding="utf-8")
    if "m_EditorVersion: 6000." not in version_text:
        fail("Project is not pinned to a Unity 6 editor version")

asmdef_names = set()
asmdef_files = list((ROOT / "Assets").rglob("*.asmdef"))
for path in asmdef_files:
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
        name = data.get("name")
        if not name:
            fail(f"Assembly definition has no name: {path.relative_to(ROOT)}")
        elif name in asmdef_names:
            fail(f"Duplicate assembly definition name: {name}")
        else:
            asmdef_names.add(name)
    except (OSError, json.JSONDecodeError) as exc:
        fail(f"Invalid assembly definition {path.relative_to(ROOT)}: {exc}")

for path in asmdef_files:
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
        for reference in data.get("references", []):
            if reference.startswith("GUID:"):
                continue
            if reference not in asmdef_names:
                fail(f"{path.relative_to(ROOT)} references missing assembly: {reference}")
    except (OSError, json.JSONDecodeError):
        pass

if not asmdef_files:
    fail("No assembly definitions were found under Assets")

# Lightweight C# delimiter validation. This catches truncated edits and unmatched
# braces/parentheses/brackets without pretending to replace the Unity compiler.
def validate_csharp_delimiters(path):
    source = path.read_text(encoding="utf-8")
    pairs = {")": "(", "]": "[", "}": "{"}
    stack = []
    state = "code"
    i = 0
    line = 1
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if ch == "\n":
            line += 1
            if state == "line_comment":
                state = "code"
            if state == "string":
                fail(f"Unterminated string literal at {path.relative_to(ROOT)}:{line - 1}")
                state = "code"
            i += 1
            continue
        if state == "line_comment":
            i += 1
            continue
        if state == "block_comment":
            if ch == "*" and nxt == "/":
                state = "code"
                i += 2
            else:
                i += 1
            continue
        if state in ("string", "char"):
            if ch == "\\":
                i += 2
                continue
            if (state == "string" and ch == '"') or (state == "char" and ch == "'"):
                state = "code"
            i += 1
            continue
        if ch == "/" and nxt == "/":
            state = "line_comment"
            i += 2
            continue
        if ch == "/" and nxt == "*":
            state = "block_comment"
            i += 2
            continue
        if ch == '"':
            state = "string"
            i += 1
            continue
        if ch == "'":
            state = "char"
            i += 1
            continue
        if ch in "([{":
            stack.append((ch, line))
        elif ch in ")]}":
            if not stack or stack[-1][0] != pairs[ch]:
                fail(f"Unmatched {ch} in {path.relative_to(ROOT)}:{line}")
            else:
                stack.pop()
        i += 1
    if state == "block_comment":
        fail(f"Unterminated block comment in {path.relative_to(ROOT)}")
    if state in ("string", "char"):
        fail(f"Unterminated literal in {path.relative_to(ROOT)}")
    for opening, opening_line in stack:
        fail(f"Unclosed {opening} in {path.relative_to(ROOT)}:{opening_line}")

cs_files = list((ROOT / "Assets").rglob("*.cs"))
for path in cs_files:
    validate_csharp_delimiters(path)

# Cross-check the automated Unity workflows against real project entry points.
android_workflow = ROOT / ".github" / "workflows" / "android-apk.yml"
build_entry = ROOT / "Assets" / "ECS" / "Editor" / "ECSAndroidBuild.cs"
if not android_workflow.is_file() or not build_entry.is_file():
    fail("Android build workflow or editor build entry point is missing")
else:
    workflow_text = android_workflow.read_text(encoding="utf-8")
    build_text = build_entry.read_text(encoding="utf-8")
    if "targetPlatform: Android" not in workflow_text:
        fail("Android workflow does not target Android")
    if "buildMethod: ECS.EditorTools.ECSAndroidBuild.BuildAndroid" not in workflow_text:
        fail("Android workflow does not call the existing APK build entry point")
    if "modules:" in workflow_text:
        fail("Android workflow contains an unsupported modules input")
    if "Builds/EarthCivilizationSimulator.apk" not in build_text:
        fail("Editor build entry point does not create the documented APK path")
    if "Builds/EarthCivilizationSimulator.apk" not in workflow_text:
        fail("Android workflow artifact path does not match the Editor build output")

test_workflow = ROOT / ".github" / "workflows" / "unity-editmode-tests.yml"
if not test_workflow.is_file():
    fail("Unity EditMode test workflow is missing")
else:
    test_text = test_workflow.read_text(encoding="utf-8")
    if "game-ci/unity-test-runner@v4" not in test_text or "testMode: EditMode" not in test_text:
        fail("Unity EditMode workflow is missing its test runner or EditMode configuration")
    for secret_name in ("UNITY_LICENSE", "UNITY_EMAIL", "UNITY_PASSWORD"):
        if secret_name not in test_text:
            fail(f"Unity EditMode workflow does not preflight {secret_name}")

activation_workflow = ROOT / ".github" / "workflows" / "unity-activation-file.yml"
if activation_workflow.exists():
    fail("Deprecated Unity activation-file workflow must not be present")

if errors:
    print("PROJECT VALIDATION FAILED")
    for error in errors:
        print(f"- {error}")
    sys.exit(1)

print("PROJECT VALIDATION PASSED")
print(f"Unity project version: {(version_path.read_text(encoding='utf-8').strip())}")
print(f"Assembly definitions checked: {len(asmdef_files)}")
print(f"C# source files delimiter-checked: {len(cs_files)}")
print("Required package manifest entries are present.")
print("Android workflow, APK output path, and EditMode runner wiring are consistent.")
if not (ROOT / "ProjectSettings" / "GraphicsSettings.asset").exists():
    print("NOTE: No committed GraphicsSettings.asset; the planet shader includes a Built-in pipeline fallback.")
