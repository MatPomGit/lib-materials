using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MatPom.Materials.Editor
{
    public static class MaterialBuilder
    {
        public const string Output = "Assets/GeneratedMaterials";

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        public static void Validate(MaterialPreset p)
        {
            if (!p || new[] { p.metallic, p.smoothness, p.occlusionStrength,
                    p.baseColor.r, p.baseColor.g, p.baseColor.b, p.baseColor.a }.Any(x => !Finite(x) || x < 0 || x > 1) ||
                !Finite(p.normalStrength) || p.normalStrength < 0 || p.normalStrength > 2 ||
                new[] { p.emissionColor.r, p.emissionColor.g, p.emissionColor.b }.Any(x => !Finite(x) || x < 0 || x > 16))
                throw new ArgumentException("Invalid artistic material values.");
            // Do not write durable references to unsaved procedural objects.
            if (new[] { p.baseMap, p.metallicGlossMap, p.normalMap, p.occlusionMap, p.emissionMap }
                .Any(x => x && !AssetDatabase.Contains(x)))
                throw new ArgumentException("Assign persistent project texture assets.");
        }

        static TextureImporter Importer(Texture2D texture) => texture
            ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter : null;

        public static string[] TextureWarnings(MaterialPreset p)
        {
            Validate(p);
            var warnings = new List<string>();
            void Check(Texture2D map, string slot, bool color)
            {
                if (!map) return;
                var importer = Importer(map);
                if (!importer) warnings.Add(slot + ": color space not available from TextureImporter; inspect manually.");
                else if (importer.sRGBTexture != color)
                    warnings.Add(slot + ": expected " + (color ? "sRGB color" : "linear data") + "; source not modified.");
                if (importer && importer.textureType == TextureImporterType.NormalMap)
                    warnings.Add(slot + ": a normal-map texture is not valid for this color/data slot; omitted.");
            }
            Check(p.baseMap, "Base", true);
            Check(p.metallicGlossMap, "Metallic/Smoothness", false);
            Check(p.occlusionMap, "Occlusion", false);
            Check(p.emissionMap, "Emission", true);
            if (p.normalMap)
            {
                var importer = Importer(p.normalMap);
                if (!importer || importer.textureType != TextureImporterType.NormalMap || importer.sRGBTexture)
                    warnings.Add("Normal: require a verified linear Normal Map importer; omitted.");
            }
            return warnings.ToArray();
        }

        static bool OrdinaryMap(Texture2D texture)
            => texture && (!Importer(texture) || Importer(texture).textureType != TextureImporterType.NormalMap);

        public static Material CreateMaterial(MaterialPreset p)
        {
            Validate(p);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !shader.isSupported)
                throw new InvalidOperationException("A graphics-capable URP project with Lit shader is required.");
            var material = new Material(shader) { name = string.IsNullOrEmpty(p.name) ? "Artistic Surface" : p.name };
            try
            {
                string[] required = { "_BaseColor", "_BaseMap", "_Metallic", "_Smoothness",
                    "_WorkflowMode", "_Surface", "_SrcBlend", "_DstBlend", "_ZWrite",
                    "_MetallicGlossMap", "_BumpMap", "_BumpScale", "_OcclusionMap",
                    "_OcclusionStrength", "_EmissionMap", "_EmissionColor", "_SmoothnessTextureChannel" };
                if (required.Any(x => !material.HasProperty(x)))
                    throw new InvalidOperationException("URP Lit material property contract unavailable.");
                material.SetFloat("_WorkflowMode", 1); // Metallic workflow.
                material.SetFloat("_Surface", 0); // Deliberately opaque, including glossy swatch.
                material.SetFloat("_SrcBlend", (float)BlendMode.One);
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                material.SetFloat("_ZWrite", 1);
                if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0);
                if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
                material.SetFloat("_SmoothnessTextureChannel", 0); // Metallic map alpha.
                material.SetColor("_BaseColor", new Color(p.baseColor.r, p.baseColor.g, p.baseColor.b, 1));
                material.SetFloat("_Metallic", p.metallic);
                material.SetFloat("_Smoothness", p.smoothness);
                material.SetOverrideTag("RenderType", "Opaque");
                material.renderQueue = (int)RenderQueue.Geometry;
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.DisableKeyword("_SPECULAR_SETUP");
                material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                if (OrdinaryMap(p.baseMap)) material.SetTexture("_BaseMap", p.baseMap);
                if (OrdinaryMap(p.metallicGlossMap))
                {
                    material.SetTexture("_MetallicGlossMap", p.metallicGlossMap);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (p.normalMap && Importer(p.normalMap) && Importer(p.normalMap).textureType == TextureImporterType.NormalMap && !Importer(p.normalMap).sRGBTexture)
                {
                    material.SetTexture("_BumpMap", p.normalMap);
                    material.SetFloat("_BumpScale", p.normalStrength);
                    material.EnableKeyword("_NORMALMAP");
                }
                if (OrdinaryMap(p.occlusionMap))
                {
                    material.SetTexture("_OcclusionMap", p.occlusionMap);
                    material.SetFloat("_OcclusionStrength", p.occlusionStrength);
                    material.EnableKeyword("_OCCLUSIONMAP");
                }
                if (OrdinaryMap(p.emissionMap)) material.SetTexture("_EmissionMap", p.emissionMap);
                material.SetColor("_EmissionColor", p.emissionColor);
                if (p.emissionColor.maxColorComponent > 0) material.EnableKeyword("_EMISSION");
                foreach (string warning in TextureWarnings(p)) Debug.LogWarning("[Materials] " + warning);
                return material;
            }
            catch { UnityEngine.Object.DestroyImmediate(material); throw; }
        }

        [MenuItem("Tools/Materials/Generate Selected")]
        public static void GenerateSelected()
        {
            var preset = Selection.activeObject as MaterialPreset;
            if (!preset) throw new ArgumentException("Select an Artistic Surface Preset.");
            Debug.Log("Generated materials: " + Generate(preset));
        }

        static MaterialPreset Swatch(string label, Color color, float metal, float smooth)
        {
            var p = ScriptableObject.CreateInstance<MaterialPreset>();
            p.name = label; p.baseColor = color; p.metallic = metal; p.smoothness = smooth;
            return p;
        }

        public static void GenerateFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-materialPreset");
            if (i < 0)
            {
                var defaults = new[] {
                    Swatch("Wood Tone (untextured)", new Color(0.39f, 0.22f, 0.11f), 0, 0.35f),
                    Swatch("Stone Tone (untextured)", new Color(0.48f, 0.45f, 0.42f), 0, 0.18f),
                    Swatch("Metal Appearance", new Color(0.72f, 0.74f, 0.78f), 1, 0.72f),
                    Swatch("Ceramic Appearance", new Color(0.88f, 0.82f, 0.72f), 0, 0.8f),
                    Swatch("Glossy Opaque Swatch", new Color(0.28f, 0.55f, 0.65f), 0, 0.9f),
                    Swatch("Matte Paint", new Color(0.25f, 0.42f, 0.28f), 0, 0.12f)
                };
                try { Debug.Log("Generated materials: " + GenerateAll(defaults)); }
                finally { foreach (var p in defaults) UnityEngine.Object.DestroyImmediate(p); }
                return;
            }
            if (i + 1 >= args.Length || !args[i + 1].StartsWith("Assets/", StringComparison.Ordinal))
                throw new ArgumentException("Specify -materialPreset Assets/...asset");
            Debug.Log("Generated materials: " + Generate(AssetDatabase.LoadAssetAtPath<MaterialPreset>(args[i + 1])));
        }

        public static string Generate(MaterialPreset p) => GenerateAll(new[] { p });

        static string GenerateAll(MaterialPreset[] presets)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Generate in Edit Mode.");
            foreach (var p in presets) Validate(p);
            var materials = new List<Material>();
            try
            {
                foreach (var p in presets) materials.Add(CreateMaterial(p));
                if (!AssetDatabase.IsValidFolder(Output) &&
                    string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "GeneratedMaterials")))
                    throw new IOException("Cannot create output root.");
                string name = Guid.NewGuid().ToString("N");
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Output, name)))
                    throw new IOException("Cannot create output folder.");
                string folder = Output + "/" + name;
                for (int i = 0; i < presets.Length; i++)
                {
                    AssetDatabase.CreateAsset(UnityEngine.Object.Instantiate(presets[i]), folder + $"/Preset-{i + 1:00}.asset");
                    AssetDatabase.CreateAsset(materials[i], folder + $"/Material-{i + 1:00}.mat");
                }
                var original = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    if (!SceneManager.SetActiveScene(scene)) throw new InvalidOperationException("Cannot activate output scene.");
                    for (int i = 0; i < materials.Count; i++)
                    {
                        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        sphere.name = materials[i].name;
                        sphere.transform.position = new Vector3((i % 3 - 1) * 2, i / 3 == 0 ? 1f : -1f, 0);
                        sphere.GetComponent<MeshRenderer>().sharedMaterial = materials[i];
                        UnityEngine.Object.DestroyImmediate(sphere.GetComponent<Collider>());
                    }
                    var light = new GameObject("Showcase Light");
                    light.transform.rotation = Quaternion.Euler(35, -30, 0);
                    light.AddComponent<Light>().type = LightType.Directional;
                    var obj = new GameObject("Palette Camera") { tag = "MainCamera" };
                    obj.transform.position = new Vector3(0, 0, -9);
                    obj.transform.LookAt(Vector3.zero);
                    var camera = obj.AddComponent<Camera>();
                    camera.orthographic = true; camera.orthographicSize = 3;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(0.14f, 0.15f, 0.16f);
                    string output = folder + "/Palette.unity";
                    if (!EditorSceneManager.SaveScene(scene, output)) throw new IOException("Cannot save palette scene.");
                    return output;
                }
                finally
                {
                    try { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
                    finally { if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true); }
                }
            }
            finally
            {
                foreach (var material in materials)
                    if (material && !AssetDatabase.Contains(material)) UnityEngine.Object.DestroyImmediate(material);
            }
        }
    }
}
