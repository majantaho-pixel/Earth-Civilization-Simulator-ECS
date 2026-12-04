using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ECS.Core;

namespace ECS.Humans
{
    [Serializable]
    public sealed class HumanWorldSaveData
    {
        public int formatVersion = 4;
        public double elapsedGameSeconds;
        public float speedMultiplier = 1f;
        public List<HumanAgent> humans = new List<HumanAgent>();
        public HumanResourcePool resources = new HumanResourcePool();
        public WorldResourceField worldResources;
        public SettlementModel settlement;
        public TechnologyProgression technology;
    }

    /// <summary>
    /// Local JSON persistence for the current human simulation slice.
    /// Saves automatically every configured real-time interval and on app pause/quit.
    /// </summary>
    public sealed class HumanSaveSystem : MonoBehaviour
    {
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private HumanFamilySystem familySystem;
        [SerializeField, Min(10f)] private float autoSaveIntervalRealSeconds = 120f;

        private float autoSaveElapsed;
        private bool initialized;

        public string SavePath => Path.Combine(Application.persistentDataPath, "earth_civilization_save.json");

        private void Start()
        {
            if (simulation == null) simulation = FindFirstObjectByType<SimulationDriver>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (familySystem == null) familySystem = FindFirstObjectByType<HumanFamilySystem>();
        }

        private void Update()
        {
            if (!initialized)
            {
                if (simulation == null || simulation.Clock == null || population == null)
                    return;

                if (File.Exists(SavePath))
                    LoadNow();

                initialized = true;
                return;
            }

            autoSaveElapsed += Time.unscaledDeltaTime;
            if (autoSaveElapsed >= Mathf.Max(10f, autoSaveIntervalRealSeconds))
                SaveNow();
        }

        public bool SaveNow()
        {
            if (simulation == null || simulation.Clock == null || population == null)
                return false;

            try
            {
                var data = new HumanWorldSaveData
                {
                    elapsedGameSeconds = simulation.Clock.ElapsedGameSeconds,
                    speedMultiplier = simulation.Clock.SpeedMultiplier,
                    formatVersion = 4,
                    humans = new List<HumanAgent>(population.Humans),
                    resources = population.Resources,
                    worldResources = population.WorldResources,
                    settlement = population.Settlement,
                    technology = population.Technology
                };

                string json = JsonUtility.ToJson(data, true);
                string temporaryPath = SavePath + ".tmp";
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporaryPath, json);

                if (File.Exists(SavePath))
                    File.Delete(SavePath);
                File.Move(temporaryPath, SavePath);

                autoSaveElapsed = 0f;
                Debug.Log("[ECS] Local world save completed: " + SavePath, this);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ECS] Local save failed: " + exception.Message, this);
                return false;
            }
        }

        public bool LoadNow()
        {
            if (simulation == null || simulation.Clock == null || population == null || !File.Exists(SavePath))
                return false;

            try
            {
                string json = File.ReadAllText(SavePath);
                HumanWorldSaveData data = JsonUtility.FromJson<HumanWorldSaveData>(json);
                if (data == null || (data.formatVersion != 1 && data.formatVersion != 2 && data.formatVersion != 3 && data.formatVersion != 4))
                    throw new InvalidDataException("Unsupported or empty save format.");

                simulation.Clock.RestoreState(data.elapsedGameSeconds, data.speedMultiplier);
                population.RestorePopulation(data.humans, data.resources, data.worldResources, data.settlement, data.technology);
                if (familySystem != null)
                    familySystem.ResetTimeBaseline(simulation.Clock.ElapsedGameSeconds);

                autoSaveElapsed = 0f;
                Debug.Log("[ECS] Local world save loaded.", this);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ECS] Local load failed; the current session was kept. " + exception.Message, this);
                return false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && initialized) SaveNow();
        }

        private void OnApplicationQuit()
        {
            if (initialized) SaveNow();
        }
    }
}