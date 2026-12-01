using LastFleet.Jammers;
using LastFleet.Shared.Blockout;
using LastFleet.Shared.Editor;
using UnityEditor;
using UnityEngine;

namespace LastFleet.Ships.Editor
{
    /// <summary>
    /// Blockout prefab of the jammer module: the Pronin jump jammer, a white disc with four antenna spikes
    /// and a glowing acid-green emitter dome, and the pulsing ring of the same green that shows how far it
    /// holds the fleet's jump. The green keeps it apart from the cyan beams, the violet plasma, the red
    /// mines and the blue-white EMP.
    /// </summary>
    public static class JammerPrefabBuilder
    {
        const string PrefabFolder = "Assets/Modules/Jammers/Prefabs";
        const string JammerPrefabPath = PrefabFolder + "/ProninJammer.prefab";
        const string LitShaderName = ShipPrefabBuilder.LitShaderName;
        const string UnlitShaderName = ShipPrefabBuilder.UnlitShaderName;

        // Unarmed, but tough: a fighter squad needs about half a minute for it.
        const float JammerHull = 400f;
        const float JammerShield = 150f;
        const float JammerShieldRecharge = 6f;
        const float JammerShieldDelay = 6f;
        const float JammerTank = 200f;
        const float JammerFuelPerKlick = 0.08f;
        const float JammerFuelPerAU = 1.5f;
        const float JammerWreckMetal = 60f;

        static readonly Color ProninHullColor = new Color(0.92f, 0.94f, 0.97f);
        static readonly Color JammerGlowColor = new Color(1.2f, 3f, 0.5f);
        static readonly Color JammerRingColor = new Color(0.6f, 1.6f, 0.25f);

        public static void RebuildAll()
        {
            AssetDatabase.DeleteAsset(JammerPrefabPath);
            LoadOrCreateJammer();
        }

        public static ShipAgent LoadOrCreateJammer()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(JammerPrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ShipAgent>();
            }

            GameObject root = new GameObject("ProninJammer");
            Material hull = ShipPrefabBuilder.LoadOrCreateMaterial("ProninHull", LitShaderName, ProninHullColor);
            Material glow = ShipPrefabBuilder.LoadOrCreateMaterial("JammerGlow", UnlitShaderName, JammerGlowColor);

            Transform body = root.transform;
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cylinder, "Disc", hull, Vector3.zero, new Vector3(1.6f, 0.12f, 1.6f));
            ShipPrefabBuilder.CreatePart(body, PrimitiveType.Sphere, "Emitter Dome", glow, new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.4f, 0.7f));
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                ShipPrefabBuilder.CreatePart(body, PrimitiveType.Cube, $"Antenna {i + 1}", hull, rotation * new Vector3(0f, 0f, 1.1f), new Vector3(0.06f, 0.06f, 0.9f))
                    .transform.localRotation = rotation;
                ShipPrefabBuilder.CreatePart(body, PrimitiveType.Sphere, $"Antenna Tip {i + 1}", glow, rotation * new Vector3(0f, 0f, 1.6f), Vector3.one * 0.14f);
            }

            Transform engineGlow = ShipPrefabBuilder.CreatePart(body, PrimitiveType.Sphere, "Engine Glow", glow,
                new Vector3(0f, 0f, -0.85f), new Vector3(0.3f, 0.15f, 0.2f)).transform;
            TrailRenderer trail = ShipPrefabBuilder.CreateTrail(body, new Vector3(0f, 0f, -0.9f), 0.25f, 3f, glow);
            LineRenderer bracket = ShipPrefabBuilder.CreateBracket(body);
            LineRenderer ring = BlockoutPrimitives.CreateLine(body,
                ShipPrefabBuilder.LoadOrCreateMaterial("JammerRing", UnlitShaderName, JammerRingColor), "Jammer Ring", 1f);
            ring.enabled = false;

            ShipAgent agent = root.AddComponent<ShipAgent>();
            ShipMovementProfile profile = ShipPrefabBuilder.LoadOrCreateProfile("ProninJammerMovement", ConfigureJammerMovement);
            ShipPrefabBuilder.ConfigureAgent(agent, "ProninJammer", ShipSize.Small, profile);

            ShipPrefabBuilder.AddPresentation(root, engineGlow, trail, bracket, 26f, 1f);
            ShipPrefabBuilder.AddDurability(root, JammerHull);
            ShipPrefabBuilder.AddFuel(root, JammerTank, JammerFuelPerKlick, JammerFuelPerAU);
            CombatShipPrefabBuilder.AddShield(root, JammerShield, JammerShieldRecharge, JammerShieldDelay);
            JumpJammer jammer = root.AddComponent<JumpJammer>();
            EditorAssetUtility.SetReferences(jammer, ("_ring", ring));
            CombatEffectsBuilder.AddHitFeedback(root, 1.8f, 0.2f);
            CombatEffectsBuilder.AddDestruction(root, 2.2f);
            ShipPrefabBuilder.AddWreckage(root, JammerWreckMetal);
            EditorAssetUtility.EnsureFolder(PrefabFolder);
            return ShipPrefabBuilder.SavePrefab(root, JammerPrefabPath);
        }

        /// <summary>Slower than the capital ships (14 units/s), so the fleet can get away from it, slowly.</summary>
        static void ConfigureJammerMovement(SerializedObject profile)
        {
            EditorAssetUtility.FindProperty(profile, "_motion._maximumSpeed").floatValue = 10f;
            EditorAssetUtility.FindProperty(profile, "_motion._mainDriveAcceleration").floatValue = 3f;
            EditorAssetUtility.FindProperty(profile, "_motion._turnRateDegreesPerSecond").floatValue = 60f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterAcceleration").floatValue = 2f;
            EditorAssetUtility.FindProperty(profile, "_motion._thrusterMaximumSpeed").floatValue = 3f;
            EditorAssetUtility.FindProperty(profile, "_jumpChargeSeconds").floatValue = 4f;
        }
    }
}
