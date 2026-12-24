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
                if ((importer ? importer.sRGBTexture : map.isDataSRGB) != color)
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

        [MenuItem("Tools/Materials/Generate Demo Palette")]
        public static void GenerateDemoMenu() => Debug.Log("Generated materials: " + GenerateDemo());

        // Ordered filenames form a stable integration contract for consumers.
        public static string GenerateDemo()
        {
            var defaults = new[] {
                Swatch("Wood Grain", new Color(0.55f, 0.34f, 0.18f), 0, 0.35f),
                Swatch("Stone Mottle", new Color(0.65f, 0.62f, 0.59f), 0, 0.18f),
                Swatch("Brushed Metal Appearance", new Color(0.77f, 0.79f, 0.82f), 1, 0.72f),
                Swatch("Ceramic Appearance", new Color(0.92f, 0.85f, 0.74f), 0, 0.8f),
                Swatch("Glossy Opaque Swatch", new Color(0.28f, 0.55f, 0.65f), 0, 0.9f),
                Swatch("Matte Paint", new Color(0.39f, 0.53f, 0.35f), 0, 0.12f)
            };
            try { return GenerateAll(defaults, true); }
            finally { foreach (var p in defaults) UnityEngine.Object.DestroyImmediate(p); }
        }

        // Original periodic artistic base-color patterns, not measured properties.
        static Texture2D CreateDemoBaseMap(int index)
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, true, false)
            { name = $"Artistic Base {index + 1:00}", wrapMode = TextureWrapMode.Repeat,
              filterMode = FilterMode.Trilinear };
            try
            {
                var colors = new Color32[n * n];
                const float tau = 2f * Mathf.PI;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = tau * x / n, v = tau * y / n;
                    float mottling = Mathf.Sin(7 * u + 3 * v) * Mathf.Sin(4 * u - 5 * v);
                    float tone = index switch
                    {
                        0 => 0.78f + 0.15f * Mathf.Sin(16 * v + 1.8f * Mathf.Sin(u) + 0.6f * Mathf.Sin(3 * u)) + 0.06f * mottling,
                        1 => 0.83f + 0.10f * mottling + 0.05f * Mathf.Sin(13 * u + 9 * v),
                        2 => 0.92f + 0.05f * Mathf.Sin(30 * v + 0.2f * Mathf.Sin(2 * u)),
                        3 => 0.97f + 0.02f * Mathf.Sin(5 * u) * Mathf.Sin(4 * v),
                        4 => 1f,
                        _ => 0.94f + 0.04f * mottling
                    };
                    byte value = (byte)Mathf.RoundToInt(Mathf.Clamp01(tone) * 255);
                    colors[y * n + x] = new Color32(value, value, value, 255);
                }
                texture.SetPixels32(colors);
                texture.Apply(true, false);
                return texture;
            }
            catch { UnityEngine.Object.DestroyImmediate(texture); throw; }
        }

        public static void GenerateFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-materialPreset");
            if (i < 0)
            {
                Debug.Log("Generated materials: " + GenerateDemo());
                return;
            }
            if (i + 1 >= args.Length || !args[i + 1].StartsWith("Assets/", StringComparison.Ordinal))
                throw new ArgumentException("Specify -materialPreset Assets/...asset");
            Debug.Log("Generated materials: " + Generate(AssetDatabase.LoadAssetAtPath<MaterialPreset>(args[i + 1])));
        }

        public static string Generate(MaterialPreset p) => GenerateAll(new[] { p });

        static string GenerateAll(MaterialPreset[] presets, bool demo = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Generate in Edit Mode.");
            foreach (var p in presets) Validate(p);
            var materials = new List<Material>();
            try
            {
                if (!AssetDatabase.IsValidFolder(Output) &&
                    string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "GeneratedMaterials")))
                    throw new IOException("Cannot create output root.");
                string name = Guid.NewGuid().ToString("N");
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Output, name)))
                    throw new IOException("Cannot create output folder.");
                string folder = Output + "/" + name;
                for (int i = 0; i < presets.Length; i++)
                {
                    if (demo)
                    {
                        var texture = CreateDemoBaseMap(i);
                        try
                        {
                            AssetDatabase.CreateAsset(texture, folder + $"/Base-{i + 1:00}.asset");
                            presets[i].baseMap = texture;
                        }
                        finally
                        {
                            if (texture && !AssetDatabase.Contains(texture)) UnityEngine.Object.DestroyImmediate(texture);
                        }
                    }
                    materials.Add(CreateMaterial(presets[i]));
                    AssetDatabase.CreateAsset(UnityEngine.Object.Instantiate(presets[i]), folder + $"/Preset-{i + 1:00}.asset");
                    AssetDatabase.CreateAsset(materials[i], folder + $"/Material-{i + 1:00}.mat");
                }
                var original = SceneManager.GetActiveScene();
                var scene = default(Scene);
                string output = folder + "/Palette.unity";
                try
                {
                    scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    if (!SceneManager.SetActiveScene(scene))
                    {
                        if (!EditorSceneManager.SaveScene(scene, output))
                            throw new IOException("Cannot initialize output scene.");
                        if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
                        scene = EditorSceneManager.OpenScene(output, OpenSceneMode.Additive);
                        if (!SceneManager.SetActiveScene(scene))
                            throw new InvalidOperationException("Cannot activate output scene.");
                    }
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
                    var key = light.AddComponent<Light>();
                    key.type = LightType.Directional; key.intensity = 1.1f;
                    var fillObject = new GameObject("Showcase Fill");
                    fillObject.transform.rotation = Quaternion.Euler(25, 150, 0);
                    var fill = fillObject.AddComponent<Light>();
                    fill.type = LightType.Directional; fill.intensity = 0.5f;
                    var obj = new GameObject("Palette Camera") { tag = "MainCamera" };
                    obj.transform.position = new Vector3(0, 0, -9);
                    obj.transform.LookAt(Vector3.zero);
                    var camera = obj.AddComponent<Camera>();
                    camera.orthographic = true; camera.orthographicSize = 3;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(0.14f, 0.15f, 0.16f);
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
