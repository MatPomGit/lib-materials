using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MatPom.Materials.Editor
{
    // Local, explicit opt-in for neutral artistic surface inputs only.
    public static class ReferencePaletteIntake
    {
        static readonly string[] Names = { "M_Ground", "M_Road", "M_TreeLeaves", "M_TreeTrunk", "M_TreePine" };
        static readonly string[] Textures = { "grass_1", "road_1", "leafs_1", "bark_1", "leafs_3" };
        const string MaterialDir = "Assets/_Project/Generated/Materials";
        const string TextureDir = "Assets/_Project/Textures";

        static bool Unit(string input, out float value) =>
            float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && value >= 0 && value <= 1;

        static Match Field(string yaml, string key) =>
            Regex.Match(yaml, @"(?m)^[ \t]*-[ \t]*" + key + @":[ \t]*([^\r\n]+)\r?$");

        // Deliberately restricted; not a general Unity YAML deserializer.
        public static bool TryReadScalars(string yaml, MaterialPreset preset)
        {
            if (yaml == null || !preset) return false;
            bool found = false;
            var color = Field(yaml, "_BaseColor");
            if (color.Success)
            {
                var m = Regex.Match(color.Groups[1].Value.Trim(), @"^\{r:\s*([^,]+),\s*g:\s*([^,]+),\s*b:\s*([^,]+),\s*a:\s*([^}]+)\}$");
                if (m.Success && Unit(m.Groups[1].Value, out var r) && Unit(m.Groups[2].Value, out var g)
                    && Unit(m.Groups[3].Value, out var b) && Unit(m.Groups[4].Value, out var a))
                { preset.baseColor = new Color(r, g, b, a); found = true; }
            }
            var metal = Field(yaml, "_Metallic");
            if (metal.Success && Unit(metal.Groups[1].Value, out var metallic))
            { preset.metallic = metallic; found = true; }
            var smooth = Field(yaml, "_Smoothness");
            if (smooth.Success && Unit(smooth.Groups[1].Value, out var smoothness))
            { preset.smoothness = smoothness; found = true; }
            return found;
        }

        static string CheckedFile(string root, string directory, string filename)
        {
            var p = root;
            foreach (var part in (directory + "/" + filename).Split('/'))
            {
                p = Path.Combine(p, part);
                if (!File.Exists(p) && !Directory.Exists(p)) return null;
                if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) return null;
            }
            return File.Exists(p) ? p : null;
        }

        static bool SafeRoot(string root)
        {
            for (var dir = new DirectoryInfo(root); dir != null; dir = dir.Parent)
                if (!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            return true;
        }

        static Texture2D CopyMap(string root, string folder, string filename, int slot, List<string> report)
        {
            var input = CheckedFile(root, TextureDir, filename);
            if (input == null || new FileInfo(input).Length > 64L * 1024 * 1024)
            { report.Add(filename + ": omitted (missing, unsafe or too large)"); return null; }
            var bytes = File.ReadAllBytes(input);
            var png = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            bool signature = filename.EndsWith(".png", StringComparison.Ordinal)
                ? bytes.Length > 8 && bytes.Take(8).SequenceEqual(png)
                : bytes.Length > 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
            if (!signature) { report.Add(filename + ": omitted (not hydrated image)"); return null; }
            var path = folder + "/" + filename;
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) stream.Write(bytes, 0, bytes.Length);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
            { File.Delete(path); AssetDatabase.Refresh(); report.Add(filename + ": omitted (import failed)"); return null; }
            importer.textureType = slot == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = slot == 0;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!map)
            { AssetDatabase.DeleteAsset(path); report.Add(filename + ": omitted (decode failed)"); return null; }
            report.Add(filename + ": copied");
            return map;
        }

        // Reusable, authored neutral scalar palette; no imported images or external assets.
        public static string GenerateDefault()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Generate in Edit Mode.");
            if (!SafeRoot(Application.dataPath)) throw new InvalidOperationException("Unsafe destination project.");
            if (!AssetDatabase.IsValidFolder(MaterialBuilder.Output))
                AssetDatabase.CreateFolder("Assets", "GeneratedMaterials");
            if (!SafeRoot(Path.GetFullPath(MaterialBuilder.Output)))
                throw new InvalidOperationException("Unsafe output root.");
            string folder = MaterialBuilder.Output + "/Reference-Default";
            if (File.Exists(folder) || Directory.Exists(folder) || File.Exists(folder + ".meta"))
            {
                if (!SafeRoot(Path.GetFullPath(folder)) || !File.Exists(folder + "/report.txt")
                    || File.ReadLines(folder + "/report.txt").LastOrDefault() != "COMPLETE: 5"
                    || !Names.All(n => AssetDatabase.LoadAssetAtPath<Material>(folder + "/" + n + ".mat")
                        && AssetDatabase.LoadAssetAtPath<MaterialPreset>(folder + "/" + n + ".asset")))
                    throw new IOException("Existing default palette is incomplete; preserve or move it explicitly.");
                return folder;
            }
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(MaterialBuilder.Output, "Reference-Default")))
                throw new IOException("Cannot create default palette.");
            var colors = new[] {
                new Color(.19f, .17f, .13f, 1),
                new Color(.509434f, .509434f, .509434f, 1),
                new Color(.15f, .34f, .09f, 1),
                new Color(.21f, .12f, .055f, 1),
                new Color(.075f, .21f, .075f, 1)
            };
            var metallic = new[] { .03f, .02f, 0f, 0f, 0f };
            var smoothness = new[] { .18f, .14f, .18f, .12f, .18f };
            try
            {
                for (int i = 0; i < Names.Length; i++)
                {
                    var p = ScriptableObject.CreateInstance<MaterialPreset>();
                    try
                    {
                        p.name = Names[i];
                        p.baseColor = colors[i];
                        p.metallic = metallic[i];
                        p.smoothness = smoothness[i];
                        SaveSurface(p, folder);
                    }
                    finally { if (p && !AssetDatabase.Contains(p)) UnityEngine.Object.DestroyImmediate(p); }
                }
                AssetDatabase.SaveAssets();
                File.WriteAllLines(folder + "/report.txt", Names.Select(n => n + ": default").Concat(new[] { "COMPLETE: 5" }));
                AssetDatabase.ImportAsset(folder + "/report.txt", ImportAssetOptions.ForceSynchronousImport);
                return folder;
            }
            catch { AssetDatabase.DeleteAsset(folder); throw; }
        }

        static void SaveSurface(MaterialPreset preset, string folder)
        {
            var m = MaterialBuilder.CreateMaterial(preset);
            try { AssetDatabase.CreateAsset(m, folder + "/" + preset.name + ".mat"); }
            finally { if (m && !AssetDatabase.Contains(m)) UnityEngine.Object.DestroyImmediate(m); }
            AssetDatabase.CreateAsset(preset, folder + "/" + preset.name + ".asset");
        }

        public static string Import(string sourceRoot)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Import in Edit Mode.");
            if (string.IsNullOrWhiteSpace(sourceRoot) || !Path.IsPathRooted(sourceRoot))
                throw new ArgumentException("Supply an absolute local project root.");
            string root = Path.GetFullPath(sourceRoot);
            if (!SafeRoot(root)) throw new ArgumentException("Missing or linked project root.");
            if (!SafeRoot(Application.dataPath)) throw new InvalidOperationException("Unsafe destination project.");
            if (!AssetDatabase.IsValidFolder(MaterialBuilder.Output))
                AssetDatabase.CreateFolder("Assets", "GeneratedMaterials");
            if (!SafeRoot(Path.GetFullPath(MaterialBuilder.Output)))
                throw new InvalidOperationException("Unsafe output root.");
            string name = "Reference-" + Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(MaterialBuilder.Output, name)))
                throw new IOException("Cannot create reference output.");
            string folder = MaterialBuilder.Output + "/" + name;
            var report = new List<string>();
            int count = 0;
            try
            {
                for (int i = 0; i < Names.Length; i++)
                {
                    var p = ScriptableObject.CreateInstance<MaterialPreset>();
                    try
                    {
                        p.name = Names[i];
                        var source = CheckedFile(root, MaterialDir, Names[i] + ".mat");
                        bool valid = source != null && new FileInfo(source).Length <= 1024 * 1024
                            && TryReadScalars(File.ReadAllText(source), p);
                        report.Add(Names[i] + (valid ? ": scalars read" : ": scalars omitted"));
                        p.baseMap = CopyMap(root, folder, Textures[i] + ".jpg", 0, report);
                        p.normalMap = CopyMap(root, folder, Textures[i] + "_normal.png", 1, report);
                        p.occlusionMap = CopyMap(root, folder, Textures[i] + "_ambient.png", 2, report);
                        if (!valid && !p.baseMap && !p.normalMap && !p.occlusionMap) continue;
                        if (!valid && p.baseMap) p.baseColor = Color.white;
                        SaveSurface(p, folder);
                        count++;
                        report.Add(Names[i] + ": generated");
                    }
                    finally { if (p && !AssetDatabase.Contains(p)) UnityEngine.Object.DestroyImmediate(p); }
                }
                if (count == 0) throw new InvalidOperationException("No valid neutral reference inputs.");
                AssetDatabase.SaveAssets();
                File.WriteAllLines(folder + "/report.txt", report.Concat(new[] { "COMPLETE: " + count }));
                AssetDatabase.ImportAsset(folder + "/report.txt", ImportAssetOptions.ForceSynchronousImport);
                foreach (var line in report.Where(x => x.Contains("omitted"))) Debug.LogWarning("[Materials] " + line);
                return folder;
            }
            catch
            {
                AssetDatabase.DeleteAsset(folder);
                throw;
            }
        }

        public static void ImportFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-referenceProject");
            if (i < 0 || i + 1 >= args.Length)
                throw new ArgumentException("Specify -referenceProject absolute-local-root");
            Debug.Log("Generated reference palette: " + Import(args[i + 1]));
        }
    }
}
