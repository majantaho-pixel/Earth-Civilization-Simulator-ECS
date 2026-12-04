using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ECS.Core;
using ECS.Planet;
using ECS.CameraSystem;
using ECS.Humans;

namespace ECS.EditorTools
{
    public static class ECSDemoSceneBootstrapper
    {
        private const string Root = "Assets/ECS";
        private const string SettingsFolder = Root + "/Settings";
        private const string MaterialsFolder = Root + "/Materials";
        private const string ScenesFolder = Root + "/Scenes";

        [MenuItem("Tools/ECS/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Scenes");

            SimulationSettings simulationSettings = LoadOrCreate<SimulationSettings>(
                SettingsFolder + "/ECS_SimulationSettings.asset");
            PlanetSettings planetSettings = LoadOrCreate<PlanetSettings>(
                SettingsFolder + "/ECS_PlanetSettings.asset");
            Material planetMaterial = LoadOrCreateMaterial(
                MaterialsFolder + "/ECS_PlanetSurface.mat");
            Shader vertexColorShader = Shader.Find("ECS/PlanetVertexColor");
            if (vertexColorShader != null && planetMaterial.shader != vertexColorShader)
            {
                planetMaterial.shader = vertexColorShader;
                EditorUtility.SetDirty(planetMaterial);
            }

            var planetSettingsObject = new SerializedObject(planetSettings);
            planetSettingsObject.FindProperty("surfaceMaterial").objectReferenceValue = planetMaterial;
            planetSettingsObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(planetSettings);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            scene.name = "Earth Civilization Simulator";

            GameObject planet = new GameObject("Procedural Planet");
            planet.transform.position = Vector3.zero;
            planet.AddComponent<MeshFilter>();
            MeshRenderer planetRenderer = planet.AddComponent<MeshRenderer>();
            planetRenderer.sharedMaterial = planetMaterial;
            planet.AddComponent<MeshCollider>();
            PlanetMeshGenerator generator = planet.AddComponent<PlanetMeshGenerator>();
            var planetObject = new SerializedObject(generator);
            planetObject.FindProperty("settings").objectReferenceValue = planetSettings;
            planetObject.ApplyModifiedPropertiesWithoutUndo();

            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                camera = cameraObject.AddComponent<Camera>();
                camera.tag = "MainCamera";
            }

            camera.name = "Planetary Camera";
            camera.transform.position = new Vector3(0f, 0f, -2500f);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.zero - camera.transform.position, Vector3.up);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 10000f;
            camera.fieldOfView = 55f;
            if (camera.GetComponent<PlanetaryCameraController>() == null)
                camera.gameObject.AddComponent<PlanetaryCameraController>();

            GameObject simulationRoot = new GameObject("ECS Simulation Root");
            SimulationDriver driver = simulationRoot.AddComponent<SimulationDriver>();
            var driverObject = new SerializedObject(driver);
            driverObject.FindProperty("settings").objectReferenceValue = simulationSettings;
            driverObject.ApplyModifiedPropertiesWithoutUndo();

            HumanSimulationSystem humans = simulationRoot.AddComponent<HumanSimulationSystem>();
            var humanObject = new SerializedObject(humans);
            humanObject.FindProperty("simulation").objectReferenceValue = driver;
            humanObject.ApplyModifiedPropertiesWithoutUndo();

            HumanFamilySystem family = simulationRoot.AddComponent<HumanFamilySystem>();
            var familyObject = new SerializedObject(family);
            familyObject.FindProperty("population").objectReferenceValue = humans;
            familyObject.FindProperty("simulation").objectReferenceValue = driver;
            familyObject.ApplyModifiedPropertiesWithoutUndo();

            HumanSaveSystem saves = simulationRoot.AddComponent<HumanSaveSystem>();
            var saveObject = new SerializedObject(saves);
            saveObject.FindProperty("simulation").objectReferenceValue = driver;
            saveObject.FindProperty("population").objectReferenceValue = humans;
            saveObject.FindProperty("familySystem").objectReferenceValue = family;
            saveObject.ApplyModifiedPropertiesWithoutUndo();

            AdvancedWorldSimulationSystem advancedWorld = simulationRoot.AddComponent<AdvancedWorldSimulationSystem>();
            var advancedWorldObject = new SerializedObject(advancedWorld);
            advancedWorldObject.FindProperty("simulation").objectReferenceValue = driver;
            advancedWorldObject.FindProperty("population").objectReferenceValue = humans;
            advancedWorldObject.FindProperty("saveSystem").objectReferenceValue = saves;
            advancedWorldObject.FindProperty("planet").objectReferenceValue = generator;
            advancedWorldObject.ApplyModifiedPropertiesWithoutUndo();
            var humanAdvancedObject = new SerializedObject(humans);
            humanAdvancedObject.FindProperty("advancedWorld").objectReferenceValue = advancedWorld;
            humanAdvancedObject.ApplyModifiedPropertiesWithoutUndo();

