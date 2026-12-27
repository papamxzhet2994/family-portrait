#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        [UnityTest]
        public IEnumerator PsycheCleanFightFreeGiftReturnsAndPersists() => PlayPsycheRoom(false, false);

        [UnityTest]
        public IEnumerator PsycheHitMaxHealthMutationPersistsThroughContinue() => PlayPsycheRoom(true, false);

        [UnityTest]
        public IEnumerator PsycheSecondFloorCoinOfferChecksFundsAndPersists() => PlayPsycheRoom(true, true);

        [UnityTest]
        public IEnumerator PsycheSecondFloorCleanFightProtectionPersists() => PlayPsycheRoom(false, true);

        [UnityTest]
        public IEnumerator PsycheLastCoinOfferKeepsItsPriceAndRespectsFalseHope() => PlayPsycheRoom(true, false, true);

        private IEnumerator PlayPsycheRoom(bool hurt, bool second, bool checkCollection = false)
        {
            int seed = 40;
            if (second)
            {
                var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
                seed = Enumerable.Range(1, 400).First(i =>
                {
                    var secondLayout = PreviewSecondFloor(config, i);
                    var plan = PsycheRoomPlan.Find(secondLayout);
                    return plan != null && PsycheRoomPlan.IsPsyche(plan.Resolve(hurt)) && plan.Site.Exits == RoomExits.South;
                });
            }
            yield return StartRun(RoomKind.Combat, fixedSeed: seed, modern: true);
            if (second) yield return AdvanceToSecondFloor();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            var layout = Prop<FloorLayout>(floor, "Layout");
            var branch = PsycheRoomPlan.Find(layout);
            Assert.That(branch, Is.Not.Null, $"Seed {seed} should have a suitable leaf");
            var expected = hurt ? ChildhoodIISpecialRoomKind.Breakdown : ChildhoodIISpecialRoomKind.Consolation;
            Assert.That(branch.Resolve(hurt), Is.EqualTo(expected));
            Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.Null);
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => layout.TryGetNeighbor(branch.Host, s, out var r) && r != branch.Site && r.Kind != RoomKind.Secret);
            Call(floor, "Enter", branch.Host, FloorGrid.Opposite(side));
            var host = Prop<Component>(run, "CurrentRoom");
            Assert.That(Prop<object>(host, "State").ToString(), Is.EqualTo("Active"));
            if (hurt)
                Assert.That(Call(Health, "ApplyDamage", 1f, Vector3.zero, null), Is.True);
            var enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            yield return WaitUntil(() =>
            {
                if (Prop<object>(host, "State").ToString() == "Cleared")
                    return true;
                foreach (Component actor in host.GetComponentsInChildren(enemy))
                    if (Prop<Component>(actor, "EnemyHealth") is Component hp && !Prop<bool>(hp, "IsDead"))
                        Call(hp, "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
                return false;
            }, 30f);
            Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.SameAs(branch.Site));
            Assert.That(Call(floor, "SpecialKind", branch.Site), Is.EqualTo(expected));
            Assert.That(Call(floor, "IsVisible", branch.Site), Is.True);
            string label = ChildhoodIISpecialRoomPlan.Title(expected);
            var map = (Component)UnityEngine.Object.FindFirstObjectByType(
                Type.GetType("FamilyPortrait.Childhood.FloorMapGraphic, Assembly-CSharp", true));
            Call(map, "ToggleSize");
            var legend = (Text)map.GetType().GetField("psycheKey", Members).GetValue(map);
            Assert.That(legend.gameObject.activeSelf && legend.text.Contains(label), Is.True);
            yield return new WaitForSeconds(.85f);
            Assert.That(ReadSlot().psyche, Is.EqualTo(hurt ? 3 : 2));
            Call(map, "ToggleSize");

            // Move to the real opening. Its hinge and the ordinary traversal gate must still work.
            yield return CrossPsycheDoor(branch.Site);
            Assert.That(Prop<ChildhoodIISpecialRoomKind>(floor, "CurrentSpecialRoom"), Is.EqualTo(expected));
            Assert.That(Prop<string>(Prop<Component>(run, "CurrentRoom"), "Title"), Is.EqualTo(label));
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.True);
            if (checkCollection)
            {
                yield return CheckPsycheCollection(branch);
                yield break;
            }
            var max = Prop<float>(Health, "Max");
            var coins = Prop<int>(player, "Coins");
            PutAtChoice(false);
            string first = Prop<string>(floor, "NearbySpecialRoomAction");
            Assert.That(first, Does.Contain(hurt ? "−1 макс. ОЗ" : "Взять «"));
            string firstId = Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId");
            PutAtChoice(true);
            string other = Prop<string>(floor, "NearbySpecialRoomAction");
            Assert.That(other, Does.Contain(hurt ? "−4 мон." : "Взять «"));
            string secondId = Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId");
            Assert.That(secondId, Is.Not.EqualTo(firstId));
            if (hurt && coins < 4)
            {
                yield return Tap();
                Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(other));
                Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(coins));
                Assert.That(Prop<float>(Health, "Max"), Is.EqualTo(max));
                Assert.That(Call(player, "OwnsItem", secondId), Is.False);
            }

            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            if (!second)
            {
                yield return ContinueThroughMainMenu();
                yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
                Assert.That(Current.Id, Is.EqualTo(branch.Site.Id));
            }
            PutAtChoice(false);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(first));
            PutAtChoice(true);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(other));
            if (second && hurt && coins < 4)
                Call(player, "AddCoins", 4 - coins);
            coins = Prop<int>(player, "Coins");
            bool takeRight = second == hurt;
            PutAtChoice(takeRight);
            string picked = takeRight ? secondId : firstId;
            yield return Tap();
            var purchased = ReadSlot().player;
            Assert.That(purchased.itemIds, Does.Contain(picked));
            Assert.That(purchased.itemIds, Does.Not.Contain(takeRight ? firstId : secondId));
            Assert.That(purchased.coins, Is.EqualTo(coins - (hurt && second ? 4 : 0)));
            if (hurt)
                Assert.That(purchased.maxHealth, Is.EqualTo(max - (second ? 0f : 1f)));
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            CallToggleAndCheckLegend();
            yield return ContinueThroughMainMenu();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(Current.Id, Is.EqualTo(branch.Site.Id));
            Assert.That(Prop<ChildhoodIISpecialRoomKind>(floor, "CurrentSpecialRoom"), Is.EqualTo(expected));
            Assert.That(Prop<float>(Health, "Max"), Is.EqualTo(purchased.maxHealth));
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(purchased.coins));
            Assert.That(Call(player, "OwnsItem", picked), Is.True);
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            PutAtChoice(!takeRight);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.Null);
            yield return Tap();
            CollectionAssert.AreEqual(purchased.itemIds, ReadSlot().player.itemIds);
            if (hurt && !second)
            {
                yield return AdvanceToSecondFloor();
                Assert.That(ReadSlot().player.maxHealth, Is.EqualTo(purchased.maxHealth));
                Assert.That(Call(player, "OwnsItem", picked), Is.True);
                Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.Null);
            }
            Debug.Log($"Psyche run seed={seed} II={second} {expected} {branch.Site.Exits} {firstId}/{secondId} -> {picked}");
        }

        private IEnumerator CheckPsycheCollection(PsycheRoomPlan branch)
        {
            string[] coins = { "nervous_system", "overdrive", "screaming_inside" };
            string last = coins.First(id => FloorModifierRules.IsMasked(branch.Site.ContentSeed, id));
            foreach (var id in new[] { "broken_jaw", "fuzz", "mute", "damaged_eardrum" }.Concat(coins))
                if (id != last)
                    Assert.That(Call(player, "TryClaimSpecialPassive", id, null, 0, 0), Is.True, id);
            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            PutAtChoice(false);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.Null);
            PutAtChoice(true);
            Assert.That(Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId"), Is.EqualTo(last));
            var modifiers = floor.GetType().GetProperty("ActiveModifiers", Members);
            var active = Prop<FloorModifier>(floor, "ActiveModifiers");
            modifiers.SetValue(floor, active | FloorModifier.FalseHope);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo("Неизвестный предмет · −4 мон."));
            Assert.That(Prop<Component>(floor, "NearbyPsycheItem"), Is.Null);
            modifiers.SetValue(floor, active);
            Assert.That(Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId"), Is.EqualTo(last));
            Assert.That(Call(player, "TryClaimSpecialPassive", last, null, 0, 0), Is.True);
            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            Assert.That(Prop<bool>(floor, "PsycheChoiceMade"), Is.False);
        }

        private static void CallToggleAndCheckLegend()
        {
            var map = (Component)UnityEngine.Object.FindFirstObjectByType(
                Type.GetType("FamilyPortrait.Childhood.FloorMapGraphic, Assembly-CSharp", true));
            Call(map, "ToggleSize");
            var legend = (Text)map.GetType().GetField("psycheKey", Members).GetValue(map);
            Assert.That(legend.text, Does.Contain("выбор сделан"));
            Call(map, "ToggleSize");
        }

        private IEnumerator AdvanceToSecondFloor()
        {
            Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            yield return WaitUntil(() => File.Exists(SlotPath) && ReadSlot().floorId == "childhood-ii", 25f);
            Bind();
        }

        private object CurrentInstance() =>
            ((Array)floor.GetType().GetField("instances", Members).GetValue(floor)).GetValue(Current.Id);

        private void PutAtChoice(bool other)
        {
            var room = CurrentInstance();
            var point = (Vector3?)room.GetType().GetField(other ? "SpecialOfferPoint" : "SpecialActionPoint", Members)
                .GetValue(room);
            Assert.That(point, Is.Not.Null);
            var root = (GameObject)room.GetType().GetField("Root", Members).GetValue(room);
            Place(root.transform.TransformPoint(point.Value));
        }

        private IEnumerator CrossPsycheDoor(FloorRoom destination)
        {
            yield return new WaitForSeconds(.84f);
            var instance = CurrentInstance();
            var root = (GameObject)instance.GetType().GetField("Root", Members).GetValue(instance);
            var visual = root.GetComponentsInChildren<MonoBehaviour>().Single(c => c.GetType().Name == "PsycheDoor");
            Assert.That(visual.GetComponentsInChildren<Collider>(), Is.Empty);
            var opening = visual.transform.parent;
            var layout = Prop<FloorLayout>(floor, "Layout");
            Assert.That(layout.TryGetNeighbor(Current, (RoomExits)Enum.Parse(typeof(RoomExits), opening.name),
                out var neighbor) && neighbor.Id == destination.Id, Is.True);
            Place(opening.TransformPoint(new Vector3(0, 0, -.38f)));
            yield return WaitUntil(() => Current.Id == destination.Id && !Prop<bool>(run, "CrossingDoor"));
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
        }
    }
}
#endif
