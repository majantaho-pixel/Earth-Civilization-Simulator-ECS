using UnityEngine;

namespace ECS.Humans
{
    /// <summary>Compact touch-friendly debug HUD for the first playable control layer.</summary>
    public sealed class WorldControlHud : MonoBehaviour
    {
        [SerializeField] private WorldControlSystem controls;
        [SerializeField] private HumanSimulationSystem population;

        private void Start()
        {
            if (controls == null) controls = FindFirstObjectByType<WorldControlSystem>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
        }

        private void OnGUI()
        {
            if (controls == null || population == null) return;
            GUILayout.BeginArea(new Rect(12f, 12f, 280f, 330f), GUI.skin.box);
            GUILayout.Label("EARTH CIVILIZATION SIMULATOR");
            GUILayout.Label("Mode: " + controls.Mode);
            GUILayout.Label("Population: " + population.Humans.Count);
            GUILayout.Label("Era: " + population.Technology.CurrentEra);
            HumanAgent selected = controls.GetSelectedHuman();
            GUILayout.Label("Selected: " + (selected != null ? selected.displayName : "None"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Observer")) controls.SetMode(WorldControlMode.Observer);
            if (GUILayout.Button("God")) controls.SetMode(WorldControlMode.GodMode);
            if (GUILayout.Button("Human")) controls.SetMode(WorldControlMode.HumanMode);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pause / Resume")) controls.TogglePause();
            if (GUILayout.Button("1×")) controls.SetSpeed(1f);
            if (GUILayout.Button("10×")) controls.SetSpeed(10f);
            if (GUILayout.Button("100×")) controls.SetSpeed(100f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Next Human")) controls.SelectNextHuman();
            if (GUILayout.Button("Focus")) controls.FocusSelected();
            GUILayout.EndHorizontal();

            if (controls.Mode == WorldControlMode.GodMode)
            {
                GUILayout.Label("God Mode");
                if (GUILayout.Button("Grant +100 food / water / wood"))
                    controls.GrantResources(100f, 100f, 100f);
                if (GUILayout.Button("Restore selected human needs"))
                    controls.SetSelectedNeeds(0f, 0f, 0f);
            }
            if (controls.Mode == WorldControlMode.HumanMode)
                GUILayout.Label("Human Mode: issue movement orders through WorldControlSystem.MoveSelectedHuman().");
            GUILayout.EndArea();
        }
    }
}
