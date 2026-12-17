using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FamilyPortrait.Tests
{
    // Tests have no dependency on the predefined game assembly.
    public sealed class FloorTransitionArchivePlayModeTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type Catalog => Runtime("FamilyPortrait.Core.FloorTransitionCatalog");
        private static Type Profile => Runtime("FamilyPortrait.Progression.ProfileProgress");

        [Test]
        public void ArchiveIncludesOnlyOpenedTransitionMemoriesWithValidMedia()
        {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            Assert.That(AlbumTransitions(), Is.Empty);
#else
            using var book = new IsolatedBook();
            var entries = Entries();
            Assert.That(entries.Length, Is.EqualTo(8), "All shipped transition assets must import as VideoClips.");
            Assert.That(entries.Select(e => Member<string>(e, "Id")).Distinct().Count(), Is.EqualTo(8));
            foreach (object entry in entries)
            {
                Assert.That(Member<VideoClip>(entry, "Clip"), Is.Not.Null);
                Assert.That(Member<int>(entry, "Width"), Is.Positive);
                Assert.That(Member<int>(entry, "Height"), Is.Positive);
            }
            Assert.That(AlbumTransitions(), Is.Empty);
            Discover(Member<string>(entries[0], "Id"));
            Discover(Member<string>(entries[0], "Id"));
            Discover("floor-transition-missing-file");
            var album = AlbumTransitions();
            Assert.That(album.Length, Is.EqualTo(1));
            Assert.That(Member<string>(album[0], "Id"), Is.EqualTo(Member<string>(entries[0], "Id")));
            Assert.That(Member<VideoClip>(album[0], "TransitionClip"), Is.SameAs(Member<VideoClip>(entries[0], "Clip")));
#endif
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [TestCase("floor-transition-dog", "Dog", 309, 309)]
        [TestCase("floor-transition-the-joke", "The Joke", 306, 307)]
        public void NewTransitionMatchesSharedPaceAndPreservesAuthoredFrames(string id, string title,
            int width, int height)
        {
            var entry = Entries().Single(e => Member<string>(e, "Id") == id);
            var clip = Member<VideoClip>(entry, "Clip");
            Assert.That(Member<string>(entry, "Title"), Is.EqualTo(title));
            Assert.That(Member<int>(entry, "Width"), Is.EqualTo(width));
            Assert.That(Member<int>(entry, "Height"), Is.EqualTo(height));
            Assert.That(clip.width, Is.EqualTo((uint)(width + width % 2)));
            Assert.That(clip.height, Is.EqualTo((uint)(height + height % 2)));
            Assert.That(clip.frameCount, Is.EqualTo(16UL));
            Assert.That(clip.frameRate, Is.EqualTo(20d / 9d).Within(.001));
            Assert.That(clip.length, Is.EqualTo(7.2).Within(.001));
            Assert.That(clip.audioTrackCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DiscoveredTransitionHasReplayDetailAndRestoresArchiveFocus()
        {
            using var book = new IsolatedBook();
            object memory = Entries().Single(e => Member<string>(e, "Id") == "floor-transition-the-joke");
            string title = Member<string>(memory, "Title");
            Discover(Member<string>(memory, "Id"));
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var openArchive = GameObject.Find("Profile archive button")?.GetComponent<Button>();
            Assert.That(openArchive, Is.Not.Null);
            openArchive.onClick.Invoke();
            var archive = GameObject.Find("Archive panel");
            Assert.That(archive, Is.Not.Null);
            ButtonNamed(archive, "Воспоминания").onClick.Invoke();

            var next = ButtonNamed(archive, "Следующая");
            Text row = MemoryTitle(archive, title);
            while (row == null && next.interactable)
            {
                next.onClick.Invoke();
                row = MemoryTitle(archive, title);
            }
            Assert.That(row, Is.Not.Null);
            var open = ButtonNamed(row.transform.parent.gameObject, "Открыть");
            EventSystem.current.SetSelectedGameObject(open.gameObject);
            open.onClick.Invoke();
            var detail = archive.transform.Find("Memory detail").gameObject;
            var replay = ButtonNamed(detail, "Воспроизвести");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(replay.gameObject));
            Assert.That(detail.GetComponentsInChildren<Text>().Any(t => t.text == title), Is.True);

            // Exercise the runtime overlay without waiting for a particular native decoder.
            // Null graphics can still verify the entire archive's reveal and focus path.
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var menuType = Runtime("FamilyPortrait.UI.MainMenuController");
                var menu = UnityEngine.Object.FindFirstObjectByType(menuType);
                var loops = ((AudioSource[])menuType.GetField("backgroundLoops", Instance).GetValue(menu)
                    ?? Array.Empty<AudioSource>()).Where(source => source != null).ToArray();
                var originalMutes = loops.Select(source => source.mute).ToArray();
                replay.onClick.Invoke();
                var overlay = GameObject.Find("Between floors · film");
                Assert.That(overlay, Is.Not.Null);
                try
                {
                    Assert.That(overlay.GetComponent<VideoPlayer>().clip, Is.SameAs(Member<VideoClip>(memory, "Clip")));
                    Assert.That(overlay.GetComponentsInChildren<Transform>().Any(t => t.name == "Handwritten floor marks"), Is.False);
                    Assert.That(loops.All(source => source.mute), Is.True);
                    menuType.GetMethod("Back", Instance).Invoke(menu, null);
                    Assert.That(detail.activeInHierarchy, Is.True, "Menu Back must only reach the film's skip route.");
                }
                finally
                {
                    overlay.SetActive(false);
                }
                Assert.That(loops.Select(source => source.mute).ToArray(), Is.EqualTo(originalMutes));
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(replay.gameObject));
                menuType.GetMethod("Back", Instance).Invoke(menu, null);
                Assert.That(detail.activeInHierarchy, Is.True, "The input that ended a film cannot also close the detail.");
                yield return null;
            }

            ButtonNamed(detail, "Назад").onClick.Invoke();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(open.gameObject));
            Assert.That(detail.activeInHierarchy, Is.False);
            Assert.That(AlbumTransitions().Length, Is.EqualTo(1));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator EditorPreviewUsesTheRunScreenWithoutDiscoveringTheClipOrChangingTheLastDraw()
        {
            using var book = new IsolatedBook();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menuType = Runtime("FamilyPortrait.UI.MainMenuController");
            var menu = UnityEngine.Object.FindFirstObjectByType(menuType);
            Assert.That(menuType.GetProperty("CanPreviewFloorTransitions", Instance).GetValue(menu), Is.True);
            var titles = (IReadOnlyList<string>)menuType.GetMethod("FloorTransitionPreviewTitles", Static).Invoke(null, null);
            Assert.That(titles.Count, Is.EqualTo(8));
            Assert.That(titles, Does.Contain("First Day"));
            Assert.That(titles, Does.Contain("Dog"));
            Assert.That(titles, Does.Contain("The Joke"));

            var preview = menuType.GetMethod("TryPreviewFloorTransition", Instance);
            Assert.That(preview.Invoke(menu, new object[] { -1, true, null }), Is.False);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                yield break;

            const string lastKey = "FamilyPortrait.Transition.LastShown";
            string previous = PlayerPrefs.GetString(lastKey, "");
            bool previouslySet = PlayerPrefs.HasKey(lastKey);
            const string sentinel = "floor-transition-previous-from-a-run";
            PlayerPrefs.SetString(lastKey, sentinel);
            GameObject overlay = null;
            try
            {
                var focusBefore = EventSystem.current.currentSelectedGameObject;
                Assert.That(preview.Invoke(menu, new object[] { 0, true, null }), Is.True);
                overlay = GameObject.Find("Between floors · film");
                Assert.That(overlay, Is.Not.Null);
                var layers = overlay.GetComponentsInChildren<Transform>().Select(t => t.name).ToArray();
                Assert.That(layers, Does.Contain("Handwritten floor marks"));
                Assert.That(layers, Does.Contain("Memory thought window"));
                Assert.That(layers, Does.Contain("Graphite thought outline"));
                var window = overlay.GetComponentsInChildren<RectTransform>().Single(t => t.name == "Memory thought window");
                Assert.That(window.GetComponentsInChildren<Graphic>(true).Select(g => g.name),
                    Is.EquivalentTo(new[] { "Uncropped frame", "Graphite thought outline" }),
                    "The animated picture and its thin outline must not have a full paper backing.");
                var stage = overlay.GetComponentsInChildren<RawImage>().Single(t => t.name == "Seated Adam and spotlight");
                var route = overlay.GetComponentsInChildren<RawImage>().Single(t => t.name == "Handwritten floor marks");
                Assert.That(stage.texture, Is.SameAs(Resources.Load<Texture2D>("FloorTransitions/InterludeStage")));
                Assert.That(route.texture, Is.SameAs(Resources.Load<Texture2D>("FloorTransitions/InterludeRoute")));
                Assert.That(stage.texture, Is.Not.Null);
                Assert.That(route.texture, Is.Not.Null);
                var frame = overlay.GetComponentsInChildren<Image>().Single(t => t.name == "Graphite thought outline");
                Assert.That(frame.sprite, Is.Not.Null);
                Assert.That(frame.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(frame.fillCenter, Is.False);
                Assert.That(overlay.GetComponent<VideoPlayer>().clip, Is.SameAs(Member<VideoClip>(Entries()[0], "Clip")));

                // Signal presentation without relying on asynchronous codec timing in this state-isolation test.
                var playerType = Runtime("FamilyPortrait.Core.FloorTransitionPlayer");
                playerType.GetMethod("FirstVisibleFrame", Instance).Invoke(overlay.GetComponent(playerType),
                    new object[] { Time.realtimeSinceStartupAsDouble });
                Assert.That(AlbumTransitions(), Is.Empty);
                Assert.That(PlayerPrefs.GetString(lastKey), Is.EqualTo(sentinel));

                overlay.SetActive(false);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(focusBefore));
                Assert.That(menuType.GetProperty("CanPreviewFloorTransitions", Instance).GetValue(menu), Is.False);
                yield return null;
                Assert.That(menuType.GetProperty("CanPreviewFloorTransitions", Instance).GetValue(menu), Is.True);
                Assert.That(AlbumTransitions(), Is.Empty);
            }
            finally
            {
                if (overlay != null) overlay.SetActive(false);
                if (previouslySet) PlayerPrefs.SetString(lastKey, previous);
                else PlayerPrefs.DeleteKey(lastKey);
            }
        }
#endif

        private sealed class IsolatedBook : IDisposable
        {
            private readonly FieldInfo field = Profile.GetField("book", Static);
            private readonly FieldInfo dirty = Profile.GetField("ledgerDirty", Static);
            private readonly PropertyInfo suppressed = Profile.GetProperty("SuppressOrdinaryRunStats", Static);
            private readonly object original, originalDirty, originalSuppressed;
            private readonly HashSet<string> reported;
            private readonly string[] originalReports;

            internal IsolatedBook()
            {
                Assert.That(Profile.GetProperty("Ephemeral", Static).GetValue(null), Is.True);
                _ = Profile.GetProperty("Book", Static).GetValue(null);
                original = field.GetValue(null);
                originalDirty = dirty.GetValue(null);
                originalSuppressed = suppressed.GetValue(null);
                reported = (HashSet<string>)Profile.GetField("reported", Static).GetValue(null);
                originalReports = reported.ToArray();
                field.SetValue(null, Activator.CreateInstance(original.GetType(), new object[] { Array.Empty<string>() }));
                suppressed.SetValue(null, false);
            }

            public void Dispose()
            {
                field.SetValue(null, original);
                dirty.SetValue(null, originalDirty);
                suppressed.SetValue(null, originalSuppressed);
                reported.Clear();
                reported.UnionWith(originalReports);
            }
        }

        private static object[] Entries() => ((IEnumerable)Catalog.GetProperty("Entries", Static).GetValue(null))
            .Cast<object>().ToArray();
        private static void Discover(string id) => Profile.GetMethod("FoundMemory", Static).Invoke(null, new object[] { id });
        private static Button ButtonNamed(GameObject root, string name) =>
            root.GetComponentsInChildren<Button>().Single(button => button.name == name);
        private static Text MemoryTitle(GameObject root, string title) =>
            root.GetComponentsInChildren<Text>().SingleOrDefault(text => text.name == "Title" && text.text == title);
#endif
        private static object[] AlbumTransitions()
        {
            var album = Runtime("FamilyPortrait.Progression.ProfileAlbumEntries");
            return ((IEnumerable)album.GetMethod("Memories", Static).Invoke(null, null)).Cast<object>()
                .Where(e => Member<VideoClip>(e, "TransitionClip") != null).ToArray();
        }

        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static T Member<T>(object target, string name)
        {
            var type = target.GetType();
            return type.GetProperty(name, Instance) is PropertyInfo property
                ? (T)property.GetValue(target)
                : (T)type.GetField(name, Instance).GetValue(target);
        }
    }
}
