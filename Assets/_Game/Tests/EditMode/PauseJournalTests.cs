using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class PauseJournalTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Journal => Type.GetType("FamilyPortrait.Childhood.PauseJournalView, Assembly-CSharp", true);
        private static Type Hud => Type.GetType("FamilyPortrait.Childhood.Stage02HudView, Assembly-CSharp", true);

        [TestCase(1280f, 720f)]
        [TestCase(1280f, 960f)]
        [TestCase(1680f, 720f)]
        [TestCase(960f, 540f)]
        [TestCase(640f, 360f)]
        public void JournalFitsTheViewport(float width, float height)
        {
            float scale = (float)Journal.GetMethod("FitScale", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { new Vector2(width, height) });
            Assert.That(scale, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f));
            Assert.That(1040f * scale + 56f, Is.LessThanOrEqualTo(width + .001f));
            Assert.That(524f * scale + 44f, Is.LessThanOrEqualTo(height + .001f));
        }

        [TestCase(-1, "00:00")]
        [TestCase(0, "00:00")]
        [TestCase(59, "00:59")]
        [TestCase(60, "01:00")]
        [TestCase(3599, "59:59")]
        [TestCase(3600, "1:00:00")]
        [TestCase(7261, "2:01:01")]
        public void TimeCaptionUsesTheRunClock(int seconds, string expected)
        {
            var value = Journal.GetMethod("TimeCaption", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { seconds });
            Assert.That(value, Is.EqualTo(expected));
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void NavigationSkipsHiddenActionsAndWraps(bool settings, bool retry)
        {
            WithJournal((view, journal, root) =>
            {
                root.gameObject.SetActive(true);
                var actions = new[] { "resume", "settings", "retry", "menu" }
                    .Select(name => (Component)Journal.GetField(name, Instance).GetValue(journal)).ToArray();
                actions[1].gameObject.SetActive(settings);
                actions[2].gameObject.SetActive(retry);
                Journal.GetMethod("ArrangeActions", Instance).Invoke(journal, null);
                var active = actions.Where(button => button.gameObject.activeSelf).ToArray();
                for (int i = 0; i < active.Length; i++)
                {
                    object navigation = active[i].GetType().GetProperty("navigation").GetValue(active[i]);
                    Assert.That(navigation.GetType().GetProperty("selectOnUp").GetValue(navigation),
                        Is.EqualTo(active[(i + active.Length - 1) % active.Length]));
                    Assert.That(navigation.GetType().GetProperty("selectOnDown").GetValue(navigation),
                        Is.EqualTo(active[(i + 1) % active.Length]));
                    Assert.That(((RectTransform)active[i].transform).anchoredPosition.y,
                        Is.EqualTo(-144f - i * 49f));
                }
            });
        }

        [TestCase("resume", "resume")]
        [TestCase("settings", "openSettings")]
        [TestCase("retry", "retry")]
        [TestCase("menu", "menu")]
        public void NewActionInvokesTheOriginalCallbackOnce(string field, string originalField)
        {
            WithJournal((view, journal, root) =>
            {
                var oldButton = (Component)Hud.GetField(originalField, Instance).GetValue(view);
                var newButton = (Component)Journal.GetField(field, Instance).GetValue(journal);
                int calls = 0;
                UnityEvent EventOf(Component button) =>
                    (UnityEvent)button.GetType().GetProperty("onClick").GetValue(button);
                EventOf(oldButton).AddListener(() => calls++);
                EventOf(newButton).Invoke();
                Assert.That(calls, Is.EqualTo(1));
            });
        }

        [Test]
        public void InventoryIsInsideJournalAndDoesNotMoveTheResultCard()
        {
            WithJournal((view, journal, root) =>
            {
                var original = (GameObject)Hud.GetField("overlayCard", Instance).GetValue(view);
                var originalRect = (RectTransform)original.transform;
                Vector2 before = originalRect.anchoredPosition;
                var area = root.Find("Run notebook/Inventory area/Run items");
                Assert.That(area, Is.Not.Null);
                var viewport = (RectTransform)area.Find("Run item viewport");
                Assert.That(viewport, Is.Not.Null);
                Assert.That(viewport.GetComponents<Component>().Any(c => c.GetType().Name == "RectMask2D"), Is.True);
                Assert.That(((RectTransform)area).sizeDelta, Is.EqualTo(new Vector2(505f, 284f)));
                Assert.That(root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Empty inventory"), Is.True);
                var scrollbar = area.Find("Inventory scrollbar");
                Assert.That(scrollbar, Is.Not.Null);
                Assert.That(scrollbar.GetComponents<Component>().Any(c => c.GetType().Name == "Scrollbar"), Is.True);
                Assert.That(scrollbar.gameObject.activeSelf, Is.False);
                root.gameObject.SetActive(true);
                Journal.GetMethod("Hide", Instance).Invoke(journal, null);
                Assert.That(root.gameObject.activeSelf, Is.False);
                Assert.That(originalRect.anchoredPosition, Is.EqualTo(before));
            });
        }

        private static void WithJournal(Action<Component, object, RectTransform> test)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/Childhood HUD View.prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = Object.Instantiate(prefab);
            try
            {
                Component view = instance.GetComponent(Hud);
                Assert.That(view, Is.Not.Null);
                object journal = Activator.CreateInstance(Journal, Instance, null, new object[] { view }, null);
                var root = (RectTransform)Journal.GetProperty("Root", Instance).GetValue(journal);
                test(view, journal, root);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
