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
#if UNITY_EDITOR
        private int previousModifierOverride;

        [SetUp]
        public void PreserveModifierOverride()
        {
            previousModifierOverride = UnityEditor.SessionState.GetInt(FloorModifierRules.PreviewOverrideKey, -1);
        }
#endif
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
#if UNITY_EDITOR
            if (previousModifierOverride < 0)
                UnityEditor.SessionState.EraseInt(FloorModifierRules.PreviewOverrideKey);
            else
                UnityEditor.SessionState.SetInt(FloorModifierRules.PreviewOverrideKey, previousModifierOverride);
#endif
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator Seed1RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(1);

        [UnityTest]
        public IEnumerator Seed5RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(5);

        [UnityTest]
        public IEnumerator Seed9RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(9);

        [UnityTest]
        public IEnumerator Seed13RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(13);

        [UnityTest]
        public IEnumerator Seed16RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(16);

        [UnityTest]
        public IEnumerator Seed56RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(56);

        [UnityTest]
        public IEnumerator Seed94RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(94);

        [UnityTest]
        public IEnumerator Seed475RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(475);

        [UnityTest]
        public IEnumerator Seed529RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(529);

        [UnityTest]
        public IEnumerator Seed1042RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(1042);

        [UnityTest]
        public IEnumerator Seed2096RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(2096);

        [UnityTest]
        public IEnumerator Seed12314RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(12314);

        [UnityTest]
        public IEnumerator Seed49179RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(49179);

        [UnityTest]
        public IEnumerator Seed73782RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(73782);

        [UnityTest]
        public IEnumerator Seed196670RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(196670);

        [UnityTest]
        public IEnumerator Seed786655RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(786655);

        [UnityTest]
        public IEnumerator Seed1052733RewardsUseNormalPickupAndDoNotRespawn() =>
            PlayRewardRoute(1052733);

        [TestCase(1, "feedback", "delay")]
        [TestCase(5, "chorus", "second_voice")]
        [TestCase(9, "distortion", "overdrive")]
        [TestCase(13, "sister_gift", "last_cookie")]
        [TestCase(16, "distortion", "chorus")]
        [TestCase(56, "chorus", "octaver")]
        [TestCase(94, "feedback", "resonance")]
        [TestCase(475, "resonance", "broken_speaker")]
        [TestCase(529, "second_voice", "mothers_sweater")]
        [TestCase(1042, "old_backpack", "feedback")]
        [TestCase(2096, "overdrive", "loose_tooth")]
        [TestCase(12314, "fuzz", "mute")]
        [TestCase(49179, "broken_jaw", "unstable_frequency")]
        [TestCase(73782, "mute", "unsent_message")]
        [TestCase(196670, "unsent_message", "not_good_enough")]
        [TestCase(786655, "white_noise", "screaming_inside")]
        [TestCase(1052733, "tinnitus", "fuzz")]
        public void LegacyCatalogPreservesRewardPairs(int seed, string first, string second)
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", GameType("FamilyPortrait.Childhood.ItemRewardCatalog"));
            Assert.That(new[] { Read(Call(catalog, "Pick", seed, true), "ItemId"),
                Read(Call(catalog, "Pick", seed, false), "ItemId") }, Is.EquivalentTo(new[] { first, second }));
        }

        [TestCase(3145917, "tinnitus", "family_portrait")]
        [TestCase(71303254, "happy_birthday", "perfect_child")]
        [TestCase(25165904, "empty_chair", "broken_glasses")]
        [TestCase(167772280, "independence", "childhood_photograph")]
        public void LegacyCatalogPreservesKeepsakeSeedAssignments(int seed, string treasure, string battle)
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog",GameType("FamilyPortrait.Childhood.ItemRewardCatalog"));
            Assert.That(Read(Call(catalog, "Pick", seed, true), "ItemId"), Is.EqualTo(treasure));
            Assert.That(Read(Call(catalog, "Pick", seed, false), "ItemId"), Is.EqualTo(battle));
        }

        private IEnumerator PlayRewardRoute(int seed)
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

            string expectedCombatId = ExpectedReward(floor, combat, false);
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
            Assert.That(firstId, Is.EqualTo(expectedCombatId));
            if (CaptureEnabled)
            {
                yield return new WaitForSecondsRealtime(1.05f);
                Capture(firstId + "-in-room.png");
            }
            yield return Take(run, player, first);

            string expectedTreasureId = ExpectedReward(floor, treasure, true);
            Enter(floor, treasure);
            Transform roomRoot = ((Component)Read(run, "CurrentRoom")).transform;
            var microphone = roomRoot.GetComponentInChildren(GameType("FamilyPortrait.Childhood.BrokenMicrophone"), true);
            Assert.That(microphone, Is.Not.Null);
            Assert.That(microphone.gameObject.activeInHierarchy, Is.True, "Keep the original treasure reward.");
            var second = roomRoot.GetComponentInChildren(GameType("FamilyPortrait.Childhood.CatalogPickup"), true);
            ValidateArt(second);
            string secondId = (string)Read(second, "ItemId");
            Assert.That(secondId, Is.EqualTo(expectedTreasureId).And.Not.EqualTo(firstId));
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
#if UNITY_EDITOR
            // This fixture counts item rows only; modifiers have their own pause tests.
            UnityEditor.SessionState.SetInt(FloorModifierRules.PreviewOverrideKey, 0);
