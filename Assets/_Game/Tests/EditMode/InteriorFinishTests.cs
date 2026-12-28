using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class InteriorFinishTests
    {
        private const string Root = "Assets/_Game/";

        [TestCase("Art/Environment/Apartment/Dulled linoleum")]
        [TestCase("Art/Environment/Apartment/Sea glass")]
        [TestCase("Art/Environment/Apartment/Briar rose")]
        [TestCase("Art/Environment/Apartment/Polished walnut")]
        [TestCase("Art/Environment/Finishes/Notebook")]
        [TestCase("Art/Materials/Intro/ModernSet/Burgundy wool")]
        [TestCase("Art/Materials/Cold Concrete")]
        [TestCase("Floors/ChildhoodII/RoomSurfaces/Washed ash veneer")]
        public void LitSurfaceUsesImportedMaps(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + path + ".mat");
            Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
            Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null);
            foreach (string keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" })
                Assert.That(material.IsKeywordEnabled(keyword), Is.True, keyword);
            TextureImporter Map(string slot) => (TextureImporter)AssetImporter.GetAtPath(
                AssetDatabase.GetAssetPath(material.GetTexture(slot)));
            Assert.That(Map("_BumpMap").textureType, Is.EqualTo(TextureImporterType.NormalMap));
            Assert.That(Map("_MetallicGlossMap").sRGBTexture, Is.False);
            Assert.That(Map("_OcclusionMap").sRGBTexture, Is.False);
        }

        [Test]
        public void SchoolNativeArtNeverSamplesAnUnsupportedTangentSpaceMap()
        {
            var folder = Root + "Floors/SchoolI/";
            string[] assets = AssetDatabase.FindAssets("t:Material", new[] { folder + "Materials" });
            Assert.That(assets.Length, Is.GreaterThanOrEqualTo(25));
            int surfaces = 0;
            foreach (string guid in assets)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.False, material.name);
                Assert.That(material.GetTexture("_BumpMap"), Is.Null, material.name);
                if (!material.GetTexture("_MetallicGlossMap")) continue;
                Assert.That(material.shader.name, Is.EqualTo("FamilyPortrait/School Surface"), material.name);
                Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False, material.name);
                // Active URP passes are validated after the gameplay camera renders in PlayMode.
                Assert.That(material.GetFloat("_BumpScale"), Is.InRange(1f, 7f), material.name);
                surfaces++;
            }
            Assert.That(surfaces, Is.EqualTo(27));
            // The baked room meshes have position, normal, UV0; no expensive additional
            // tangent vertex stream. Tangented independent props may still use relief.
            var art = AssetDatabase.FindAssets("t:Mesh", new[] { folder + "Art" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(mesh => mesh != null).ToArray();
            Assert.That(art.Length, Is.GreaterThanOrEqualTo(29));
            foreach (var mesh in art)
                Assert.That(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent),
                    Is.False, mesh.name);
        }

        [TestCase("lino")]
        [TestCase("metal")]
        [TestCase("stageWood")]
        [TestCase("serviceTile")]
        public void SchoolAuthoredMasksUseLinearInputAndMatchingAlbedoTiling(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Floors/SchoolI/Materials/" + name + ".mat");
            var diffuse = material.GetTexture("_BaseMap");
            Assert.That(diffuse, Is.Not.Null);
            var mask = material.GetTexture("_MetallicGlossMap");
            Assert.That(mask, Is.Not.Null);
            Assert.That(material.GetTexture("_OcclusionMap"), Is.SameAs(mask));
            foreach (string keyword in new[] { "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" })
                Assert.That(material.IsKeywordEnabled(keyword), Is.True, keyword);
            TextureImporter Importer(Texture map) => (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
            Assert.That(Importer(diffuse).sRGBTexture, Is.True);
            Assert.That(Importer(mask).sRGBTexture, Is.False);
            Assert.That(Importer(mask).alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput));
            Assert.That(material.GetTextureScale("_BaseMap"), Is.EqualTo(material.GetTextureScale("_MetallicGlossMap")));
            Assert.That(material.GetTextureScale("_BaseMap"), Is.EqualTo(material.GetTextureScale("_OcclusionMap")));
        }

        [TestCase("Settings/Dining Room Look")]
        [TestCase("Settings/Intro Modern Cinematic Look")]
        [TestCase("Settings/Opening Apartment Look")]
        [TestCase("Settings/Test Room Look")]
        [TestCase("Art/Environment/AfterDinner/Blue Hour")]
        [TestCase("Art/Environment/AfterDinner/Blue Hour Childhood II")]
        [TestCase("Art/Environment/AfterDinner/Blue Hour School I")]
        public void GradeAndBloomAreActive(string path)
        {
            var profile = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Root + path + ".asset"));
            var list = profile.FindProperty("components");
            var parts = Enumerable.Range(0,list.arraySize)
                .Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            foreach (string type in new[] { "Bloom", "ColorAdjustments", "SplitToning" })
            {
                var part = new SerializedObject(parts.Single(p => p.GetType().Name == type));
                Assert.That(part.FindProperty("active").boolValue, Is.True);
                string parameter = type == "Bloom" ? "intensity" : type == "SplitToning" ? "balance" : "contrast";
                Assert.That(part.FindProperty(parameter+".m_OverrideState").boolValue, Is.True);
                Assert.That(part.FindProperty(parameter+".m_Value").floatValue, Is.Not.Zero);
            }
        }
    }
}
