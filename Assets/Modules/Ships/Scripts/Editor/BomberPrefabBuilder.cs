using LastFleet.Bombers;
using LastFleet.Shared.Editor;
using UnityEditor;
using UnityEngine;

namespace LastFleet.Ships.Editor
{
    /// <summary>
    /// Blockout prefabs of the bomber module: the Pronin bomber (a broad white delta, heavier than the
    /// Pronin fighter, with a violet torpedo bay in the nose that swells while a torpedo charges) and the
    /// plasma torpedo (a large violet ball with a trail). Violet keeps the plasma apart from the cyan
    /// beams, the orange tracers, the red mines and the blue-white EMP.
    /// </summary>
    public static class BomberPrefabBuilder
    {
        const string PrefabFolder = "Assets/Modules/Bombers/Prefabs";
        const string BomberPrefabPath = PrefabFolder + "/ProninBomber.prefab";
        const string TorpedoPrefabPath = PrefabFolder + "/PlasmaTorpedo.prefab";
        const string LitShaderName = ShipPrefabBuilder.LitShaderName;
        const string UnlitShaderName = ShipPrefabBuilder.UnlitShaderName;

        // About 2.5 times as tough as a Pronin fighter: intercepting it takes time, two mines do not finish it.
        const float BomberHull = 150f;
        const float BomberShield = 80f;
        const float BomberShieldRecharge = 5f;
        const float BomberShieldDelay = 5f;
        const float BomberTank = 200f;
        const float BomberFuelPerKlick = 0.08f;
        const float BomberFuelPerAU = 1.5f;
        // Bigger than a fighter's wreck.
        const float BomberWreckMetal = 50f;

        static readonly Color ProninHullColor = new Color(0.92f, 0.94f, 0.97f);
        static readonly Color ProninGlowColor = new Color(0.6f, 2.2f, 3f);
        static readonly Color PlasmaColor = new Color(3f, 0.9f, 4f);
        static readonly Color PlasmaTrailColor = new Color(2.2f, 0.6f, 3f);

        public static void RebuildAll()
        {
            AssetDatabase.DeleteAsset(BomberPrefabPath);
            AssetDatabase.DeleteAsset(TorpedoPrefabPath);
            LoadOrCreateTorpedo();
            LoadOrCreateBomber();
        }

        public static ShipAgent LoadOrCreateBomber()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BomberPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("ProninBomber");
            Material hull = ShipPrefabBuilder.LoadOrCreateMaterial("ProninHull", LitShaderName, ProninHullColor);
            Material glow = ShipPrefabBuilder.LoadOrCreateMaterial("ProninGlow", UnlitShaderName, ProninGlowColor);
            Material plasma = LoadOrCreatePlasmaMaterial();

            Transform body = root.transform;
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Capsule, "Body", hull, new Vector3(0f, 0f, 0f), new Vector3(0.45f, 0.8f, 0.3f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cube, "Wing Port", hull, new Vector3(-0.55f, 0f, -0.25f), new Vector3(1f, 0.05f, 0.5f))
                .transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cube, "Wing Starboard", hull, new Vector3(0.55f, 0f, -0.25f), new Vector3(1f, 0.05f, 0.5f))
                .transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cube, "Sensor Line", glow, new Vector3(0f, 0.15f, 0.1f), new Vector3(0.05f, 0.03f, 0.9f));
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cylinder, "Torpedo Bay", plasma, new Vector3(0f, 0f, 0.78f), new Vector3(0.22f, 0.04f, 0.22f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Transform launchPoint = new GameObject("Launch Point").transform;
            launchPoint.SetParent(body, false);
            launchPoint.localPosition = new Vector3(0f, 0f, 1.1f);
            Transform chargeGlow = ShipPrefabBuilder.CreatePart(body, PrimitiveType.Sphere, "Charge Glow", plasma,
                new Vector3(0f, 0f, 0.95f), Vector3.one * 0.5f).transform;

            Transform engineGlow = ShipPrefabBuilder.CreatePart(body, PrimitiveType.Sphere, "Engine Glow", glow,
                new Vector3(0f, 0f, -0.8f), new Vector3(0.35f, 0.2f, 0.25f)).transform;
            TrailRenderer trail = ShipPrefabBuilder.CreateTrail(body, new Vector3(0f, 0f, -0.85f), 0.25f, 3f, glow);
            LineRenderer bracket = ShipPrefabBuilder.CreateBracket(body);

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ShipMovementProfile profile = ShipPrefabBuilder.LoadOrCreateProfile("ProninBomberMovement", ConfigureBomberMovement);
            ShipPrefabBuilder.ConfigureAgent(agent, "ProninBomber", ShipSize.Small, profile);

            ShipPrefabBuilder.AddPresentation(root, engineGlow, trail, bracket, 22f, 1f);
            ShipPrefabBuilder.AddDurability(root, BomberHull);
            ShipPrefabBuilder.AddFuel(root, BomberTank, BomberFuelPerKlick, BomberFuelPerAU);
            CombatShipPrefabBuilder.AddShield(root, BomberShield, BomberShieldRecharge, BomberShieldDelay);
            // No guns: torpedoes for capital ships only, nothing against small ships.
            BomberAttack attack = root.AddComponent<BomberAttack>();
            EditorAssetUtility.SetReferences(attack, ("_torpedoPrefab", LoadOrCreateTorpedo()), ("_launchPoint", launchPoint),
                ("_chargeGlow", chargeGlow));
            CombatEffectsBuilder.AddHitFeedback(root, 1.2f, 0.18f);
            CombatEffectsBuilder.AddDestruction(root, 1.8f);
            ShipPrefabBuilder.AddWreckage(root, BomberWreckMetal);
            EditorAssetUtility.EnsureFolder(PrefabFolder);
            return ShipPrefabBuilder.SavePrefab(root, BomberPrefabPath);
        }

        public static PlasmaTorpedo LoadOrCreateTorpedo()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TorpedoPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<PlasmaTorpedo>();
            }

            GameObject root = new GameObject("PlasmaTorpedo");
            Material plasma = LoadOrCreatePlasmaMaterial();
            // Larger than a fighter, so it reads at the default zoom and the player sees it coming.
            ShipPrefabBuilder.CreatePart(root.transform, PrimitiveType.Sphere, "Plasma Ball", plasma, Vector3.zero, Vector3.one * 1.3f);
            ShipPrefabBuilder.CreateTrail(root.transform, Vector3.zero, 0.9f, 1.2f,
                ShipPrefabBuilder.LoadOrCreateMaterial("PlasmaTrail", UnlitShaderName, PlasmaTrailColor));
            PlasmaTorpedo torpedo = root.AddComponent<PlasmaTorpedo>();
            EditorAssetUtility.SetReferences(torpedo, ("_explosionPrefab", CombatEffectsBuilder.LoadOrCreateExplosion()));

            EditorAssetUtility.EnsureFolder(PrefabFolder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TorpedoPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PlasmaTorpedo>();
        }

        static Material LoadOrCreatePlasmaMaterial()
        {
            return ShipPrefabBuilder.LoadOrCreateMaterial("PlasmaTorpedo", UnlitShaderName, PlasmaColor);
        }

        /// <summary>About half as fast as a Pronin fighter and slow to turn: it flies a straight line in, and fighters catch it.</summary>
        static void ConfigureBomberMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 35f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 10f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 90f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 5f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 6f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 3f;
        }
    }
}
