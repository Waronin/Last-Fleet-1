using System.IO;
using LastFleet.Shared.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFleet.Ships.Editor
{
    /// <summary>
    /// The reusable maneuvering nozzle: two crossed quads with a soft steam texture, so the jet reads
    /// from above and from the side, stretched by <see cref="ThrusterJet"/> along +z.
    /// </summary>
    public static class ThrusterPrefabBuilder
    {
        const string PrefabPath = "Assets/Modules/Ships/Prefabs/Thruster.prefab";
        const string GraphicsFolder = "Assets/Modules/Ships/Graphics/Blockout";
        const string TexturePath = GraphicsFolder + "/ThrusterSteam.png";
        const string MaterialPath = GraphicsFolder + "/ThrusterSteam.mat";
        const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";

        const int TextureWidthPixels = 64;
        const int TextureLengthPixels = 128;

        // Full-burn size: about a fifth of a harvester's width, a third of its length.
        static readonly Vector3 FullBurnScale = new Vector3(0.2f, 0.2f, 0.6f);

        [MenuItem("Last Fleet/Rebuild Thruster Prefab")]
        public static void Rebuild()
        {
            AssetDatabase.DeleteAsset(PrefabPath);
            LoadOrCreate();
        }

        public static ThrusterJet LoadOrCreate()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
            {
                return existing.GetComponent<ThrusterJet>();
            }

            Material steam = LoadOrCreateMaterial();
            GameObject root = new GameObject("Thruster");
            Transform jet = new GameObject("Jet").transform;
            jet.SetParent(root.transform, false);
            jet.localScale = FullBurnScale;

            // A quad faces -z; turned upright along +z, the texture's length runs from the nozzle outward.
            Quaternion alongJet = Quaternion.Euler(90f, 0f, 0f);
            CreateSteamQuad(jet, "Steam Flat", steam, alongJet);
            CreateSteamQuad(jet, "Steam Upright", steam, Quaternion.Euler(0f, 0f, 90f) * alongJet);

            ThrusterJet thruster = root.AddComponent<ThrusterJet>();
            EditorAssetUtility.SetReferences(thruster, ("_jet", jet));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ThrusterJet>();
        }

        static void CreateSteamQuad(Transform jet, string name, Material material, Quaternion rotation)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            // A collider would catch the clicks meant for the ship.
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(jet, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            quad.transform.localRotation = rotation;

            MeshRenderer quadRenderer = quad.GetComponent<MeshRenderer>();
            quadRenderer.sharedMaterial = material;
            quadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            quadRenderer.receiveShadows = false;
        }

        static Material LoadOrCreateMaterial()
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null;
            Material material = EditorAssetUtility.LoadOrCreateMaterial(MaterialPath, ParticleShaderName);
            if (!isNew)
            {
                return material;
            }

            material.SetTexture("_BaseMap", LoadOrCreateTexture());
            material.SetColor("_BaseColor", Color.white);
            // Transparent, alpha blended and two-sided, so the quads read from every side.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// A soft plume: dense at the nozzle, widening and thinning out along its length (texture v).
        /// White, so the jet's color tints it.
        /// </summary>
        static Texture2D LoadOrCreateTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (existing != null)
            {
                return existing;
            }

            Texture2D texture = new Texture2D(TextureWidthPixels, TextureLengthPixels, TextureFormat.RGBA32, false);
            for (int y = 0; y < TextureLengthPixels; y++)
            {
                float along = (y + 0.5f) / TextureLengthPixels;
                float spread = Mathf.Lerp(0.1f, 0.3f, along);
                float lengthFade = Mathf.SmoothStep(0f, 1f, along / 0.06f) * Mathf.Pow(1f - along, 1.6f);
                for (int x = 0; x < TextureWidthPixels; x++)
                {
                    float across = ((x + 0.5f) / TextureWidthPixels - 0.5f) / spread;
                    float alpha = Mathf.Exp(-across * across * 2f) * lengthFade;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            EditorAssetUtility.EnsureFolder(GraphicsFolder);
            File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TexturePath);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }
    }
}
