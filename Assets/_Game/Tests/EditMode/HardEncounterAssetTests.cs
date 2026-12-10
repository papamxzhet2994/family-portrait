using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class HardEncounterAssetTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void ProfilesMatchTheirPersistedRevisionAndNormalCurseGeneration()
        {
            var normal = Load("Normal");
            var hard = Load("Hard");
            Assert.That(Get<int>(normal, "Revision"), Is.Zero);
            Assert.That(Get<int>(hard, "Revision"), Is.EqualTo(1));
            Assert.That(Get<int>(normal, "CurseChance"), Is.EqualTo(48));
            Assert.That(Get<int>(hard, "CurseChance"), Is.EqualTo(74));
            int normalCurses = 0, hardCurses = 0;
            for (int seed = -128; seed < 128; seed++)
            {
                var old = FloorModifierRules.ForSeed(seed);
                var next = FloorModifierRules.ForSeed(seed, Get<int>(hard, "CurseChance"));
                Assert.That(FloorModifierRules.ForSeed(seed, Get<int>(normal, "CurseChance")), Is.EqualTo(old));
                Assert.That(FloorModifierRules.IsValid(next), Is.True);
                if (FloorModifierRules.ActiveCurse(old) != FloorModifier.None)
                {
                    Assert.That(FloorModifierRules.ActiveCurse(next), Is.EqualTo(FloorModifierRules.ActiveCurse(old)));
                    normalCurses++;
                }
                if (FloorModifierRules.ActiveCurse(next) != FloorModifier.None)
                    hardCurses++;
            }
            Assert.That(hardCurses - normalCurses, Is.GreaterThan(35));
        }

        [Test]
        public void BothModesReachTheBossWithoutPaidConditionalOrSecretEdges()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            Assert.That(config, Is.Not.Null);
            foreach (string mode in new[] { "Normal", "Hard" })
            {
                int chance = Get<int>(Load(mode), "CurseChance");
                for (int seed = -32; seed < 32; seed++)
                {
                    var floor = FloorGenerator.Generate(config, seed, null, FloorModifierRules.ForSeed(seed, chance), true);
                    var reachable = new HashSet<int>();
                    var queue = new Queue<FloorRoom>();
                    queue.Enqueue(floor.Rooms.Single(room => room.Kind == RoomKind.Start));
                    while (queue.TryDequeue(out var room))
                    {
                        if (!reachable.Add(room.Id))
                            continue;
                        for (int i = 0; i < 4; i++)
                            if (floor.TryGetNeighbor(room, FloorGrid.Direction(i), out var next) &&
                                next.Kind != RoomKind.Secret && next.Id != floor.Routes.GatedRoomId &&
                                next.Id != floor.Routes.ConditionalRoomId && next.Id != floor.Routes.PostBossRoomId &&
                                floor.Routes.SecretShortcut?.Includes(room.Id, next.Id) != true)
                                queue.Enqueue(next);
                    }
                    Assert.That(reachable.Contains(floor.Rooms.Single(room => room.Kind == RoomKind.Boss).Id),
                        Is.True, $"{mode}: seed {seed}");
                }
            }
        }

        [Test]
        public void HardChangesLaterPlansAndEliteFrequencyWithoutChangingFirstTrainingFight()
        {
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            Assert.That(config, Is.Not.Null);
            var stageEnemy = RuntimeType("Enemies.Stage02Enemy");
            // Match the six serialized CHILDHOOD I slots. The shared enum also contains
            // CHILDHOOD II-only entries whose prefabs are not in the Stage02 folder.
            var archetypeType = stageEnemy.GetNestedType("Archetype");
            string[] archetypes = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            var roster = Array.CreateInstance(stageEnemy, archetypes.Length);
            for (int i = 0; i < archetypes.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/_Game/Prefabs/Characters/Stage02/{archetypes[i]}.prefab");
                Assert.That(prefab, Is.Not.Null, archetypes[i]);
                var enemy = prefab.GetComponentInChildren(stageEnemy, true);
                Assert.That(enemy, Is.Not.Null, archetypes[i]);
                roster.SetValue(enemy, Convert.ToInt32(Enum.Parse(archetypeType, archetypes[i])));
            }
            var plan = RuntimeType("Floors.EnemyEncounter").GetMethod("PlanFloorForGeometry", PrivateStatic, null,
                new[] { typeof(FloorLayout), stageEnemy.MakeArrayType(), typeof(EncounterTuning),
                    typeof(FloorModifier), typeof(int), typeof(Func<FloorRoom, Vector2>),
                    RuntimeType("Difficulty.DifficultyDefinition") }, null);
            Assert.That(plan, Is.Not.Null);
            var normal = Load("Normal");
            var hard = Load("Hard");
            int normalElites = 0, hardElites = 0, normalMixed = 0, hardMixed = 0, different = 0, checkedRooms = 0;
            for (int seed = -128; seed < 128; seed++)
            {
                var floor = FloorGenerator.Generate(config, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(floor, RoomFormatPlan.CurrentVersion);
                Func<FloorRoom, Vector2> geometry = room => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                Array Run(object profile) => (Array)plan.Invoke(null,
                    new object[] { floor, roster, config.Encounters, FloorModifier.None, 0, geometry, profile });
                var baseline = Run(null);
                var regular = Run(normal);
                var tougher = Run(hard);
                foreach (var room in floor.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var reference = baseline.GetValue(room.Id);
                    var a = regular.GetValue(room.Id);
                    var b = tougher.GetValue(room.Id);
                    Assert.That(Key(a), Is.EqualTo(Key(reference)), $"Normal planner drift at {seed}/{room.Id}");
                    CheckPlan(a, config.Encounters);
                    CheckPlan(b, config.Encounters);
                    if (room.Depth == 1)
                    {
                        Assert.That(Key(a), Is.EqualTo(Key(b)), $"Training drift at seed {seed}");
                        continue;
                    }
                    checkedRooms++;
                    if (Key(a) != Key(b)) different++;
                    if (Field(a, "Style").ToString() == "Elite") normalElites++;
                    if (Field(b, "Style").ToString() == "Elite") hardElites++;
                    if (Mixed(a)) normalMixed++;
                    if (Mixed(b)) hardMixed++;
                }
            }
            Assert.That(different, Is.GreaterThan(checkedRooms / 8));
            Assert.That(hardElites, Is.GreaterThan(normalElites));
            Assert.That(hardMixed, Is.GreaterThan(normalMixed));
        }

        private static bool Mixed(object plan)
        {
            var enemies = ((Array)Field(plan, "Roster")).Cast<object>().Select(enemy => enemy.ToString()).ToArray();
            int ranged = enemies.Count(enemy => enemy is "Watcher" or "Mockery");
            return ranged > 0 && ranged < enemies.Length;
        }

        private static void CheckPlan(object plan, EncounterTuning tuning)
        {
            Assert.That(plan, Is.Not.Null);
            var enemies = ((Array)Field(plan, "Roster")).Cast<object>().ToArray();
            var variants = ((Array)Field(plan, "Variants")).Cast<object>().ToArray();
            int cost = enemies.Sum(enemy => tuning.Cost(Convert.ToInt32(enemy))) +
                variants.Sum(variant => variant.ToString() == "None" ? 0 : variant.ToString() == "Elite" ? 2 : 1);
            Assert.That(enemies.Length, Is.GreaterThan(0));
            Assert.That(variants.Length, Is.EqualTo(enemies.Length));
            Assert.That(cost, Is.LessThanOrEqualTo((int)Field(plan, "Budget")));
        }

        private static string Key(object plan) =>
            $"{Field(plan, "Style")}:{Field(plan, "Budget")}:" +
            string.Join(",", ((Array)Field(plan, "Roster")).Cast<object>()) + ":" +
            string.Join(",", ((Array)Field(plan, "Variants")).Cast<object>());

        private static UnityEngine.Object Load(string id)
        {
            var asset = Resources.Load("Difficulties/" + id, RuntimeType("Difficulty.DifficultyDefinition"));
            Assert.That(asset, Is.Not.Null, id);
            return asset;
        }

        private static Type RuntimeType(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static T Get<T>(object source, string member) => (T)source.GetType().GetProperty(member).GetValue(source);
        private static object Field(object source, string member) => source.GetType().GetField(member, Fields).GetValue(source);
    }
}
