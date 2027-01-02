using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class BuildRecipeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static Type Game(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Call(object instance, string method, params object[] args) =>
            instance.GetType().GetMethod(method, Members).Invoke(instance, args);
        private static object Field(object instance, string name) => instance.GetType().GetField(name, Members).GetValue(instance);
        private static object Prop(object instance, string name) => instance.GetType().GetProperty(name, Members).GetValue(instance);
        private static UnityEngine.Object Catalog() => AssetDatabase.LoadAssetAtPath(
            "Assets/_Game/Resources/ChildhoodRewards/ItemRewardCatalog.asset", Game("Childhood.ItemRewardCatalog"));
        private static object[] Rules(object catalog) => ((IEnumerable)Prop(catalog,"BuildRules")).Cast<object>().ToArray();
        private static string Id(object rule) => (string)Field(rule, "id");
        private static object Pool(int index) => Enum.ToObject(Game("Childhood.BuildPool"), index);

        [Test]
        public void AllExistingItemsHaveUniqueMetadataAndSeparateSourceWeights()
        {
            var catalog = Catalog();
            Assert.That(catalog, Is.Not.Null);
            var rules = Rules(catalog);
            Assert.That(rules.Length, Is.EqualTo(53));
            Assert.That(rules.Select(Id).Distinct().Count(), Is.EqualTo(53));
            Assert.That(rules.Select(r => (int)Field(r,"quality")).Distinct(), Is.EquivalentTo(new[] {0,1,2,3,4}));
            var active = rules.Where(r => (Convert.ToInt32(Field(r,"roles")) & 2) != 0).ToArray();
            Assert.That(active.Length, Is.EqualTo(10));
            foreach(var r in rules)
            {
                var weights = (int[])Field(r,"weights");
                Assert.That(weights.Length, Is.EqualTo(8), Id(r));
                Assert.That(weights.All(w => w >= 0), Is.True, Id(r));
                if (active.Contains(r))
                    Assert.That(Call(catalog,"FindActive",Id(r)), Is.Not.Null, Id(r));
                else
                    Assert.That(Game("Combat.RunItemLoadout").GetMethod("IsKnownPassive",Members).Invoke(null,new object[]{Id(r)}),Is.True,Id(r));
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void TwoHundredSeedsHaveDeterministicWeightedDiverseUniqueOffers(int tier)
        {
            var catalog = Catalog();
            var rules = Rules(catalog).ToDictionary(Id);
            var bySource = new HashSet<string>[8];
            int[] qualityCounts = new int[5];
            for(int i=0;i<8;i++) bySource[i] = new HashSet<string>();
            for(int seed=1;seed<=200;seed++)
            {
                var excluded = new HashSet<string>(StringComparer.Ordinal);
                for(int pool=0;pool<8;pool++)
                {
                    bool active = pool == 2;
                    bool? rare = active ? null : (seed % 5 == 0 || pool == 3 || pool == 6);
                    object[] args = {seed, seed * 31 + pool, (uint)(0x531002u + pool), Pool(pool), rare, tier, excluded, active, null, false};
                    string id=(string)Call(catalog,"PickBuildId",args);
                    Assert.That(id,Is.Not.Null,$"seed {seed}, tier {tier}, source {pool}");
                    Assert.That(Call(catalog,"PickBuildId",args),Is.EqualTo(id),"Same seed and inventory must replay exactly.");
                    Assert.That(((int[])Field(rules[id],"weights"))[pool],Is.GreaterThan(0));
                    Assert.That(excluded.Add(id),Is.True,"No repeated slot or owned item.");
                    bySource[pool].Add(id);
                    qualityCounts[(int)Field(rules[id],"quality")]++;
                    if (tier==1) Assert.That(new[]{"sound_collapse","screaming_mirror","inner_demons","uncontrolled_anger","memory_loss"}.Contains(id),Is.False);
                }
            }
            Assert.That(bySource.All(source=>source.Count >= 5),Is.True);
            Assert.That(qualityCounts[4],Is.LessThan(qualityCounts[2]));
            Assert.That(qualityCounts[4],Is.LessThan(qualityCounts[3]));
            Debug.Log($"Recipe tier {tier}: 200 seeds / 1600 draws; Q0-Q4 {string.Join(",",qualityCounts)}; distinct per pool {string.Join(",",bySource.Select(s=>s.Count))}");
        }

        [Test]
        public void EveryPassiveHasOrderIndependentStatsAndWeakItemsReallyCostPower()
        {
            var catalog=Catalog();
            var ids=Rules(catalog).Where(r=>(Convert.ToInt32(Field(r,"roles"))&2)==0).Select(Id).ToArray();
            var type=Game("Combat.RunItemLoadout");
            var contextType=Game("Combat.RunItemContext");
            var context=Activator.CreateInstance(contextType, Members, null, new object[]{true,true,true,0,4},null);
            var basis=Game("Combat.PlayerStats").GetProperty("TacticalDefaults",Members).GetValue(null);
            var temporary=Activator.CreateInstance(Game("Combat.StatModifiers"));
            foreach(var pair in new Dictionary<string,float>{{"DamageRatio",.15f},{"FireRateRatio",.12f},{"AddedRange",1.2f},{"RadiusRatio",.12f}})
                temporary.GetType().GetField(pair.Key,Members).SetValue(temporary,pair.Value);
            object Make(IEnumerable<string> items,bool configured)
            {
                var loadout=Activator.CreateInstance(type, true);
                if(configured)Call(loadout,"Configure",catalog);
                foreach(var id in items)Assert.That(Call(loadout,"TryEquip",id),Is.True,id);
                return loadout;
            }
            object Resolve(object loadout) => Call(loadout,"Resolve",basis,temporary,context);
            void Equivalent(object x,object y)
            {
                foreach(var field in x.GetType().GetFields())
                    Assert.That(Convert.ToSingle(field.GetValue(x)),Is.EqualTo(Convert.ToSingle(field.GetValue(y))).Within(.0001f),field.Name);
            }
            // A real stock Adam has no low-health, flawless, or solo-item effects.
            var neutral=Activator.CreateInstance(contextType);
            object Stock(bool configured)=>Call(Make(Array.Empty<string>(),configured),"Resolve",basis,temporary,neutral);
            Equivalent(Stock(false),Stock(true));
            var positional=Resolve(Make(new[]{"feedback","delay","octaver"},true));
            var configuredStock=Resolve(Make(Array.Empty<string>(),true));
            Assert.That(Field(positional,"Damage"),Is.EqualTo(Field(configuredStock,"Damage")));
            Assert.That(Field(positional,"FireRate"),Is.EqualTo(Field(configuredStock,"FireRate")));
            foreach(var id in ids)
            {
                var value=Resolve(Make(new[]{id},true));
                foreach(var field in value.GetType().GetFields())Assert.That(float.IsNaN(Convert.ToSingle(field.GetValue(value))),Is.False,id);
            }
            float Dps(object value)=>Convert.ToSingle(Field(value,"Damage"))*Convert.ToSingle(Field(value,"FireRate"));
            var stock=Resolve(Make(Array.Empty<string>(),true));
            foreach(var id in new[]{"unsent_message","unstable_frequency","tinnitus","broken_jaw"})
                Assert.That(Dps(Resolve(Make(new[]{id},true))),Is.LessThan(Dps(stock)),id);
            var early=new[]{"broken_microphone","silenced","distortion","family_portrait"};
            Assert.That(Dps(Resolve(Make(early,true))),Is.LessThan(Dps(Resolve(Make(early,false)))*.75f));
            var first=Make(ids,true);
            var reversed=Make(ids.Reverse(),true);
            Equivalent(Resolve(first),Resolve(reversed));
            Assert.That(Dps(Resolve(first)),Is.LessThan(Dps(Resolve(Make(ids,false)))));
            string[] saved=(string[])Call(first,"ItemIds");
            var restored=Make(saved,true);
            Equivalent(Resolve(first),Resolve(restored));
            Assert.That(Call(restored,"TryEquip",saved[0]),Is.False);
            Equivalent(Resolve(first),Resolve(restored));
        }


        [TestCase(1,"Assets/_Game/Settings/Childhood I Floor.asset")]
        [TestCase(2,"Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodII/ChildhoodIIFloor.asset")]
        public void ActualRoomContentSeedsChooseStableShopPassivesAndTreasureItems(int tier,string path)
        {
            var catalog=Catalog();
            var config=AssetDatabase.LoadAssetAtPath<FamilyPortrait.Floors.FloorConfiguration>(path);
            var shopIds=new HashSet<string>();
            var treasureIds=new HashSet<string>();
            int checkedSlots=0;
            for(int seed=1;seed<=200;seed++)
            {
                var layout=FamilyPortrait.Floors.FloorGenerator.Generate(config,seed);
                var excluded=new HashSet<string>(StringComparer.Ordinal);
                foreach(var room in layout.Rooms.OrderBy(r=>r.Id))
                {
                    bool shop=room.Kind==FamilyPortrait.Floors.RoomKind.Shop;
                    if(!shop&&room.Kind!=FamilyPortrait.Floors.RoomKind.Treasure)continue;
                    object[] args={layout.Seed,room.ContentSeed,shop?0x5A09B117u:0x419A0F63u,Pool(shop?2:0),false,
                        tier,excluded,false,null,false};
                    string id=(string)Call(catalog,"PickBuildId",args);
                    Assert.That(id,Is.Not.Null);
                    Assert.That(Call(catalog,"PickBuildId",args),Is.EqualTo(id));
                    Assert.That(excluded.Add(id),Is.True);
                    (shop?shopIds:treasureIds).Add(id);
                    checkedSlots++;
                }
            }
            Assert.That(checkedSlots,Is.GreaterThanOrEqualTo(200));
            Assert.That(shopIds.Count,Is.GreaterThan(8));
            Assert.That(treasureIds.Count,Is.GreaterThan(8));
            Debug.Log($"Native floor layouts tier {tier}: 200 seeds, {checkedSlots} distinct per-floor slots, shop {shopIds.Count} different items / treasure {treasureIds.Count}.");
        }
        [Test]
        public void AttackTraitsCombineAndDisappearWhenTheItemIsTraded()
        {
            var catalog=Catalog();
            var loadout=Activator.CreateInstance(Game("Combat.RunItemLoadout"),true);
            object Trait(int flag)=>Enum.ToObject(Game("Childhood.BuildAttackTrait"), flag);
            foreach(var id in new[]{"broken_glasses","broken_speaker","screaming_inside"})Assert.That(Call(loadout,"TryEquip",id),Is.True);
            foreach(int flag in new[]{1,2,4})Assert.That(Call(loadout,"HasTrait",catalog,Trait(flag)),Is.True);
            Assert.That(Call(loadout,"TryExchangePassive","broken_glasses","old_backpack"),Is.True);
            Assert.That(Call(loadout,"HasTrait",catalog,Trait(1)),Is.False);
            Assert.That(Call(loadout,"HasTrait",catalog,Trait(2)),Is.True);
            Call(loadout,"ClearForCheckpoint");
            Assert.That(Call(loadout,"HasTrait",catalog,Trait(4)),Is.False);
        }
    }
}