#endif
            yield return SceneManager.LoadSceneAsync("Childhood");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var hud = Find("FamilyPortrait.Childhood.Stage02Hud");
            var player = (Component)Read(run,"Player");
            var health = Read(player,"Health");
            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","chorus"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipBrokenMicrophone"),Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","screaming_inside"),Is.True);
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
            Assert.That(rows.childCount,Is.EqualTo(4));
            Assert.That(rows.Find("sister_gift/Item detail").GetComponent<Text>().text,Does.StartWith("Потрачен"));
            Assert.That(rows.Find("chorus/Item icon").GetComponent<Image>().sprite,Is.Not.Null);
            Assert.That(rows.Find("broken_microphone"),Is.Not.Null);
            Assert.That(rows.Find("overdrive"),Is.Null);
            var journal = GameObject.Find("Pause journal");
            Assert.That(journal, Is.Not.Null);
            Assert.That(page.transform.IsChildOf(journal.transform), Is.True);
            Assert.That(GameObject.Find("Overlay card"), Is.Null, "The result card stays hidden during pause.");
            Canvas.ForceUpdateCanvases();
            var detail = rows.Find("screaming_inside/Item detail").GetComponent<Text>();
            Assert.That(detail.text, Does.Contain("Белым шумом"));
            var panel = RectTransformUtility.CalculateRelativeRectTransformBounds(journal.transform, page.transform);
            foreach (Button button in journal.GetComponentsInChildren<Button>())
            {
                var control = RectTransformUtility.CalculateRelativeRectTransformBounds(journal.transform, button.transform);
                Assert.That(panel.min.x - control.max.x, Is.GreaterThan(4f),
                    "The readout cannot cover " + button.name);
            }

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

        private static string ExpectedReward(Component floor, FloorRoom room, bool treasure)
        {
            object reward = floor.GetType().GetMethod("PickModifiedReward", Hidden)
                .Invoke(floor, new object[] { room, treasure });
            Assert.That(reward, Is.Not.Null);
            return (string)Read(reward, "ItemId");
        }

        private static void ValidateArt(Component item)
        {
            Assert.That(item, Is.Not.Null);
            Assert.That(item.gameObject.activeInHierarchy, Is.True);
            var renderers = item.GetComponentsInChildren<MeshRenderer>();
            Assert.That(renderers, Is.Not.Empty, "A reward needs visible geometry, not a particular child count.");
            foreach (var renderer in renderers)
                Assert.That(renderer.sharedMaterial, Is.Not.Null);
            Assert.That(item.GetComponentsInChildren<MeshFilter>().Any(
                filter => filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0), Is.True);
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
