#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        private const string OverrideRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string directory, previous;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior background;
        private Component run, floor, player;
        private FloorRoom Current => Prop<FloorRoom>(floor, "Current");
        private Component Health => Prop<Component>(run, "Health");

        [Serializable] private sealed class Slot
        {
            public string currentRoomId, floorId, layoutSignature;
            public float elapsedSeconds;
            public Actor player;
            public Journal history;
            public BossSlot boss;
            public SavedRoom[] rooms;
            public int seed, campaignSeed, psyche, specialRoomVersion, hazardVersion, difficulty, handoffCombatClears;
            public bool advanceToSecondFloor, advanceToThirdFloor;
            public int initialModifierFlags, activeModifierFlags, itemRecipeVersion;
            public string[] itemHistory;
            public BuildDraw[] itemDraws;
        }
        [Serializable] private sealed class BuildDraw { public string key, itemId; }
        [Serializable] private sealed class SavedRoom { public string roomId; public int status; }
        [Serializable] private sealed class BossSlot
        {
            public string bossId, templateId;
            public string[] eligibleTemplateIds;
            public int status;
            public bool rewardClaimed;
        }
        [Serializable] private sealed class Actor
        {
            public float health, maxHealth;
            public int coins, activeCharges;
            public string activeItemId;
            public string[] itemIds;
        }
        [Serializable]
        private sealed class Journal
        {
            public string id;
            public int floorIndex, visited, cleared, seed, priorFloorVisited, priorFloorCleared, priorFloorCombatClears;
            public string[] completedFloorIds, mutationIds;
            public BuildStats build;
        }
        [Serializable] private sealed class BuildStats { public float damage, fireRate, moveSpeed; }

        [SetUp]
        public void SetUp()
        {
            previous = System.Environment.GetEnvironmentVariable(OverrideRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-run-transactions-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(OverrideRoot, directory);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SessionState.EraseBool(HasSeed);
            SessionState.EraseBool("FamilyPortrait.TestSingleFloor");
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = background;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            System.Environment.SetEnvironmentVariable(OverrideRoot, previous);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(directory, recursive: true);
        }

        [UnityTest]
        public IEnumerator ShopSpendsCoinsOnceAndKeepsThePurchaseOnContinue()
        {
            yield return StartRun(RoomKind.Shop, modern: true);
            Assert.That(Prop<float>(Health,"Max"),Is.EqualTo(3f));
            Call(player, "AddCoins", 4);
            Assert.That(Call(Health, "ApplyDamage", 1.5f, Vector3.zero, null), Is.True);
            FloorRoom shop = Enter(RoomKind.Shop);
            Call(run, "SetPaused", true); // Same frame as entry; the outgoing room still renders.
            Assert.That(ReadSlot().currentRoomId, Is.EqualTo(Id(shop)));
            Call(run, "SetPaused", false);
            Transform table = Prop<Component>(run, "CurrentRoom").GetComponentsInChildren<Transform>()
                .First(t => t.name == "KitchenRoundTable");
            Place(table.position);
            Assert.That(Prop<string>(floor, "NearbyQuietAction"), Does.Contain("3 монеты"));
            yield return Tap();
            Assert.That(ReadSlot().player.coins, Is.EqualTo(1));
            Assert.That(ReadSlot().player.health, Is.EqualTo(2.5f));

            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id, Is.EqualTo(shop.Id));
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(1));
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(2.5f));
            table = Prop<Component>(run, "CurrentRoom").GetComponentsInChildren<Transform>()
                .First(t => t.name == "KitchenRoundTable");
            Place(table.position);
            yield return Tap();
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(1), "The spent shop offer cannot be bought again.");
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(2.5f));
        }


        [UnityTest, Timeout(120000)]
        public IEnumerator ModernShopPassiveIsPricedDeterministicAndPurchasedOnlyOnce()
        {
            yield return StartRun(RoomKind.Shop, modern:true);
            Assert.That(ReadSlot().itemRecipeVersion,Is.EqualTo(1));
            FloorRoom shop=Enter(RoomKind.Shop);
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            var pickup=Prop<Component>(floor,"CurrentReward");
            Assert.That(pickup,Is.Not.Null);
            string id=Prop<string>(pickup,"ItemId");
            int price=(int)Call(floor,"PassiveShopPrice",pickup);
            Assert.That(price,Is.InRange(7,12));
            var activeOffer=Prop<Component>(run,"CurrentRoom").GetComponentInChildren(Type.GetType("FamilyPortrait.Childhood.ActiveItemPickup, Assembly-CSharp",true));
            Assert.That(activeOffer,Is.Not.Null);
            Assert.That(price+Prop<int>(activeOffer,"Price"),Is.GreaterThan(12),"Even a full wallet cannot buy both offers.");
            yield return CaptureSchoolRoom("items-shop-offers.png", .35f);
            Place(pickup.transform.position);
            yield return Tap();
            Assert.That(Call(player,"OwnsItem",id),Is.False,"A shop item is not free.");
            Call(player,"AddCoins",12);
            Call(run,"SetPaused",true);
            Call(run,"SetPaused",false);
            var prior=ReadSlot();
            Assert.That(prior.itemDraws.Select(d=>d.itemId).Distinct().Count(),Is.EqualTo(prior.itemDraws.Length));
            Assert.That(prior.itemDraws.Any(d=>d.itemId==id),Is.True);
            yield return Tap();
            Assert.That(Call(player,"OwnsItem",id),Is.True);
            Assert.That(ReadSlot().player.coins,Is.EqualTo(12-price));
            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id,Is.EqualTo(shop.Id));
            Assert.That(Call(player,"OwnsItem",id),Is.True);
            Assert.That(ReadSlot().player.coins,Is.EqualTo(12-price));
            Assert.That(Prop<Component>(floor,"CurrentReward"),Is.Null);
            Assert.That(ReadSlot().itemDraws.Select(d=>d.itemId),Is.EquivalentTo(prior.itemDraws.Select(d=>d.itemId)));
        }



        [UnityTest, Timeout(120000)]
        public IEnumerator ModernTreasureActiveAndMicrophoneAreAlternativesNotFreeStacks()
        {
            yield return StartRun(RoomKind.Treasure, fixedSeed:TreasureVariantSeed(0,16), modern:true);
            Enter(RoomKind.Treasure);
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            var room=Prop<Component>(run,"CurrentRoom");
            var passive=room.GetComponentsInChildren(Type.GetType("FamilyPortrait.Childhood.RunPickup, Assembly-CSharp",true));
            var active=room.GetComponentsInChildren(Type.GetType("FamilyPortrait.Childhood.ActiveItemPickup, Assembly-CSharp",true));
            Assert.That(passive.Length+active.Length,Is.EqualTo(1),"An active treasure replaces, not supplements, its passive.");
            Assert.That(active.Length,Is.EqualTo(1));
            Assert.That(Prop<int>(active[0],"Price"),Is.Zero);
            Assert.That(ReadSlot().itemDraws.Select(d=>d.itemId).Distinct().Count(),Is.EqualTo(ReadSlot().itemDraws.Length));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ModernMemoryLossReservesAUniqueReplacementAndPreservesItOnContinue()
        {
            yield return StartRun(RoomKind.Treasure, fixedSeed: PassiveTreasureSeed(), modern:true);
            var catalog=Resources.Load("ChildhoodRewards/ItemRewardCatalog",Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp",true));
            var active=Call(catalog,"FindActive","memory_loss");
            Call(player,"EquipActiveItem",active,3);
            FloorRoom treasure=Enter(RoomKind.Treasure);
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            var pickupType=Type.GetType("FamilyPortrait.Childhood.CatalogPickup, Assembly-CSharp",true);
            var room=Prop<Component>(run,"CurrentRoom");
            var previous=room.GetComponentInChildren(pickupType);
            Assert.That(previous,Is.Not.Null);
            Assert.That(room.GetComponentsInChildren(Type.GetType("FamilyPortrait.Childhood.RunPickup, Assembly-CSharp",true)).Length,Is.EqualTo(1),"Treasure offers exactly one free item.");
            Assert.That(room.GetComponentsInChildren(Type.GetType("FamilyPortrait.Childhood.ActiveItemPickup, Assembly-CSharp",true)).Length,Is.Zero);
            string original=Prop<string>(previous,"ItemId");
            var reserved=new HashSet<string>(ReadSlot().itemDraws.Select(d=>d.itemId));
            Place(previous.transform.position);
            Assert.That(Call(run,"TryActivateEquippedItem"),Is.True);
            Assert.That(Prop<int>(player,"ActiveCharges"),Is.Zero);
            var replacement=room.GetComponentInChildren(pickupType);
            string replacementId=Prop<string>(replacement,"ItemId");
            Assert.That(replacementId,Is.Not.EqualTo(original));
            Assert.That(reserved.Contains(replacementId),Is.False);
            Assert.That(ReadSlot().itemDraws.Select(d=>d.itemId).Distinct().Count(),Is.EqualTo(ReadSlot().itemDraws.Length));
            Assert.That(ReadSlot().itemDraws.Any(d=>d.itemId==replacementId),Is.True);
            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id,Is.EqualTo(treasure.Id));
            Assert.That(Prop<int>(player,"ActiveCharges"),Is.Zero);
            replacement=Prop<Component>(run,"CurrentRoom").GetComponentInChildren(pickupType);
            Assert.That(Prop<string>(replacement,"ItemId"),Is.EqualTo(replacementId));
            Call(player,"EquipActiveItem",active,3);
            Assert.That(Call(run,"TryActivateEquippedItem"),Is.False);
            Assert.That(Prop<int>(player,"ActiveCharges"),Is.EqualTo(3));
        }


        [UnityTest, Timeout(120000)]
        public IEnumerator TacticalCoinSurvivesActualContinueAndPaysExactlyOnce()
        {
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            bool HasCoin(FloorLayout plan) => plan.Rooms.Any(r=>r.Kind==RoomKind.Combat &&
                FloorRoutePlan.RollForRoom(plan.Seed,r.ContentSeed,0x7DF512B3u)%100u is >=11u and <48u);
            // Pick a reproducible coin-bearing seed, regardless of optional unlocked first-floor bosses.
            int seed=Enumerable.Range(1,400).First(value=>HasCoin(FloorGenerator.Generate(config,value,null,FloorModifier.None,true)) &&
                HasCoin(FloorGenerator.Generate(config,value,t=>t.Identifier is not ("no-signal-arena" or "mr-cuddles-arena"),FloorModifier.None,true)));
            yield return StartRun(RoomKind.Combat, fixedSeed: seed, modern: true);
            var layout = Prop<FloorLayout>(floor,"Layout");
            var room = layout.Rooms.FirstOrDefault(r=>r.Kind==RoomKind.Combat &&
                FloorRoutePlan.RollForRoom(layout.Seed,r.ContentSeed,0x7DF512B3u)%100u is >=11u and <48u);
            Assert.That(room,Is.Not.Null);
            var roomId=room.Id;
            var side=Enumerable.Range(0,4).Select(FloorGrid.Direction)
                .First(s=>layout.TryGetNeighbor(room,s,out var neighbor)&&neighbor.Kind!=RoomKind.Secret);
            Call(floor,"Enter",room,FloorGrid.Opposite(side));
            Type enemyType=Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp",true);
            var combatRoom=Prop<Component>(run,"CurrentRoom");
            yield return WaitUntil(()=>{
                if(Prop<object>(combatRoom,"State").ToString()=="Cleared") return true;
                foreach(Component actor in combatRoom.GetComponentsInChildren(enemyType,false))
                {
                    var hp=Prop<Component>(actor,"EnemyHealth");
                    if(!Prop<bool>(hp,"IsDead")) Call(hp,"ApplyDamage",1000f,Vector3.zero,player.gameObject);
                }
                return false;
            });
            Transform Resource()=>Prop<Component>(run,"CurrentRoom").GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t=>t.name=="Clear resource / Coin");
            var token=Resource();
            Assert.That(token,Is.Not.Null);
            Assert.That(token.gameObject.activeSelf,Is.True);
            Assert.That(token.GetComponentsInChildren<MeshRenderer>().Length,Is.EqualTo(1));
            int before=Prop<int>(player,"Coins");
            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id,Is.EqualTo(roomId));
            token=Resource();
            Assert.That(token,Is.Not.Null);
            Assert.That(token.gameObject.activeSelf,Is.True);
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(before));
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            Place(token.position);
            yield return WaitUntil(()=>Prop<int>(player,"Coins")==before+1);
            Assert.That(token.gameObject.activeSelf,Is.False);
            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id,Is.EqualTo(roomId));
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(before+1));
            Assert.That(Resource(),Is.Null,"Consumed coin must not respawn from its deterministic seed.");
        }

        [UnityTest]
        public IEnumerator PaidMirrorRestoresUnclaimedRewardThenKeepsItClaimed()
        {
            yield return StartRun(RoomKind.Curse);
            FloorRoom curse = Enter(RoomKind.Curse);
            Component mirror = FindMirror();
            Place(mirror.transform.position);
            yield return Tap();
            Assert.That(Prop<bool>(mirror, "Paid"), Is.True);
            Assert.That(ReadSlot().player.health, Is.EqualTo(4f));
            Assert.That(ReadSlot().player.itemIds, Is.Empty);

            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id, Is.EqualTo(curse.Id));
            Assert.That(Prop<bool>(FindMirror(), "Paid"), Is.True);
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(4f));
            var reward = Prop<Component>(floor, "CurrentReward");
            Assert.That(reward, Is.Not.Null, "An already paid reward is still available.");
            string item = Prop<string>(reward, "ItemId");
            Place(reward.transform.position);
            yield return Tap();
            Assert.That(ReadSlot().player.itemIds, Is.EqualTo(new[] { item }));

            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id, Is.EqualTo(curse.Id));
            Assert.That(Prop<bool>(FindMirror(), "Paid"), Is.True);
            Assert.That(Call(player, "OwnsItem", item), Is.True);
            Assert.That(Prop<Component>(floor, "CurrentReward"), Is.Null, "A claimed item must not reappear.");
            Place(FindMirror().transform.position);
            yield return Tap();
            Assert.That(ReadSlot().player.itemIds, Is.EqualTo(new[] { item }));
        }

        [UnityTest]
        public IEnumerator MirrorCurseAndPhotographCleansingPersistAfterContinue()
        {
            yield return StartRun(RoomKind.Curse,
                modifiers => FloorModifierRules.ActiveCurse(modifiers) == FloorModifier.None);
            FloorRoom mirrorRoom = Enter(RoomKind.Curse);
            Place(FindMirror().transform.position);
            yield return Tap();
            var initial = (FloorModifier)ReadSlot().initialModifierFlags;
            var gained = (FloorModifier)ReadSlot().activeModifierFlags;
            Assert.That(FloorModifierRules.ActiveCurse(gained), Is.Not.EqualTo(FloorModifier.None));
            Assert.That(gained & initial, Is.EqualTo(initial));

            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id, Is.EqualTo(mirrorRoom.Id));
            Assert.That(Prop<FloorModifier>(floor, "ActiveModifiers"), Is.EqualTo(gained));
            Assert.That(Prop<bool>(FindMirror(), "Paid"), Is.True);

            Type catalogType = Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp", true);
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", catalogType);
            var photograph = Call(catalog, "FindActive", "old-photograph");
            Call(player, "EquipActiveItem", photograph, Prop<int>(photograph, "StartingCharges"));
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That((FloorModifier)ReadSlot().activeModifierFlags, Is.EqualTo(initial));

            yield return ContinueThroughMainMenu();
            Assert.That(Prop<FloorModifier>(floor, "ActiveModifiers"), Is.EqualTo(initial));
            Assert.That(Prop<int>(player, "ActiveCharges"), Is.Zero);
            Assert.That(Prop<bool>(FindMirror(), "Paid"), Is.True, "Cleansing cannot reset the paid mirror.");
        }

        [UnityTest]
        public IEnumerator QuitDuringActiveCombatKeepsTheLastSafeCheckpoint()
        {
            yield return StartRun(RoomKind.Shop);
            string start = Id(Current);
            Slot baseline = ReadSlot();
            Enter(RoomKind.Combat);
            Assert.That(Prop<int>(run, "EnemyCount"), Is.GreaterThan(0));
            Call(run, "OnApplicationQuit"); // Exercise the real quit callback without closing the Test Runner.
            Slot written = ReadSlot();
            Assert.That(written.currentRoomId, Is.EqualTo(baseline.currentRoomId));
            Assert.That(written.player.health, Is.EqualTo(baseline.player.health));
            Assert.That(written.player.coins, Is.EqualTo(baseline.player.coins));
            Assert.That(written.player.itemIds, Is.EqualTo(baseline.player.itemIds));
            Assert.That(written.elapsedSeconds, Is.GreaterThanOrEqualTo(baseline.elapsedSeconds),
                "Elapsed time is allowed to advance while the safe checkpoint remains unchanged.");
            yield return ContinueThroughMainMenu();
            Assert.That(Id(Current), Is.EqualTo(start));
            Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator DefeatedBossResumesWithoutRespawningAndExitCommitsOnlyOnce()
        {
            SessionState.SetBool("FamilyPortrait.TestSingleFloor", true);
            yield return StartRun(RoomKind.Boss);
            FloorRoom arena = Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            string bossName = Prop<string>(boss, "EncounterName");
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject),
                Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            yield return null;
            Assert.That(ReadSlot().currentRoomId, Is.EqualTo(Id(arena)));
            var projector = (GameObject)boss.GetType().GetField("exit", Members).GetValue(boss);
            var reel = projector.GetComponentsInChildren<Transform>().Single(t => t.name == "FilmReelLeft");
            var startRotation = reel.localRotation;
            Place(projector.transform.position + Vector3.back * 7.7f);
            yield return new WaitForSeconds(1.35f);
            Assert.That(GameObject.Find("Memory exit · guidance"), Is.Not.Null, "Offscreen exit needs a pointer");
            Place(projector.transform.position + Vector3.back * 2.45f);
            yield return new WaitForSeconds(1.65f);
            Assert.That(Prop<bool>(run, "CanFinishFloor"), Is.False);
            Assert.That(GameObject.Find("Memory exit · guidance"), Is.Null, "The visible screen needs no label");
            var effects = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
            if ((float)effects.GetProperty("EffectsIntensity").GetValue(null) > .1f)
                Assert.That(Quaternion.Angle(startRotation, reel.localRotation), Is.GreaterThan(.1f));
            var pool = projector.GetComponentsInChildren<Light>().Single(l => l.type == LightType.Spot);
            float idle = pool.intensity;
            Place(projector.transform.position + Vector3.back * .95f);
            yield return new WaitForSeconds(.45f);
            Assert.That(Prop<bool>(run, "CanFinishFloor"), Is.True);
            Assert.That(pool.intensity, Is.GreaterThanOrEqualTo(idle));
            Assert.That(Prop<bool>(run, "Completed"), Is.False, "Approach alone must not end the run");

            var statsType = Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true);
            object statistics = statsType.GetProperty("Statistics", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            var finished = statistics.GetType().GetField("finished");
            var bossWins = statistics.GetType().GetField("bosses");
            int winsAtDefeat = (int)bossWins.GetValue(statistics);
            int beforeExit = (int)finished.GetValue(statistics);

            yield return ContinueThroughMainMenu();
            Assert.That(Current.Id, Is.EqualTo(arena.Id));
            boss = CurrentBoss();
            Assert.That(Prop<bool>(boss, "Cleared"), Is.True);
            Assert.That(Prop<bool>(boss, "IntroActive"), Is.False);
            Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero);
            Assert.That((int)bossWins.GetValue(statistics), Is.EqualTo(winsAtDefeat));
            var reward = Prop<Component>(boss, "Reward");
            Assert.That(reward.gameObject.activeInHierarchy, Is.True);
            Place(reward.transform.position);
            yield return Tap();
            Assert.That(Prop<bool>(player, "Silenced"), Is.True);

            yield return ContinueThroughMainMenu();
            boss = CurrentBoss();
            Assert.That(Prop<bool>(boss, "Cleared"), Is.True);
            Assert.That(Prop<Component>(boss, "Reward").gameObject.activeSelf, Is.False);
            Assert.That(Prop<bool>(player, "Silenced"), Is.True);
            Assert.That((int)bossWins.GetValue(statistics), Is.EqualTo(winsAtDefeat));
            var hatch = (GameObject)boss.GetType().GetField("exit", Members).GetValue(boss);
            Assert.That(hatch.activeInHierarchy, Is.True);
            Place(hatch.transform.position);
            Assert.That(Prop<bool>(run, "CanFinishFloor"), Is.True);

            // A directory at the terminal marker simulates blocked writes in the test slot.
            string block = SlotPath + ".cleared";
            Directory.CreateDirectory(block);
            yield return Tap();
            Assert.That(Prop<bool>(run, "Completed"), Is.False);
            Assert.That(Prop<bool>(player, "CanControl"), Is.True);
            Assert.That((int)finished.GetValue(statistics), Is.EqualTo(beforeExit));
            Assert.That(File.Exists(SlotPath), Is.True);

            Directory.Delete(block);
            yield return Tap();
            Assert.That(Prop<bool>(run, "Completed"), Is.True);
            Assert.That((int)finished.GetValue(statistics), Is.EqualTo(beforeExit + 1));
            Assert.That(File.Exists(SlotPath), Is.False);
            yield return WaitUntil(() => GameObject.Find("Floor completion summary") != null);
            Assert.That(GameObject.Find("Floor completion summary").GetComponent<Text>().text, Does.Contain(bossName).IgnoreCase);

            Call(run, "ReturnToMenu");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            Assert.That(GameObject.Find("Continue run button"), Is.Null);
            Assert.That((int)finished.GetValue(statistics), Is.EqualTo(beforeExit + 1));
        }

        private static FloorLayout PreviewSecondFloor(FloorConfiguration config, int i)
        {
            int secondSeed = unchecked((int)FloorRoutePlan.RollForRoom(i, 0, 0xC8192A6Du));
            return FloorGenerator.Generate(config, secondSeed, t => t.Identifier is
                "ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited", FloorModifier.None, true)
                .WithChildhoodIISpecialRooms(ChildhoodIISpecialRoomPlan.CurrentVersion);
        }

        [UnityTest]
        public IEnumerator ChildhoodIISpecialTradeConsumesExactlyOnceAndRestoresThroughContinue()
        {
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            int seed = Enumerable.Range(1, 200).First(i =>
            {
                FloorLayout plan = PreviewSecondFloor(config, i);
                return plan.Rooms.Any(r => plan.SpecialRooms.KindFor(r.Id) == ChildhoodIISpecialRoomKind.LostAndFound);
            });
            yield return StartRun(RoomKind.Boss, fixedSeed: seed);
            Call(player, "EquipItem", "distortion");
            Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            yield return WaitUntil(() => File.Exists(SlotPath) && ReadSlot().floorId == "childhood-ii", 25f);
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(ReadSlot().specialRoomVersion, Is.EqualTo(ChildhoodIISpecialRoomPlan.CurrentVersion));

            FloorLayout level = Prop<FloorLayout>(floor, "Layout");
            var target = level.Rooms.Single(r => level.SpecialRooms.KindFor(r.Id) == ChildhoodIISpecialRoomKind.LostAndFound);
            Call(floor, "Enter", target, FloorGrid.Opposite(target.Exits));
            PutAdamAtStation();
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Does.Contain("Отдать"));
            yield return Tap();
            string[] purchased = ReadSlot().player.itemIds;
            Assert.That(purchased, Has.Length.EqualTo(1));
            Assert.That(purchased, Does.Not.Contain("distortion"));
            Assert.That(ReadSlot().currentRoomId, Is.EqualTo(Id(target)));

            yield return ContinueThroughMainMenu();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(Current.Id, Is.EqualTo(target.Id));
            PutAdamAtStation();
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.Null);
            yield return Tap();
            CollectionAssert.AreEqual(purchased, ReadSlot().player.itemIds);
            foreach (string gained in purchased)
                Assert.That(Call(player, "OwnsItem", gained), Is.True);
            Assert.That(Call(player, "OwnsItem", "distortion"), Is.False);

            void PutAdamAtStation()
            {
                var rooms = (Array)floor.GetType().GetField("instances", Members).GetValue(floor);
                var room = rooms.GetValue(target.Id);
                var station = (Vector3?)room.GetType().GetField("SpecialActionPoint", Members).GetValue(room);
                Assert.That(station.HasValue, Is.True);
                var root = (GameObject)room.GetType().GetField("Root", Members).GetValue(room);
                Place(root.transform.TransformPoint(station.Value));
            }
        }

