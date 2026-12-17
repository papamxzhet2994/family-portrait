using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FamilyPortrait.Tests
{
    public sealed class FloorTransitionWarmupPlayModeTests
    {
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type Catalog => Runtime("FamilyPortrait.Core.FloorTransitionCatalog");
        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object[] Entries() => ((IEnumerable)Catalog.GetProperty("Entries", Static).GetValue(null))
            .Cast<object>().ToArray();
        private static T Get<T>(object target, string property) =>
            (T)target.GetType().GetProperty(property, Instance).GetValue(target);

        [UnityTest]
        public IEnumerator ChapterCurtainRevealsWithoutAnExtraTextLayer()
        {
            var root = new GameObject("Chapter curtain test");
            root.SetActive(false);
            try
            {
                var curtain = root.AddComponent<CanvasGroup>();
                var type = Runtime("FamilyPortrait.Core.SceneTransition");
                var transition = root.AddComponent(type);
                type.GetField("curtain", Instance).SetValue(transition, curtain);
                type.GetField("startRevealed", Instance).SetValue(transition, true);
                root.SetActive(true);

                type.GetMethod("RevealChapter", Instance).Invoke(transition, null);
                Assert.That(curtain.alpha, Is.EqualTo(1f));
                Assert.That(curtain.blocksRaycasts, Is.True);
                Assert.That(root.GetComponentsInChildren<Text>(true), Is.Empty);
                double until = Time.realtimeSinceStartupAsDouble + 4d;
                while (curtain.blocksRaycasts && Time.realtimeSinceStartupAsDouble < until)
                {
                    Assert.That(root.GetComponentsInChildren<Text>(true), Is.Empty);
                    yield return null;
                }
                Assert.That(curtain.alpha, Is.Zero);
                Assert.That(curtain.blocksRaycasts, Is.False);
                Assert.That(Get<bool>(transition, "GameplayRevealed"), Is.True);
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
        }

#if UNITY_EDITOR
        [TestCase("Assets/_Game/Scenes/Childhood.unity")]
        [TestCase("Assets/_Game/Scenes/Development/ChildhoodFloorPreview.unity")]
        public void GameplaySceneDoesNotAuthorTheOldChildhoodOneTitle(string scene)
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), scene);
            string authored = System.IO.File.ReadAllText(path);
            Assert.That(authored, Does.Not.Contain("m_Name: Chapter title"));
            Assert.That(authored, Does.Not.Contain("Assembly-CSharp::FamilyPortrait.Cinematics.ChildhoodTitle"));
        }
#endif

        [Test]
        public void ColdHatchSelectionResolvesOnlyTheChosenClip()
        {
            var entriesField = Catalog.GetField("entries", Static);
            var musicField = Catalog.GetField("music", Static);
            object oldEntries = entriesField.GetValue(null), oldMusic = musicField.GetValue(null);
            try
            {
                Catalog.GetMethod("ResetCache", Static).Invoke(null, null);
                object[] entries = Entries();
                Assert.That(entries.Length, Is.EqualTo(8));
                Assert.That(entries.Count(entry => Get<bool>(entry, "ClipLoaded")), Is.Zero);
                object picked = Catalog.GetMethod("Pick", Static).Invoke(null, null);
                Assert.That(picked, Is.Not.Null);
                Assert.That(Get<VideoClip>(picked, "Clip"), Is.Not.Null);
                Assert.That(entries.Count(entry => Get<bool>(entry, "ClipLoaded")), Is.EqualTo(1));
                Assert.That(Catalog.GetProperty("Available", Static).GetValue(null), Is.True);
                Assert.That(entries.Count(entry => Get<bool>(entry, "ClipLoaded")), Is.EqualTo(1),
                    "The destination availability check should use the already selected clip.");
            }
            finally
            {
                entriesField.SetValue(null, oldEntries);
                musicField.SetValue(null, oldMusic);
            }
        }

        [UnityTest]
        public IEnumerator PreparedDecoderCannotExposeTheFilmOrPlayItsMusicBeforeTheCurtain()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("The decoded surface requires a graphics device.");
            var canvas = new GameObject("Transition warmup test", typeof(Canvas));
            try
            {
                var player = Runtime("FamilyPortrait.Core.FloorTransitionPlayer");
                object entry = Entries()[0];
                int started = 0, finished = 0, interrupted = 0;
                var overlay = (Component)player.GetMethod("PrepareDuringFade", Static).Invoke(null, new object[]
                {
                    canvas.transform, Get<VideoClip>(entry, "Clip"), Catalog.GetProperty("Music", Static).GetValue(null),
                    null, null, null, (Action)(() => started++), (Action)(() => finished++),
                    (Action)(() => interrupted++), Get<int>(entry, "Width"), Get<int>(entry, "Height")
                });
                Assert.That(overlay, Is.Not.Null);
                var video = overlay.GetComponent<VideoPlayer>();
                // Simulate decoder readiness synchronously without relying on OS/codec timings.
                player.GetMethod("DecoderPrepared", Instance).Invoke(overlay, new object[] { video });
                Assert.That(player.GetField("state", Instance).GetValue(overlay).ToString(), Is.EqualTo("Prepared"));
                Assert.That(overlay.GetComponent<Image>().enabled, Is.False);
                Assert.That(overlay.GetComponentInChildren<CanvasGroup>().alpha, Is.Zero);
                Assert.That(video.isPlaying, Is.False);
                Assert.That(overlay.GetComponent<AudioSource>().isPlaying, Is.False);
                Assert.That(started, Is.Zero);
                overlay.gameObject.SetActive(false);
                Assert.That(finished, Is.Zero);
                Assert.That(interrupted, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.Destroy(canvas);
            }
            yield return null;
        }
#endif
    }
}
