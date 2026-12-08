#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class DailyRunMenuPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator DailyIsInsideModesAndShowsOnlyTheBriefUntilDetailsOpen()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            GameObject mode = null;
            yield return WaitFor(() => (mode = GameObject.Find("Modes menu button")) != null);
            Type type = Type.GetType("FamilyPortrait.UI.MainMenuController, Assembly-CSharp", true);
            Component menu = UnityEngine.Object.FindFirstObjectByType(type) as Component;
            Assert.That(GameObject.Find("Daily run menu button"), Is.Null);
            Assert.That(GameObject.Find("Challenges menu button"), Is.Null);
            Assert.That(GameObject.Find("Run history panel"), Is.Null);

            EventSystem.current.SetSelectedGameObject(mode);
            mode.GetComponent<Button>().onClick.Invoke();
            var challenges = GameObject.Find("Challenges menu button").GetComponent<Button>();
            var daily = GameObject.Find("Daily run menu button").GetComponent<Button>();
            Assert.That(challenges.navigation.selectOnDown, Is.EqualTo(daily));
            Assert.That(((RectTransform)challenges.transform).anchoredPosition.x,
                Is.EqualTo(((RectTransform)daily.transform).anchoredPosition.x));
            EventSystem.current.SetSelectedGameObject(daily.gameObject);
            daily.onClick.Invoke();
            GameObject panel = GameObject.Find("Daily run panel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Сегодня"));
            var todayTab = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
            var archiveTab = todayTab.navigation.selectOnRight as Button;
            Assert.That(archiveTab?.name, Is.EqualTo("Архив"));
            foreach (string snippet in new[] { "Активный предмет:", "Модификатор:", "Личный рекорд:" })
                Assert.That(HasText(panel, snippet), Is.True, $"Missing {snippet} on the daily brief.");
            Assert.That(HasText(panel, "CHILDHOOD I"), Is.False);
            GameObject.Find("Подробнее").GetComponent<Button>().onClick.Invoke();
            Assert.That(HasText(panel, "CHILDHOOD I"), Is.True);
            Assert.That(HasText(panel, "монеты:"), Is.True);
            archiveTab.onClick.Invoke();
            Assert.That(panel.transform.Find("Календарь ежедневных забегов").gameObject.activeSelf, Is.True);

            type.GetMethod("Back", Members).Invoke(menu, Array.Empty<object>());
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(daily.gameObject));
            type.GetMethod("Back", Members).Invoke(menu, Array.Empty<object>());
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(mode));
        }

        private static bool HasText(GameObject panel, string snippet) =>
            Array.Exists(panel.GetComponentsInChildren<Text>(), text => text.text?.Contains(snippet) == true);

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True, "Timed out waiting for the daily menu.");
        }
    }
}
#endif
