using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ECS.EditorTools;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class DemoSceneIntegrationTests
    {
        [Test]
        public void BootstrapperCreatesSceneAndWiresPhase16And17Systems()
        {
            ECSDemoSceneBootstrapper.CreateDemoScene();

            Scene scene = EditorSceneManager.OpenScene("Assets/ECS/Scenes/ECS_Demo.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Assert.IsTrue(scene.isLoaded);

            HumanSimulationSystem population = Object.FindFirstObjectByType<HumanSimulationSystem>();
            SocialCognitionSystem social = Object.FindFirstObjectByType<SocialCognitionSystem>();
            HumanConversationSystem conversations = Object.FindFirstObjectByType<HumanConversationSystem>();
            FirstPersonPlayerController player = Object.FindFirstObjectByType<FirstPersonPlayerController>();
            WorldControlHud hud = Object.FindFirstObjectByType<WorldControlHud>();
            WorldControlSystem worldControls = Object.FindFirstObjectByType<WorldControlSystem>();
            AdvancedWorldSimulationSystem advancedWorld = Object.FindFirstObjectByType<AdvancedWorldSimulationSystem>();
            HumanSaveSystem saves = Object.FindFirstObjectByType<HumanSaveSystem>();

            Assert.NotNull(population, "Population system was not created.");
            Assert.NotNull(social, "Social cognition system was not created.");
            Assert.NotNull(conversations, "Conversation system was not created.");
            Assert.NotNull(player, "First-person player controller was not created.");
            Assert.NotNull(hud, "World control HUD was not created.");
            Assert.NotNull(worldControls, "World control system was not created.");
            Assert.NotNull(advancedWorld, "Advanced world simulation was not created.");
            Assert.NotNull(saves, "Local save system was not created.");

            var advancedSerialized = new SerializedObject(advancedWorld);
            Assert.AreSame(population, advancedSerialized.FindProperty("population").objectReferenceValue);
            Assert.AreSame(saves, advancedSerialized.FindProperty("saveSystem").objectReferenceValue);
            Assert.IsNotNull(advancedSerialized.FindProperty("planet").objectReferenceValue);

            var humanAdvancedSerialized = new SerializedObject(population);
            Assert.AreSame(advancedWorld, humanAdvancedSerialized.FindProperty("advancedWorld").objectReferenceValue);
            Assert.AreSame(worldControls, humanAdvancedSerialized.FindProperty("worldControls").objectReferenceValue);

            var hudSerialized = new SerializedObject(hud);
            Assert.AreSame(advancedWorld, hudSerialized.FindProperty("advancedWorld").objectReferenceValue);
            Assert.AreSame(saves, hudSerialized.FindProperty("saveSystem").objectReferenceValue);

            var populationSerialized = new SerializedObject(population);
            Assert.AreSame(social, populationSerialized.FindProperty("socialCognition").objectReferenceValue);

            var conversationSerialized = new SerializedObject(conversations);
            Assert.AreSame(social, conversationSerialized.FindProperty("socialCognition").objectReferenceValue);
            Assert.AreSame(player, conversationSerialized.FindProperty("player").objectReferenceValue);

            var playerSerialized = new SerializedObject(player);
            Assert.NotNull(playerSerialized.FindProperty("playerCamera").objectReferenceValue);
            Assert.NotNull(playerSerialized.FindProperty("planet").objectReferenceValue);
            Assert.AreSame(population, playerSerialized.FindProperty("population").objectReferenceValue);
        }
    }
}