using UnityEngine;

namespace ECS.Humans
{
    /// <summary>Compact touch-friendly debug HUD for the first playable control layer.</summary>
    public sealed class WorldControlHud : MonoBehaviour
    {
        [SerializeField] private WorldControlSystem controls;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private FirstPersonPlayerController player;
        private string renameInput = string.Empty;

        private void Start()
        {
            if (controls == null) controls = FindFirstObjectByType<WorldControlSystem>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (player == null) player = FindFirstObjectByType<FirstPersonPlayerController>();
        }

        private readonly Rect panelRect = new Rect(12f, 12f, 280f, 450f);

        private void Update()
        {
            if (controls == null || controls.Mode != WorldControlMode.HumanMode ||
                (player != null && player.IsFirstPerson) || Camera.main == null) return;
            Vector2 screenPoint;
            bool pressed = false;
            if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                screenPoint = Input.GetTouch(0).position;
                pressed = true;
            }
            else if (Input.touchCount == 0 && Input.GetMouseButtonDown(0))
            {
                screenPoint = Input.mousePosition;
                pressed = true;
            }
            else return;

            if (!pressed) return;
            Vector2 guiPoint = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            if (panelRect.Contains(guiPoint)) return;
            Ray ray = Camera.main.ScreenPointToRay(screenPoint);
            if (Physics.Raycast(ray, out RaycastHit hit, 10000f))
                controls.MoveSelectedHuman(hit.point + hit.normal * 0.1f);
        }

        private void OnGUI()
        {
            if (controls == null || population == null || (player != null && player.IsFirstPerson)) return;
            GUILayout.BeginArea(panelRect, GUI.skin.box);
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
                renameInput = GUILayout.TextField(renameInput);
                if (GUILayout.Button("Rename selected human"))
                {
                    if (controls.RenameSelected(renameInput)) renameInput = string.Empty;
                }
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Spawn Male"))
                    controls.SpawnHuman("Settler " + (population.Humans.Count + 1), BiologicalSex.Male);
                if (GUILayout.Button("Spawn Female"))
                    controls.SpawnHuman("Settler " + (population.Humans.Count + 1), BiologicalSex.Female);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Grant +100 food / water / wood"))
                    controls.GrantResources(100f, 100f, 100f);
                if (GUILayout.Button("Restore selected human needs"))
                    controls.SetSelectedNeeds(0f, 0f, 0f);
            }
            if (controls.Mode == WorldControlMode.HumanMode)
                GUILayout.Label("Tap the planet surface to move the selected human.");
            GUILayout.EndArea();
        }
    }
}
