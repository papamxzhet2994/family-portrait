using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIISpecialEconomyPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject fixture;

        [TearDown]
        public void DestroyFixture()
        {
            if (fixture != null)
                UnityEngine.Object.DestroyImmediate(fixture);
        }

        [Test]
        public void PassiveExchangeRecalculatesMaximumAndDamageAndRestoresNewLoadout()
        {
            Component player = Player();
            float baseMax = Hp(player, "Max");
            float baseDamage = Stat(player, "Damage");
            Assert.That(Call(player, "EquipItem", "last_cookie"), Is.True);
            Assert.That(Hp(player, "Max"), Is.EqualTo(baseMax + 1f));
            Assert.That(Call(player, "EquipItem", "delay"), Is.True);
            Assert.That(Trade(player, "mute", "last_cookie"), Is.True);
            Assert.That(Hp(player, "Max"), Is.EqualTo(baseMax));
            Assert.That(Hp(player, "Current"), Is.EqualTo(baseMax));
            Assert.That(Stat(player, "Damage"), Is.GreaterThan(baseDamage));
            Assert.That(Call(player, "OwnsItem", "last_cookie"), Is.False);
            Assert.That(Call(player, "OwnsItem", "mute"), Is.True);
            Assert.That(Call(player, "OwnsItem", "delay"), Is.True);

            object saved = Call(player, "CaptureCheckpoint");
            Component next = Player();
            Assert.That(Call(next, "CanRestoreCheckpoint", saved), Is.True);
            Call(next, "RestoreCheckpoint", saved);
            Assert.That(Call(next, "OwnsItem", "last_cookie"), Is.False);
            Assert.That(Call(next, "OwnsItem", "mute"), Is.True);
            Assert.That(Stat(next, "Damage"), Is.EqualTo(Stat(player, "Damage")));
            Assert.That(Hp(next, "Current"), Is.EqualTo(baseMax));
        }

        [Test]
        public void InvalidTradesDoNotChangeCoinsOrItemsAndCollectorPriceSurvivesRestore()
        {
            Component player = Player();
            Call(player, "AddCoins", 2);
            Assert.That(Trade(player, "feedback", coins: 3), Is.False);
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(2));
            Call(player, "AddCoins", 3);
            Assert.That(Trade(player, "unknown", coins: 3), Is.False);
            Assert.That(Call(player, "EquipItem", "sister_gift"), Is.True);
            Assert.That(Trade(player, "feedback", "sister_gift"), Is.False);
            Assert.That(Call(player, "OwnsItem", "sister_gift"), Is.True);
            Assert.That(Call(player, "EquipItem", "broken_microphone"), Is.True);
            Assert.That(Trade(player, "feedback", "broken_microphone"), Is.False);
            Assert.That(Call(player, "OwnsItem", "feedback"), Is.False);
            Call(player, "SetRoomBattle", true);
            Assert.That(Trade(player, "feedback", coins: 3), Is.False);
            Call(player, "SetRoomBattle", false);
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(5));

            Assert.That(Trade(player, "feedback", coins: 3), Is.True);
            Assert.That(Trade(player, "feedback", coins: 1), Is.False);
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(2));
            object saved = Call(player, "CaptureCheckpoint");
            Component next = Player();
            Assert.That(Call(next, "CanRestoreCheckpoint", saved), Is.True);
            Call(next, "RestoreCheckpoint", saved);
            Assert.That(Prop<int>(next, "Coins"), Is.EqualTo(2));
            Assert.That(Call(next, "OwnsItem", "feedback"), Is.True);
            Assert.That(Call(next, "OwnsItem", "sister_gift"), Is.True);
        }

        [Test]
        public void BargainLeavesOneMaximumHealthAndSacrificeSurvivesRestore()
        {
            Component player = Player();
            string[] rewards = { "tinnitus", "perfect_child", "independence", "not_good_enough", "empty_chair" };
            foreach (string reward in rewards)
                Assert.That(Trade(player, reward, health: 1), Is.True);
            Assert.That(Hp(player, "Max"), Is.EqualTo(1f));
            Assert.That(Hp(player, "Current"), Is.EqualTo(1f));
            Assert.That(Trade(player, "screaming_inside", health: 1), Is.False);
            Assert.That(Call(player, "OwnsItem", "screaming_inside"), Is.False);

            object saved = Call(player, "CaptureCheckpoint");
            Component next = Player();
            Assert.That(Call(next, "CanRestoreCheckpoint", saved), Is.True);
            Call(next, "RestoreCheckpoint", saved);
            Assert.That(Hp(next, "Max"), Is.EqualTo(1f));
            Assert.That(Hp(next, "Current"), Is.EqualTo(1f));
            Assert.That(Call(next, "OwnsItem", "empty_chair"), Is.True);
        }

        [Test]
        public void QuietHealIsNeverWastedAtFullHealthAndNeverExceedsOnePoint()
        {
            Component player = Player();
            object hp = Prop<object>(player, "Health");
            Assert.That(Call(player, "RecoverInQuietRoom", 1f), Is.EqualTo(0f));
            Assert.That(Call(hp, "TrySpendHealth", 1.5f, 1f), Is.True);
            Call(player, "SetRoomBattle", true);
            Assert.That(Call(player, "RecoverInQuietRoom", 1f), Is.EqualTo(0f));
            Call(player, "SetRoomBattle", false);
            Assert.That(Call(player, "RecoverInQuietRoom", 999f), Is.EqualTo(1f));
            Assert.That(Call(player, "RecoverInQuietRoom", 1f), Is.EqualTo(.5f));
            Assert.That(Call(player, "RecoverInQuietRoom", 1f), Is.EqualTo(0f));
        }

        [Test]
        public void ExistingRarityPoolRecognizesBothAssetAndClonedPickup()
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", Game("Childhood.ItemRewardCatalog"));
            Assert.That(catalog, Is.Not.Null);
            var rare = (Component)Call(catalog, "BaseRareOffer", 0);
            Assert.That(rare, Is.Not.Null);
            var copy = UnityEngine.Object.Instantiate(rare);
            try
            {
                Assert.That(Call(catalog, "IsRarePassive", rare), Is.True);
                Assert.That(Call(catalog, "IsRarePassive", copy), Is.True);
                Assert.That(Call(catalog, "IsRarePassive", catalog.GetType().GetField("lastCookie", Members)
                    .GetValue(catalog)), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy.gameObject);
            }
        }

        private Component Player()
        {
            if (fixture == null)
                fixture = new GameObject("Childhood II economy test");
            var child = new GameObject("Adam test");
            child.transform.SetParent(fixture.transform, false);
            var player = child.AddComponent(Game("Combat.PlayerCombat"));
            ((Behaviour)child.GetComponent(Game("Characters.GameplayHeroMotor"))).enabled = false;
            return player;
        }

        private static bool Trade(Component player, string reward, string relinquished = null, int coins = 0, int health = 0) =>
            (bool)Call(player, "TryClaimSpecialPassive", reward, relinquished, coins, health);
        private static float Hp(object player, string name) => Prop<float>(Prop<object>(player, "Health"), name);
        private static float Stat(object player, string name) =>
            (float)Prop<object>(player, "Stats").GetType().GetField(name, Members)
                .GetValue(Prop<object>(player, "Stats"));
        private static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
    }
}
