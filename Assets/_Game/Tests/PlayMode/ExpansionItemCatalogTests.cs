#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionItemCatalogTests
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;

        private static readonly string[] Passives =
        {
            "sound_collapse", "screaming_mirror", "broken_frequency", "nervous_system", "dead_channel",
            "inner_demons", "pressure_point", "damaged_eardrum", "aftershock", "uncontrolled_anger", "deep_breath"
        };
        private static readonly string[] SecondFloorOnly =
            { "sound_collapse", "screaming_mirror", "inner_demons", "uncontrolled_anger", "memory_loss" };

        [Test]
        public void ExpandedPassiveDefinitionsCloneIntoOrdinaryVisibleRewardsAndAppearInTheArchive()
        {
            var catalog = Catalog();
            var items = ((IEnumerable)Call(catalog, "Entries")).Cast<Component>()
                .Where(item => item != null && Passives.Contains(Read<string>(item, "ItemId"))).ToArray();
            Assert.That(items.Select(item => Read<string>(item, "ItemId")), Is.EquivalentTo(Passives));
            var art = GameType("Childhood.ExpansionItemArt");
            var album = GameType("Progression.ProfileAlbumEntries");
            var archiveItems = ((IEnumerable)album.GetMethod("Items", Members).Invoke(null, null)).Cast<object>();
            string[] archiveIds = archiveItems.Select(item => (string)item.GetType().GetField("Id", Members).GetValue(item)).ToArray();
            Assert.That(archiveIds.Intersect(Passives.Append("dead_pixels").Append("memory_loss")).Count(), Is.EqualTo(13));
            var stage = new GameObject("Reward test");
            var textures = new HashSet<Texture2D>();
            var cues = new HashSet<AudioClip>();
            var meshes = new HashSet<Mesh>();
            try
            {
                foreach (var item in items)
                {
                    string id = Read<string>(item, "ItemId");
                    var reward = Object.Instantiate(item, stage.transform, false);
                    Assert.That(reward.gameObject.activeInHierarchy, Is.True, id);
                    Assert.That(Read<string>(reward, "ItemName"), Is.Not.Empty, id);
                    Assert.That(Read<string>(reward, "Effect"), Is.Not.Empty, id);
                    var icon = Read<Sprite>(reward, "Icon");
                    var sound = (AudioClip)art.GetMethod("Cue", Members).Invoke(null, new object[] { id });
                    var figure = reward.GetComponentsInChildren<MeshFilter>().FirstOrDefault();
                    Assert.That(icon != null && textures.Add(icon.texture), Is.True, id);
                    Assert.That(sound != null && sound.length > .1f && cues.Add(sound), Is.True, id);
                    Assert.That(figure != null && figure.sharedMesh != null && meshes.Add(figure.sharedMesh),
                        Is.True, id);
                }
            }
            finally
            {
                Object.DestroyImmediate(stage);
            }
        }

        [Test]
        public void RunProgressUnlocksNewRewardsWithoutAlteringTheLegacyActivePool()
        {
            var catalog = Catalog();
            var expansion = GameType("Childhood.ExpansionItemCatalog");
            var pickPassive = expansion.GetMethod("Pick", Members);
            var activeSource = Enum.Parse(GameType("Childhood.ActiveItemSource"), "Treasure");
            var excluded = new HashSet<string>();
            var earlyRares = new HashSet<string>();
            var tierOne = new HashSet<string>();
            var tierTwo = new HashSet<string>();
            for (int seed = -128; seed < 128; seed++)
            {
                var legacy = Call(catalog, "PickActive", seed, seed * 31, activeSource, excluded);
                var tierOneActive = Call(catalog, "PickActiveExpansion", seed, seed * 31, activeSource, excluded, 1);
                var tierTwoActive = Call(catalog, "PickActiveExpansion", seed, seed * 31, activeSource, excluded, 2);
                Assert.That(Read<string>(legacy, "Id"), Is.Not.EqualTo("dead_pixels").And.Not.EqualTo("memory_loss"));
                tierOne.Add(Read<string>(tierOneActive, "Id"));
                tierTwo.Add(Read<string>(tierTwoActive, "Id"));
                foreach (bool rare in new[] { false, true })
                {
                    var first = pickPassive.Invoke(null, new object[] { seed, seed * 31, 1, rare, true, null });
                    var second = pickPassive.Invoke(null, new object[] { seed, seed * 31, 2, rare, true, null });
                    string id = Read<string>(first, "ItemId");
                    tierOne.Add(id);
                    if (rare)
                        earlyRares.Add(id);
                    else
                        Assert.That(id, Is.Not.EqualTo("nervous_system").And.Not.EqualTo("aftershock").And.Not.EqualTo("deep_breath"));
                    Assert.That(Call(catalog, "IsRarePassive", second), Is.EqualTo(rare));
                    tierTwo.Add(Read<string>(second, "ItemId"));
                    Assert.That(second, Is.SameAs(pickPassive.Invoke(null,
                        new object[] { seed, seed * 31, 2, rare, true, null })));
                }
            }
            Assert.That(earlyRares, Is.EquivalentTo(new[] { "nervous_system", "aftershock", "deep_breath" }));
            Assert.That(tierOne.Intersect(SecondFloorOnly), Is.Empty);
            Assert.That(tierOne.Contains("dead_pixels"), Is.True);
            Assert.That(Passives.All(tierTwo.Contains) && SecondFloorOnly.All(tierTwo.Contains), Is.True);
        }

        [TestCase("cassette-rewind", 3, 1)]
        [TestCase("broken-megaphone", 4, 1)]
        [TestCase("emergency-battery", 5, 2)]
        public void ShopPricesReflectUsesFromFullCharge(string id, int price, int uses)
        {
            var definition = Call(Catalog(), "FindActive", id);
            Assert.That(Read<int>(definition, "Price"), Is.EqualTo(price));
            Assert.That(Read<int>(definition, "StartingCharges") / Read<int>(definition, "UseCost"), Is.EqualTo(uses));
        }

        [Test]
        public void CommonRollCannotLeakALegacyRareWhenPreviewingWithoutHero()
        {
            var catalog = Catalog();
            foreach (bool treasure in new[] { false, true })
            for (int seed = 0; seed < 256; seed++)
            {
                var item = Call(catalog, "PickAvailableCommon", seed, seed * 31, treasure, null);
                Assert.That(item, Is.Not.Null);
                Assert.That(Call(catalog, "IsRarePassive", item), Is.False);
            }
        }

        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static Object Catalog() => Resources.Load("ChildhoodRewards/ItemRewardCatalog", GameType("Childhood.ItemRewardCatalog"));
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
        private static T Read<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
    }
}
#endif
