#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class ComfortPresentationPlayModeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string CheckpointRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private static Type GameType(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static PropertyInfo Preference(string name) => GameType("AccessibilitySettings").GetProperty(name);

        [UnityTest]
        public IEnumerator LiveHudScaleKeepsTheViewportAndShakeCanBeZeroInCombat()
        {
            PropertyInfo scale = Preference("HudScale"), shake = Preference("CameraShake");
            object oldScale = scale.GetValue(null), oldShake = shake.GetValue(null);
            string originalRoot = System.Environment.GetEnvironmentVariable(CheckpointRoot);
            string testRoot = Path.Combine(Path.GetTempPath(), "FP-comfort-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testRoot);
            System.Environment.SetEnvironmentVariable(CheckpointRoot, testRoot);
            try
            {
                yield return SceneManager.LoadSceneAsync("Childhood");
                var run = UnityEngine.Object.FindFirstObjectByType(GameType("Childhood.Stage02Run"));
                Assert.That(run, Is.Not.Null);
                var view = UnityEngine.Object.FindFirstObjectByType(GameType("Childhood.Stage02HudView"));
                Assert.That(view, Is.Not.Null);
                var area = ((GameObject)view.GetType().GetField("gameplay", Fields).GetValue(view)).GetComponent<RectTransform>();
                var parent = (RectTransform)area.parent;
                var overlay = ((CanvasGroup)view.GetType().GetField("overlay", Fields).GetValue(view)).transform;
                Vector3 originalOverlayScale = overlay.localScale;

                foreach (float factor in new[] { .8f, 1.3f, 1f })
                {
                    scale.SetValue(null, factor);
                    yield return null;
                    yield return null;
                    Assert.That(area.localScale.x, Is.EqualTo(factor).Within(.0001f));
                    Assert.That(area.rect.width * factor, Is.EqualTo(parent.rect.width).Within(.01f));
                    Assert.That(area.rect.height * factor, Is.EqualTo(parent.rect.height).Within(.01f));
                    Assert.That(overlay.localScale, Is.EqualTo(originalOverlayScale));
                }

                var camera = UnityEngine.Object.FindFirstObjectByType(GameType("Environment.RoomCameraFrame"));
                Assert.That(camera, Is.Not.Null);
                var emit = camera.GetType().GetMethod("Shake", Fields);
                var offset = camera.GetType().GetMethod("ShakeOffset", Fields);
                shake.SetValue(null, 0f);
                emit.Invoke(camera, new object[] { .12f });
                Assert.That((Vector3)offset.Invoke(camera, null), Is.EqualTo(Vector3.zero));
                shake.SetValue(null, 1f);
                emit.Invoke(camera, new object[] { .12f });
                Assert.That(((Vector3)offset.Invoke(camera, null)).sqrMagnitude, Is.GreaterThan(.000001f));
            }
            finally
            {
                scale.SetValue(null, oldScale);
                shake.SetValue(null, oldShake);
                System.Environment.SetEnvironmentVariable(CheckpointRoot, originalRoot);
                Directory.Delete(testRoot, recursive: true);
            }
        }

        [Test]
        public void SubtitleChangesOnlyVisibilityAndFontPresentation()
        {
            PropertyInfo enabled = Preference("SubtitlesEnabled"), scale = Preference("SubtitleScale");
            object oldEnabled = enabled.GetValue(null), oldScale = scale.GetValue(null);
            var fixture = new GameObject("Subtitle test canvas", typeof(RectTransform), typeof(Canvas));
            var card = new GameObject("Subtitle box", typeof(RectTransform), typeof(CanvasGroup), typeof(AudioSource));
            var label = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            ScriptableObject line = ScriptableObject.CreateInstance(GameType("Cinematics.IntroDialogueClip"));
            card.SetActive(false);
            card.transform.SetParent(fixture.transform, false);
            label.transform.SetParent(card.transform, false);
            var rect = (RectTransform)card.transform;
            rect.sizeDelta = new Vector2(850f, 77f);
            rect.anchoredPosition = new Vector2(0f, 75f);
            var text = label.GetComponent<Text>();
            text.fontSize = 24;
            var view = card.AddComponent(GameType("Cinematics.IntroDialogueView"));
            var group = card.GetComponent<CanvasGroup>();
            var voice = card.GetComponent<AudioSource>();
            voice.volume = .43f;
            view.GetType().GetField("panel", Fields).SetValue(view, group);
            view.GetType().GetField("caption", Fields).SetValue(view, text);
            view.GetType().GetField("voice", Fields).SetValue(view, voice);
            card.SetActive(true);
            line.GetType().GetField("speaker").SetValue(line, "Адам");
            line.GetType().GetField("russian").SetValue(line, "Проверка реплики");
            var arguments = new object[] { line, .2f, true };
            MethodInfo show = view.GetType().GetMethod("Show", Fields);
            try
            {
                enabled.SetValue(null, true);
                scale.SetValue(null, 1.5f);
                show.Invoke(view, arguments);
                Assert.That(group.alpha, Is.EqualTo(1f));
                Assert.That(text.text, Does.Contain("Проверка реплики"));
                Assert.That(text.fontSize, Is.EqualTo(36));
                Assert.That(rect.sizeDelta.y, Is.GreaterThan(77f));
                enabled.SetValue(null, false);
                show.Invoke(view, arguments);
                Assert.That(group.alpha, Is.Zero);
                Assert.That(text.text, Is.Empty);
                Assert.That(voice.volume, Is.EqualTo(.43f).Within(.001f));
            }
            finally
            {
                enabled.SetValue(null, oldEnabled);
                scale.SetValue(null, oldScale);
                UnityEngine.Object.DestroyImmediate(line);
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }
    }
}
#endif
