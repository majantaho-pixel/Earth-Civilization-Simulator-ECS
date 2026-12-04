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

if errors:
    print("PROJECT VALIDATION FAILED")
    for error in errors:
        print(f"- {error}")
    sys.exit(1)

print("PROJECT VALIDATION PASSED")
print(f"Unity project version: {(version_path.read_text(encoding='utf-8').strip())}")
print(f"Assembly definitions checked: {len(asmdef_files)}")
print("Required package manifest entries are present.")
