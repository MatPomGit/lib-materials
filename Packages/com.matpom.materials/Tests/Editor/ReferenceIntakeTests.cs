using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MatPom.Materials.Editor.Tests
{
    public sealed class ReferenceIntakeTests
    {
        const string Sample = "    - _BaseColor: {r: 0.1, g: 0.2, b: 0.3, a: 1}\r\n    - _Metallic: 0.2\r\n    - _Smoothness: 0.6\r\n";

        [Test]
        public void ReadsOnlyAllowedScalarsWithInvariantParsing()
        {
            var p = ScriptableObject.CreateInstance<MaterialPreset>();
            try
            {
                Assert.IsTrue(ReferencePaletteIntake.TryReadScalars(Sample, p));
                Assert.AreEqual(0.2f, p.baseColor.g);
                Assert.AreEqual(0.2f, p.metallic);
                Assert.AreEqual(0.6f, p.smoothness);
                Assert.IsFalse(ReferencePaletteIntake.TryReadScalars("    - _Metallic: NaN\n    - _Smoothness: 2\n    - _Unrelated: 1", p));
                Assert.AreEqual(0.2f, p.metallic);
            }
            finally { Object.DestroyImmediate(p); }
        }

        [Test]
        public void DefaultPaletteIsCompleteAndReusable()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !shader.isSupported) Assert.Ignore("Graphics-capable URP required.");
            string folder = MaterialBuilder.Output + "/Reference-Default";
            bool hadPalette = Directory.Exists(folder) || File.Exists(folder) || File.Exists(folder + ".meta");
            var names = new[] { "M_Ground", "M_Road", "M_TreeLeaves", "M_TreeTrunk", "M_TreePine" };
            var paths = System.Linq.Enumerable.SelectMany(names, n => new[] { folder + "/" + n + ".mat", folder + "/" + n + ".asset" });
            Hash128[] Snapshot() => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(paths, path => AssetDatabase.GetAssetDependencyHash(path)));
            var before = hadPalette ? Snapshot() : null;
            try
            {
                Assert.AreEqual(folder, ReferencePaletteIntake.GenerateDefault());
                foreach (string name in names)
                {
                    Assert.IsTrue(AssetDatabase.LoadAssetAtPath<Material>(folder + "/" + name + ".mat"));
                    Assert.IsTrue(AssetDatabase.LoadAssetAtPath<MaterialPreset>(folder + "/" + name + ".asset"));
                }
                if (!hadPalette)
                {
                    var ground = AssetDatabase.LoadAssetAtPath<MaterialPreset>(folder + "/M_Ground.asset");
                    Assert.AreEqual(.19f, ground.baseColor.r);
                    Assert.AreEqual(.03f, ground.metallic);
                    Assert.IsNull(ground.baseMap);
                    var pine = AssetDatabase.LoadAssetAtPath<MaterialPreset>(folder + "/M_TreePine.asset");
                    Assert.AreEqual(.21f, pine.baseColor.g);
                    Assert.AreEqual(.18f, pine.smoothness);
                }
                Assert.AreEqual("COMPLETE: 5", System.Linq.Enumerable.Last(File.ReadAllLines(folder + "/report.txt")));
                var hash = Snapshot();
                if (hadPalette) CollectionAssert.AreEqual(before, hash);
                Assert.AreEqual(folder, ReferencePaletteIntake.GenerateDefault());
                CollectionAssert.AreEqual(hash, Snapshot());
            }
            finally { if (!hadPalette) AssetDatabase.DeleteAsset(folder); }
        }

        [Test]
        public void EmptyAndUnlistedSourcesFailClosed()
        {
            Assert.Throws<ArgumentException>(() => ReferencePaletteIntake.Import("../other"));
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string materials = Path.Combine(root, "Assets/_Project/Generated/Materials");
            Directory.CreateDirectory(materials);
            try
            {
                File.WriteAllText(Path.Combine(materials, "unlisted.mat"), Sample);
                Assert.Throws<InvalidOperationException>(() => ReferencePaletteIntake.Import(root));
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public void ImportsOnlyAllowlistedFilesWithoutChangingSourceOrPreviousOutput()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !shader.isSupported) Assert.Ignore("Graphics-capable URP required.");
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string materials = Path.Combine(root, "Assets/_Project/Generated/Materials");
            string textures = Path.Combine(root, "Assets/_Project/Textures");
            Directory.CreateDirectory(materials);
            Directory.CreateDirectory(textures);
            var pixel = new Texture2D(4, 4);
            string first = null, second = null;
            try
            {
                string ground = Path.Combine(materials, "M_Ground.mat");
                string jpeg = Path.Combine(textures, "grass_1.jpg");
                File.WriteAllText(ground, Sample);
                File.WriteAllBytes(jpeg, pixel.EncodeToJPG());
                var original = File.ReadAllBytes(jpeg);
                File.WriteAllBytes(Path.Combine(textures, "leafs_3.jpg"), original);
                File.WriteAllText(Path.Combine(textures, "grass_1_normal.png"), "version https://git-lfs.github.com/spec/v1");
                File.WriteAllText(Path.Combine(materials, "unlisted.mat"), Sample);
                first = ReferencePaletteIntake.Import(root);
                second = ReferencePaletteIntake.Import(root);
                Assert.AreNotEqual(first, second);
                Assert.IsTrue(File.Exists(first + "/report.txt"));
                Assert.IsTrue(File.Exists(first + "/M_Ground.mat"));
                Assert.IsTrue(File.Exists(first + "/M_TreePine.mat"));
                var pine = AssetDatabase.LoadAssetAtPath<MaterialPreset>(first + "/M_TreePine.asset");
                Assert.AreEqual(first + "/leafs_3.jpg", AssetDatabase.GetAssetPath(pine.baseMap));
                Assert.IsFalse(File.Exists(first + "/unlisted.mat"));
                Assert.IsFalse(File.Exists(first + "/grass_1_normal.png"));
                Assert.AreEqual(Sample, File.ReadAllText(ground));
                CollectionAssert.AreEqual(original, File.ReadAllBytes(jpeg));
                var importer = (TextureImporter)AssetImporter.GetAtPath(first + "/grass_1.jpg");
                Assert.IsTrue(importer.sRGBTexture);
                Assert.IsTrue(importer.mipmapEnabled);
                Assert.AreEqual(2048, importer.maxTextureSize);
            }
            finally
            {
                Object.DestroyImmediate(pixel);
                if (first != null) AssetDatabase.DeleteAsset(first);
                if (second != null) AssetDatabase.DeleteAsset(second);
                Directory.Delete(root, true);
            }
        }
    }
}
