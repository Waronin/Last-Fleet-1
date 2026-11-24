using LastFleet.Mines;
using LastFleet.Shared.Blockout;
using LastFleet.Shared.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFleet.Ships.Editor
{
    /// <summary>
    /// Blockout prefabs of the mine module: the minelayer (a boxy small ship with a mine drum on its back
    /// and hazard stripes, no guns), the mine, the field ring and the placing ring's material. Mines glow
    /// in a warm warning red, apart from the cold EMP blue.
    /// </summary>
    public static class MinePrefabBuilder
    {
        const string PrefabFolder = "Assets/Modules/Mines/Prefabs";
        const string MinelayerPrefabPath = PrefabFolder + "/Minelayer.prefab";
        const string MinePrefabPath = PrefabFolder + "/Mine.prefab";
        const string FieldPrefabPath = PrefabFolder + "/MineField.prefab";
        const string LitShaderName = ShipPrefabBuilder.LitShaderName;
        const string UnlitShaderName = ShipPrefabBuilder.UnlitShaderName;

        // A minelayer carries mines, not guns: a bit tougher and slower than a fighter, same crew.
        const float MinelayerHull = 80f;
        const int MinelayerCrew = 2;
        const float MinelayerTank = 80f;
        const float MinelayerFuelPerKlick = 0.08f;
        const float MinelayerFuelPerAU = 1.5f;

        static readonly Color MinelayerHullColor = new Color(0.2f, 0.21f, 0.2f);
        static readonly Color DrumColor = new Color(0.32f, 0.3f, 0.26f);
        static readonly Color HazardColor = new Color(0.9f, 0.7f, 0.1f);
        static readonly Color MineColor = new Color(4f, 0.6f, 0.3f);
        static readonly Color MineTrailColor = new Color(3f, 0.8f, 0.3f);
        static readonly Color FieldColor = new Color(0.7f, 0.2f, 0.12f);
        static readonly Color PlacingColor = new Color(1.6f, 0.5f, 0.25f);

        public static void RebuildAll()
        {
            AssetDatabase.DeleteAsset(MinelayerPrefabPath);
            AssetDatabase.DeleteAsset(MinePrefabPath);
            AssetDatabase.DeleteAsset(FieldPrefabPath);
            LoadOrCreateMinelayer();
            LoadOrCreateMine();
            LoadOrCreateField();
        }

        public static Material LoadOrCreatePlacingMaterial()
        {
            return ShipPrefabBuilder.LoadOrCreateMaterial("MinePlacing", UnlitShaderName, PlacingColor);
        }

        public static ShipAgent LoadOrCreateMinelayer()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(MinelayerPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("Minelayer");
            Material hull = ShipPrefabBuilder.LoadOrCreateMaterial("MinelayerHull", LitShaderName, MinelayerHullColor);
            Material drum = ShipPrefabBuilder.LoadOrCreateMaterial("MinelayerDrum", LitShaderName, DrumColor);
            Material hazard = ShipPrefabBuilder.LoadOrCreateMaterial("MinelayerHazard", LitShaderName, HazardColor);

            ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Cube, "Fuselage", hull, Vector3.zero, new Vector3(0.45f, 0.22f, 1.1f));
            Renderer drumPart = ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Cylinder, "Mine Drum", drum,
                new Vector3(0f, 0.2f, -0.15f), new Vector3(0.42f, 0.25f, 0.42f));
            // The cylinder's axis is Y; lay the drum across the hull.
            drumPart.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Cube, "Hazard Stripe", hazard, new Vector3(0f, 0.115f, 0.4f), new Vector3(0.46f, 0.02f, 0.12f));
            ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Cube, "Stub Wings", hull, new Vector3(0f, -0.05f, -0.25f), new Vector3(0.8f, 0.04f, 0.3f));
            ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Cube, "Drop Chute", hazard, new Vector3(0f, -0.12f, -0.55f), new Vector3(0.2f, 0.06f, 0.1f));

            Transform engineGlow = ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Sphere, "Engine Glow", ShipPrefabBuilder.Engine(),
                new Vector3(0f, 0f, -0.6f), Vector3.one * 0.22f).transform;
            TrailRenderer trail = ShipPrefabBuilder.CreateTrail(root.transform, new Vector3(0f, 0f, -0.65f), 0.15f, 3f);
            LineRenderer bracket = ShipPrefabBuilder.CreateBracket(root.transform);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ShipMovementProfile profile = ShipPrefabBuilder.LoadOrCreateProfile("MinelayerMovement", ConfigureMinelayerMovement);
            ShipPrefabBuilder.ConfigureAgent(agent, "Minelayer", ShipSize.Small, profile);

            ShipPrefabBuilder.AddPresentation(root, engineGlow, trail, bracket, 18f, 1f);
            ShipPrefabBuilder.AddDurability(root, MinelayerHull);
            ShipPrefabBuilder.AddWreckage(root, ShipPrefabBuilder.SmallShipWreckMetal);
            ShipPrefabBuilder.AddFuel(root, MinelayerTank, MinelayerFuelPerKlick, MinelayerFuelPerAU);
            ShipPrefabBuilder.AddCrew(root, MinelayerCrew);
            CombatShipPrefabBuilder.AddShield(root, 60f, 6f, 4f);
            // Magazine, field size and ring live on the component's defaults.
            root.AddComponent<MineLayer>();
            CombatEffectsBuilder.AddHitFeedback(root, 0.9f, 0.12f);
            CombatEffectsBuilder.AddDestruction(root, 1.2f);
            EditorAssetUtility.EnsureFolder(PrefabFolder);
            return ShipPrefabBuilder.SavePrefab(root, MinelayerPrefabPath);
        }

        public static Mine LoadOrCreateMine()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(MinePrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<Mine>();
            }

            GameObject root = new GameObject("Mine");
            Material glow = ShipPrefabBuilder.LoadOrCreateMaterial("Mine", UnlitShaderName, MineColor);
            Renderer body = BlockoutPrimitives.CreatePrimitive(PrimitiveType.Sphere, root.transform, glow, "Body");
            body.transform.localScale = Vector3.one * 0.8f;
            body.shadowCastingMode = ShadowCastingMode.Off;
            // Only a moving mine leaves a streak, so the pull reads as it speeds up.
            ShipPrefabBuilder.CreateTrail(root.transform, Vector3.zero, 0.5f, 0.6f,
                ShipPrefabBuilder.LoadOrCreateMaterial("MineTrail", UnlitShaderName, MineTrailColor));
            root.AddComponent<Mine>();
            return Save(root, MinePrefabPath).GetComponent<Mine>();
        }

        public static MineField LoadOrCreateField()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(FieldPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<MineField>();
            }

            GameObject root = new GameObject("MineField");
            LineRenderer ring = BlockoutPrimitives.CreateLine(root.transform,
                ShipPrefabBuilder.LoadOrCreateMaterial("MineFieldRing", UnlitShaderName, FieldColor), "Field Ring", 0.6f);
            MineField field = root.AddComponent<MineField>();
            EditorAssetUtility.SetReferences(field, ("_ring", ring));
            return Save(root, FieldPrefabPath).GetComponent<MineField>();
        }

        /// <summary>Slower to turn and accelerate than a fighter: it hauls a drum of mines.</summary>
        static void ConfigureMinelayerMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 50f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 18f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 140f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 7f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 8f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 3f;
        }

        static GameObject Save(GameObject root, string path)
        {
            EditorAssetUtility.EnsureFolder(PrefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
