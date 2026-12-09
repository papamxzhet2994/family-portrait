#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class ActiveItemPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private const string HasSeed = "FamilyPortrait.FloorPreview.HasSeed";
        private const string SeedKey = "FamilyPortrait.FloorPreview.Seed";
        private const string OverrideRoot = "FP_TEST_RUN_CHECKPOINT_ROOT";
        private const string CatalogPath = "ChildhoodRewards/ItemRewardCatalog";
        private static readonly string[] Ids = { "panic-button", "broken-megaphone", "cassette-rewind",
            "dead-silence", "comfort-blanket", "emergency-battery", "old-photograph", "faulty-speaker",
            "dead_pixels", "memory_loss" };
        private string directory, previousRoot;
        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private Component run, floor, player;
        private Component Room => Prop<Component>(run, "CurrentRoom");
        private Component Health => Prop<Component>(run, "Health");
        private string SlotPath => Path.Combine(directory, "childhood-i-run.json");
        private int Charges => Prop<int>(player, "ActiveCharges");
        private static UnityEngine.Object Catalog => Resources.Load(CatalogPath, GameType("Childhood.ItemRewardCatalog"));

        [Serializable] private sealed class Slot { public Actor player; public SavedRoom[] rooms; }
        [Serializable] private sealed class SavedRoom
        {
            public string roomId, offeredActiveItemId;
            public int activeOfferState, offeredActiveCharges, offeredActivePrice;
        }
        [Serializable] private sealed class Actor { public string activeItemId; public int activeCharges, coins; }

        [SetUp]
        public void SetUp()
        {
            previousRoot = System.Environment.GetEnvironmentVariable(OverrideRoot);
            directory = Path.Combine(Path.GetTempPath(), "fp-active-items-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            System.Environment.SetEnvironmentVariable(OverrideRoot, directory);
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            SessionState.EraseBool(HasSeed);
            SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            System.Environment.SetEnvironmentVariable(OverrideRoot, previousRoot);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(directory, recursive: true);
        }

        [Test]
        public void CatalogAndArchiveExposeTenDistinctModelsIconsAndCues()
        {
            Assert.That(Catalog, Is.Not.Null);
            var definitions = ((IEnumerable)Prop<object>(Catalog, "ActiveItems")).Cast<object>().ToArray();
            Assert.That(definitions.Select(d => Prop<string>(d, "Id")), Is.EquivalentTo(Ids));
            var models = new HashSet<GameObject>();
            var icons = new HashSet<Texture2D>();
            var sounds = new HashSet<AudioClip>();
            var entries = ((IEnumerable)CallStatic(GameType("Progression.ProfileAlbumEntries"), "Items")).Cast<object>();
            Assert.That(entries.Select(e => Field<string>(e, "Id")).Intersect(Ids), Is.EquivalentTo(Ids));
            foreach (var item in definitions)
            {
                string id = Prop<string>(item, "Id");
                var model = Prop<GameObject>(item, "Model");
                var icon = Prop<Sprite>(item, "Icon");
                var cue = Prop<AudioClip>(item, "Cue");
                Assert.That(model, Is.Not.Null, id);
                Assert.That(model.GetComponentsInChildren<Renderer>(true), Is.Not.Empty, id);
                Assert.That(icon, Is.Not.Null, id);
                Assert.That(cue, Is.Not.Null, id);
                Assert.That(cue.length, Is.GreaterThan(.1f), id);
                Assert.That(models.Add(model) && icons.Add(icon.texture) && sounds.Add(cue), Is.True, id);
                Assert.That(Prop<int>(item, "UseCost"), Is.InRange(1, Prop<int>(item, "Capacity")), id);
            }
        }

        [UnityTest]
        public IEnumerator FloorOffersAreDeterministicDistinctAndValidForEachSource()
        {
            yield return Open(RoomKind.Shop);
            var layout = Prop<FloorLayout>(floor, "Layout");
            var offers = (IDictionary)Field<object>(floor, "activeOffers");
            var first = offers.Keys.Cast<int>().ToDictionary(key => key, key => Prop<string>(offers[key], "Id"));
            Assert.That(first.Count, Is.EqualTo(3), "Treasure, shop and one later combat reward.");
            Assert.That(first.Values.Distinct().Count(), Is.EqualTo(first.Count));
            foreach (var kv in first)
            {
                var room = layout.Rooms[kv.Key];
                var item = offers[kv.Key];
                var source = Enum.Parse(GameType("Childhood.ActiveItemSource"),
                    room.Kind == RoomKind.Shop ? "Shop" : room.Kind == RoomKind.Treasure ? "Treasure" : "Combat");
                Assert.That(Call(item, "AvailableFrom", source), Is.True, kv.Value);
            }
            Assert.That(first.Keys.Select(key => layout.Rooms[key].Kind),
                Is.EquivalentTo(new[] { RoomKind.Shop, RoomKind.Treasure, RoomKind.Combat }));
            Call(floor, "PlanActiveOffers");
            Assert.That(offers.Keys.Cast<int>().ToDictionary(key => key, key => Prop<string>(offers[key], "Id")),
                Is.EqualTo(first));
        }

        [UnityTest]
        public IEnumerator PurchaseSwapChargesAndDropSurviveRealContinue()
        {
            yield return Open(RoomKind.Shop);
            Equip("old-photograph", 3);
            // Fill the wallet and enter a deterministic shop. The old item remains on the offer's spot.
            Call(player, "AddCoins", 12);
            FloorRoom shop = Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Shop));
            Component offer = ActivePickup();
            string otherId = Prop<string>(Prop<object>(offer, "Definition"), "Id");
            if (otherId == "old-photograph")
                Equip("comfort-blanket", 2);
            string droppedId = Prop<string>(Prop<object>(player, "ActiveItem"), "Id");
            int droppedCharges = Charges;
            int price = Prop<int>(offer, "Price");
            Assert.That(price, Is.GreaterThan(0));
            Place(offer.transform.position);
            yield return Tap(Key.E);
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(12 - price));
            Assert.That(Prop<string>(Prop<object>(player, "ActiveItem"), "Id"), Is.EqualTo(otherId));
            AssertDrop(droppedId, droppedCharges);
            Assert.That(ReadSlot().player.activeCharges, Is.EqualTo(Charges));

            int equippedCharges = Charges;
            Call(run, "ReturnToMenu");
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            var button = GameObject.Find("Continue run button")?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
            yield return Until(() => SceneManager.GetActiveScene().name == "Childhood");
            yield return null;
            Bind();
            Assert.That(Prop<FloorRoom>(floor, "Current").Id, Is.EqualTo(shop.Id));
            Assert.That(Prop<string>(Prop<object>(player, "ActiveItem"), "Id"), Is.EqualTo(otherId));
            Assert.That(Charges, Is.EqualTo(equippedCharges));
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(12 - price));
            AssertDrop(droppedId, droppedCharges);

            offer = ActivePickup();
            Place(offer.transform.position);
            yield return Tap(Key.E);
            Assert.That(Charges, Is.EqualTo(droppedCharges));
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(12 - price), "The dropped item is free.");
            AssertDrop(otherId, equippedCharges);
        }

        [UnityTest]
        public IEnumerator UntouchedOfferKeepsItsIdChargesAndPriceWhenCatalogChangesBeforeContinue()
        {
            yield return Open(RoomKind.Shop);
            FloorRoom shop = Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Shop));
            Component offer = ActivePickup();
            object definition = Prop<object>(offer, "Definition");
            string id = Prop<string>(definition, "Id");
            int charges = Prop<int>(offer, "Charges"), price = Prop<int>(offer, "Price");
            Assert.That(price, Is.Positive);
            Call(run, "SaveStableCheckpoint");
            var snapshot = ReadSlot().rooms.Single(room => room.roomId == shop.Id.ToString());
            Assert.That(snapshot.activeOfferState, Is.Zero);
            Assert.That(snapshot.offeredActiveItemId, Is.EqualTo(id));
            Assert.That(snapshot.offeredActiveCharges, Is.EqualTo(charges));
            Assert.That(snapshot.offeredActivePrice, Is.EqualTo(price));

            var kind = definition.GetType();
            var cents = kind.GetField("price", Members);
            var capacity = kind.GetField("capacity", Members);
            var sources = kind.GetField("sources", Members);
            object oldPrice = cents.GetValue(definition), oldCapacity = capacity.GetValue(definition),
                oldSources = sources.GetValue(definition);
            try
            {
                cents.SetValue(definition, price == 12 ? 2 : 12);
                capacity.SetValue(definition, charges == 1 ? 8 : 1);
                sources.SetValue(definition, Enum.ToObject(sources.FieldType, 0));
                Call(run, "ReturnToMenu");
                yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
                var button = GameObject.Find("Continue run button")?.GetComponent<Button>();
                Assert.That(button?.interactable, Is.True);
                button.onClick.Invoke();
                yield return Until(() => SceneManager.GetActiveScene().name == "Childhood");
                yield return null;
                Bind();
                Assert.That(Prop<FloorRoom>(floor, "Current").Id, Is.EqualTo(shop.Id));
                offer = ActivePickup();
                Assert.That(Prop<string>(Prop<object>(offer, "Definition"), "Id"), Is.EqualTo(id));
                Assert.That(Prop<int>(offer, "Charges"), Is.EqualTo(charges));
                Assert.That(Prop<int>(offer, "Price"), Is.EqualTo(price));
                var offers = (IDictionary)Field<object>(floor, "activeOffers");
                Assert.That(offers.Keys.Cast<int>().Count(key =>
                    Prop<FloorLayout>(floor, "Layout").Rooms[key].Kind == RoomKind.Shop), Is.EqualTo(1));
            }
            finally
            {
                cents.SetValue(definition, oldPrice);
                capacity.SetValue(definition, oldCapacity);
                sources.SetValue(definition, oldSources);
            }
        }

        [UnityTest]
        public IEnumerator KeyPauseHealingAndFirstRoomClearDoNotDuplicateCharges()
        {
            yield return Open();
            Equip("old-photograph");
            int starting = Charges;
            yield return Until(() => GameObject.Find("Слот активного предмета") != null);
            var hud = GameObject.Find("Слот активного предмета");
            Assert.That(hud.transform.Find("Activation key").GetComponent<Text>().text, Is.EqualTo("Q"));
            Assert.That(hud.transform.Find("Charge count").GetComponent<Text>().text, Does.StartWith($"{starting}/"));
            yield return Tap(Key.Q);
            Assert.That(Charges, Is.EqualTo(starting), "Full-health healing does not spend a charge.");
            Assert.That(Call(Health, "ApplyDamage", 3f, Vector3.zero, null), Is.True);
            float low = Prop<float>(Health, "Current");
            Call(run, "SetPaused", true);
            yield return Tap(Key.Q);
            Assert.That(hud.activeInHierarchy, Is.False);
            Assert.That(Charges, Is.EqualTo(starting));
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(low));
            Call(run, "SetPaused", false);
            yield return Tap(Key.Q);
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(low + 2f));
            Assert.That(Charges, Is.LessThan(starting));
            Assert.That(hud.transform.Find("Charge count").GetComponent<Text>().text, Does.StartWith($"{Charges}/"));
            Assert.That(ReadSlot().player.activeCharges, Is.EqualTo(Charges));

            Equip("panic-button", 0);
            FloorRoom combat = Enter(FirstCombat());
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False);
            foreach (var foe in Room.GetComponentsInChildren<MonoBehaviour>()
                .Where(e => e.GetType().Name == "Stage02Enemy"))
                Call(Prop<Component>(foe, "EnemyHealth"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
            yield return Until(() => Prop<object>(Room, "State").ToString() == "Cleared");
            int afterClear = Charges;
            Assert.That(afterClear, Is.EqualTo(1));
            Call(run, "OnFloorRoomCleared", Room);
            Assert.That(Charges, Is.EqualTo(afterClear));
            Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Start));
            Enter(combat);
            Assert.That(Charges, Is.EqualTo(afterClear));
            Assert.That(Prop<int>(run, "EnemyCount"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator CombatBuffsLayerOnPassivesShieldTakesOneHitAndRewindKeepsHealth()
        {
            yield return Open();
            Enter(FirstCombat());
            Call(Health, "Configure", 50f, 0f);
            foreach (var foe in Room.GetComponentsInChildren<MonoBehaviour>().Where(e => e.GetType().Name == "Stage02Enemy"))
                foe.enabled = false; // Measure the item effects without enemy AI racing test assertions.
            Assert.That(Call(player, "EquipBrokenMicrophone"), Is.True);
            float damage = Stat("Damage"), rate = Stat("FireRate");
            Equip("broken-megaphone");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Stat("Damage"), Is.GreaterThan(damage * 1.4f));
            Equip("emergency-battery");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Stat("Damage"), Is.EqualTo(damage).Within(.01f));
            Assert.That(Stat("FireRate"), Is.GreaterThan(rate * 1.4f));

            Equip("comfort-blanket");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            float before = Prop<float>(Health, "Current");
            Call(Health, "ApplyDamage", 1f, Vector3.zero, null);
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(before));
            Assert.That(Prop<bool>(player, "ActiveItemShieldReady"), Is.False);
            yield return Until(() => !Prop<bool>(Health, "Invulnerable"));
            Assert.That(Call(Health, "ApplyDamage", 1f, Vector3.zero, null), Is.True);
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(before - 1f));

            Equip("faulty-speaker");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Prop<bool>(player, "HasActiveSpeaker"), Is.True);
            Assert.That(GameObject.Find("Active item · Faulty Speaker"), Is.Not.Null);

            Equip("cassette-rewind");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False, "An empty trail cannot consume a charge.");
            var initial = player.transform.position;
            float seconds = Prop<float>(Definition("cassette-rewind"), "Duration");
            yield return new WaitForSeconds(seconds + .04f);
            Vector3 toward = Vector3.ProjectOnPlane(Room.transform.position - initial, Vector3.up).normalized;
            Place(initial + toward * 1.3f);
            float damaged = Prop<float>(Health, "Current");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Vector3.Distance(player.transform.position, initial), Is.LessThan(.4f));
            Assert.That(Prop<float>(Health, "Current"), Is.EqualTo(damaged));
            Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Start));
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False, "Cannot rewind across a door.");
            Assert.That(Prop<bool>(player, "HasActiveSpeaker"), Is.False);
        }

        [UnityTest]
        public IEnumerator BossIntroBlocksUseAndPanicClearsOnlyNearbyHostileShots()
        {
            yield return Open(RoomKind.Boss);
            Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Boss));
            var boss = Prop<Component>(Room, "Boss");
            Equip("dead-silence");
            Assert.That(Prop<bool>(boss, "IntroActive"), Is.True);
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False);
            Assert.That(Charges, Is.EqualTo(Prop<int>(Definition("dead-silence"), "StartingCharges")));
            yield return Until(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Prop<float>(Health, "HostileClockScale"), Is.LessThan(1f));
            Assert.That(Prop<float>(Health, "BossClockScale"), Is.GreaterThan(Prop<float>(Health, "HostileClockScale")));

            Equip("panic-button");
            var pool = Field<Component>(run, "projectiles");
            var owner = boss.gameObject;
            Vector3 at = player.transform.position + Vector3.up * .8f;
            Call(pool, "PreviewHostileFlight", at + Vector3.forward, Vector3.right, 10f, owner, false);
            Call(pool, "PreviewHostileFlight", at + Vector3.forward * 20f, Vector3.right, 10f, owner, false);
            var projectiles = ((IEnumerable)Field<object>(pool, "projectiles")).Cast<Component>();
            var near = projectiles.First(p => p.gameObject.activeSelf && Prop<bool>(p, "IsHostileFlight") &&
                Vector2.Distance(new Vector2(at.x, at.z), new Vector2(p.transform.position.x, p.transform.position.z)) < 2f);
            var far = projectiles.First(p => p.gameObject.activeSelf && Prop<bool>(p, "IsHostileFlight") &&
                Vector2.Distance(new Vector2(at.x, at.z), new Vector2(p.transform.position.x, p.transform.position.z)) > 19f);
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(near.gameObject.activeSelf, Is.False);
            Assert.That(far.gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator DeadPixelsFreezesOnlyPresentIncomingShotsAndFizzlesWithoutTargets()
        {
            yield return Open();
            Enter(FirstCombat());
            foreach (var foe in Room.GetComponentsInChildren<MonoBehaviour>().Where(e => e.GetType().Name == "Stage02Enemy"))
                foe.enabled = false;
            Equip("dead_pixels");
            int full = Charges;
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False);
            Assert.That(Charges, Is.EqualTo(full));

            var pool = Field<Component>(run, "projectiles");
            var owner = new GameObject("Dead pixels emitter");
            try
            {
                owner.transform.position = Room.transform.position + new Vector3(0f, 0f, 45f);
                var poolEntries = ((IEnumerable)Field<object>(pool, "projectiles")).Cast<Component>();
                Call(pool, "PreviewHostileFlight", owner.transform.position, Vector3.right, 10f, owner, false);
                var frozen = poolEntries.Single(p => p.gameObject.activeSelf && Prop<bool>(p, "IsHostileFlight"));
                var point = frozen.transform.position;
                Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
                Assert.That(Charges, Is.EqualTo(full - Prop<int>(Definition("dead_pixels"), "UseCost")));
                Assert.That(Prop<float>(Health, "HostileClockScale"), Is.EqualTo(1f));

                Call(pool, "PreviewHostileFlight", owner.transform.position + Vector3.forward, Vector3.right, 10f, owner, false);
                var later = poolEntries.Single(p => p != frozen && p.gameObject.activeSelf && Prop<bool>(p, "IsHostileFlight"));
                var laterPoint = later.transform.position;
                yield return new WaitForSeconds(.10f);
                Assert.That(frozen.gameObject.activeSelf, Is.True);
                Assert.That(frozen.transform.position, Is.EqualTo(point));
                Assert.That(later.transform.position, Is.Not.EqualTo(laterPoint), "Shots launched after activation keep moving.");
                Call(run, "SetPaused", true);
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That(frozen.gameObject.activeSelf, Is.True);
                Assert.That(frozen.transform.position, Is.EqualTo(point));
                Call(run, "SetPaused", false);
                yield return Until(() => !frozen.gameObject.activeSelf);
            }
            finally
            {
                UnityEngine.Object.Destroy(owner);
            }
        }

        [UnityTest]
        public IEnumerator MemoryLossKeepsReplacementAndUseMarkerOncePerRoomThroughContinue()
        {
            yield return Open(RoomKind.Treasure);
            Equip("memory_loss");
            int full = Charges;
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False);
            Assert.That(Charges, Is.EqualTo(full));

            FloorRoom treasure = Enter(Prop<FloorLayout>(floor, "Layout").Rooms.First(r => r.Kind == RoomKind.Treasure));
            var catalogPickup = GameType("Childhood.CatalogPickup");
            Component old = Room.GetComponentInChildren(catalogPickup);
            Assert.That(old, Is.Not.Null);
            string originalId = Prop<string>(old, "ItemId");
            var position = old.transform.position;
            Component activeOffer = ActivePickup();
            string activeOfferId = Prop<string>(Prop<object>(activeOffer, "Definition"), "Id");
            int offerCharges = Prop<int>(activeOffer, "Charges");
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.True);
            Assert.That(Charges, Is.EqualTo(full - Prop<int>(Definition("memory_loss"), "UseCost")));
            var replacement = Room.GetComponentInChildren(catalogPickup);
            string replacementId = Prop<string>(replacement, "ItemId");
            Assert.That(replacementId, Is.Not.EqualTo(originalId));
            Assert.That(replacement.transform.position, Is.EqualTo(position));

            Call(run, "ReturnToMenu");
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
            var button = GameObject.Find("Continue run button")?.GetComponent<Button>();
            Assert.That(button?.interactable, Is.True);
            button.onClick.Invoke();
            yield return Until(() => SceneManager.GetActiveScene().name == "Childhood");
            yield return null;
            Bind();
            Assert.That(Prop<FloorRoom>(floor, "Current").Id, Is.EqualTo(treasure.Id));
            Assert.That(Prop<string>(Room.GetComponentInChildren(catalogPickup), "ItemId"), Is.EqualTo(replacementId));
            activeOffer = ActivePickup();
            Assert.That(Prop<string>(Prop<object>(activeOffer, "Definition"), "Id"), Is.EqualTo(activeOfferId));
            Assert.That(Prop<int>(activeOffer, "Charges"), Is.EqualTo(offerCharges));
            int restoredCharges = Charges;
            Assert.That(restoredCharges, Is.EqualTo(full - Prop<int>(Definition("memory_loss"), "UseCost")));
            Equip("memory_loss", full); // Verify the once-per-room gate independently of remaining charges.
            Assert.That(Call(run, "TryActivateEquippedItem"), Is.False);
            Assert.That(Charges, Is.EqualTo(full));
        }

        private IEnumerator Open(RoomKind kind = RoomKind.Combat)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            int seed = Enumerable.Range(1, 200).First(i => FloorGenerator.Generate(cfg, i,
                t => ChildhoodBossUnlocks.None.Allows(t)).Rooms.Any(r => r.Kind == kind));
            SessionState.SetInt(ChildhoodBossPool.PreviewOverrideKey, (int)ChildhoodBossUnlocks.None);
            SessionState.SetInt(SeedKey, seed);
            UnityEditor.SessionState.SetInt(FamilyPortrait.Floors.FloorModifierRules.PreviewOverrideKey, 0);
            UnityEditor.SessionState.SetBool(FamilyPortrait.Floors.RoomFormatPlan.PreviewLegacyKey, true);
            SessionState.SetBool(HasSeed, true);
            yield return SceneManager.LoadSceneAsync("Childhood");
            yield return Until(() => File.Exists(SlotPath));
            Bind();
        }

        private void Bind()
        {
            run = (Component)UnityEngine.Object.FindFirstObjectByType(GameType("Childhood.Stage02Run"));
            floor = Prop<Component>(run, "Floor");
            player = Prop<Component>(run, "Player");
        }

        private FloorRoom FirstCombat() => Prop<FloorLayout>(floor, "Layout").Rooms
            .Where(r => r.Kind == RoomKind.Combat).OrderBy(r => r.Depth).ThenBy(r => r.Id).First();

        private FloorRoom Enter(FloorRoom target)
        {
            var layout = Prop<FloorLayout>(floor, "Layout");
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => layout.TryGetNeighbor(target, s, out FloorRoom room) && room.Kind != RoomKind.Secret);
            Call(floor, "Enter", target, FloorGrid.Opposite(side));
            return target;
        }

        private Component ActivePickup() => Room.GetComponentsInChildren<MonoBehaviour>()
            .First(x => x.GetType().Name == "ActiveItemPickup");

        private void AssertDrop(string id, int charges)
        {
            var offer = ActivePickup();
            Assert.That(Prop<string>(Prop<object>(offer, "Definition"), "Id"), Is.EqualTo(id));
            Assert.That(Prop<int>(offer, "Charges"), Is.EqualTo(charges));
            Assert.That(Prop<int>(offer, "Price"), Is.Zero);
        }

        private Slot ReadSlot() => JsonUtility.FromJson<Slot>(File.ReadAllText(SlotPath));
        private float Stat(string name) => Field<float>(Prop<object>(player, "Stats"), name);
        private static object Definition(string id) => Call(Catalog, "FindActive", id);

        private void Equip(string id, int? charges = null)
        {
            object item = Definition(id);
            Assert.That(item, Is.Not.Null);
            Call(player, "EquipActiveItem", item, charges ?? Prop<int>(item, "StartingCharges"));
        }

        private void Place(Vector3 position)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = new Vector3(position.x, player.transform.position.y, position.z);
            capsule.enabled = true;
            Physics.SyncTransforms();
        }

        private IEnumerator Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSecondsRealtime(.06f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.08f);
        }

        private static IEnumerator Until(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 12f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the real Childhood route.");
        }

        private static Type GameType(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Members).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
        private static object CallStatic(Type type, string name, params object[] args) =>
            type.GetMethod(name, Members).Invoke(null, args);
    }
}
#endif