#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
        [UnityTest]
        public IEnumerator SecondFloorPersistsBossRewardThenSchoolDeathRestartsOnFirstFloor()
        {
            using var book = new ChildhoodIIStoryPlayModeTests.IsolatedBook();
            yield return StartRun(RoomKind.Boss, modern: true);
            Assert.That(Prop<float>(Health,"Max"),Is.EqualTo(3f));
            var before = ReadSlot();
            Call(player, "EquipItem", "distortion");
            Call(player, "AddCoins", 4);
            Assert.That(Call(Health, "ApplyDamage", 2f, Vector3.zero, null), Is.True);
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog",
                Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp", true));
            Call(player, "EquipActiveItem", Call(catalog, "FindActive", "old-photograph"), 1);
            Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject),
                Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            string firstBossId = Prop<string>(boss, "EncounterId");
            int oldScene = SceneManager.GetActiveScene().handle;
            Assert.That(Prop<bool>(run, "AdvancesToSecondFloor"), Is.True);
            yield return Tap();
            Slot marker = ReadSlot();
            Assert.That(marker.advanceToSecondFloor, Is.True, "Hatch commits before the animation.");
            Assert.That(marker.floorId, Is.EqualTo("childhood-i"));
            Assert.That(Prop<bool>(Health, "DamageEnabled"), Is.False);
            Assert.That(Call(Health, "ApplyDamage", 1f, Vector3.zero, null), Is.False);
            yield return WaitUntil(() => SceneManager.GetActiveScene().handle != oldScene &&
                ReadSlot().floorId == "childhood-ii", 25f);
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Slot landed = ReadSlot();
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
            Assert.That(Current.Template.Identifier, Is.EqualTo("ch2-landing"));
            AssertActiveRoomGrade("Blue Hour Childhood II");
            var second = Prop<FloorLayout>(floor, "Layout");
            Assert.That(second.Rooms.All(r => r.Template.Identifier.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
            Assert.That(landed.boss.eligibleTemplateIds, Does.Contain(landed.boss.templateId));
            Assert.That(landed.boss.eligibleTemplateIds.All(id => id.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
            Assert.That(landed.boss.templateId, Is.EqualTo(second.Rooms.Single(r => r.Kind == RoomKind.Boss).Template.Identifier));
            Assert.That(landed.advanceToSecondFloor, Is.False);
            Assert.That(landed.campaignSeed, Is.EqualTo(before.seed));
            Assert.That(landed.seed, Is.EqualTo(unchecked((int)FloorRoutePlan.RollForRoom(before.seed, 0, 0xC8192A6Du))));
            Assert.That(landed.history.id, Is.EqualTo(before.history.id));
            Assert.That(landed.history.floorIndex, Is.EqualTo(1));
            Assert.That(landed.history.visited, Is.GreaterThan(marker.history.visited));
            Assert.That(landed.player.health, Is.EqualTo(marker.player.health));
            Assert.That(landed.player.maxHealth, Is.EqualTo(3f));
            Assert.That(landed.player.coins, Is.EqualTo(marker.player.coins));
            Assert.That(landed.itemRecipeVersion, Is.EqualTo(1));
            Assert.That(landed.itemHistory, Does.Contain("distortion"));
            Assert.That(landed.itemHistory, Does.Contain("old-photograph"));
            Assert.That(landed.itemDraws.Select(d=>d.itemId).Intersect(landed.itemHistory),Is.Empty);
            Assert.That(landed.player.itemIds, Does.Contain("distortion"));
            Assert.That(landed.player.itemIds, Is.EqualTo(marker.player.itemIds));
            Assert.That(landed.player.activeItemId, Is.EqualTo("old-photograph"));
            Assert.That(landed.player.activeCharges, Is.EqualTo(marker.player.activeCharges));

            yield return ContinueThroughMainMenu();
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
            AssertActiveRoomGrade("Blue Hour Childhood II");
            Assert.That(ReadSlot().layoutSignature, Is.EqualTo(landed.layoutSignature));
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(landed.player.health));
            FloorRoom inspected = Enter(RoomKind.Combat);
            Type enemyType = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            Component combatRoom = Prop<Component>(run, "CurrentRoom");
            Component[] actors = combatRoom.GetComponentsInChildren(enemyType, true);
            string[] secondRoster = { "Puppet", "Hollow", "Twins", "Grudge", "Reflection", "BrokenDoll" };
            Assert.That(actors.Any(actor => secondRoster.Contains(Prop<object>(actor, "EnemyType").ToString())),
                Is.True, "A standard campaign room after Continue must actually spawn the second-floor roster.");
            // Fast travel is a test helper, not a way around the locked combat exit: finish any
            // active room (including delayed waves) before the next checkpoint is written.
            Type enemyHealth = Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp", true);
            yield return WaitUntil(() =>
            {
                if (Prop<object>(combatRoom, "State").ToString() == "Cleared")
                    return true;
                foreach (Component actor in combatRoom.GetComponentsInChildren(enemyType, false))
                    if (actor.GetComponent(enemyHealth) is Component target && !Prop<bool>(target, "IsDead"))
                        Call(target, "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
                return Prop<object>(combatRoom, "State").ToString() == "Cleared";
            }, 30f);
            Enter(RoomKind.Boss);
            var lastBoss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(lastBoss, "IntroActive") && Prop<bool>(player, "CanControl"));
            string secondBossId = Prop<string>(lastBoss, "EncounterId");
            Assert.That(secondBossId, Is.EqualTo("puppet_master").Or.EqualTo("other_me").Or.EqualTo("uninvited"));
            Assert.That(secondBossId, Is.Not.EqualTo(firstBossId));
            Assert.That(Call(Prop<Component>(lastBoss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(lastBoss, "Cleared") && ReadSlot().boss.status == 1);
            Assert.That(ReadSlot().boss.bossId, Is.EqualTo(secondBossId));
            Assert.That(ReadSlot().boss.templateId, Is.EqualTo(landed.boss.templateId));
            Assert.That(ReadSlot().boss.rewardClaimed, Is.False);
            Assert.That(ReadSlot().rooms.Single(room => room.roomId == Id(inspected)).status, Is.EqualTo(2));
            Assert.That(Prop<Component>(lastBoss, "Reward").gameObject.activeInHierarchy, Is.True);

            yield return ContinueThroughMainMenu();
            lastBoss = CurrentBoss();
            Assert.That(Current.Template.Identifier, Is.EqualTo(landed.boss.templateId));
            Assert.That(Prop<string>(lastBoss, "EncounterId"), Is.EqualTo(secondBossId));
            Assert.That(Prop<bool>(lastBoss, "Cleared"), Is.True);
            Assert.That(Prop<bool>(lastBoss, "IntroActive"), Is.False);
            Assert.That(Prop<Component>(lastBoss, "Reward").gameObject.activeInHierarchy, Is.True,
                "The pending reward is still present, but not a second encounter.");
            Assert.That(ReadSlot().layoutSignature, Is.EqualTo(landed.layoutSignature));
            var pendingPrize = Prop<Component>(lastBoss, "Reward");
            string prizeId = Prop<string>(pendingPrize, "ItemId");
            Assert.That(prizeId, Is.Not.Empty, "Second-floor bosses award ordinary compatible catalogue items.");
            Place(pendingPrize.transform.position);
            yield return Tap();
            Assert.That(ReadSlot().boss.rewardClaimed, Is.True);
            Assert.That(ReadSlot().player.itemIds, Does.Contain(prizeId));
            Assert.That(pendingPrize.gameObject.activeSelf, Is.False);
            float expectedCap = ReadSlot().player.maxHealth;

            Place(((GameObject)lastBoss.GetType().GetField("exit", Members).GetValue(lastBoss)).transform.position);
            yield return Tap();
            var epilogue = GameObject.Find("Skip memory");
            if (epilogue != null)
                epilogue.GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => File.Exists(SlotPath) && ReadSlot().floorId == "school-i", 25f);
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(Prop<bool>(run, "IsThirdFloor"), Is.True);
            Assert.That(Prop<float>(Health,"Max"),Is.EqualTo(expectedCap));
            Assert.That(ReadSlot().itemHistory,Does.Contain(prizeId));
            Assert.That(ReadSlot().itemDraws.Select(d=>d.itemId).Intersect(ReadSlot().itemHistory),Is.Empty);
            AssertActiveRoomGrade("Blue Hour School I");
            Assert.That(ReadSlot().history.priorFloorCombatClears, Is.GreaterThanOrEqualTo(1));
            Assert.That(Call(player, "OwnsItem", prizeId), Is.True);

            Enter(RoomKind.Combat);
            Assert.That(Prop<int>(run, "EnemyCount"), Is.GreaterThan(0), "A School combat room must actually spawn tested enemies.");
            yield return CaptureSchoolRoom("school-i-combat.png", 1.5f);
            yield return WaitUntil(() => !Prop<bool>(Health, "Invulnerable"));
            Assert.That(Call(Health, "ApplyDamage", 1000f, Vector3.zero, null), Is.True);
            yield return WaitUntil(() => Prop<bool>(run, "Dead") && !File.Exists(SlotPath));
            object defeat = Prop<object>(run, "ResultReport");
            Assert.That(defeat, Is.Not.Null);
            Assert.That(defeat.GetType().GetField("floorIndex").GetValue(defeat), Is.EqualTo(2));
            Assert.That(defeat.GetType().GetField("outcome").GetValue(defeat).ToString(), Is.EqualTo("Defeat"));
            oldScene = SceneManager.GetActiveScene().handle;
            Call(run, "Restart");
            yield return WaitUntil(() => SceneManager.GetActiveScene().handle != oldScene && File.Exists(SlotPath));
            Bind();
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.False);
            Assert.That(Prop<bool>(run, "IsThirdFloor"), Is.False);
            Assert.That(ReadSlot().floorId, Is.EqualTo("childhood-i"));
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            AssertActiveRoomGrade("Blue Hour");
            Assert.That(ReadSlot().history.id, Is.Not.EqualTo(before.history.id));
            Assert.That(Prop<int>(player, "Coins"), Is.Zero);
        }

        private static void AssertActiveRoomGrade(string expected)
        {
            var grades = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(c => c && c.isActiveAndEnabled && c.GetType().Name == "RoomLightRig")
                .SelectMany(c => c.GetComponents<Component>())
                .Where(c => c && c.GetType().Name == "Volume")
                .Select(c => (UnityEngine.Object)c.GetType().GetField("sharedProfile").GetValue(c))
                .Where(profile => profile).Select(profile => profile.name).ToArray();
            Assert.That(grades, Is.Not.Empty);
            Assert.That(grades, Has.All.EqualTo(expected), "A prior floor's global volume must never survive the transition.");
        }

        [UnityTest]
        public IEnumerator InterruptedEpilogueKeepsTheBossCheckpointAndSchoolHandoffResumesExactlyOnce()
        {
            using var book = new ChildhoodIIStoryPlayModeTests.IsolatedBook();
            var pendingDifficulty = Type.GetType("FamilyPortrait.Childhood.PendingRunDifficulty, Assembly-CSharp", true);
            var difficultyType = Type.GetType("FamilyPortrait.Saving.RunDifficulty, FamilyPortrait.RunSaving", true);
            pendingDifficulty.GetMethod("Set", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { Enum.Parse(difficultyType, "Hard") });
            yield return StartRun(RoomKind.Boss);
            int rootSeed = ReadSlot().seed;
            Assert.That(ReadSlot().difficulty, Is.EqualTo(1));
            Assert.That(Call(player, "EquipItem", "distortion"), Is.True);
            Assert.That(Call(player, "EquipItem", "chorus"), Is.True);
            Call(player, "AddCoins", 4);
            Assert.That(Call(Health, "ApplyDamage", 1f, Vector3.zero, null), Is.True);
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog",
                Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp", true));
            Call(player, "EquipActiveItem", Call(catalog, "FindActive", "old-photograph"), 1);
            Enter(RoomKind.Boss);
            AssertFootprintsBoundToCurrentRoom();
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            Assert.That(ReadSlot().advanceToSecondFloor, Is.True);
            int departure = SceneManager.GetActiveScene().handle;
            yield return WaitUntil(() => SceneManager.GetActiveScene().handle != departure &&
                ReadSlot().floorId == "childhood-ii", 25f);
            // An unsupported decoder can use the regular chapter fallback. The handoff still lands.
            var oldThreshold = GameObject.Find("Skip memory");
            if (oldThreshold != null) oldThreshold.GetComponent<Button>().onClick.Invoke();
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);

            Enter(RoomKind.Boss);
            AssertFootprintsBoundToCurrentRoom();
            boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared") && ReadSlot().boss.status == 1);
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            var skip = GameObject.Find("Skip memory");
            Assert.That(skip, Is.Not.Null);
            Assert.That(Prop<bool>(run, "Completed"), Is.False);
            Assert.That(Time.timeScale, Is.Zero);

            // Removing the playback UI must not act like winning, but it must release gameplay.
            skip.transform.parent.gameObject.SetActive(false);
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(Prop<bool>(player, "CanControl"), Is.True);
            Assert.That(Prop<bool>(run, "Completed"), Is.False);
            Assert.That(ReadSlot().boss.status, Is.EqualTo(1));

            yield return ContinueThroughMainMenu();
            boss = CurrentBoss();
            Assert.That(Prop<bool>(boss, "Cleared"), Is.True);
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            Assert.That(GameObject.Find("Skip memory"), Is.Null, "The already discovered epilogue belongs in the archive.");
            int oldScene = SceneManager.GetActiveScene().handle;
            var marker = ReadSlot();
            byte[] markerOnDisk = File.ReadAllBytes(SlotPath);
            Assert.That(marker.floorId, Is.EqualTo("childhood-ii"));
            Assert.That(marker.advanceToThirdFloor, Is.True, "The II exit must commit a durable marker before loading School.");
            Assert.That(marker.advanceToSecondFloor, Is.False);
            Assert.That(marker.history.floorIndex, Is.EqualTo(1));
            Assert.That(Prop<bool>(run, "Completed"), Is.False);
            Assert.That(Prop<bool>(Health, "DamageEnabled"), Is.False);
            Assert.That(Call(run, "TryFinishFloor"), Is.False, "The hatch cannot accept a second interaction.");
            Assert.That(SchoolAchievement("school_i_reached"), Is.False, "The destination is not reached until its checkpoint lands.");
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11)
            {
                yield return WaitUntil(() => GameObject.Find("Between floors · film") != null ||
                    SceneManager.GetActiveScene().handle != oldScene);
                var film = GameObject.Find("Between floors · film");
                Assert.That(film, Is.Not.Null, "The School hatch uses the existing floor film overlay.");
                Assert.That(film.GetComponent<UnityEngine.Video.VideoPlayer>().clip, Is.Not.Null);
                var route = film.GetComponentsInChildren<RawImage>().Single(t => t.name == "Handwritten floor marks");
                Assert.That(route.texture, Is.SameAs(Resources.Load<Texture2D>("FloorTransitions/InterludeRouteSchool")));
                var theme = Resources.Load<AudioClip>("FloorTransitions/TheSpaceBetween");
                Assert.That(theme, Is.Not.Null);
                Assert.That(film.GetComponent<AudioSource>().clip, Is.SameAs(theme));
            }
            yield return WaitUntil(() => SceneManager.GetActiveScene().handle != oldScene &&
                File.Exists(SlotPath) && ReadSlot().floorId == "school-i", 25f);
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Slot landed = ReadSlot();
            CheckSchoolLanding(landed, marker, rootSeed);
            Assert.That(SchoolAchievement("school_i_reached"), Is.True);
            Assert.That(SchoolAchievement("school_i_completed"), Is.False);
            yield return CaptureSchoolRoom("school-i-start.png", .35f);
            Assert.That(landed.history.mutationIds, Does.Contain("distortion"),
                "Loadout-based mutations must be rebuilt, not just item IDs restored.");
            Assert.That(landed.history.build.damage, Is.EqualTo(marker.history.build.damage).Within(.0001f));
            Assert.That(landed.history.build.fireRate, Is.EqualTo(marker.history.build.fireRate).Within(.0001f));
            Assert.That(landed.history.build.moveSpeed, Is.EqualTo(marker.history.build.moveSpeed).Within(.0001f));

            // Restore the exact bytes that would remain on disk if the process died during the interlude.
            // Re-open via the same menu button and insist that the consumed marker is replaced by School.
            Call(run, "ReturnToMenu");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            File.WriteAllBytes(SlotPath, markerOnDisk);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return ChooseContinue();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl") && ReadSlot().floorId == "school-i");
            Slot recovered = ReadSlot();
            CheckSchoolLanding(recovered, marker, rootSeed);
            Assert.That(recovered.layoutSignature, Is.EqualTo(landed.layoutSignature));
            Assert.That(recovered.history.visited, Is.EqualTo(landed.history.visited));
            Assert.That(recovered.history.cleared, Is.EqualTo(landed.history.cleared));

            Enter(RoomKind.Boss);
            AssertFootprintsBoundToCurrentRoom();
            boss = CurrentBoss();
            Assert.That(Current.Template.Identifier, Is.EqualTo("school1-assembly-hall"));
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            yield return ContinueThroughMainMenu();
            boss = CurrentBoss();
            Assert.That(Prop<bool>(boss, "Cleared"), Is.True, "A defeated School fixture must not respawn on Continue.");
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            Assert.That(Prop<bool>(run, "Completed"), Is.True, "The placeholder arena must finish the current campaign, not open a fourth floor.");
            Assert.That(File.Exists(SlotPath), Is.False);
            Assert.That(Call(run, "TryFinishFloor"), Is.False);
            object report = Prop<object>(run, "ResultReport");
            Assert.That(report.GetType().GetField("completedFloorIds").GetValue(report),
                Is.EqualTo(new[] { "childhood-i", "childhood-ii", "school-i" }));
            Assert.That(report.GetType().GetField("outcome").GetValue(report).ToString(), Is.EqualTo("Victory"));
            Assert.That(SchoolAchievement("school_i_completed"), Is.True);
        }

        private void AssertFootprintsBoundToCurrentRoom()
        {
            var room = Prop<Component>(run, "CurrentRoom");
            var type = Type.GetType("FamilyPortrait.Environment.RoomFootprints, Assembly-CSharp", true);
            var prints = room.GetComponent(type);
            Assert.That(prints, Is.Not.Null, Current.Template.Identifier);
            Assert.That(room.GetComponents(type).Length, Is.EqualTo(1));
            Assert.That(type.GetField("motor", Members).GetValue(prints),
                Is.SameAs(player.GetComponent(Type.GetType(
                    "FamilyPortrait.Characters.GameplayHeroMotor, Assembly-CSharp", true))));
            Assert.That(type.GetField("limits", Members).GetValue(prints),
                Is.EqualTo((Vector2)Call(floor, "RoomDimensions", Current) * .5f));
            Assert.That(((Behaviour)prints).enabled, Is.False,
                "No footprint updates before the first liquid pool.");
        }

        private static bool SchoolAchievement(string id) =>
            (bool)Type.GetType("FamilyPortrait.Progression.ProfileProgress, Assembly-CSharp", true)
                .GetMethod("Awarded", BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { id });

        private static IEnumerator CaptureSchoolRoom(string filename, float settleSeconds)
        {
            string folder = System.Environment.GetEnvironmentVariable("FP_SCHOOL_CAPTURE_DIR");
            if (string.IsNullOrEmpty(folder) ||
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Direct3D11)
                yield break;
            yield return new WaitForSecondsRealtime(settleSeconds);
            var camera = Camera.main;
            if (camera == null)
                yield break;
            const int width = 1280, height = 720;
            RenderTexture target = null;
            Texture2D image = null;
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            try
            {
                Directory.CreateDirectory(folder);
                target = RenderTexture.GetTemporary(width, height, 24);
                image = new Texture2D(width, height, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, filename), image.EncodeToPNG());
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Optional School room capture failed: " + exception.Message);
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (image != null) UnityEngine.Object.Destroy(image);
            }
        }

        private void CheckSchoolLanding(Slot arrived, Slot marker, int rootSeed)
        {
            Assert.That(Prop<bool>(run, "IsThirdFloor"), Is.True);
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.False);
            Assert.That(Prop<string>(run, "FloorTitle"), Is.EqualTo("SCHOOL I"));
            var mapTitle = GameObject.Find("Заголовок схемы")?.GetComponent<Text>();
            Assert.That(mapTitle, Is.Not.Null);
            Assert.That(mapTitle.text, Does.Contain("SCHOOL I"));
            Assert.That(Current.Kind, Is.EqualTo(RoomKind.Start));
            Assert.That(arrived.advanceToThirdFloor || arrived.advanceToSecondFloor, Is.False);
            Assert.That(arrived.campaignSeed, Is.EqualTo(rootSeed));
            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            Assert.That(arrived.seed, Is.EqualTo(campaign.GetMethod("ThirdSeed").Invoke(null, new object[] { rootSeed })));
            Assert.That(arrived.boss.templateId, Is.EqualTo("school1-assembly-hall"));
            Assert.That(arrived.specialRoomVersion, Is.Zero, "Apartment-only special rooms do not leak into School.");
            Assert.That(arrived.hazardVersion, Is.Zero, "Apartment-only hazards do not leak into School.");
            Assert.That(arrived.difficulty, Is.EqualTo(marker.difficulty));
            Assert.That(arrived.history.id, Is.EqualTo(marker.history.id));
            Assert.That(arrived.history.floorIndex, Is.EqualTo(2));
            Assert.That(arrived.history.completedFloorIds, Is.EqualTo(new[] { "childhood-i", "childhood-ii" }));
            Assert.That(arrived.history.priorFloorVisited, Is.EqualTo(marker.history.visited));
            Assert.That(arrived.history.priorFloorCleared, Is.EqualTo(marker.history.cleared));
            Assert.That(arrived.history.priorFloorCombatClears,
                Is.EqualTo(marker.history.priorFloorCombatClears + marker.handoffCombatClears));
            Assert.That(arrived.player.health, Is.EqualTo(marker.player.health));
            Assert.That(arrived.player.maxHealth, Is.EqualTo(marker.player.maxHealth));
            Assert.That(arrived.player.coins, Is.EqualTo(marker.player.coins));
            Assert.That(arrived.player.itemIds, Is.EqualTo(marker.player.itemIds));
            Assert.That(arrived.player.activeItemId, Is.EqualTo(marker.player.activeItemId));
            Assert.That(arrived.player.activeCharges, Is.EqualTo(marker.player.activeCharges));
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(arrived.player.health));
        }

        [Test]
        public void SchoolConfigurationVariesBySeedWithoutBlockingTheMainRoute()
        {
            var config = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            Assert.That(config, Is.Not.Null);
            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            var thirdSeed = campaign.GetMethod("ThirdSeed");
            var signatures = new HashSet<string>();
            var templates = new HashSet<string>();
            int[] roots = Enumerable.Range(0, 256).Append(-1).Append(int.MinValue).Append(int.MaxValue).ToArray();
            foreach (int root in roots)
            {
                int seed = (int)thirdSeed.Invoke(null, new object[] { root });
                var modifiers = FloorModifierRules.ForSeed(root);
                FloorLayout layout = Pick(seed, modifiers);
                string fingerprint = Fingerprint(layout);
                Assert.That(Fingerprint(Pick(seed, modifiers)), Is.EqualTo(fingerprint), $"seed {root}");
                signatures.Add(fingerprint);
                Assert.That(layout.UsedFallback, Is.False, $"seed {root}");
                Assert.That(layout.Rooms[0].Kind, Is.EqualTo(RoomKind.Start));
                var boss = layout.Rooms.Single(room => room.Kind == RoomKind.Boss);
                Assert.That(boss.Template.Identifier, Is.EqualTo("school1-assembly-hall"));
                var reachable = new HashSet<int> { 0 };
                var queue = new Queue<FloorRoom>();
                queue.Enqueue(layout.Rooms[0]);
                foreach (var room in layout.Rooms)
                {
                    Assert.That(room.Template.Identifier, Does.StartWith("school1-"), $"seed {root}");
                    Assert.That(room.Template.Environment, Is.Not.Null, room.Template.Identifier);
                    templates.Add(room.Template.Identifier);
                    foreach (RoomExits direction in Sides())
                        if (layout.TryGetNeighbor(room, direction, out var neighbor))
                        {
                            Assert.That(layout.TryGetNeighbor(neighbor, FloorGrid.Opposite(direction), out var reverse), Is.True);
                            Assert.That(reverse, Is.SameAs(room));
                        }
                        else
                            Assert.That((room.Exits & direction) == 0, Is.True, $"dangling door: {room.Template.Identifier}");
                }
                while (queue.Count > 0)
                {
                    var room = queue.Dequeue();
                    foreach (RoomExits direction in Sides())
                        if (layout.TryGetNeighbor(room, direction, out var neighbor) &&
                            neighbor.Kind != RoomKind.Secret &&
                            layout.Routes.SecretShortcut?.Includes(room.Id, neighbor.Id) != true &&
                            neighbor.Id != layout.Routes.GatedRoomId && neighbor.Id != layout.Routes.ConditionalRoomId &&
                            neighbor.Id != layout.Routes.PostBossRoomId &&
                            reachable.Add(neighbor.Id))
                            queue.Enqueue(neighbor);
                }
                Assert.That(reachable, Does.Contain(boss.Id), $"seed {root} requires a secret or optional gated door");
            }
            Assert.That(signatures.Count, Is.GreaterThan(220));
            Assert.That(templates.Count, Is.GreaterThanOrEqualTo(8), "A School run must use a distinct authored room pool.");

            FloorLayout Pick(int seed, FloorModifier modifiers) => FloorGenerator.Generate(config, seed,
                template => template.Identifier == "school1-assembly-hall", modifiers, true);
            static IEnumerable<RoomExits> Sides() => Enumerable.Range(0, 4).Select(FloorGrid.Direction);
            static string Fingerprint(FloorLayout layout) => string.Join("/", layout.Rooms.Select(room =>
                $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
        }
#endif

        private Component CurrentBoss() => Prop<Component>(Prop<Component>(run, "CurrentRoom"), "Boss");

        [UnityTest]
        public IEnumerator RepeatedRoomVisitsReuseInstancesAndResumeTheLatestCheckpoint()
        {
            yield return StartRun(RoomKind.Shop);
            for (int resume = 0; resume < 4; resume++)
            {
                FloorRoom shop = Enter(RoomKind.Shop);
                var original = Prop<Component>(run, "CurrentRoom");
                for (int transition = 0; transition < 12; transition++)
                {
                    Assert.That(Enter(RoomKind.Start).Id, Is.Zero);
                    yield return null;
                    Assert.That(Enter(RoomKind.Shop).Id, Is.EqualTo(shop.Id));
                    Assert.That(Prop<Component>(run, "CurrentRoom"), Is.SameAs(original));
                    Call(run, "SetPaused", true);
                    Assert.That(ReadSlot().currentRoomId, Is.EqualTo(Id(shop)));
                    Call(run, "SetPaused", false);
                    yield return null;
                }
                yield return ContinueThroughMainMenu();
                Assert.That(Current.Id, Is.EqualTo(shop.Id));
                Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero);
            }

            for (int restart = 0; restart < 2; restart++)
            {
                int oldScene = SceneManager.GetActiveScene().handle;
                Call(run, "Restart");
                yield return WaitUntil(() => SceneManager.GetActiveScene().handle != oldScene && File.Exists(SlotPath));
                Bind();
                Assert.That(Current.Id, Is.Zero);
                Assert.That(Prop<int>(player, "Coins"), Is.Zero);
                Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero);
            }
        }

        private string SlotPath => Path.Combine(directory, "childhood-i-run.json");
        private Slot ReadSlot() => JsonUtility.FromJson<Slot>(File.ReadAllText(SlotPath));
        private static string Id(FloorRoom room) => room.Id.ToString(CultureInfo.InvariantCulture);

        private static int PassiveTreasureSeed() => TreasureVariantSeed(28,100);
        private static int TreasureVariantSeed(int min,int max)
        {
            var config=AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var roll=Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp",true).GetMethod("TreasureRewardRoll", BindingFlags.Static|BindingFlags.NonPublic);
            bool Suitable(FloorLayout plan)=>plan.Rooms.Any(r=>r.Kind==RoomKind.Treasure && (int)roll.Invoke(null,new object[]{plan.Seed,r.ContentSeed}) is int result && result>=min && result<max);
            return Enumerable.Range(1,400).First(seed=>Suitable(FloorGenerator.Generate(config,seed,null,FloorModifier.None,true)) &&
                Suitable(FloorGenerator.Generate(config,seed,t=>t.Identifier is not ("no-signal-arena" or "mr-cuddles-arena"),FloorModifier.None,true)));
        }

        private IEnumerator StartRun(RoomKind needed, Func<FloorModifier, bool> filter = null, int? fixedSeed = null, bool modern = false)
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed = fixedSeed ?? Enumerable.Range(1, 400).First(i =>
            {
                var modifiers = filter == null ? FloorModifier.None : FloorModifierRules.ForSeed(i);
                return (filter == null || filter(modifiers)) && FloorGenerator.Generate(config, i,
                    t => t.Identifier is not ("no-signal-arena" or "mr-cuddles-arena"), modifiers)
                    .Rooms.Any(r => r.Kind == needed);
            });
            SessionState.SetInt(FloorModifierRules.PreviewOverrideKey, filter == null ? 0 : -1);
            SessionState.SetInt(SeedKey, seed);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, !modern);
            SessionState.SetBool(HasSeed, true);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return WaitUntil(() => File.Exists(SlotPath));
            Bind();
            Assert.That(Prop<FloorLayout>(floor, "Layout").Seed, Is.EqualTo(seed));
        }

        private IEnumerator ContinueThroughMainMenu()
        {
            Call(run, "ReturnToMenu");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "MainMenu");
            yield return ChooseContinue();
        }

        private IEnumerator ChooseContinue()
        {
            // A direct async MainMenu load can finish before MainMenuController.Start creates its buttons.
            yield return WaitUntil(() => GameObject.Find("Continue run button") != null);
            var button = GameObject.Find("Continue run button")?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
            yield return WaitUntil(() =>
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.name != "Childhood")
                    return false;
                var resumed = UnityEngine.Object.FindFirstObjectByType(Type.GetType(
                    "FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true)) as Component;
                return resumed != null && resumed.gameObject.scene == scene &&
                    Prop<Component>(resumed, "CurrentRoom") != null &&
                    Prop<Component>(resumed, "Player") != null &&
                    Prop<Component>(resumed, "Floor") is Component resumedFloor &&
                    Prop<FloorLayout>(resumedFloor, "Layout") != null;
            });
            Bind();
        }

        private void Bind()
        {
            run = (Component)UnityEngine.Object.FindFirstObjectByType(Type.GetType(
                "FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true));
            floor = Prop<Component>(run, "Floor");
            player = Prop<Component>(run, "Player");
        }

        private FloorRoom Enter(RoomKind kind)
        {
            var layout = Prop<FloorLayout>(floor, "Layout");
            FloorRoom target = layout.Rooms.First(r => r.Kind == kind);
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => layout.TryGetNeighbor(target, s, out FloorRoom room) && room.Kind != RoomKind.Secret);
            // Fast-forward travel, but keep the real entry, room, interactions and disk paths.
            Call(floor, "Enter", target, FloorGrid.Opposite(side));
            return target;
        }

        private Component FindMirror() => Prop<Component>(run, "CurrentRoom").GetComponentsInChildren<MonoBehaviour>()
            .First(x => x.GetType().Name == "CurseMirror");

        private void Place(Vector3 position)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = new Vector3(position.x, player.transform.position.y, position.z);
            capsule.enabled = true;
        }

        private IEnumerator Tap()
        {
            pad.MakeCurrent();
            var controls=Type.GetType("FamilyPortrait.Controls.GameControls, Assembly-CSharp",true);
            bool faces=controls.GetProperty("AimMode").GetValue(null).ToString()=="FaceButtons";
            InputSystem.QueueStateEvent(pad, new GamepadState(faces ? GamepadButton.RightShoulder : GamepadButton.South));
            yield return new WaitForSecondsRealtime(.06f);
            InputSystem.QueueStateEvent(pad, default(GamepadState));
            yield return new WaitForSecondsRealtime(.08f);
        }

        private static IEnumerator WaitUntil(Func<bool> done, float timeout = 10f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the normal scene or checkpoint.");
        }

        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
#endif
