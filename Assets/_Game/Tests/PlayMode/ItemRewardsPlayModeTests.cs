using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed class ItemRewardsPlayModeTests
    {
        private Gamepad pad;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static Component Find(string name) =>
            (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name));
        private static object Read(object obj, string name) =>
            obj.GetType().GetProperty(name).GetValue(obj);
        private static object Call(object obj, string name, params object[] args) =>
            obj.GetType().GetMethod(name).Invoke(obj, args);

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator BothRewardsCanBeEquippedWithTheNormalInteractionAndDoNotRespawn() =>
            PlayRewardRoute(1, "feedback", "delay");

        [UnityTest]
        public IEnumerator AlternateSeedAwardsChorusAndSecondVoice() =>
            PlayRewardRoute(5, "chorus", "second_voice");

        [UnityTest]
        public IEnumerator ThirdSeedAwardsDistortionAndOverdrive() =>
            PlayRewardRoute(9, "distortion", "overdrive");

        [UnityTest]
        public IEnumerator FamilySeedAwardsSisterGiftAndLastCookie() =>
            PlayRewardRoute(13, "sister_gift", "last_cookie");

        private IEnumerator PlayRewardRoute(int seed, string expectedA, string expectedB)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetBool("FamilyPortrait.FloorPreview.HasSeed", true);
            UnityEditor.SessionState.SetInt("FamilyPortrait.FloorPreview.Seed", seed);
#endif
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return null;
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var floor = (Component)Read(run, "Floor");
            var player = (Component)Read(run, "Player");
            var layout = (FloorLayout)Read(floor, "Layout");
            var combat = layout.Rooms.Where(room => room.Kind == RoomKind.Combat)
                .OrderBy(room => room.Depth).ThenBy(room => room.Id).First();
            var treasure = layout.Rooms.Single(room => room.Kind == RoomKind.Treasure);
            pad = InputSystem.AddDevice<Gamepad>();

            Enter(floor, combat);
            Assert.That(Read(floor, "CurrentReward"), Is.Null, "Reward may not be taken during combat.");
            var current = (Component)Read(run, "CurrentRoom");
            Array enemies = (Array)current.GetType().GetField("enemies", Hidden).GetValue(current);
            Assert.That(enemies.Length, Is.GreaterThan(0));
            foreach (Component enemy in enemies)
                Assert.That(Call(Read(enemy, "EnemyHealth"), "ApplyDamage", 999f, Vector3.zero, player.gameObject),
                    Is.EqualTo(true));
            // Enemies signal Defeated after their death animation, not on the damage call.
            float deathDeadline = Time.realtimeSinceStartup + 4f;
            while ((int)Read(run, "EnemyCount") != 0 && Time.realtimeSinceStartup < deathDeadline)
                yield return null;
            Assert.That((int)Read(run, "EnemyCount"), Is.Zero);

            var first = (Component)Read(floor, "CurrentReward");
            ValidateArt(first);
            string firstId = (string)Read(first, "ItemId");
            if (CaptureEnabled)
            {
                yield return new WaitForSecondsRealtime(1.05f);
                Capture(firstId + "-in-room.png");
            }
            yield return Take(run, player, first);

            Enter(floor, treasure);
            Transform roomRoot = ((Component)Read(run, "CurrentRoom")).transform;
            var microphone = roomRoot.GetComponentInChildren(GameType("FamilyPortrait.Childhood.BrokenMicrophone"), true);
            Assert.That(microphone, Is.Not.Null);
            Assert.That(microphone.gameObject.activeInHierarchy, Is.True, "Keep the original treasure reward.");
            var second = roomRoot.GetComponentInChildren(GameType("FamilyPortrait.Childhood.CatalogPickup"), true);
            ValidateArt(second);
            string secondId = (string)Read(second, "ItemId");
#if UNITY_EDITOR
            Assert.That(new[] { firstId, secondId }, Is.EquivalentTo(new[] { expectedA, expectedB }));
#else
            Assert.That(new[] { firstId, secondId }, Is.EquivalentTo(new[] { "feedback", "delay" })
                .Or.EquivalentTo(new[] { "chorus", "second_voice" })
                .Or.EquivalentTo(new[] { "distortion", "overdrive" })
                .Or.EquivalentTo(new[] { "sister_gift", "last_cookie" }));
#endif
            if (CaptureEnabled)
            {
                yield return new WaitForSecondsRealtime(1.05f);
                Capture(secondId + "-in-room.png");
            }
            yield return Take(run, player, second);
            Assert.That(microphone.gameObject.activeInHierarchy, Is.True);

            Enter(floor, combat);
            Assert.That(Read(floor, "CurrentReward"), Is.Null, "Re-entering the cleared room cannot duplicate loot.");
        }

        [Test]
        public void SeedAssignmentIsDeterministicAndCanSwapTheRewards()
        {
            Type catalogType = GameType("FamilyPortrait.Childhood.ItemRewardCatalog");
            UnityEngine.Object catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", catalogType);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(Read(catalog, "Ready"), Is.EqualTo(true));
            object first = Call(catalog, "Pick", 1, true);
            Assert.That(Call(catalog, "Pick", 1, true), Is.SameAs(first));
            Assert.That(Call(catalog, "Pick", 1, false), Is.SameAs(Call(catalog, "Pick", 2, true)));
            Assert.That(Call(catalog, "Pick", 2, true), Is.Not.SameAs(first));
        }

        private static void ValidateArt(Component item)
        {
            Assert.That(item, Is.Not.Null);
            Assert.That(item.gameObject.activeInHierarchy, Is.True);
            Assert.That(item.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(12));
            foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                Assert.That(renderer.sharedMaterial, Is.Not.Null);
            Assert.That(Read(item, "Icon"), Is.TypeOf<Sprite>());
        }

        private IEnumerator Take(Component run, Component player, Component item)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = item.transform.position + new Vector3(.3f,.03f,0f);
            controller.enabled = true;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            Assert.That(Read(run, "CanTakeItem"), Is.EqualTo(true));
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South));
            yield return null;
            yield return null;
            Assert.That(item.gameObject.activeSelf, Is.False);
            Assert.That(Call(player, "EquipItem", (string)Read(item, "ItemId")), Is.EqualTo(false));
            Assert.That(GameObject.Find("Reward ink stamp").GetComponent<Image>().sprite, Is.SameAs(Read(item, "Icon")));
        }

        private static void Enter(Component floor, FloorRoom room)
        {
            RoomExits side = Enumerable.Range(0,4).Select(FloorGrid.Direction)
                .First(s => ((FloorLayout)Read(floor, "Layout")).TryGetNeighbor(room, s, out var neighbor)
                    && neighbor.Kind != RoomKind.Secret);
            floor.GetType().GetMethod("Enter", Hidden).Invoke(floor, new object[] {room, FloorGrid.Opposite(side)});
        }

        private static bool CaptureEnabled => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("FP_ITEM_CAPTURE_DIR"));

        private static void Capture(string name)
        {
            var camera = Camera.main;
            if (camera == null)
                return;
            var rt = RenderTexture.GetTemporary(1280,720,24);
            var active = RenderTexture.active;
            var old = camera.targetTexture;
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(System.Environment.GetEnvironmentVariable("FP_ITEM_CAPTURE_DIR"),name),
                    image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}
