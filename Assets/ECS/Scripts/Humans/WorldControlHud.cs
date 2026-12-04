using UnityEngine;
using ECS.Planet;

namespace ECS.Humans
{
    /// <summary>Compact touch-friendly debug HUD for the first playable control layer.</summary>
    public sealed class WorldControlHud : MonoBehaviour
    {
        [SerializeField] private WorldControlSystem controls;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private FirstPersonPlayerController player;
        [SerializeField] private CharacterExplorationAccessSystem explorationAccess;
        [SerializeField] private AdvancedWorldSimulationSystem advancedWorld;
        [SerializeField] private HumanSaveSystem saveSystem;
        private string renameInput = string.Empty;
        private Vector2 scrollPosition;
        private SettlementBuildingKind selectedBuildingKind = SettlementBuildingKind.Shelter;
        private string lastPlacementMessage = "Choose a building, then tap dry land.";

        private void Start()
        {
            if (controls == null) controls = FindFirstObjectByType<WorldControlSystem>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (player == null) player = FindFirstObjectByType<FirstPersonPlayerController>();
            if (explorationAccess == null) explorationAccess = FindFirstObjectByType<CharacterExplorationAccessSystem>();
            if (advancedWorld == null) advancedWorld = FindFirstObjectByType<AdvancedWorldSimulationSystem>();
            if (saveSystem == null) saveSystem = FindFirstObjectByType<HumanSaveSystem>();
        }

        private Rect PanelRect => new Rect(12f, 12f, 300f, Mathf.Max(180f, Screen.height - 24f));

        private void Update()
        {
            if (controls == null ||
                (controls.Mode != WorldControlMode.HumanMode && controls.Mode != WorldControlMode.GodMode) ||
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
            if (PanelRect.Contains(guiPoint)) return;
            Ray ray = Camera.main.ScreenPointToRay(screenPoint);
            if (Physics.Raycast(ray, out RaycastHit hit, 10000f))
            {
                if (controls.Mode == WorldControlMode.HumanMode)
                    controls.MoveSelectedHuman(hit.point + hit.normal * 0.1f);
                else
                    TryPlaceSelectedBuilding(hit);
            }
        }

        private void TryPlaceSelectedBuilding(RaycastHit hit)
        {
            if (population == null || population.Settlement == null)
            {
                lastPlacementMessage = "Settlement is unavailable.";
                return;
            }

            Vector3 direction = hit.point.normalized;
            float latitude = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            float longitude = Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg;
            bool isWater = !EarthGeographyData.IsLand(latitude, longitude);
            string reason;
            bool queued = population.Settlement.QueueConstructionAt(
                selectedBuildingKind, population.Humans.Count, population.Resources,
                hit.point, hit.normal, isWater, out reason);
            lastPlacementMessage = queued
                ? selectedBuildingKind + " construction queued."
                : reason;
        }

        private void OnGUI()
        {
            if (controls == null || population == null || (player != null && player.IsFirstPerson)) return;
            Rect panelRect = PanelRect;
            GUILayout.BeginArea(panelRect, GUI.skin.box);
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Width(280f),
                GUILayout.Height(Mathf.Max(160f, panelRect.height - 20f)));
            GUILayout.Label("EARTH CIVILIZATION SIMULATOR");
            GUILayout.Label("Civilization Overview (Free) — " + controls.Mode);
            if (player != null && GUILayout.Button("ENTER CHARACTER EXPLORATION"))
                player.SetFirstPerson(true);
            if (explorationAccess != null)
            {
                GUILayout.Label("Free time: " + (explorationAccess.FreeSecondsRemaining / 60d).ToString("0.0") + " min");
                GUILayout.Label("Rewarded time: " + (explorationAccess.RewardedSecondsRemaining / 60d).ToString("0.0") + " min");
                GUILayout.Label(explorationAccess.StatusMessage);
                if (explorationAccess.RewardedAdsToday < 3)
                    GUILayout.Label("Optional rewarded ads: " + explorationAccess.RewardedAdsToday + "/3 (AdMob integration pending)");
            }
            GUILayout.Label("Population: " + population.Humans.Count);
            GUILayout.Label("Era: " + population.Technology.CurrentEra);
            if (advancedWorld != null && advancedWorld.State != null)
            {
                GUILayout.Label("Wildlife species: " + advancedWorld.State.wildlife.Count);
                GUILayout.Label("Nations: " + advancedWorld.State.nations.Count);
            }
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
            if (saveSystem != null && GUILayout.Button("SAVE WORLD")) saveSystem.SaveNow();
            if (saveSystem != null && GUILayout.Button("LOAD WORLD")) saveSystem.LoadNow();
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

                GUILayout.Space(8f);
                GUILayout.Label("Building placement");
                GUILayout.Label("Tap dry land outside this panel to place the selected building.");
                GUILayout.Label("Selected: " + selectedBuildingKind);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Shelter")) selectedBuildingKind = SettlementBuildingKind.Shelter;
                if (GUILayout.Button("Farm")) selectedBuildingKind = SettlementBuildingKind.Farm;
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Storehouse")) selectedBuildingKind = SettlementBuildingKind.Storehouse;
                if (GUILayout.Button("Workshop")) selectedBuildingKind = SettlementBuildingKind.Workshop;
                GUILayout.EndHorizontal();
                GUILayout.Label(lastPlacementMessage);

                if (advancedWorld != null && advancedWorld.State != null)
                {
                    GUILayout.Space(8f);
                    GUILayout.Label("Planet Environment");
                    GUILayout.Label("Sea level: " + advancedWorld.State.worldEdits.seaLevelOffset.ToString("0.00"));
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Sea −")) advancedWorld.AdjustSeaLevel(-0.1f);
                    if (GUILayout.Button("Sea +")) advancedWorld.AdjustSeaLevel(0.1f);
                    GUILayout.EndHorizontal();

                    GUILayout.Label("Climate: " + advancedWorld.State.worldEdits.globalTemperatureOffset.ToString("0.0") + " °C");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Cool")) advancedWorld.AdjustClimate(-1f);
                    if (GUILayout.Button("Warm")) advancedWorld.AdjustClimate(1f);
                    GUILayout.EndHorizontal();

                    GUILayout.Label("Vegetation: " + advancedWorld.State.worldEdits.vegetationBoost.ToString("0.0") + "×");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Less green")) advancedWorld.SetVegetation(advancedWorld.State.worldEdits.vegetationBoost - 0.25f);
                    if (GUILayout.Button("More green")) advancedWorld.SetVegetation(advancedWorld.State.worldEdits.vegetationBoost + 0.25f);
                    GUILayout.EndHorizontal();

                    GUILayout.Label("Resource multiplier: " + advancedWorld.State.worldEdits.resourceMultiplier.ToString("0.0") + "×");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("− 0.5×")) advancedWorld.SetResourceMultiplier(advancedWorld.State.worldEdits.resourceMultiplier - 0.5f);
                    if (GUILayout.Button("+ 0.5×")) advancedWorld.SetResourceMultiplier(advancedWorld.State.worldEdits.resourceMultiplier + 0.5f);
                    GUILayout.EndHorizontal();

                    if (GUILayout.Button(advancedWorld.State.worldEdits.pausedByPlayer
                        ? "Resume advanced world systems" : "Pause advanced world systems"))
                        advancedWorld.ToggleAdvancedPause();
                }
            }
            if (controls.Mode == WorldControlMode.HumanMode)
                GUILayout.Label("Tap the planet surface to move the selected human.");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
