using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    // Match the Play Mode assembly definition: game code is accessed only through reflection.
    public sealed class ChildhoodIIStoryPlayModeTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string FirstMemory = "behind-the-door";
        private static Type Story => Runtime("FamilyPortrait.ChildhoodIIStory");
        private static Type Profile => Runtime("FamilyPortrait.Progression.ProfileProgress");

        [Test]
        public void StoryCatalogUsesUniqueIdsAndASeparateOptionalVoiceSlotPerSpokenBeat()
        {
            var entries = (Array)Story.GetProperty("Entries", Static).GetValue(null);
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            Assert.That(entries.Length, Is.Zero, "Standalone Childhood I must not load this catalog.");
#else
            var expected = new[] { FirstMemory, "her-empty-room", "the-comparison", "dont-tell-dad",
                "the-first-headphones", "nobody-asked-me", "another-birthday", "stay-a-little-longer",
                "childhood-ii-threshold", "after-childhood-ii" };
            var ids = new HashSet<string>();
            var voices = new HashSet<string>();
            foreach (object entry in entries)
            {
                string id = (string)Read(entry, "id");
                Assert.That(ids.Add(id), Is.True, id);
                Assert.That((string)Read(entry, "title"), Is.Not.Empty, id);
                Assert.That((string)Read(entry, "medium"), Is.Not.Empty, id);
                var beats = (Array)Read(entry, "beats");
                Assert.That(beats.Length, Is.InRange(2, 6), id);
                for (int i = 0; i < beats.Length; i++)
                {
                    object beat = beats.GetValue(i);
                    Assert.That((string)Read(beat, "line"), Is.Not.Empty, id);
                    Assert.That((float)Read(beat, "seconds"), Is.GreaterThanOrEqualTo(.65f), id);
                    if (string.IsNullOrEmpty((string)Read(beat, "speaker")))
                        continue;
                    string path = (string)Invoke(Story, "VoiceResource", id, i);
                    Assert.That(voices.Add(path), Is.True, path);
                    Assert.That(path, Is.EqualTo($"Story/ChildhoodII/Voice/{id}/{i + 1:00}"));
                }
            }
            Assert.That(ids, Is.EquivalentTo(expected));
            Assert.That(voices.Count, Is.GreaterThanOrEqualTo(20));
#endif
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [Test]
        public void DiscoveryIsIdempotentAndSurvivesAProfileFactRoundTrip()
        {
            using var book = new IsolatedBook();
            Assert.That(IsDiscovered(FirstMemory), Is.False);
            Assert.That(Invoke(Story, "Discover", "unknown-story-id"), Is.False);
            Assert.That(Invoke(Story, "Discover", FirstMemory), Is.True);
            Assert.That(Invoke(Story, "Discover", FirstMemory), Is.False);
            object current = book.Field.GetValue(null);
            var exported = (string[])current.GetType().GetMethod("Export", Instance).Invoke(current, null);
            Assert.That(exported.Count(fact => fact == "memory:" + FirstMemory), Is.EqualTo(1));
            book.Field.SetValue(null, Activator.CreateInstance(current.GetType(), new object[] { exported }));
            Assert.That(IsDiscovered(FirstMemory), Is.True);
        }

        [UnityTest]
        public IEnumerator DiscoveredSceneReplaysThroughTheExistingArchiveAndSkipRestoresFocus()
        {
            using var book = new IsolatedBook();
            Assert.That(Invoke(Story, "Discover", FirstMemory), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var openArchive = GameObject.Find("Profile archive button")?.GetComponent<Button>();
            Assert.That(openArchive, Is.Not.Null);
            openArchive.onClick.Invoke();
            var archive = GameObject.Find("Archive panel");
            Assert.That(archive, Is.Not.Null);
            ButtonNamed(archive, "Воспоминания").onClick.Invoke();
            ButtonNamed(archive, "Следующая").onClick.Invoke();
            var firstRow = archive.GetComponentsInChildren<Text>()
                .Single(t => t.name == "Title" && t.text == "За дверью").transform.parent.gameObject;
            // Another CHILDHOOD II card sharing this page remains unnamed and cannot be opened.
            Assert.That(archive.GetComponentsInChildren<Text>()
                .Any(t => t.text == "Её пустая комната"), Is.False);
            var openedRow = ButtonNamed(firstRow, "Открыть");
            EventSystem.current.SetSelectedGameObject(openedRow.gameObject);
            openedRow.onClick.Invoke();

            var detail = archive.transform.Find("Memory detail").gameObject;
            var replay = ButtonNamed(detail, "Воспроизвести");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(replay.gameObject));
            for (int i = 0; i < 2; i++)
            {
                replay.onClick.Invoke();
                yield return null; // let the unvoiced caption and visual update at least once
                var skip = GameObject.Find("Skip memory")?.GetComponent<Button>();
                Assert.That(skip, Is.Not.Null);
                var menuType = Runtime("FamilyPortrait.UI.MainMenuController");
                var menu = UnityEngine.Object.FindFirstObjectByType(menuType);
                menuType.GetMethod("Back", Instance).Invoke(menu, null);
                Assert.That(detail.activeInHierarchy, Is.True, "Menu Back must not dismiss the detail while replaying.");
                skip.onClick.Invoke();
                yield return null;
                // Callback may be deferred until the next update to avoid processing Back twice.
                yield return null;
                Assert.That(GameObject.Find("Skip memory"), Is.Null);
                Assert.That(detail.activeInHierarchy, Is.True);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(replay.gameObject));
            }
            ButtonNamed(detail, "Назад").onClick.Invoke();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(openedRow.gameObject));
            Assert.That(IsDiscovered(FirstMemory), Is.True);
            Assert.That(IsDiscovered("her-empty-room"), Is.False, "Archive playback must not grant discoveries.");
        }

        private sealed class IsolatedBook : IDisposable
        {
            internal readonly FieldInfo Field = Profile.GetField("book", Static);
            private readonly FieldInfo dirty = Profile.GetField("ledgerDirty", Static);
            private readonly PropertyInfo suppressed = Profile.GetProperty("SuppressOrdinaryRunStats", Static);
            private readonly object original, originalDirty, originalSuppressed;
            private readonly HashSet<string> reported;
            private readonly string[] originalReports;

            internal IsolatedBook()
            {
                // Refuse to touch the profile if somehow run outside the isolated tester.
                Assert.That(Profile.GetProperty("Ephemeral", Static).GetValue(null), Is.True);
                _ = Profile.GetProperty("Book", Static).GetValue(null);
                original = Field.GetValue(null);
                originalDirty = dirty.GetValue(null);
                originalSuppressed = suppressed.GetValue(null);
                reported = (HashSet<string>)Profile.GetField("reported", Static).GetValue(null);
                originalReports = reported.ToArray();
                Field.SetValue(null, Activator.CreateInstance(original.GetType(), new object[] { Array.Empty<string>() }));
                suppressed.SetValue(null, false);
            }

            public void Dispose()
            {
                Field.SetValue(null, original);
                dirty.SetValue(null, originalDirty);
                suppressed.SetValue(null, originalSuppressed);
                reported.Clear();
                reported.UnionWith(originalReports);
            }
        }

        private static bool IsDiscovered(string id) => (bool)Invoke(Story, "Discovered", id);
        private static Button ButtonNamed(GameObject root, string name) =>
            root.GetComponentsInChildren<Button>().Single(button => button.name == name);
        private static object Invoke(Type type, string method, params object[] args) =>
            type.GetMethod(method, Static).Invoke(null, args);
#endif
        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object Read(object target, string field) => target.GetType().GetField(field, Instance).GetValue(target);
    }
}
