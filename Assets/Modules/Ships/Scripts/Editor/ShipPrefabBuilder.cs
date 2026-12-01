using LastFleet.Exploration;
using LastFleet.Mining;
using LastFleet.People;
using LastFleet.Rewards;
using LastFleet.Shared.Editor;
using LastFleet.Stations;
using LastFleet.Zones;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFleet.Ships.Editor
{
    /// <summary>
    /// Creates the blockout ship prefabs with their movement profiles and materials.
    /// Game scale (GDD): a harvester looks like about 200 m (2 units), the refinery about 1 km (10 units),
    /// the tanker about 1.2 km (12 units), the liner about 1.6 km (16 units).
    /// Menu: Last Fleet / Rebuild Ship Prefabs.
    /// </summary>
    public static class ShipPrefabBuilder
    {
        const string ModuleRoot = "Assets/Modules/Ships";
        internal const string PrefabFolder = ModuleRoot + "/Prefabs";
        const string DataFolder = ModuleRoot + "/Data";
        const string MaterialFolder = ModuleRoot + "/Graphics/Blockout";
        const string HarvesterPrefabPath = PrefabFolder + "/Harvester.prefab";
        const string RefineryPrefabPath = PrefabFolder + "/Refinery.prefab";
        const string LinerPrefabPath = PrefabFolder + "/Liner.prefab";
        const string ShuttlePrefabPath = PrefabFolder + "/Shuttle.prefab";
        const string TankerPrefabPath = PrefabFolder + "/Tanker.prefab";
        // All industrial ships share one profile; the asset keeps the name of the first of them.
        const string IndustrialMovementProfileName = "RefineryMovement";
        internal const string LitShaderName = "Universal Render Pipeline/Lit";
        internal const string UnlitShaderName = "Universal Render Pipeline/Unlit";
        const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
        const float HarvesterHull = 100f;
        const float RefineryHull = 2000f;
        const float LinerHull = 2500f;
        const float TankerHull = 1800f;
        const int LinerHangarCapacity = 6;
        // Capital ships are obstacles and cover, as circles about as wide as their hull is long.
        const float RefineryObstacleRadius = 4.5f;
        const float LinerObstacleRadius = 6.5f;
        const float TankerObstacleRadius = 6f;
        const float ShuttleHull = 80f;
        // Wrecks: small ships yield as much as a Pronin fighter; capital ships break into 6 pieces (900 metal).
        internal const float SmallShipWreckMetal = 25f;
        const int CapitalWreckPieces = 6;
        const float CapitalWreckPieceMetal = 150f;
        const float CapitalWreckPieceRadius = 2.5f;
        const float CapitalWreckSpreadUnits = 4.5f;
        const float ShuttleScanSeconds = 2f;

        // Blockout balance: a harvester tank lasts about 1000 km or 50 AU; the refinery carries enough
        // to refuel its harvesters several times. Zones are 50 km in radius, zone jumps a few AU.
        const float HarvesterTank = 100f;
        const float HarvesterFuelPerKlick = 0.1f;
        const float HarvesterFuelPerAU = 2f;
        const float RefineryTank = 5000f;
        const float RefineryFuelPerKlick = 1f;
        const float RefineryFuelPerAU = 50f;
        const float LinerTank = 4000f;
        const float LinerFuelPerKlick = 1f;
        const float LinerFuelPerAU = 40f;
        const float ShuttleTank = 120f;
        const float ShuttleFuelPerKlick = 0.08f;
        const float ShuttleFuelPerAU = 1.5f;
        // The tanker's own drive burns like the refinery's. Its store holds four times the refinery's
        // tank and arrives filled to 40 %, a reserve for a few jumps (GDD: about 3 fleet jumps at start).
        const float TankerTank = 5000f;
        const float TankerFuelPerKlick = 1f;
        const float TankerFuelPerAU = 50f;
        const float TankerFuelStoreCapacity = 20000f;
        const float TankerStartingFuel = 8000f;
        // Half the refinery's water store: about 17 minutes for the starting population (see FleetWaterSupply).
        const float RefineryStartingWater = 2500f;
        // Six times the first value: two harvester squads took only about 5 minutes to fill 5000.
        const float RefineryMetalCapacity = 30000f;

        // GDD: capital ships start below capacity, so rescued people have room.
        const int RefineryPassengerCapacity = 1200;
        const int RefineryStartingPassengers = 800;
        const int LinerPassengerCapacity = 8000;
        const int LinerStartingPassengers = 6000;
        const int TankerPassengerCapacity = 600;
        const int TankerStartingPassengers = 400;
        // A shuttle carries more people than any other small ship (GDD: Small ships), and starts empty.
        const int ShuttleSeats = 40;

        // Crew of small ships: a harvester needs a pilot and two for mining, a shuttle two pilots.
        const int HarvesterCrew = 3;
        const int ShuttleCrew = 2;
        const float AirlockCollarHalfDepthUnits = 0.06f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Industrial design language (GDD): angular, yellow-black warning colors, rust, warm orange engines.
        static readonly Color HarvesterHullColor = new Color(0.85f, 0.7f, 0.2f);
        static readonly Color CargoColor = new Color(0.25f, 0.25f, 0.28f);
        static readonly Color RefineryHullColor = new Color(0.32f, 0.32f, 0.34f);
        static readonly Color RustColor = new Color(0.5f, 0.3f, 0.2f);
        static readonly Color WarningColor = new Color(0.9f, 0.75f, 0.1f);
        static readonly Color FuelTankColor = new Color(0.72f, 0.4f, 0.16f);
        internal static readonly Color BayColor = new Color(0.3f, 1.5f, 2f);
        internal static readonly Color EngineColor = new Color(4f, 1.8f, 0.5f);
        static readonly Color TrailColor = new Color(1f, 0.5f, 0.15f);

        // Civilian design language (GDD): bright, rounded, many windows, faded advertising.
        static readonly Color LinerHullColor = new Color(0.86f, 0.87f, 0.83f);
        static readonly Color LinerAccentColor = new Color(0.35f, 0.5f, 0.65f);
        static readonly Color WindowColor = new Color(2f, 1.8f, 1.3f);
        static readonly Color AdvertisingColor = new Color(0.62f, 0.32f, 0.3f);

        [MenuItem("Last Fleet/Rebuild Ship Prefabs")]
        public static void RebuildAll()
        {
            AssetDatabase.DeleteAsset(HarvesterPrefabPath);
            AssetDatabase.DeleteAsset(RefineryPrefabPath);
            AssetDatabase.DeleteAsset(LinerPrefabPath);
            AssetDatabase.DeleteAsset(ShuttlePrefabPath);
            AssetDatabase.DeleteAsset(TankerPrefabPath);
            LoadOrCreateHarvester();
            LoadOrCreateRefinery();
            LoadOrCreateLiner();
            LoadOrCreateShuttle();
            LoadOrCreateTanker();
            CombatShipPrefabBuilder.RebuildAll();
            MinePrefabBuilder.RebuildAll();
            BomberPrefabBuilder.RebuildAll();
            JammerPrefabBuilder.RebuildAll();
        }

        public static ShipAgent LoadOrCreateHarvester()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(HarvesterPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Harvester");
            Material hull = LoadOrCreateMaterial("HarvesterHull", LitShaderName, HarvesterHullColor);
            Material cargo = LoadOrCreateMaterial("HarvesterCargo", LitShaderName, CargoColor);

            // Everything visible sits under Model, so mining can clamp the model onto a rock while the
            // ship's gameplay position stays at its mining slot.
            Transform model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            CreatePart(model, PrimitiveType.Cube, "Hull", hull, new Vector3(0f, 0f, 0.2f), new Vector3(0.6f, 0.4f, 1.6f));
            CreatePart(model, PrimitiveType.Cube, "Cargo Left", cargo, new Vector3(-0.5f, 0f, -0.1f), new Vector3(0.4f, 0.35f, 1f));
            CreatePart(model, PrimitiveType.Cube, "Cargo Right", cargo, new Vector3(0.5f, 0f, -0.1f), new Vector3(0.4f, 0.35f, 1f));
            CreatePart(model, PrimitiveType.Cube, "Clamp Front", cargo, new Vector3(0f, -0.28f, 0.6f), new Vector3(0.5f, 0.16f, 0.12f));
            CreatePart(model, PrimitiveType.Cube, "Clamp Rear", cargo, new Vector3(0f, -0.28f, -0.3f), new Vector3(0.5f, 0.16f, 0.12f));

            Transform engineGlow = CreatePart(model, PrimitiveType.Sphere, "Engine Glow", Engine(),
                new Vector3(0f, 0f, -0.75f), Vector3.one * 0.35f).transform;
            TrailRenderer trail = CreateTrail(model, new Vector3(0f, 0f, -0.8f), 0.3f, 4f);
            ParticleSystem debris = CreateDebrisParticles(model, new Vector3(0f, -0.35f, 0.15f));
            LineRenderer bracket = CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ShipMovementProfile profile = LoadOrCreateProfile("HarvesterMovement", null);
            EditorAssetUtility.SetReferences(agent, ("_movementProfile", profile));
            AddPresentation(root, engineGlow, trail, bracket, 22f, 1f);
            EditorAssetUtility.SetReferences(root.GetComponent<ShipPresentation>(), ("_model", model));
            AddDurability(root, HarvesterHull);
            AddWreckage(root, SmallShipWreckMetal);
            AddFuel(root, HarvesterTank, HarvesterFuelPerKlick, HarvesterFuelPerAU);
            AddCrew(root, HarvesterCrew);
            StationDocking harvesterDocking = root.AddComponent<StationDocking>();
            EditorAssetUtility.SetReferences(harvesterDocking, ("_airlock", AddAirlock(model, new Vector3(0f, 0f, 1.0f), 0.18f)));
            root.AddComponent<StationSearching>();
            root.AddComponent<ShipRewardHold>();
            root.AddComponent<HarvesterMining>();
            root.AddComponent<ShipScanner>();
            MiningAttachment attachment = root.AddComponent<MiningAttachment>();
            EditorAssetUtility.SetReferences(attachment, ("_model", model), ("_debris", debris));
            return SavePrefab(root, HarvesterPrefabPath);
        }

        public static ShipAgent LoadOrCreateRefinery()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RefineryPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Refinery");
            Material hull = LoadOrCreateMaterial("RefineryHull", LitShaderName, RefineryHullColor);
            Material rust = LoadOrCreateMaterial("RefineryRust", LitShaderName, RustColor);
            Material warning = LoadOrCreateMaterial("RefineryWarning", LitShaderName, WarningColor);
            Material bay = LoadOrCreateMaterial("HangarBay", UnlitShaderName, BayColor);

            CreatePart(root.transform, PrimitiveType.Cube, "Hull", hull, new Vector3(0f, 0f, 0.5f), new Vector3(2.2f, 1.6f, 8f));
            CreatePart(root.transform, PrimitiveType.Cube, "Bridge", hull, new Vector3(0f, 1.1f, 3.8f), new Vector3(1f, 0.6f, 1.2f));
            CreatePart(root.transform, PrimitiveType.Cube, "Processing Port", rust, new Vector3(-1.6f, 0.2f, 1.5f), new Vector3(1.4f, 1.2f, 1.4f));
            CreatePart(root.transform, PrimitiveType.Cube, "Processing Starboard", rust, new Vector3(1.6f, 0.2f, 1.5f), new Vector3(1.4f, 1.2f, 1.4f));
            CreatePart(root.transform, PrimitiveType.Cube, "Ore Silo", rust, new Vector3(0f, 1.3f, -0.5f), new Vector3(1.4f, 1.2f, 1.8f));
            CreatePart(root.transform, PrimitiveType.Cube, "Gantry Port", warning, new Vector3(-1.2f, 0.9f, 0.5f), new Vector3(0.2f, 0.2f, 7f));
            CreatePart(root.transform, PrimitiveType.Cube, "Gantry Starboard", warning, new Vector3(1.2f, 0.9f, 0.5f), new Vector3(0.2f, 0.2f, 7f));
            CreatePart(root.transform, PrimitiveType.Cube, "Hangar Bay Door", bay, new Vector3(1.12f, -0.2f, -1.5f), new Vector3(0.1f, 0.8f, 1.6f));

            // Landing bay on the starboard side; its forward axis points out of the bay.
            Transform bayTransform = new GameObject("Landing Bay").transform;
            bayTransform.SetParent(root.transform, false);
            bayTransform.localPosition = new Vector3(1.4f, 0f, -1.5f);
            bayTransform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            Transform engineGlow = CreateTwinEngines(root.transform, new Vector3(0f, 0f, -3.7f));
            TrailRenderer trail = CreateTrail(root.transform, new Vector3(0f, 0f, -4f), 1.2f, 8f);
            LineRenderer bracket = CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ConfigureAgent(agent, "Refinery", ShipSize.Capital, LoadOrCreateIndustrialProfile(), RefineryObstacleRadius);

            Hangar hangar = root.AddComponent<Hangar>();
            EditorAssetUtility.SetReferences(hangar, ("_bay", bayTransform));
            SupplyStorage storage = root.AddComponent<SupplyStorage>();
            SerializedObject storageData = new SerializedObject(storage);
            EditorAssetUtility.FindProperty(storageData, "_metalCapacity").floatValue = RefineryMetalCapacity;
            EditorAssetUtility.FindProperty(storageData, "_startingWater").floatValue = RefineryStartingWater;
            storageData.ApplyModifiedPropertiesWithoutUndo();
            AddDurability(root, RefineryHull);
            AddCapitalWreckage(root, RefineryObstacleRadius);
            AddFuel(root, RefineryTank, RefineryFuelPerKlick, RefineryFuelPerAU);
            AddPassengers(root, RefineryPassengerCapacity, RefineryStartingPassengers);
            AddPresentation(root, engineGlow, trail, bracket, 34f, 1f);
            return SavePrefab(root, RefineryPrefabPath);
        }

        /// <summary>
        /// Industrial fuel tanker (GDD: space tanker): stores fuel and pumps it into the capital ships
        /// around it. A long spine carrying a row of spherical tanks, built like the refinery from the
        /// industrial parts: same engines, movement, store and warning colors. It has no hangar.
        /// </summary>
        public static ShipAgent LoadOrCreateTanker()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TankerPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Tanker");
            Material hull = LoadOrCreateMaterial("RefineryHull", LitShaderName, RefineryHullColor);
            Material rust = LoadOrCreateMaterial("RefineryRust", LitShaderName, RustColor);
            Material warning = LoadOrCreateMaterial("RefineryWarning", LitShaderName, WarningColor);
            Material fuelTank = LoadOrCreateMaterial("TankerFuelTank", LitShaderName, FuelTankColor);

            CreatePart(root.transform, PrimitiveType.Cube, "Spine", hull, new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.8f, 11f));
            CreatePart(root.transform, PrimitiveType.Cube, "Drive Section", hull, new Vector3(0f, 0f, -4.6f), new Vector3(2f, 1.4f, 2f));
            CreatePart(root.transform, PrimitiveType.Cube, "Bridge", hull, new Vector3(0f, 0.9f, 4.9f), new Vector3(1f, 0.6f, 1.2f));
            float[] tankPositions = { 3.2f, 1.0f, -1.2f, -3.3f };
            for (int i = 0; i < tankPositions.Length; i++)
            {
                CreatePart(root.transform, PrimitiveType.Sphere, $"Fuel Tank {i + 1}", fuelTank, new Vector3(0f, 0f, tankPositions[i]), Vector3.one * 2.1f);
                CreatePart(root.transform, PrimitiveType.Cube, $"Tank Band {i + 1}", warning, new Vector3(0f, 0f, tankPositions[i]), new Vector3(2.2f, 0.25f, 0.3f));
            }
            // Refuelling booms on both flanks, swung out toward the ships it supplies.
            CreatePart(root.transform, PrimitiveType.Cube, "Boom Port", rust, new Vector3(-1.6f, 0.6f, 4.2f), new Vector3(2.4f, 0.15f, 0.15f));
            CreatePart(root.transform, PrimitiveType.Cube, "Boom Starboard", rust, new Vector3(1.6f, 0.6f, 4.2f), new Vector3(2.4f, 0.15f, 0.15f));

            Transform engineGlow = CreateTwinEngines(root.transform, new Vector3(0f, 0f, -5.7f));
            TrailRenderer trail = CreateTrail(root.transform, new Vector3(0f, 0f, -6f), 1.2f, 8f);
            LineRenderer bracket = CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ConfigureAgent(agent, "Tanker", ShipSize.Capital, LoadOrCreateIndustrialProfile(), TankerObstacleRadius);

            SupplyStorage storage = root.AddComponent<SupplyStorage>();
            SerializedObject storageData = new SerializedObject(storage);
            EditorAssetUtility.FindProperty(storageData, "_fuelCapacity").floatValue = TankerFuelStoreCapacity;
            EditorAssetUtility.FindProperty(storageData, "_metalCapacity").floatValue = 0f;
            EditorAssetUtility.FindProperty(storageData, "_waterCapacity").floatValue = 0f;
            EditorAssetUtility.FindProperty(storageData, "_startingFuel").floatValue = TankerStartingFuel;
            storageData.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<FuelTanker>();
            AddDurability(root, TankerHull);
            AddCapitalWreckage(root, TankerObstacleRadius);
            AddFuel(root, TankerTank, TankerFuelPerKlick, TankerFuelPerAU);
            AddPassengers(root, TankerPassengerCapacity, TankerStartingPassengers);
            AddPresentation(root, engineGlow, trail, bracket, 34f, 1f);
            return SavePrefab(root, TankerPrefabPath);
        }

        /// <summary>Civilian passenger liner with a shuttle hangar (GDD: Interplanetary Liner 1).</summary>
        public static ShipAgent LoadOrCreateLiner()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(LinerPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Liner");
            Material hull = LoadOrCreateMaterial("LinerHull", LitShaderName, LinerHullColor);
            Material accent = LoadOrCreateMaterial("LinerAccent", LitShaderName, LinerAccentColor);
            Material advertising = LoadOrCreateMaterial("LinerAdvertising", LitShaderName, AdvertisingColor);
            Material windows = LoadOrCreateMaterial("LinerWindows", UnlitShaderName, WindowColor);
            Material bay = LoadOrCreateMaterial("HangarBay", UnlitShaderName, BayColor);

            // Rounded hull along +z: a long cylinder with spherical bow and stern.
            Renderer body = CreatePart(root.transform, PrimitiveType.Cylinder, "Hull", hull, new Vector3(0f, 0f, 0f), new Vector3(2.4f, 6.5f, 2.4f));
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(root.transform, PrimitiveType.Sphere, "Bow", hull, new Vector3(0f, 0f, 6.5f), new Vector3(2.4f, 2.4f, 3f));
            CreatePart(root.transform, PrimitiveType.Sphere, "Stern", hull, new Vector3(0f, 0f, -6.5f), new Vector3(2.4f, 2.4f, 2f));
            CreatePart(root.transform, PrimitiveType.Capsule, "Bridge", accent, new Vector3(0f, 1.3f, 4.5f), new Vector3(0.9f, 0.45f, 1.6f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(root.transform, PrimitiveType.Cube, "Accent Stripe", accent, new Vector3(0f, -0.9f, 0f), new Vector3(2.2f, 0.25f, 12f));
            CreatePart(root.transform, PrimitiveType.Cube, "Advertising", advertising, new Vector3(0f, 1.15f, -1.5f), new Vector3(1.4f, 0.1f, 3.5f));

            // Rows of lit windows along both flanks.
            for (int row = 0; row < 2; row++)
            {
                float height = 0.45f - row * 0.5f;
                CreatePart(root.transform, PrimitiveType.Cube, $"Windows Port {row + 1}", windows, new Vector3(-1.19f, height, 0.5f), new Vector3(0.05f, 0.12f, 10f));
                CreatePart(root.transform, PrimitiveType.Cube, $"Windows Starboard {row + 1}", windows, new Vector3(1.19f, height, 0.5f), new Vector3(0.05f, 0.12f, 10f));
            }
            CreatePart(root.transform, PrimitiveType.Cube, "Hangar Bay Door", bay, new Vector3(-1.2f, -0.3f, -3.5f), new Vector3(0.1f, 0.7f, 1.6f));

            // Landing bay on the port side; its forward axis points out of the bay.
            Transform bayTransform = new GameObject("Landing Bay").transform;
            bayTransform.SetParent(root.transform, false);
            bayTransform.localPosition = new Vector3(-1.5f, -0.3f, -3.5f);
            bayTransform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            Transform engineGlow = new GameObject("Engine Glow").transform;
            engineGlow.SetParent(root.transform, false);
            engineGlow.localPosition = new Vector3(0f, 0f, -7.4f);
            CreatePart(engineGlow, PrimitiveType.Sphere, "Engine Port", Engine(), new Vector3(-0.7f, 0f, 0f), Vector3.one * 0.7f);
            CreatePart(engineGlow, PrimitiveType.Sphere, "Engine Center", Engine(), new Vector3(0f, 0f, -0.1f), Vector3.one * 0.8f);
            CreatePart(engineGlow, PrimitiveType.Sphere, "Engine Starboard", Engine(), new Vector3(0.7f, 0f, 0f), Vector3.one * 0.7f);
            TrailRenderer trail = CreateTrail(root.transform, new Vector3(0f, 0f, -7.8f), 1.4f, 9f);
            LineRenderer bracket = CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ConfigureAgent(agent, "Liner", ShipSize.Capital, LoadOrCreateProfile("LinerMovement", ConfigureLinerMovement), LinerObstacleRadius);

            Hangar hangar = root.AddComponent<Hangar>();
            SerializedObject hangarData = new SerializedObject(hangar);
            EditorAssetUtility.FindProperty(hangarData, "_bay").objectReferenceValue = bayTransform;
            EditorAssetUtility.FindProperty(hangarData, "_capacity").intValue = LinerHangarCapacity;
            hangarData.ApplyModifiedPropertiesWithoutUndo();
            AddDurability(root, LinerHull);
            AddCapitalWreckage(root, LinerObstacleRadius);
            AddFuel(root, LinerTank, LinerFuelPerKlick, LinerFuelPerAU);
            AddPassengers(root, LinerPassengerCapacity, LinerStartingPassengers);
            AddPresentation(root, engineGlow, trail, bracket, 38f, 1f);
            return SavePrefab(root, LinerPrefabPath);
        }

        /// <summary>
        /// Civilian shuttle (GDD: Small ships): carries people, scans and later docks at stations. A
        /// rounded white body with a window band, about the size of a harvester.
        /// </summary>
        public static ShipAgent LoadOrCreateShuttle()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ShuttlePrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Shuttle");
            Material hull = LoadOrCreateMaterial("LinerHull", LitShaderName, LinerHullColor);
            Material accent = LoadOrCreateMaterial("LinerAccent", LitShaderName, LinerAccentColor);
            Material windows = LoadOrCreateMaterial("LinerWindows", UnlitShaderName, WindowColor);

            CreatePart(root.transform, PrimitiveType.Capsule, "Hull", hull, new Vector3(0f, 0f, 0.1f), new Vector3(0.6f, 0.75f, 0.5f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(root.transform, PrimitiveType.Sphere, "Cockpit", accent, new Vector3(0f, 0.12f, 0.6f), new Vector3(0.38f, 0.26f, 0.36f));
            CreatePart(root.transform, PrimitiveType.Cube, "Windows Port", windows, new Vector3(-0.29f, 0.05f, 0f), new Vector3(0.03f, 0.08f, 0.8f));
            CreatePart(root.transform, PrimitiveType.Cube, "Windows Starboard", windows, new Vector3(0.29f, 0.05f, 0f), new Vector3(0.03f, 0.08f, 0.8f));
            CreatePart(root.transform, PrimitiveType.Cube, "Wing", accent, new Vector3(0f, -0.12f, -0.35f), new Vector3(1.2f, 0.05f, 0.35f));

            Transform engineGlow = CreatePart(root.transform, PrimitiveType.Sphere, "Engine Glow", Engine(),
                new Vector3(0f, 0f, -0.68f), Vector3.one * 0.28f).transform;
            TrailRenderer trail = CreateTrail(root.transform, new Vector3(0f, 0f, -0.72f), 0.25f, 3.5f);
            LineRenderer bracket = CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ConfigureAgent(agent, "Shuttle", ShipSize.Small, LoadOrCreateProfile("ShuttleMovement", ConfigureShuttleMovement));

            AddPresentation(root, engineGlow, trail, bracket, 20f, 1f);
            AddDurability(root, ShuttleHull);
            AddWreckage(root, SmallShipWreckMetal);
            AddFuel(root, ShuttleTank, ShuttleFuelPerKlick, ShuttleFuelPerAU);
            AddCrew(root, ShuttleCrew);
            StationDocking shuttleDocking = root.AddComponent<StationDocking>();
            EditorAssetUtility.SetReferences(shuttleDocking, ("_airlock", AddAirlock(root.transform, new Vector3(0f, 0f, 0.85f), 0.2f)));
            root.AddComponent<StationSearching>();
            root.AddComponent<ShipRewardHold>();
            ShipScanner scanner = root.AddComponent<ShipScanner>();
            SerializedObject scannerData = new SerializedObject(scanner);
            EditorAssetUtility.FindProperty(scannerData, "_scanSeconds").floatValue = ShuttleScanSeconds;
            EditorAssetUtility.FindProperty(scannerData, "_isScout").boolValue = true;
            scannerData.ApplyModifiedPropertiesWithoutUndo();
            AddPassengers(root, ShuttleSeats, 0);
            SerializedObject passengerData = new SerializedObject(root.GetComponent<ShipPassengers>());
            EditorAssetUtility.FindProperty(passengerData, "_disembarkWhenDocked").boolValue = true;
            passengerData.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, ShuttlePrefabPath);
        }

        /// <summary>Quick and nimble: shuttles are the fleet's eyes and ferries.</summary>
        static void ConfigureShuttleMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 50f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 16f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 100f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 5f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 7f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 4f;
        }

        /// <summary>A little livelier than the industrial ships, but still a capital ship.</summary>
        static void ConfigureLinerMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 12f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 1f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 12f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 0.7f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 2.5f;
            EditorAssetUtility.FindProperty(profile, "_motion._maneuverRangeUnits").floatValue = 45f;
            EditorAssetUtility.FindProperty(profile, "_motion._arrivalToleranceUnits").floatValue = 1.5f;
            EditorAssetUtility.FindProperty(profile, "_motion._alignToleranceDegrees").floatValue = 4f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 15f;
        }

        /// <summary>Heavy and slow, like a flying building (GDD: capital ships).</summary>
        static void ConfigureIndustrialMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 10f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 0.8f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 10f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 0.6f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 2f;
            EditorAssetUtility.FindProperty(profile, "_motion._maneuverRangeUnits").floatValue = 40f;
            EditorAssetUtility.FindProperty(profile, "_motion._arrivalToleranceUnits").floatValue = 1.5f;
            EditorAssetUtility.FindProperty(profile, "_motion._alignToleranceDegrees").floatValue = 4f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 15f;
        }

        internal static ShipMovementProfile LoadOrCreateIndustrialProfile()
        {
            return LoadOrCreateProfile(IndustrialMovementProfileName, ConfigureIndustrialMovement);
        }

        /// <summary>Class, size and movement; capital ships also get the radius others fly around and hide behind.</summary>
        internal static void ConfigureAgent(ShipAgent agent, string className, ShipSize size, ShipMovementProfile profile,
            float obstacleRadiusUnits = 0f)
        {
            SerializedObject agentData = new SerializedObject(agent);
            EditorAssetUtility.FindProperty(agentData, "_className").stringValue = className;
            EditorAssetUtility.FindProperty(agentData, "_size").enumValueIndex = (int)size;
            EditorAssetUtility.FindProperty(agentData, "_movementProfile").objectReferenceValue = profile;
            EditorAssetUtility.FindProperty(agentData, "_obstacleRadiusUnits").floatValue = obstacleRadiusUnits;
            agentData.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The paired engine glow of the heavy capital ships; the returned parent scales with thrust.</summary>
        internal static Transform CreateTwinEngines(Transform parent, Vector3 localPosition)
        {
            Transform engineGlow = new GameObject("Engine Glow").transform;
            engineGlow.SetParent(parent, false);
            engineGlow.localPosition = localPosition;
            CreatePart(engineGlow, PrimitiveType.Sphere, "Engine Port", Engine(), new Vector3(-0.6f, 0f, 0f), Vector3.one * 0.8f);
            CreatePart(engineGlow, PrimitiveType.Sphere, "Engine Starboard", Engine(), new Vector3(0.6f, 0f, 0f), Vector3.one * 0.8f);
            return engineGlow;
        }

        internal static ShipMovementProfile LoadOrCreateProfile(string name, System.Action<SerializedObject> configure)
        {
            string path = $"{DataFolder}/{name}.asset";
            ShipMovementProfile profile = AssetDatabase.LoadAssetAtPath<ShipMovementProfile>(path);
            if (profile != null)
            {
                return profile;
            }

            EditorAssetUtility.EnsureFolder(DataFolder);
            profile = ScriptableObject.CreateInstance<ShipMovementProfile>();
            AssetDatabase.CreateAsset(profile, path);
            if (configure != null)
            {
                SerializedObject serialized = new SerializedObject(profile);
                configure(serialized);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            return profile;
        }

        internal static void AddPresentation(GameObject root, Transform engineGlow, TrailRenderer trail, LineRenderer bracket,
            float bracketSizePixels, float engineGlowScale)
        {
            ShipPresentation presentation = root.AddComponent<ShipPresentation>();
            SerializedObject serialized = new SerializedObject(presentation);
            EditorAssetUtility.FindProperty(serialized, "_engineGlow").objectReferenceValue = engineGlow;
            EditorAssetUtility.FindProperty(serialized, "_trail").objectReferenceValue = trail;
            EditorAssetUtility.FindProperty(serialized, "_bracket").objectReferenceValue = bracket;
            EditorAssetUtility.FindProperty(serialized, "_bracketSizePixels").floatValue = bracketSizePixels;
            EditorAssetUtility.FindProperty(serialized, "_engineGlowMaximumScale").floatValue = engineGlowScale;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Wreckage left on destruction (GDD: destroyed ships yield metal). Small ships leave one piece;
        /// capital ships break up into several pieces spread over about their hull radius.
        /// </summary>
        internal static void AddWreckage(GameObject root, float metalPerPiece, int pieceCount = 1, float scatterRadiusUnits = 0f,
            float pieceRadiusUnits = ResourceDeposit.WreckRadiusUnits)
        {
            ShipWreckage wreckage = root.AddComponent<ShipWreckage>();
            SerializedObject serialized = new SerializedObject(wreckage);
            EditorAssetUtility.FindProperty(serialized, "_metalAmount").floatValue = metalPerPiece;
            EditorAssetUtility.FindProperty(serialized, "_pieceCount").intValue = pieceCount;
            EditorAssetUtility.FindProperty(serialized, "_scatterRadiusUnits").floatValue = scatterRadiusUnits;
            EditorAssetUtility.FindProperty(serialized, "_pieceRadiusUnits").floatValue = pieceRadiusUnits;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void AddCapitalWreckage(GameObject root, float obstacleRadiusUnits)
        {
            // Large hull sections, spread beyond the hull so they and their salvage slots keep apart.
            AddWreckage(root, CapitalWreckPieceMetal, CapitalWreckPieces, obstacleRadiusUnits + CapitalWreckSpreadUnits, CapitalWreckPieceRadius);
        }

        internal static void AddDurability(GameObject root, float maximumHull)
        {
            ShipDurability durability = root.AddComponent<ShipDurability>();
            SerializedObject serialized = new SerializedObject(durability);
            EditorAssetUtility.FindProperty(serialized, "_maximumHull").floatValue = maximumHull;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void AddFuel(GameObject root, float tankCapacity, float fuelPerKlick, float fuelPerAU)
        {
            ShipFuel fuel = root.AddComponent<ShipFuel>();
            SerializedObject serialized = new SerializedObject(fuel);
            EditorAssetUtility.FindProperty(serialized, "_tankCapacity").floatValue = tankCapacity;
            EditorAssetUtility.FindProperty(serialized, "_fuelPerKlick").floatValue = fuelPerKlick;
            EditorAssetUtility.FindProperty(serialized, "_fuelPerAU").floatValue = fuelPerAU;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A lit collar at the bow and the airlock point just in front of it; the ship docks with this point
        /// against a station's port, so the collar matches the port frames.
        /// </summary>
        static Transform AddAirlock(Transform parent, Vector3 localPosition, float radius)
        {
            Renderer collar = CreatePart(parent, PrimitiveType.Cylinder, "Airlock Collar", LoadOrCreateMaterial("HangarBay", UnlitShaderName, BayColor),
                localPosition, new Vector3(radius * 2f, AirlockCollarHalfDepthUnits, radius * 2f));
            collar.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Transform airlock = new GameObject("Airlock").transform;
            airlock.SetParent(parent, false);
            airlock.localPosition = localPosition + Vector3.forward * AirlockCollarHalfDepthUnits;
            return airlock;
        }

        internal static void AddCrew(GameObject root, int requiredCrew)
        {
            ShipCrew crew = root.AddComponent<ShipCrew>();
            SerializedObject serialized = new SerializedObject(crew);
            EditorAssetUtility.FindProperty(serialized, "_requiredCrew").intValue = requiredCrew;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddPassengers(GameObject root, int capacity, int startingPassengers)
        {
            ShipPassengers passengers = root.AddComponent<ShipPassengers>();
            SerializedObject serialized = new SerializedObject(passengers);
            EditorAssetUtility.FindProperty(serialized, "_capacity").intValue = capacity;
            EditorAssetUtility.FindProperty(serialized, "_startingPassengers").intValue = startingPassengers;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static ShipAgent SavePrefab(GameObject root, string path)
        {
            EditorAssetUtility.EnsureFolder(PrefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ShipAgent>();
        }

        internal static Material Engine()
        {
            return LoadOrCreateMaterial("ShipEngine", UnlitShaderName, EngineColor);
        }

        /// <summary>
        /// One material per blockout color: property blocks are not saved in prefabs, so colors that
        /// must survive in the asset need their own material.
        /// </summary>
        internal static Material LoadOrCreateMaterial(string name, string shaderName, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
            Material material = EditorAssetUtility.LoadOrCreateMaterial(path, shaderName);
            if (isNew)
            {
                material.SetColor(BaseColorId, color);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        internal static Renderer CreatePart(Transform parent, PrimitiveType type, string name, Material material,
            Vector3 localPosition, Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>An engine trail; without a material it glows in the warm human engine color.</summary>
        internal static TrailRenderer CreateTrail(Transform parent, Vector3 localPosition, float width, float seconds, Material material = null)
        {
            GameObject trailObject = new GameObject("Engine Trail");
            trailObject.transform.SetParent(parent, false);
            trailObject.transform.localPosition = localPosition;

            // The trail is longer than the ship so direction and speed read from afar (GDD: Light LOD).
            TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material != null ? material : LoadOrCreateMaterial("ShipTrail", UnlitShaderName, TrailColor);
            trail.time = seconds;
            trail.minVertexDistance = 0.5f;
            trail.widthMultiplier = width;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        /// <summary>
        /// Blockout debris spray at the clamps: small chunks thrown away from the rock in world space,
        /// so they drift off instead of following the ship. The color is set per resource at runtime.
        /// </summary>
        static ParticleSystem CreateDebrisParticles(Transform parent, Vector3 localPosition)
        {
            GameObject debrisObject = new GameObject("Mining Debris");
            debrisObject.transform.SetParent(parent, false);
            debrisObject.transform.localPosition = localPosition;
            // Cone shapes emit along local +z; turn it to spray along the ship's up axis, away from the rock.
            debrisObject.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem debris = debrisObject.AddComponent<ParticleSystem>();
            debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = debris.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;

            ParticleSystem.EmissionModule emission = debris.emission;
            emission.rateOverTime = 35f;

            ParticleSystem.ShapeModule shape = debris.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.25f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = debris.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            ParticleSystemRenderer renderer = debrisObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = LoadOrCreateMaterial("MiningDebris", ParticleShaderName, Color.white);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return debris;
        }

        internal static LineRenderer CreateBracket(Transform parent)
        {
            GameObject bracketObject = new GameObject("Bracket");
            bracketObject.transform.SetParent(parent, false);

            LineRenderer bracket = bracketObject.AddComponent<LineRenderer>();
            bracket.sharedMaterial = LoadOrCreateMaterial("ShipBracket", UnlitShaderName, Color.white);
            bracket.useWorldSpace = false;
            bracket.loop = true;
            bracket.positionCount = 4;
            bracket.SetPositions(new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
            });
            bracket.shadowCastingMode = ShadowCastingMode.Off;
            bracket.receiveShadows = false;
            return bracket;
        }
    }
}
