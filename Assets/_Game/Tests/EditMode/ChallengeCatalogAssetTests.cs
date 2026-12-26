using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChallengeCatalogAssetTests
    {
        private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;

        private static readonly string[] StockIds =
        {
            "dead-silence", "glass-child", "noise-pollution", "imaginary-friends", "perfect-child",
            "empty-pockets", "family-pressure", "broken-headphones", "against-the-clock", "happy-birthday"
        };

        [Test]
        public void ResourceCatalogRegistersAllStockTrialsAndOnlyKnownUnlocks()
        {
            var definitions = ReadCatalog();
            Assert.That(definitions.Keys, Does.Contain("dead-silence"));
            foreach (string id in StockIds)
                Assert.That(definitions.ContainsKey(id), Is.True, id);
            Assert.That(definitions.Values.Select(d => Read<string>(d, "RewardTitle")).Distinct().Count(),
                Is.EqualTo(definitions.Count), "First victories must grant distinct collection rewards.");

            foreach (string id in definitions.Keys)
            {
                string next = id;
                var chain = new HashSet<string>();
                while (!string.IsNullOrEmpty(next))
                {
                    Assert.That(chain.Add(next), Is.True, "Cyclic unlock: " + id);
                    Assert.That(definitions.ContainsKey(next), Is.True, "Missing prerequisite: " + next);
                    next = Read<string>(definitions[next], "PrerequisiteId");
                }
            }

            var dead = definitions["dead-silence"];
            Assert.That(Read<bool>(dead, "SuppressScream"), Is.True);
            Assert.That(Read<int>(dead, "CompanionCount"), Is.GreaterThan(0));
            Assert.That(Read<int>(definitions["imaginary-friends"], "CompanionCount"), Is.GreaterThan(1));
            Assert.That(Read<float>(definitions["glass-child"], "MaximumHealth"), Is.EqualTo(1f));
            Assert.That(Read<bool>(definitions["perfect-child"], "NoHit"), Is.True);
            Assert.That(Read<float>(definitions["against-the-clock"], "TimeLimitSeconds"), Is.GreaterThan(0f));
            var empty = definitions["empty-pockets"];
            Assert.That(Read<bool>(empty, "NoCoinEarnings"), Is.True);
            Assert.That(Read<bool>(empty, "NoShops"), Is.True);
            Assert.That(Invoke<bool>(empty, "AllowsRoom", "exchange"), Is.False);
        }

        [Test]
        public void ChallengeArtRefreshPreservesAllowedArchetypesOrderAndBaseCombatTuning()
        {
            var enemyType = RuntimeType("Enemies.Stage02Enemy");
            var refresh = RuntimeType("Floors.FloorSession").GetMethod("RefreshChallengeArt",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(refresh, Is.Not.Null);
            string[] names = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            var old = names.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/_Game/Prefabs/Characters/Stage02/{name}.prefab").GetComponent(enemyType)).ToArray();
            var modern = names.Select(name => Resources.Load<GameObject>(
                $"ChildhoodIClassic/{name}").GetComponent(enemyType)).ToArray();

            // Validate every nonempty subset in reverse order, including restricted trials.
            for (int mask = 1; mask < (1 << names.Length); mask++)
            {
                var indices = Enumerable.Range(0, names.Length).Reverse().Where(i => (mask & (1 << i)) != 0).ToArray();
                var permitted = Array.CreateInstance(enemyType, indices.Length);
                for (int i = 0; i < indices.Length; i++)
                    permitted.SetValue(old[indices[i]], i);
                var actual = (Array)refresh.Invoke(null, new object[] { permitted });
                Assert.That(actual.Cast<Component>(), Is.EqualTo(indices.Select(i => modern[i])), "Allowed mask " + mask);
            }

            // The challenge uses the same legacy rules, not the campaign's revised combat tuning.
            string[] profile = { "health", "move", "reach", "warning", "dash", "attack", "recovery",
                "damage", "knockback", "shotSpeed", "impactRadius", "staggerThreshold", "staggerInterval", "releaseDelay" };
            for (int i = 0; i < names.Length; i++)
            {
                var before = new SerializedObject(old[i]);
                var after = new SerializedObject(modern[i]);
                Assert.That(after.FindProperty("overrideTuning").boolValue, Is.EqualTo(before.FindProperty("overrideTuning").boolValue));
                foreach (string field in profile)
                    Assert.That(after.FindProperty("tuning." + field).floatValue,
                        Is.EqualTo(before.FindProperty("tuning." + field).floatValue), names[i] + "/" + field);
                var oldBody = old[i].GetComponent<CharacterController>();
                var newBody = modern[i].GetComponent<CharacterController>();
                Assert.That(newBody.radius, Is.EqualTo(oldBody.radius), names[i]);
                Assert.That(newBody.height, Is.EqualTo(oldBody.height), names[i]);
                Assert.That(newBody.center, Is.EqualTo(oldBody.center), names[i]);
            }
        }

        [Test]
        public void EveryTrialHasRequiredRoomTemplateCoverageAndKnownStartingLoadouts()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var itemCatalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog");
            Assert.That(config, Is.Not.Null);
            Assert.That(itemCatalog, Is.Not.Null);
            var findActive = itemCatalog.GetType().GetMethod("FindActive", BindingFlags.Instance | BindingFlags.NonPublic);
            var loadout = RuntimeType("Combat.RunItemLoadout");
            var tryEquip = loadout.GetMethod("TryEquip", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(findActive, Is.Not.Null);
            Assert.That(tryEquip, Is.Not.Null);

            foreach (var pair in ReadCatalog())
            {
                var definition = pair.Value;
                var working = config.Templates.Where(template =>
                    Invoke<bool>(definition, "AllowsRoom", template.Identifier)).ToArray();
                Assert.That(working.Any(template => template.Supports(RoomKind.Start, RoomExits.West)), Is.True, pair.Key);
                Assert.That(working.Any(template => template.Supports(RoomKind.Combat, RoomExits.All)), Is.True, pair.Key);
                Assert.That(working.Any(template => template.Supports(RoomKind.Treasure, RoomExits.All)), Is.True, pair.Key);
                Assert.That(working.Any(template => template.Supports(RoomKind.Boss, RoomExits.All) &&
                    Invoke<bool>(definition, "AllowsBoss", template.Identifier)), Is.True, pair.Key);

                for (int seed = -16; seed <= 16; seed++)
                {
                    var items = Invoke<string[]>(definition, "StartingItemsForSeed", seed);
                    Assert.That(items.Distinct().Count(), Is.EqualTo(items.Length));
                    foreach (string item in items)
                        Assert.That(tryEquip.Invoke(Activator.CreateInstance(loadout, nonPublic: true),
                            new object[] { item }), Is.EqualTo(true), $"{pair.Key}: {item}");

                    string active = Invoke<string>(definition, "StartingActiveItemForSeed", seed);
                    if (!string.IsNullOrEmpty(active))
                        Assert.That(findActive.Invoke(itemCatalog, new object[] { active }), Is.Not.Null,
                            $"{pair.Key}: {active}");
                }
            }
        }

        [Test]
        public void StockTrialsKeepAnUngatedRouteToAnAllowedBoss()
        {
            var normal = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            Assert.That(normal, Is.Not.Null);
            foreach (var trial in ReadCatalog())
            {
                object definition = trial.Value;
                bool noCoins = Read<bool>(definition, "NoCoinEarnings");
                bool noShops = Read<bool>(definition, "NoShops");
                var config = normal.WithChallengeRules(
                    template => Invoke<bool>(definition, "AllowsRoom", template.Identifier), noShops, noCoins);
                try
                {
                    for (int seed = -16; seed <= 16; seed++)
                    {
                        var layout = FloorGenerator.Generate(config, seed,
                            template => Invoke<bool>(definition, "AllowsBoss", template.Identifier),
                            Invoke<FloorModifier>(definition, "ModifiersForSeed", seed), true);
                        Assert.That(layout.Rooms.All(room => Invoke<bool>(definition, "AllowsRoom", room.Template.Identifier)),
                            Is.True, trial.Key);
                        Assert.That(!noShops || layout.Rooms.All(room => room.Kind != RoomKind.Shop), Is.True);
                        Assert.That(!noCoins || layout.Routes.GatedRoomId < 0, Is.True);

                        var seen = new HashSet<int>();
                        var queue = new Queue<FloorRoom>();
                        queue.Enqueue(layout.Rooms.Single(room => room.Kind == RoomKind.Start));
                        while (queue.TryDequeue(out var room))
                        {
                            if (!seen.Add(room.Id))
                                continue;
                            for (int side = 0; side < 4; side++)
                                if (layout.TryGetNeighbor(room, FloorGrid.Direction(side), out var next) &&
                                    next.Kind != RoomKind.Secret && next.Id != layout.Routes.GatedRoomId &&
                                    next.Id != layout.Routes.ConditionalRoomId && next.Id != layout.Routes.PostBossRoomId &&
                                    layout.Routes.SecretShortcut?.Includes(room.Id, next.Id) != true)
                                    queue.Enqueue(next);
                        }
                        var boss = layout.Rooms.Single(room => room.Kind == RoomKind.Boss);
                        Assert.That(seen.Contains(boss.Id), Is.True, $"{trial.Key}: seed {seed}");
                        Assert.That(Invoke<bool>(definition, "AllowsBoss", boss.Template.Identifier), Is.True);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(config);
                }
            }
        }

        [Test]
        public void BirthdayLoadoutAndModifiersVaryButReproduceWithoutIncompatibleInputs()
        {
            object birthday = ReadCatalog()["happy-birthday"];
            var observed = new HashSet<string>();
            var modifiers = new HashSet<FloorModifier>();
            for (int seed = -32; seed <= 32; seed++)
            {
                var first = Invoke<string[]>(birthday, "StartingItemsForSeed", seed);
                Assert.That(first.Length, Is.EqualTo(4));
                Assert.That(first.Distinct().Count(), Is.EqualTo(first.Length));
                Assert.That(Invoke<string[]>(birthday, "StartingItemsForSeed", seed), Is.EqualTo(first));
                observed.Add(string.Join(",", first));
                FloorModifier flags = Invoke<FloorModifier>(birthday, "ModifiersForSeed", seed);
                Assert.That(FloorModifierRules.IsValid(flags), Is.True);
                Assert.That((flags & FloorModifier.StrangeBirthday) != 0, Is.True);
                Assert.That(FloorModifierRules.ActiveCurse(flags), Is.Not.EqualTo(FloorModifier.None));
                Assert.That(Invoke<FloorModifier>(birthday, "ModifiersForSeed", seed), Is.EqualTo(flags));
                modifiers.Add(flags);
            }
            Assert.That(observed.Count, Is.GreaterThan(20));
            Assert.That(modifiers.Count, Is.GreaterThan(1));
        }

        private static Dictionary<string, object> ReadCatalog()
        {
            var values = (IEnumerable)RuntimeType("Challenges.ChallengeCatalog")
                .GetProperty("All", PublicStatic).GetValue(null);
            return values.Cast<object>().ToDictionary(value => Read<string>(value, "Id"), StringComparer.Ordinal);
        }

        private static Type RuntimeType(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static T Read<T>(object source, string member) =>
            (T)source.GetType().GetProperty(member, PublicInstance).GetValue(source);
        private static T Invoke<T>(object source, string member, object value) =>
            (T)source.GetType().GetMethod(member, PublicInstance).Invoke(source, new[] { value });
    }
}
