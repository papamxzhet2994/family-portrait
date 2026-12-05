using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class PolishRouteTests
    {
        private Gamepad pad;

        // The game lives in Assembly-CSharp. Resolve the component at the test boundary.
        private static Component Find(string type) =>
            (Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType(type + ", Assembly-CSharp", true));

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        [UnityTest]
        public IEnumerator HeldSkipDoesNotPauseAndPauseSettingsKeepTheGameFrozen()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Invoke(Find("FamilyPortrait.UI.MainMenuController"), "NewGame");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Intro");
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Childhood");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            Assert.That(run, Is.Not.Null);
            Assert.That(run.GetType().GetProperty("Floor").GetValue(run), Is.Not.Null);
            Assert.That(GameObject.Find("Floor map"), Is.Not.Null);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => Time.timeScale == 0f);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Does.StartWith("Продолжить"));
            var settings = GameObject.Find("Настройки").GetComponent<Button>();
            settings.onClick.Invoke();
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponent<Slider>(), Is.Not.Null);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(AudioListener.pause, Is.True);
            var camera = Camera.main;
            Vector3 position = camera.transform.position;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(camera.transform.position, Is.EqualTo(position));

            Queue();
            yield return null;
            Queue(GamepadButton.East);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(settings.gameObject));
            Assert.That(Time.timeScale, Is.Zero);

            Queue();
            yield return null;
            Queue(GamepadButton.Start);
            yield return WaitUntil(() => Time.timeScale == 1f);
            Assert.That(AudioListener.pause, Is.False);
        }

        [UnityTest]
        public IEnumerator FamilyAlbumAssetsLoadOnMenuAndGameplay()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var cover = GameObject.Find("Album / Cover paper").GetComponent<Image>();
            Assert.That(cover.sprite, Is.Not.Null, "The original paper artwork imports as a sprite.");
            Assert.That(GameObject.Find("Album / Cover annotation"), Is.Null);
            Assert.That(GameObject.Find("Album / Cover page no."), Is.Null);
            var title = GameObject.Find("Title line 1").GetComponent<Text>();
            Assert.That(title.font, Is.Not.Null);
            Assert.That(title.font.HasCharacter('Ж'), Is.True, "Album headings support Cyrillic.");
            yield return new WaitForSecondsRealtime(.55f); // Allow the menu's title entrance to finish.
            Canvas.ForceUpdateCanvases();
            var secondLine = GameObject.Find("Title line 2").GetComponent<Text>();
            foreach (var line in new[] { title, secondLine })
            {
                Assert.That(line.canvasRenderer.GetInheritedAlpha(), Is.GreaterThan(.9f));
                Assert.That(line.cachedTextGenerator.vertexCount, Is.GreaterThanOrEqualTo(line.text.Length * 4),
                    $"The canvas must produce glyph geometry for {line.text}.");
            }
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Новая игра"));

            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            Assert.That(GameObject.Find("Pulse label"), Is.Null);
            Assert.That(GameObject.Find("Hit points").GetComponent<Text>().text, Is.EqualTo("6 / 6"));
            var stitch = GameObject.Find("Pulse cell 1").transform.Find("Fill").GetComponent<Image>();
            Assert.That(stitch.sprite, Is.Not.Null);
            Assert.That(stitch.type, Is.EqualTo(Image.Type.Filled));
            var map = GameObject.Find("Floor map").GetComponent<Graphic>();
            Assert.That(map.raycastTarget, Is.False);
            Assert.That(map.transform.Find("Заголовок схемы").GetComponent<Text>().text,
                Is.EqualTo("План квартиры"));
        }

        [UnityTest]
        public IEnumerator RestartResetsMicrophoneAndPlayerHealth()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(Invoke(player, "EquipBrokenMicrophone"), Is.EqualTo(true));
            Assert.That(Invoke(player, "EquipBrokenMicrophone"), Is.EqualTo(false));
            var health = (Component)player.GetType().GetProperty("Health").GetValue(player);
            Invoke(health, "ApplyDamage", 1f, Vector3.zero, null);
            Assert.That(health.GetType().GetProperty("Current").GetValue(health), Is.EqualTo(5f));

            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var floor = run.GetType().GetProperty("Floor").GetValue(run);
            Assert.That(floor, Is.Not.Null);
            Invoke(run, "Restart");
            yield return WaitUntil(() => run == null);
            player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetType().GetProperty("Overloaded").GetValue(player), Is.EqualTo(false));
            health = (Component)player.GetType().GetProperty("Health").GetValue(player);
            Assert.That(health.GetType().GetProperty("Current").GetValue(health), Is.EqualTo(6f));
            var newRun = Find("FamilyPortrait.Childhood.Stage02Run");
            Assert.That(newRun.GetType().GetProperty("Floor").GetValue(newRun), Is.Not.SameAs(floor));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private void Queue(params GamepadButton[] buttons) =>
            InputSystem.QueueStateEvent(pad, new GamepadState(buttons));

        private static object Invoke(Component component, string method, params object[] arguments) =>
            component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public).Invoke(component, arguments);

        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for the game state.");
        }
    }
}