            HumanVisualSystem visuals = simulationRoot.AddComponent<HumanVisualSystem>();
            var visualObject = new SerializedObject(visuals);
            visualObject.FindProperty("population").objectReferenceValue = humans;
            visualObject.FindProperty("planet").objectReferenceValue = generator;
            visualObject.ApplyModifiedPropertiesWithoutUndo();

            WorldControlSystem controls = simulationRoot.AddComponent<WorldControlSystem>();
            var controlObject = new SerializedObject(controls);
            controlObject.FindProperty("population").objectReferenceValue = humans;
            controlObject.FindProperty("simulation").objectReferenceValue = driver;
            controlObject.FindProperty("planetaryCamera").objectReferenceValue = camera.GetComponent<PlanetaryCameraController>();
            controlObject.ApplyModifiedPropertiesWithoutUndo();
            var humanControlObject = new SerializedObject(humans);
            humanControlObject.FindProperty("worldControls").objectReferenceValue = controls;
            humanControlObject.ApplyModifiedPropertiesWithoutUndo();
            WorldControlHud hud = simulationRoot.AddComponent<WorldControlHud>();
            var hudObject = new SerializedObject(hud);
            hudObject.FindProperty("controls").objectReferenceValue = controls;
            hudObject.FindProperty("population").objectReferenceValue = humans;
            hudObject.FindProperty("advancedWorld").objectReferenceValue = advancedWorld;
            hudObject.FindProperty("saveSystem").objectReferenceValue = saves;
            hudObject.ApplyModifiedPropertiesWithoutUndo();

            SocialCognitionSystem social = simulationRoot.AddComponent<SocialCognitionSystem>();
            var socialObject = new SerializedObject(social);
            socialObject.FindProperty("population").objectReferenceValue = humans;
            socialObject.ApplyModifiedPropertiesWithoutUndo();
            var humanSocialObject = new SerializedObject(humans);
            humanSocialObject.FindProperty("socialCognition").objectReferenceValue = social;
            humanSocialObject.ApplyModifiedPropertiesWithoutUndo();

            HumanConversationSystem conversations = simulationRoot.AddComponent<HumanConversationSystem>();
            var conversationObject = new SerializedObject(conversations);
            conversationObject.FindProperty("population").objectReferenceValue = humans;
            conversationObject.FindProperty("socialCognition").objectReferenceValue = social;
            conversationObject.ApplyModifiedPropertiesWithoutUndo();

            GameObject playerObject = new GameObject("Player Avatar");
            FirstPersonPlayerController player = playerObject.AddComponent<FirstPersonPlayerController>();
            CharacterExplorationAccessSystem explorationAccess = simulationRoot.AddComponent<CharacterExplorationAccessSystem>();
            var accessObject = new SerializedObject(explorationAccess);
            accessObject.FindProperty("player").objectReferenceValue = player;
            accessObject.ApplyModifiedPropertiesWithoutUndo();
            var playerSerialized = new SerializedObject(player);
            playerSerialized.FindProperty("playerCamera").objectReferenceValue = camera;
            playerSerialized.FindProperty("planet").objectReferenceValue = generator;
            playerSerialized.FindProperty("population").objectReferenceValue = humans;
            playerSerialized.FindProperty("orbitCamera").objectReferenceValue = camera.GetComponent<PlanetaryCameraController>();
            playerSerialized.FindProperty("conversations").objectReferenceValue = conversations;
            playerSerialized.FindProperty("explorationAccess").objectReferenceValue = explorationAccess;
            playerSerialized.ApplyModifiedPropertiesWithoutUndo();
            var conversationSerialized = new SerializedObject(conversations);
            conversationSerialized.FindProperty("player").objectReferenceValue = player;
            conversationSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenesFolder + "/ECS_Demo.unity");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = simulationRoot;
            Debug.Log("ECS demo scene created. Open Assets/ECS/Scenes/ECS_Demo.unity and press Play.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material LoadOrCreateMaterial(string path)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            Shader shader = Shader.Find("ECS/PlanetVertexColor");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            material.name = "ECS Planet Surface";
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", new Color(0.19f, 0.38f, 0.29f));
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", new Color(0.19f, 0.38f, 0.29f));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}