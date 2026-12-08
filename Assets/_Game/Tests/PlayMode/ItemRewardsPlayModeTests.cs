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

        [UnityTest]
        public IEnumerator MixedSeedAwardsItemsFromTwoDifferentSets() =>
            PlayRewardRoute(16, "distortion", "chorus");

        [UnityTest]
        public IEnumerator ExtendedMixedSeedAwardsOctaverInOrdinaryCombat() =>
            PlayRewardRoute(56, "chorus", "octaver");

        [UnityTest]
        public IEnumerator ResonanceAndFeedbackAreOfferedThroughTheOrdinaryRoute() =>
            PlayRewardRoute(94, "feedback", "resonance");

        [UnityTest]
        public IEnumerator SpeakerAndResonanceCanBeEquippedInTheSameOrdinaryRun() =>
            PlayRewardRoute(475, "resonance", "broken_speaker");

        [UnityTest]
        public IEnumerator MothersSweaterCanBePickedUpThroughOrdinaryCombatReward() =>
            PlayRewardRoute(529, "second_voice", "mothers_sweater");

        [UnityTest]
        public IEnumerator BackpackIsOfferedInTheOrdinaryTreasureRoom() =>
            PlayRewardRoute(1042, "old_backpack", "feedback");

        [UnityTest]
        public IEnumerator ToothCanBeObtainedWithOverdriveInAnOrdinaryRun() =>
            PlayRewardRoute(2096, "overdrive", "loose_tooth");

        [UnityTest]
        public IEnumerator BothAnalogPedalsCanBePickedUpInTheNormalRun() =>
            PlayRewardRoute(12314, "fuzz", "mute");

        [UnityTest]
        public IEnumerator CurvedWidePulseItemsAppearTogetherInTheNormalRun() =>
            PlayRewardRoute(49179, "broken_jaw", "unstable_frequency");

        [UnityTest]
        public IEnumerator MuteAndUnsentMessageCanBePickedUpTogether() =>
            PlayRewardRoute(73782, "mute", "unsent_message");

        [UnityTest]
        public IEnumerator BothPersonalItemsCanBePickedUpTogether() =>
            PlayRewardRoute(196670, "unsent_message", "not_good_enough");

        [UnityTest]
        public IEnumerator ReactiveItemsCanBePickedUpTogether() =>
            PlayRewardRoute(786655, "white_noise", "screaming_inside");

        [UnityTest]
        public IEnumerator TinnitusAndFuzzAreReachableInTheSameOrdinaryRun() =>
            PlayRewardRoute(1052733, "tinnitus", "fuzz");

        [TestCase(3145917, "tinnitus", "family_portrait")]
        [TestCase(71303254, "happy_birthday", "perfect_child")]
        [TestCase(25165904, "empty_chair", "broken_glasses")]
        [TestCase(167772280, "independence", "childhood_photograph")]
        public void KeepsakeSeedsAssignBothOrdinaryRewards(int seed, string treasure, string battle)
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog",GameType("FamilyPortrait.Childhood.ItemRewardCatalog"));
            Assert.That(Read(Call(catalog, "Pick", seed, true), "ItemId"), Is.EqualTo(treasure));
            Assert.That(Read(Call(catalog, "Pick", seed, false), "ItemId"), Is.EqualTo(battle));
        }

        private IEnumerator PlayRewardRoute(int seed, string expectedA, string expectedB)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetInt(FamilyPortrait.Floors.FloorModifierRules.PreviewOverrideKey, 0);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, true);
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
            Assert.That(firstId, Is.Not.Empty);
            Assert.That(secondId, Is.Not.Empty.And.Not.EqualTo(firstId));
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

        [Test]
        public void MixedPoolIsDeterministicAndOmitsDuplicatesAcrossManySeeds()
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog",GameType("FamilyPortrait.Childhood.ItemRewardCatalog"));
            Assert.That(catalog,Is.Not.Null);
            var variants = new System.Collections.Generic.HashSet<string>();
            var ids = new[] { "feedback", "delay", "chorus", "second_voice", "distortion", "overdrive", "sister_gift", "last_cookie", "octaver", "resonance", "broken_speaker", "mothers_sweater", "old_backpack", "loose_tooth", "fuzz", "mute", "broken_jaw", "unstable_frequency" };
            for(int seed=0;seed<65536;seed++)
            {
                if((seed&16)==0)
                    continue;
                object first=Call(catalog,"Pick",seed,true), second=Call(catalog,"Pick",seed,false);
                Assert.That(first,Is.Not.Null);
                Assert.That(second,Is.Not.Null);
                Assert.That(Call(catalog,"Pick",seed,true),Is.SameAs(first));
                Assert.That(Call(catalog,"Pick",seed,false),Is.SameAs(second));
                string firstId=(string)Read(first,"ItemId"), secondId=(string)Read(second,"ItemId");
                int a=Array.IndexOf(ids,firstId), b=Array.IndexOf(ids,secondId);
                Assert.That(a,Is.GreaterThanOrEqualTo(0));
                Assert.That(b,Is.GreaterThanOrEqualTo(0));
                int Group(int index) => ids[index] switch { "octaver" or "broken_speaker" or "fuzz" or "broken_jaw" => 2, "resonance" or "mothers_sweater" or "old_backpack" => 3, "loose_tooth" or "mute" or "unstable_frequency" => 1, _ => index / 2 };
                Assert.That(Group(a),Is.Not.EqualTo(Group(b)));
                if ((seed & 32) == 0)
                    Assert.That(firstId == "octaver" || secondId == "octaver", Is.False);
                if ((seed & 64) == 0)
                    Assert.That(firstId == "resonance" || secondId == "resonance", Is.False);
                if ((seed & 128) == 0)
                    Assert.That(firstId == "broken_speaker" || secondId == "broken_speaker", Is.False);
                if ((seed & 512) == 0)
                    Assert.That(firstId == "mothers_sweater" || secondId == "mothers_sweater", Is.False);
                if ((seed & 1024) == 0)
                    Assert.That(firstId == "old_backpack" || secondId == "old_backpack", Is.False);
                if ((seed & 2048) == 0)
                    Assert.That(firstId == "loose_tooth" || secondId == "loose_tooth", Is.False);
                if ((seed & 4096) == 0)
                    Assert.That(firstId == "fuzz" || secondId == "fuzz", Is.False);
                if ((seed & 8192) == 0)
                    Assert.That(firstId == "mute" || secondId == "mute", Is.False);
                if ((seed & 16384) == 0)
                    Assert.That(firstId == "broken_jaw" || secondId == "broken_jaw", Is.False);
                if ((seed & 32768) == 0)
                    Assert.That(firstId == "unstable_frequency" || secondId == "unstable_frequency", Is.False);
                variants.Add(firstId+"/"+secondId);
            }
            Assert.That(variants.Count,Is.GreaterThanOrEqualTo(38));
            Assert.That(variants.Any(pair => pair.Contains("octaver")), Is.True);
            Assert.That(variants.Any(pair => pair.Contains("resonance")), Is.True);
            Assert.That(variants.Any(pair => pair.Contains("broken_speaker")), Is.True);
            Assert.That(variants.Any(pair => pair.Contains("mothers_sweater")), Is.True);
            Assert.That(variants.Any(pair => pair.Contains("old_backpack")), Is.True);
            Assert.That(variants.Any(pair => pair.Contains("loose_tooth")), Is.True);
            Assert.That(variants.Contains("fuzz/mute"), Is.True);
            Assert.That(variants.Contains("broken_jaw/unstable_frequency"), Is.True);
        }

        [UnityTest]
        public IEnumerator PauseListsOwnedItemsAndSpentGiftAndKeepsSettingsUsable()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var hud = Find("FamilyPortrait.Childhood.Stage02Hud");
            var player = (Component)Read(run,"Player");
            var health = Read(player,"Health");
            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","chorus"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipBrokenMicrophone"),Is.EqualTo(true));
            Assert.That(Call(health,"ApplyDamage",999f,Vector3.zero,null),Is.EqualTo(true));
            Assert.That(Read(run,"Dead"),Is.EqualTo(false));
            pad=InputSystem.AddDevice<Gamepad>();
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.Start));
            yield return null;
            yield return null;
            Assert.That(Time.timeScale,Is.Zero);
            GameObject page=GameObject.Find("Run items");
            Assert.That(page,Is.Not.Null);
            Transform rows=page.transform.Find("Run item viewport/Run item rows");
            Assert.That(rows.childCount,Is.EqualTo(3));
            Assert.That(rows.Find("sister_gift/Item detail").GetComponent<Text>().text,Does.StartWith("Потрачен"));
            Assert.That(rows.Find("chorus/Item icon").GetComponent<Image>().sprite,Is.Not.Null);
            Assert.That(rows.Find("broken_microphone"),Is.Not.Null);
            Assert.That(rows.Find("overdrive"),Is.Null);
            Assert.That(GameObject.Find("Overlay card").activeInHierarchy,Is.True);
            Canvas.ForceUpdateCanvases();
            var card = (RectTransform)GameObject.Find("Overlay card").transform;
            var panel = (RectTransform)page.transform;
            float clearX = Mathf.Abs(panel.anchoredPosition.x-card.anchoredPosition.x)-(panel.rect.width+card.rect.width)*.5f;
            float clearY = Mathf.Abs(panel.anchoredPosition.y-card.anchoredPosition.y)-(panel.rect.height+card.rect.height)*.5f;
            Assert.That(Mathf.Max(clearX,clearY),Is.GreaterThan(4f),"The readout cannot cover pause controls.");

            if(CaptureEnabled)
            {
                var canvas=page.GetComponentInParent<Canvas>();
                var previous=canvas.renderMode;
                Camera oldCamera=canvas.worldCamera;
                try
                {
                    canvas.worldCamera=Camera.main;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    Canvas.ForceUpdateCanvases();
                    Capture("pause-run-items.png");
                }
                catch (Exception ex) { Debug.LogWarning("Optional pause capture: "+ex.Message); }
                finally
                {
                    canvas.renderMode=previous;
                    canvas.worldCamera=oldCamera;
                }
            }

            hud.GetType().GetMethod("OpenSettings",Hidden).Invoke(hud,null);
            Assert.That(page.activeSelf,Is.False);
            Assert.That((bool)Call(hud,"CloseSettings"),Is.True);
            Assert.That(page.activeSelf,Is.True);
            Call(run,"SetPaused",false);
            yield return null;
            Assert.That(page.activeInHierarchy,Is.False);
            Assert.That(Time.timeScale,Is.EqualTo(1f));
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
