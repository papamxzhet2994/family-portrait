using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class PortraitCursorTests
    {
        private static Type CursorType => Type.GetType("FamilyPortrait.UI.PortraitCursor, Assembly-CSharp", true);
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase(true, true, false, false, false, false, false, false, "Album")]
        [TestCase(true, true, false, false, true, false, true, false, "Aim")]
        [TestCase(true, true, false, false, true, true, false, false, "Album")]
        [TestCase(true, true, false, false, true, true, true, false, "Album")]
        [TestCase(true, true, false, false, true, false, false, false, "Hidden")]
        [TestCase(true, true, false, false, false, false, false, true, "Hidden")]
        [TestCase(true, true, false, true, true, false, false, false, "Album")]
        [TestCase(true, true, false, true, false, false, false, true, "Album")]
        [TestCase(true, true, true, false, true, false, true, false, "Hidden")]
        [TestCase(true, true, true, true, true, true, true, false, "Hidden")]
        [TestCase(true, false, false, false, false, false, false, false, "Hidden")]
        [TestCase(false, true, true, false, true, false, true, false, "System")]
        public void CursorFollowsInputAndContext(bool focused, bool mouse, bool pad, bool film,
            bool hasRun, bool menu, bool aim, bool cinematic, string expected)
        {
            object actual = CursorType.GetMethod("SelectStyle", Internal)
                .Invoke(null, new object[] { focused, mouse, pad, film, hasRun, menu, aim, cinematic });
            Assert.That(actual.ToString(), Is.EqualTo(expected));
        }

        [TestCase("MenuResource", "MenuHotspot", 3, 2)]
        [TestCase("AimResource", "AimHotspot", 16, 16)]
        public void ArtworkImportsAsNativeCursor(string resourceField, string hotspotField, int x, int y)
        {
            string key = (string)CursorType.GetField(resourceField, Internal).GetRawConstantValue();
            var texture = Resources.Load<Texture2D>(key);
            Assert.That(texture, Is.Not.Null, key);
            Assert.That(texture.width, Is.EqualTo(32));
            Assert.That(texture.height, Is.EqualTo(32));
            Assert.That(texture.isReadable, Is.True);
            Assert.That(texture.mipmapCount, Is.EqualTo(1));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Cursor));
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Vector2 hotspot = (Vector2)CursorType.GetField(hotspotField, Internal).GetValue(null);
            Assert.That(hotspot, Is.EqualTo(new Vector2(x, y)));
            // Aiming center remains transparent; the artist's pointer tip
            // intentionally touches the cursor hotspot instead.
            if (x == 16)
                Assert.That(texture.GetPixel(x, texture.height - 1 - y).a, Is.LessThan(.05f));
        }
    }
}
