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
        [TestCase("Floors/SchoolI/Materials/lino")]
        [TestCase("Floors/SchoolI/Materials/metal")]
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
