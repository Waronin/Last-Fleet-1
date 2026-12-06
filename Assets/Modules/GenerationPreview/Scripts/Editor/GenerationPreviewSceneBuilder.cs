using LastFleet.AbandonedShips;
using LastFleet.CameraControl;
using LastFleet.CameraControl.Editor;
using LastFleet.Dialogue;
using LastFleet.Combat;
using LastFleet.Exploration;
using LastFleet.FleetJump;
using LastFleet.FleetModules;
using LastFleet.Galaxy;
using LastFleet.Hud;
using LastFleet.Inspection;
using LastFleet.Jammers;
using LastFleet.LateSignals;
using LastFleet.Mines;
using LastFleet.Mining;
using LastFleet.People;
using LastFleet.Provisions;
using LastFleet.Pursuit;
using LastFleet.Quests;
using LastFleet.Repairs;
using LastFleet.TacticalWeapons;
using LastFleet.Rewards;
using LastFleet.RunEnd;
using LastFleet.Stations;
using LastFleet.Stations.Editor;
using LastFleet.StrandedShips;
using LastFleet.Shared.Editor;
using LastFleet.ShipControl;
using LastFleet.Ships;
using LastFleet.Ships.Editor;
using LastFleet.Space;
using LastFleet.Space.Editor;
using LastFleet.StarSystem;
using LastFleet.Tutorial;
using LastFleet.Zones;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LastFleet.GenerationPreview.Editor
{
    /// <summary>
    /// Builds the generation preview scene: starfield backdrop, star map, star system view and an
    /// RTS camera. Menu: Last Fleet / Create Generation Preview Scene.
    /// </summary>
    public static class GenerationPreviewSceneBuilder
    {
        const string ModuleRoot = "Assets/Modules/GenerationPreview";
        const string SceneFolder = ModuleRoot + "/Scenes";
        const string ScenePath = SceneFolder + "/GenerationPreview.unity";
        const string LitMaterialPath = ModuleRoot + "/Graphics/Blockout/BlockoutLit.mat";
        const string UnlitMaterialPath = ModuleRoot + "/Graphics/Blockout/BlockoutUnlit.mat";
        const string LitShaderName = "Universal Render Pipeline/Lit";
        const string UnlitShaderName = "Universal Render Pipeline/Unlit";
        const float InitialBoundsRadius = 500f;
        const float InitialCameraDistance = 600f;
        static readonly Vector3 ZoneWorldOrigin = new Vector3(6000f, 0f, 0f);

        [MenuItem("Last Fleet/Create Generation Preview Scene")]
        static void CreateFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Generation preview exists", $"Overwrite {ScenePath}?", "Overwrite", "Cancel"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Build();
        }

        public static void Build()
        {
            Material litMaterial = EditorAssetUtility.LoadOrCreateMaterial(LitMaterialPath, LitShaderName);
            Material unlitMaterial = EditorAssetUtility.LoadOrCreateMaterial(UnlitMaterialPath, UnlitShaderName);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // No sun on the maps: in the system map the star lights the planets; zones use the zone sun.
            SpaceEnvironment environment = SpaceSceneFactory.CreateEnvironment(null);
            SpaceSceneFactory.CreateGlobalVolume();
            RtsCameraRig cameraRig = CameraRigFactory.Create(Vector3.zero, InitialBoundsRadius, InitialCameraDistance);
            ZoneWorld zoneWorld = CreateZoneWorld(litMaterial, unlitMaterial);

            GameObject mapObject = new GameObject("Galaxy Map View");
            GalaxyMapView mapView = mapObject.AddComponent<GalaxyMapView>();
            EditorAssetUtility.SetReferences(mapView, ("_markerMaterial", unlitMaterial), ("_lineMaterial", unlitMaterial));

            GameObject systemObject = new GameObject("Star System View");
            StarSystemView systemView = systemObject.AddComponent<StarSystemView>();
            EditorAssetUtility.SetReferences(systemView, ("_bodyMaterial", litMaterial), ("_glowMaterial", unlitMaterial));

            GameObject shipsObject = new GameObject("Ships");
            ShipRegistry shipRegistry = shipsObject.AddComponent<ShipRegistry>();
            EditorAssetUtility.SetReferences(shipRegistry, ("_zoneWorld", zoneWorld), ("_camera", cameraRig.Camera));
            // The enemy keeps its own registry, so fleet systems such as mining or recall never see its ships.
            GameObject proninObject = new GameObject("Pronin Ships");
            ShipRegistry proninRegistry = proninObject.AddComponent<ShipRegistry>();
            SerializedObject proninData = new SerializedObject(proninRegistry);
            EditorAssetUtility.FindProperty(proninData, "_allegiance").enumValueIndex = (int)Allegiance.Pronin;
            proninData.ApplyModifiedPropertiesWithoutUndo();
            EditorAssetUtility.SetReferences(proninRegistry, ("_zoneWorld", zoneWorld), ("_camera", cameraRig.Camera));
            // Stranded hulks are a side of their own: the Pronin hunt them, the fleet's systems never see them.
            GameObject strandedObject = new GameObject("Stranded Ships");
            ShipRegistry strandedRegistry = strandedObject.AddComponent<ShipRegistry>();
            SerializedObject strandedRegistryData = new SerializedObject(strandedRegistry);
            EditorAssetUtility.FindProperty(strandedRegistryData, "_allegiance").enumValueIndex = (int)Allegiance.Stranded;
            strandedRegistryData.ApplyModifiedPropertiesWithoutUndo();
            EditorAssetUtility.SetReferences(strandedRegistry, ("_zoneWorld", zoneWorld), ("_camera", cameraRig.Camera));
            // Rocks, stations and capital ships of both sides are flown around and give cover.
            ObstacleField obstacles = shipsObject.AddComponent<ObstacleField>();
            SerializedObject obstacleData = new SerializedObject(obstacles);
            SerializedProperty registries = EditorAssetUtility.FindProperty(obstacleData, "_registries");
            registries.arraySize = 2;
            registries.GetArrayElementAtIndex(0).objectReferenceValue = shipRegistry;
            registries.GetArrayElementAtIndex(1).objectReferenceValue = proninRegistry;
            obstacleData.ApplyModifiedPropertiesWithoutUndo();
            EditorAssetUtility.SetReferences(shipRegistry, ("_obstacles", obstacles));
            EditorAssetUtility.SetReferences(proninRegistry, ("_obstacles", obstacles));
            CombatService combat = shipsObject.AddComponent<CombatService>();
            EditorAssetUtility.SetReferences(combat, ("_fleet", shipRegistry), ("_obstacles", obstacles));
            SerializedObject combatData = new SerializedObject(combat);
            SerializedProperty otherSides = EditorAssetUtility.FindProperty(combatData, "_otherSides");
            otherSides.arraySize = 2;
            otherSides.GetArrayElementAtIndex(0).objectReferenceValue = proninRegistry;
            otherSides.GetArrayElementAtIndex(1).objectReferenceValue = strandedRegistry;
            combatData.ApplyModifiedPropertiesWithoutUndo();

            ShipCommandInput shipInput = shipsObject.AddComponent<ShipCommandInput>();
            EditorAssetUtility.SetReferences(shipInput, ("_camera", cameraRig.Camera), ("_registry", shipRegistry), ("_combat", combat));
            ControlGroupInput groupInput = shipsObject.AddComponent<ControlGroupInput>();
            EditorAssetUtility.SetReferences(groupInput, ("_commandInput", shipInput), ("_registry", shipRegistry));
            HangarCommandInput hangarInput = shipsObject.AddComponent<HangarCommandInput>();
            EditorAssetUtility.SetReferences(hangarInput, ("_commandInput", shipInput), ("_registry", shipRegistry));
            FuelReturnService fuelReturn = shipsObject.AddComponent<FuelReturnService>();
            EditorAssetUtility.SetReferences(fuelReturn, ("_registry", shipRegistry));
            MiningCoordinator mining = shipsObject.AddComponent<MiningCoordinator>();
            EditorAssetUtility.SetReferences(mining, ("_registry", shipRegistry));
            ScoutingService scouting = shipsObject.AddComponent<ScoutingService>();
            EditorAssetUtility.SetReferences(scouting, ("_registry", shipRegistry));
            DockingService docking = shipsObject.AddComponent<DockingService>();
            EditorAssetUtility.SetReferences(docking, ("_registry", shipRegistry));
            EditorAssetUtility.SetReferences(shipInput, ("_scouting", scouting), ("_docking", docking));
            SearchService search = shipsObject.AddComponent<SearchService>();
            EditorAssetUtility.SetReferences(search, ("_docking", docking));
            RewardDelivery rewards = shipsObject.AddComponent<RewardDelivery>();
            EditorAssetUtility.SetReferences(rewards, ("_registry", shipRegistry));
            FleetPopulation population = shipsObject.AddComponent<FleetPopulation>();
            EditorAssetUtility.SetReferences(population, ("_registry", shipRegistry));
            EvacuationService evacuation = shipsObject.AddComponent<EvacuationService>();
            EditorAssetUtility.SetReferences(evacuation, ("_fleet", shipRegistry), ("_docking", docking), ("_zoneWorld", zoneWorld));
            FleetWaterSupply water = shipsObject.AddComponent<FleetWaterSupply>();
            EditorAssetUtility.SetReferences(water, ("_registry", shipRegistry), ("_population", population));
            RepairService repairs = shipsObject.AddComponent<RepairService>();
            EditorAssetUtility.SetReferences(repairs, ("_registry", shipRegistry));
            StrandedShipRecovery strandedShips = shipsObject.AddComponent<StrandedShipRecovery>();
            EditorAssetUtility.SetReferences(strandedShips, ("_registry", shipRegistry), ("_docking", docking));
            SerializedObject strandedData = new SerializedObject(strandedShips);
            SerializedProperty capitalPrefabs = EditorAssetUtility.FindProperty(strandedData, "_shipPrefabs");
            ShipAgent[] recoverable =
            {
                ShipPrefabBuilder.LoadOrCreateLiner(), ShipPrefabBuilder.LoadOrCreateRefinery(), ShipPrefabBuilder.LoadOrCreateTanker(),
                CombatShipPrefabBuilder.LoadOrCreateCruiser()
            };
            capitalPrefabs.arraySize = recoverable.Length;
            for (int i = 0; i < recoverable.Length; i++)
            {
                capitalPrefabs.GetArrayElementAtIndex(i).objectReferenceValue = recoverable[i];
            }
            strandedData.ApplyModifiedPropertiesWithoutUndo();
            StrandedHulkBodies hulkBodies = shipsObject.AddComponent<StrandedHulkBodies>();
            EditorAssetUtility.SetReferences(hulkBodies, ("_zoneWorld", zoneWorld), ("_stranded", strandedRegistry), ("_recovery", strandedShips),
                ("_docking", docking), ("_hulkPrefab", CombatShipPrefabBuilder.LoadOrCreateStrandedHulk()));
            AbandonedShipBodies abandonedShips = shipsObject.AddComponent<AbandonedShipBodies>();
            EditorAssetUtility.SetReferences(abandonedShips, ("_zoneWorld", zoneWorld), ("_stranded", strandedRegistry),
                ("_shuttlePrefab", ShipPrefabBuilder.LoadOrCreateShuttle()), ("_harvesterPrefab", ShipPrefabBuilder.LoadOrCreateHarvester()),
                ("_fighterPrefab", CombatShipPrefabBuilder.LoadOrCreateFighter()));
            CrewTransferService crewTransfer = shipsObject.AddComponent<CrewTransferService>();
            EditorAssetUtility.SetReferences(crewTransfer, ("_fleet", shipRegistry), ("_stranded", strandedRegistry), ("_abandoned", abandonedShips));
            EditorAssetUtility.SetReferences(shipInput, ("_crewTransfer", crewTransfer));
            EmpService emp = shipsObject.AddComponent<EmpService>();
            EditorAssetUtility.SetReferences(emp, ("_fleet", shipRegistry), ("_pronin", proninRegistry),
                ("_missilePrefab", TacticalWeaponPrefabBuilder.LoadOrCreateMissile()), ("_blastPrefab", TacticalWeaponPrefabBuilder.LoadOrCreateBlast()));
            EmpTargetingInput empTargeting = shipsObject.AddComponent<EmpTargetingInput>();
            EditorAssetUtility.SetReferences(empTargeting, ("_camera", cameraRig.Camera), ("_commandInput", shipInput), ("_emp", emp),
                ("_previewMaterial", TacticalWeaponPrefabBuilder.LoadOrCreateTargetingMaterial()));
            MineService mines = shipsObject.AddComponent<MineService>();
            EditorAssetUtility.SetReferences(mines, ("_fleet", shipRegistry), ("_pronin", proninRegistry), ("_combat", combat),
                ("_minePrefab", MinePrefabBuilder.LoadOrCreateMine()), ("_fieldPrefab", MinePrefabBuilder.LoadOrCreateField()),
                ("_explosionPrefab", CombatEffectsBuilder.LoadOrCreateExplosion()));
            MineFieldTargetingInput mineTargeting = shipsObject.AddComponent<MineFieldTargetingInput>();
            EditorAssetUtility.SetReferences(mineTargeting, ("_camera", cameraRig.Camera), ("_commandInput", shipInput), ("_mines", mines),
                ("_previewMaterial", MinePrefabBuilder.LoadOrCreatePlacingMaterial()));
            // Stunned ships of both sides get a ring, so the player sees whom the EMP holds.
            StunMarkerView stunMarkers = shipsObject.AddComponent<StunMarkerView>();
            SerializedObject stunMarkerData = new SerializedObject(stunMarkers);
            SerializedProperty markedRegistries = EditorAssetUtility.FindProperty(stunMarkerData, "_registries");
            markedRegistries.arraySize = 2;
            markedRegistries.GetArrayElementAtIndex(0).objectReferenceValue = shipRegistry;
            markedRegistries.GetArrayElementAtIndex(1).objectReferenceValue = proninRegistry;
            EditorAssetUtility.FindProperty(stunMarkerData, "_ringMaterial").objectReferenceValue = TacticalWeaponPrefabBuilder.LoadOrCreateStunMarkerMaterial();
            stunMarkerData.ApplyModifiedPropertiesWithoutUndo();
            CrewRecruitment recruitment = shipsObject.AddComponent<CrewRecruitment>();
            EditorAssetUtility.SetReferences(recruitment, ("_registry", shipRegistry));

            HudContextMenu contextMenu = CreateContextMenu(shipInput);
            HudFeed feed = CreateFeed(shipInput);

            HudSelectionPanel selectionPanel = CreateSelectionPanel(shipRegistry, shipInput);

            GameObject pursuitObject = new GameObject("Pursuit Clock");
            PursuitClock pursuit = pursuitObject.AddComponent<PursuitClock>();
            LateSignalReceiver lateSignals = pursuitObject.AddComponent<LateSignalReceiver>();
            EditorAssetUtility.SetReferences(lateSignals, ("_pursuit", pursuit), ("_fleet", shipRegistry));
            ProninAttack proninAttack = pursuitObject.AddComponent<ProninAttack>();
            EditorAssetUtility.SetReferences(proninAttack, ("_pursuit", pursuit), ("_zoneWorld", zoneWorld),
                ("_fleet", shipRegistry), ("_pronin", proninRegistry),
                ("_carrierPrefab", CombatShipPrefabBuilder.LoadOrCreateProninCarrier()),
                ("_fighterPrefab", CombatShipPrefabBuilder.LoadOrCreateProninFighter()),
                ("_bomberPrefab", BomberPrefabBuilder.LoadOrCreateBomber()),
                ("_jammerPrefab", JammerPrefabBuilder.LoadOrCreateJammer()));

            FleetJumpService fleetJump = pursuitObject.AddComponent<FleetJumpService>();
            EditorAssetUtility.SetReferences(fleetJump, ("_fleet", shipRegistry));
            JammerService jammers = pursuitObject.AddComponent<JammerService>();
            EditorAssetUtility.SetReferences(jammers, ("_fleet", shipRegistry), ("_pronin", proninRegistry), ("_zoneWorld", zoneWorld),
                ("_fleetJump", fleetJump));
            HudJumpPanel jumpPanel = CreateJumpPanel(fleetJump, shipRegistry, hangarInput, shipInput);

            FleetModuleService fleetModules = shipsObject.AddComponent<FleetModuleService>();
            EditorAssetUtility.SetReferences(fleetModules, ("_fleet", shipRegistry), ("_rewards", rewards));
            HudModuleWindow fleetModuleWindow = CreateModuleWindow(fleetModules, shipInput);

            HudTopBar topBar = CreateTopBar(pursuit, fleetJump, mining, water, population, shipInput, fleetModuleWindow);
            HudFleetRoster fleetRoster = CreateFleetRoster(shipRegistry, shipInput);

            GameObject questObject = new GameObject("Quests");
            DialogueService dialogue = questObject.AddComponent<DialogueService>();
            CreateDialogueWindow(dialogue, shipInput);
            DistressCallRadio distressCalls = pursuitObject.AddComponent<DistressCallRadio>();
            EditorAssetUtility.SetReferences(distressCalls, ("_receiver", lateSignals), ("_dialogue", dialogue), ("_scouting", scouting));
            QuestDirector quests = questObject.AddComponent<QuestDirector>();
            EditorAssetUtility.SetReferences(quests, ("_fleet", shipRegistry), ("_pronin", proninRegistry), ("_zoneWorld", zoneWorld),
                ("_search", search), ("_dialogue", dialogue),
                ("_shuttlePrefab", ShipPrefabBuilder.LoadOrCreateShuttle()),
                ("_proninFighterPrefab", CombatShipPrefabBuilder.LoadOrCreateProninFighter()),
                ("_guardFighterPrefab", CombatShipPrefabBuilder.LoadOrCreateStationGuard()),
                ("_explosionPrefab",CombatEffectsBuilder.LoadOrCreateExplosion()));
            StationRequestBoard requests = questObject.AddComponent<StationRequestBoard>();
            EditorAssetUtility.SetReferences(requests, ("_zoneWorld", zoneWorld), ("_fleet", shipRegistry), ("_dialogue", dialogue),
                ("_rewards", rewards));
            HudQuestPanel questPanel = CreateQuestPanel(quests, requests, shipInput);
            HudZoneStrip zoneStrip = CreateZoneStrip(shipRegistry, proninRegistry, shipInput, quests);
            EditorAssetUtility.SetReferences(jumpPanel, ("_quests", quests));

            HudRunEndWindow runEndWindow = CreateRunEndWindow(shipInput);

            GameObject prologueObject = new GameObject("Prologue");
            PrologueDirector prologue = prologueObject.AddComponent<PrologueDirector>();
            EditorAssetUtility.SetReferences(prologue, ("_dialogue", dialogue), ("_fleet", shipRegistry), ("_pronin", proninRegistry),
                ("_zoneWorld", zoneWorld), ("_search", search), ("_mining", mining),
                ("_proninFighterPrefab", CombatShipPrefabBuilder.LoadOrCreateProninFighter()));
            PrologueObjectivePanel prologuePanel = prologueObject.AddComponent<PrologueObjectivePanel>();
            EditorAssetUtility.SetReferences(prologuePanel, ("_prologue", prologue), ("_shipInput", shipInput));

            GameObject previewObject = new GameObject("Generation Preview");
            GenerationPreviewController preview = previewObject.AddComponent<GenerationPreviewController>();
            EditorAssetUtility.SetReferences(preview,
                ("_galaxyMapView", mapView), ("_starSystemView", systemView), ("_zoneWorld", zoneWorld),
                ("_environment", environment), ("_cameraRig", cameraRig), ("_shipRegistry", shipRegistry),
                ("_shipInput", shipInput), ("_groupInput", groupInput), ("_hangarInput", hangarInput), ("_mining", mining),
                ("_scouting", scouting), ("_population", population), ("_docking", docking), ("_search", search), ("_rewards", rewards), ("_combat", combat), ("_pursuit", pursuit), ("_lateSignals", lateSignals), ("_proninAttack", proninAttack), ("_fleetJump", fleetJump), ("_jumpPanel", jumpPanel), ("_topBar", topBar), ("_fleetRoster", fleetRoster), ("_contextMenu", contextMenu), ("_feed", feed), ("_selectionPanel", selectionPanel), ("_questPanel", questPanel), ("_zoneStrip", zoneStrip), ("_moduleWindow", fleetModuleWindow), ("_quests", quests),
                ("_runEndWindow", runEndWindow), ("_water", water), ("_evacuation", evacuation), ("_requests", requests), ("_repairs", repairs), ("_strandedShips", strandedShips), ("_hulkBodies", hulkBodies), ("_abandonedShips", abandonedShips), ("_crewTransfer", crewTransfer), ("_emp", emp), ("_empTargeting", empTargeting), ("_mines", mines), ("_mineTargeting", mineTargeting), ("_fuelReturn", fuelReturn), ("_fleetModules", fleetModules), ("_prologue", prologue),
                ("_cruiserPrefab", CombatShipPrefabBuilder.LoadOrCreateCruiser()),
                ("_fighterPrefab", CombatShipPrefabBuilder.LoadOrCreateFighter()),
                ("_minelayerPrefab", MinePrefabBuilder.LoadOrCreateMinelayer()),
                ("_refineryPrefab", ShipPrefabBuilder.LoadOrCreateRefinery()),
                ("_tankerPrefab", ShipPrefabBuilder.LoadOrCreateTanker()),
                ("_linerPrefab", ShipPrefabBuilder.LoadOrCreateLiner()),
                ("_shuttlePrefab", ShipPrefabBuilder.LoadOrCreateShuttle()),
                ("_harvesterPrefab", ShipPrefabBuilder.LoadOrCreateHarvester()));
            RunTallyRecorder runTally = previewObject.AddComponent<RunTallyRecorder>();
            EditorAssetUtility.SetReferences(runTally, ("_controller", preview), ("_fleet", shipRegistry), ("_population", population),
                ("_quests", quests), ("_water", water), ("_strandedShips", strandedShips), ("_crewTransfer", crewTransfer));
            NewRunReset newRunReset = previewObject.AddComponent<NewRunReset>();
            EditorAssetUtility.SetReferences(newRunReset, ("_controller", preview), ("_rewards", rewards), ("_fleetModules", fleetModules),
                ("_fleetModuleWindow", fleetModuleWindow), ("_water", water));
            CapitalShipLossWatch lossWatch = previewObject.AddComponent<CapitalShipLossWatch>();
            EditorAssetUtility.SetReferences(lossWatch, ("_fleet", shipRegistry));
            RunEndFlow runEnd = previewObject.AddComponent<RunEndFlow>();
            EditorAssetUtility.SetReferences(runEnd, ("_controller", preview), ("_quests", quests), ("_dialogue", dialogue),
                ("_fleet", shipRegistry), ("_population", population), ("_window", runEndWindow), ("_tally", runTally),
                ("_lossWatch", lossWatch));
            GenerationPreviewOverlay overlay = previewObject.AddComponent<GenerationPreviewOverlay>();
            EditorAssetUtility.SetReferences(overlay, ("_controller", preview));
            DeveloperRaidInput raid = previewObject.AddComponent<DeveloperRaidInput>();
            EditorAssetUtility.SetReferences(raid, ("_controller", preview), ("_pronin", proninRegistry),
                ("_proninFighterPrefab", CombatShipPrefabBuilder.LoadOrCreateProninFighter()),
                ("_proninBomberPrefab", BomberPrefabBuilder.LoadOrCreateBomber()),
                ("_proninJammerPrefab", JammerPrefabBuilder.LoadOrCreateJammer()));
            SuccessFeedSources successSources = previewObject.AddComponent<SuccessFeedSources>();
            EditorAssetUtility.SetReferences(successSources, ("_feed", feed), ("_population", population), ("_combat", combat),
                ("_rewards", rewards), ("_mining", mining), ("_water", water), ("_strandedShips", strandedShips), ("_crewTransfer", crewTransfer));

            EditorAssetUtility.EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorAssetUtility.AddSceneToBuildSettings(ScenePath, true);
            Debug.Log($"Generation preview scene created at {ScenePath}.");
        }

        const string HudFolder = "Assets/Modules/Hud/UI";

        static HudTopBar CreateTopBar(PursuitClock pursuit, FleetJumpService fleetJump, MiningCoordinator mining, FleetWaterSupply water,
            FleetPopulation population, ShipCommandInput shipInput, HudModuleWindow moduleWindow)
        {
            GameObject topBarObject = new GameObject("HUD Top Bar");
            UIDocument document = topBarObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudTopBar.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD top bar layout " + HudFolder + "/HudTopBar.uxml is missing.");
            }
            HudTopBar topBar = topBarObject.AddComponent<HudTopBar>();
            EditorAssetUtility.SetReferences(topBar, ("_document", document), ("_pursuit", pursuit), ("_fleetJump", fleetJump),
                ("_mining", mining), ("_water", water), ("_population", population), ("_shipInput", shipInput),
                ("_moduleWindow", moduleWindow));
            return topBar;
        }

        static HudFleetRoster CreateFleetRoster(ShipRegistry fleet, ShipCommandInput shipInput)
        {
            GameObject rosterObject = new GameObject("HUD Fleet Roster");
            UIDocument document = rosterObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudFleetRoster.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD fleet roster layout " + HudFolder + "/HudFleetRoster.uxml is missing.");
            }
            HudFleetRoster roster = rosterObject.AddComponent<HudFleetRoster>();
            EditorAssetUtility.SetReferences(roster, ("_document", document), ("_fleet", fleet), ("_shipInput", shipInput));
            return roster;
        }

        static HudFeed CreateFeed(ShipCommandInput shipInput)
        {
            GameObject feedObject = new GameObject("HUD Feed");
            UIDocument document = feedObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudFeed.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD feed layout " + HudFolder + "/HudFeed.uxml is missing.");
            }
            HudFeed feed = feedObject.AddComponent<HudFeed>();
            EditorAssetUtility.SetReferences(feed, ("_document", document), ("_shipInput", shipInput));
            return feed;
        }

        static HudModuleWindow CreateModuleWindow(FleetModuleService modules, ShipCommandInput shipInput)
        {
            GameObject windowObject = new GameObject("HUD Module Window");
            UIDocument document = windowObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudModuleWindow.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD module window layout " + HudFolder + "/HudModuleWindow.uxml is missing.");
            }
            HudModuleWindow window = windowObject.AddComponent<HudModuleWindow>();
            EditorAssetUtility.SetReferences(window, ("_document", document), ("_modules", modules), ("_shipInput", shipInput));
            return window;
        }

        static void CreateDialogueWindow(DialogueService dialogue, ShipCommandInput shipInput)
        {
            GameObject windowObject = new GameObject("HUD Dialogue Window");
            UIDocument document = windowObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudDialogueWindow.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD dialogue window layout " + HudFolder + "/HudDialogueWindow.uxml is missing.");
            }
            HudDialogueWindow window = windowObject.AddComponent<HudDialogueWindow>();
            EditorAssetUtility.SetReferences(window, ("_document", document), ("_dialogue", dialogue), ("_shipInput", shipInput));
        }

        static HudRunEndWindow CreateRunEndWindow(ShipCommandInput shipInput)
        {
            GameObject windowObject = new GameObject("HUD Run End");
            UIDocument document = windowObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            // Above every other HUD document, the context menu included: the veil covers the whole screen.
            document.sortingOrder = 100f;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudRunEndWindow.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD end screen layout " + HudFolder + "/HudRunEndWindow.uxml is missing.");
            }
            HudRunEndWindow window = windowObject.AddComponent<HudRunEndWindow>();
            EditorAssetUtility.SetReferences(window, ("_document", document), ("_shipInput", shipInput));
            return window;
        }

        static HudZoneStrip CreateZoneStrip(ShipRegistry fleet, ShipRegistry enemies, ShipCommandInput shipInput, QuestDirector quests)
        {
            GameObject stripObject = new GameObject("HUD Zone Strip");
            UIDocument document = stripObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudZoneStrip.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD zone strip layout " + HudFolder + "/HudZoneStrip.uxml is missing.");
            }
            HudZoneStrip strip = stripObject.AddComponent<HudZoneStrip>();
            EditorAssetUtility.SetReferences(strip, ("_document", document), ("_fleet", fleet), ("_enemies", enemies), ("_shipInput", shipInput), ("_quests", quests));
            return strip;
        }

        static HudQuestPanel CreateQuestPanel(QuestDirector quests, StationRequestBoard requests, ShipCommandInput shipInput)
        {
            GameObject panelObject = new GameObject("HUD Quest Panel");
            UIDocument document = panelObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudQuestPanel.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD quest panel layout " + HudFolder + "/HudQuestPanel.uxml is missing.");
            }
            HudQuestPanel panel = panelObject.AddComponent<HudQuestPanel>();
            EditorAssetUtility.SetReferences(panel, ("_document", document), ("_quests", quests), ("_shipInput", shipInput), ("_requests", requests));
            return panel;
        }

        static HudSelectionPanel CreateSelectionPanel(ShipRegistry fleet, ShipCommandInput shipInput)
        {
            GameObject panelObject = new GameObject("HUD Selection Panel");
            UIDocument document = panelObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudSelectionPanel.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD selection panel layout " + HudFolder + "/HudSelectionPanel.uxml is missing.");
            }
            HudSelectionPanel panel = panelObject.AddComponent<HudSelectionPanel>();
            EditorAssetUtility.SetReferences(panel, ("_document", document), ("_fleet", fleet), ("_shipInput", shipInput));
            return panel;
        }

        static HudJumpPanel CreateJumpPanel(FleetJumpService fleetJump, ShipRegistry fleet, HangarCommandInput hangarInput, ShipCommandInput shipInput)
        {
            GameObject panelObject = new GameObject("HUD Jump Panel");
            UIDocument document = panelObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudJumpPanel.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD jump panel layout " + HudFolder + "/HudJumpPanel.uxml is missing.");
            }
            HudJumpPanel panel = panelObject.AddComponent<HudJumpPanel>();
            EditorAssetUtility.SetReferences(panel, ("_document", document), ("_fleetJump", fleetJump), ("_fleet", fleet), ("_hangarInput", hangarInput),
                ("_shipInput", shipInput));
            return panel;
        }

        static HudContextMenu CreateContextMenu(ShipCommandInput shipInput)
        {
            GameObject menuObject = new GameObject("HUD Context Menu");
            UIDocument document = menuObject.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreateHudPanelSettings();
            // Above the other HUD documents: the menu opens over the roster when an object sits behind it.
            document.sortingOrder = 10f;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudFolder + "/HudContextMenu.uxml");
            if (document.visualTreeAsset == null)
            {
                throw new System.InvalidOperationException("The HUD context menu layout " + HudFolder + "/HudContextMenu.uxml is missing.");
            }
            HudContextMenu menu = menuObject.AddComponent<HudContextMenu>();
            EditorAssetUtility.SetReferences(menu, ("_document", document), ("_shipInput", shipInput));
            return menu;
        }

        /// <summary>One panel for all UI Toolkit HUD documents, in screen pixels like the IMGUI panels beside it.</summary>
        static PanelSettings LoadOrCreateHudPanelSettings()
        {
            string path = HudFolder + "/HudPanelSettings.asset";
            PanelSettings settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings != null)
            {
                return settings;
            }
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(HudFolder + "/HudTheme.tss");
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = 1f;
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        static ZoneWorld CreateZoneWorld(Material litMaterial, Material unlitMaterial)
        {
            GameObject sunObject = new GameObject("Zone Sun");
            Light zoneSun = sunObject.AddComponent<Light>();
            zoneSun.type = LightType.Directional;
            zoneSun.color = new Color(1f, 0.95f, 0.88f);
            zoneSun.intensity = 1.6f;
            zoneSun.shadows = LightShadows.None;
            zoneSun.enabled = false;

            // Far from the maps at the origin, so zones never appear in the map views.
            GameObject worldObject = new GameObject("Zone World");
            worldObject.transform.position = ZoneWorldOrigin;
            worldObject.SetActive(false);
            ZoneWorld zoneWorld = worldObject.AddComponent<ZoneWorld>();
            EditorAssetUtility.SetReferences(zoneWorld,
                ("_gridMaterial", SpaceSceneFactory.LoadOrCreateGridMaterial()), ("_bodyMaterial", litMaterial),
                ("_glowMaterial", unlitMaterial), ("_zoneSun", zoneSun), ("_stationViews", StationPrefabBuilder.LoadOrCreateCatalog()));
            worldObject.SetActive(true);
            return zoneWorld;
        }
    }
}
