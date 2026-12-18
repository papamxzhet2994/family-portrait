using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class IntroLoadingOverlayPlayModeTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Overlay => Type.GetType("FamilyPortrait.Core.IntroLoadingOverlay, Assembly-CSharp", true);

        [Test]
        public void LoadingIllustrationAndFourAlbumPrintsAreReady()
        {
            var print = Resources.Load<Texture2D>("Ink/BirthdayPrint");
            Assert.That(print, Is.Not.Null);
            Assert.That((float)print.width / print.height, Is.EqualTo(16f / 9f).Within(.01f));
            Assert.That(print.mipmapCount, Is.EqualTo(1));
            foreach (var name in new[] { "Sonya", "Truck", "Builders", "School" })
            {
                var photo = Resources.Load<Texture2D>("FamilyAlbumCut/Prints/" + name);
                Assert.That(photo, Is.Not.Null, name);
                Assert.That(photo.width, Is.EqualTo(480));
                Assert.That(photo.height, Is.EqualTo(330));
                Assert.That(photo.isReadable, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator LoaderReleasesOnlyForTheIntendedSceneAndDissolves()
        {
            Scene destination = SceneManager.GetActiveScene();
            Component loader = (Component)Overlay.GetMethod("Open", Static).Invoke(null, new object[] { destination.path });
            try
            {
                Overlay.GetMethod("Cover", Instance).Invoke(loader, new object[] { 1f });
                var canvas = loader.GetComponent<CanvasGroup>();
                Assert.That(canvas.alpha, Is.EqualTo(1f));
                Assert.That(loader.gameObject.scene.name, Is.EqualTo("DontDestroyOnLoad"));

                var ready = Overlay.GetMethod("FirstFrameReady", Static);
                ready.Invoke(null, new object[] { default(Scene) });
                Assert.That((double)Overlay.GetField("revealAt", Instance).GetValue(loader), Is.LessThan(0d));
                ready.Invoke(null, new object[] { destination });
                Assert.That(canvas.alpha, Is.EqualTo(1f), "Hide neither the complete loader nor the first pose abruptly.");
                Assert.That((double)Overlay.GetField("revealAt", Instance).GetValue(loader), Is.GreaterThanOrEqualTo(0d));

                double until = Time.realtimeSinceStartupAsDouble + 2;
                while (loader && Time.realtimeSinceStartupAsDouble < until)
                    yield return null;
                Assert.That(loader == null, Is.True, "The overlay and its canvas should be gone after the reveal.");
            }
            finally
            {
                if (loader)
                    UnityEngine.Object.Destroy(loader.gameObject);
            }
        }
    }
}
