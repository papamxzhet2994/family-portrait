using System.Collections;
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
    public sealed class ProfileArchivePlayModeTests
    {
        [UnityTest]
        public IEnumerator ExistingMenuAddsArchiveAndRestoresSelectionWhenBack()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var entry = GameObject.Find("Profile archive button")?.GetComponent<Button>();
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.GetComponentInChildren<Text>().text, Is.EqualTo("Архив"));
            Assert.That(entry.navigation.selectOnUp, Is.Not.Null);
            Assert.That(entry.navigation.selectOnDown, Is.Not.Null);

            EventSystem.current.SetSelectedGameObject(entry.gameObject);
            entry.onClick.Invoke();
            yield return null;
            var archive = GameObject.Find("Archive panel");
            Assert.That(archive, Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Предметы"));
            Assert.That(archive.GetComponentsInChildren<Text>().Any(t => t.text == "Не открыто"), Is.True);
            var bossTab = archive.GetComponentsInChildren<Button>().Single(b => b.name == "Бестиарий");
            bossTab.onClick.Invoke();
            var page = archive.GetComponentsInChildren<Button>().Single(b => b.name == "Следующая");
            Assert.That(page.interactable, Is.True);
            page.onClick.Invoke();
            Assert.That(archive.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith("Лист 2 / ")), Is.True);
            var historyEntry = archive.GetComponentsInChildren<Button>().Single(b => b.name == "История забегов");
            historyEntry.onClick.Invoke();
            var history = GameObject.Find("Run history panel");
            Assert.That(history, Is.Not.Null);
            Assert.That(archive.activeSelf, Is.False);
            history.GetComponentsInChildren<Button>().Single(b => b.name == "Назад").onClick.Invoke();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(historyEntry.gameObject));
            archive.GetComponentsInChildren<Button>().Single(b => b.name == "Назад").onClick.Invoke();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(entry.gameObject));
            Assert.That(archive.activeSelf, Is.False);
        }

        [Test]
        public void RunnerUsesMemoryOnlyAndLeavesPersistentProfileUntouched()
        {
            const string key = "family-portrait.profile.album";
            const string backup = key + ".previous";
            string primaryBefore = PlayerPrefs.GetString(key);
            string backupBefore = PlayerPrefs.GetString(backup);
#if UNITY_EDITOR
            var profile = System.Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true);
            profile.GetMethod("PickedUp", BindingFlags.Static | BindingFlags.Public)
                .Invoke(null, new object[] { "test_probe_item" });
            Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(primaryBefore));
            Assert.That(PlayerPrefs.GetString(backup), Is.EqualTo(backupBefore));
#else
            Assert.Pass("This guard specifically verifies Unity Editor test sessions.");
#endif
        }
    }
}
