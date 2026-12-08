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
        public IEnumerator EntryUsesAuthoredColumnAndDailySpreadHasGamepadNavigation()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            GameObject entry = null;
            yield return WaitFor(() => (entry = GameObject.Find("Daily run menu button")) != null);
            Type type = Type.GetType("FamilyPortrait.UI.MainMenuController, Assembly-CSharp", true);
            Component menu = UnityEngine.Object.FindFirstObjectByType(type) as Component;
            var home = (GameObject)type.GetField("home", Members).GetValue(menu);
            var first = (Selectable)type.GetField("firstHomeControl", Members).GetValue(menu);
            Component animation = home.GetComponent(Type.GetType("FamilyPortrait.UI.MenuPanel, Assembly-CSharp", true));
            var rest = animation.GetType().GetMethod("RestPosition", Members);
            var firstBox = (RectTransform)first.transform;
            var entryBox = (RectTransform)entry.transform;

            var column = (Vector2)rest.Invoke(animation, new object[] { firstBox });
            var dailyTarget = (Vector2)rest.Invoke(animation, new object[] { entryBox });
            Assert.That(dailyTarget.x, Is.EqualTo(column.x).Within(.01f));
            var challenges = GameObject.Find("Challenges menu button").GetComponent<Button>();
            var daily = entry.GetComponent<Button>();
            Assert.That(challenges.navigation.selectOnDown, Is.EqualTo(daily));

            EventSystem.current.SetSelectedGameObject(entry);
            daily.onClick.Invoke();
            GameObject panel = GameObject.Find("Daily run panel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Сегодня"));
            var todayTab = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
            var archiveTab = todayTab.navigation.selectOnRight as Button;
            Assert.That(archiveTab?.name, Is.EqualTo("Архив"));
            foreach (string snippet in new[] { "CHILDHOOD I", "Монеты:", "Личные рекорды" })
                Assert.That(Array.Exists(panel.GetComponentsInChildren<Text>(), text => text.text?.Contains(snippet) == true),
                    Is.True, $"Missing {snippet} on the daily brief.");
            archiveTab.onClick.Invoke();
            Assert.That(panel.transform.Find("Календарь ежедневных забегов").gameObject.activeSelf, Is.True);

            type.GetMethod("Back", Members).Invoke(menu, Array.Empty<object>());
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(entry));
            yield return WaitFor(() => Mathf.Abs(entryBox.anchoredPosition.x - column.x) <= .01f);
        }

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
