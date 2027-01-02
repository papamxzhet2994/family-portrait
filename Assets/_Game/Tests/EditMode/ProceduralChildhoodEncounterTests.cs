using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ProceduralChildhoodEncounterTests
    {
        private const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Planner = Type.GetType("FamilyPortrait.Floors.EnemyEncounter, Assembly-CSharp", true);
        private static readonly Type Enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);

        [TestCase(false, "Normal")]
        [TestCase(false, "Hard")]
        [TestCase(true, "Normal")]
        [TestCase(true, "Hard")]
        public void SeedSweepIsDeterministicVariedBudgetedAndRare(bool second, string mode)
        {
            var configuration = Configuration(second);
            var rules = configuration.ProceduralEncounters;
            var costs = rules.actors.ToDictionary(a => a.id, a => a.threat, StringComparer.Ordinal);
            var roster = FirstFloorPrefabs();
            var difficulty = Resources.Load("Difficulties/" + mode);
            Assert.That(difficulty, Is.Not.Null);
            var counts = new int[13];
            var signatures = new HashSet<string>();
            var topologies = new HashSet<string>();
            var formatRecipes = new HashSet<string>();
            var rosterRecipes = new HashSet<string>();
            var raidSeeds = new List<int>();
            int neighborPairs = 0, repeatedNeighbors = 0, total = 0, combatBudget = 0;
            for (int seed = -384; seed < 384; seed++)
            {
                var layout = FloorGenerator.Generate(configuration, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom r) => RoomFormatPlan.Size(formats[r.Id], r.Template.RoomSize);
                var legacy = Baseline(layout, configuration, roster, difficulty, Size, second, FloorModifier.None);
                var current = Generate(layout, configuration, legacy, difficulty, Size, second, FloorModifier.None);
                var repeat = Generate(layout, configuration, legacy, difficulty, Size, second, FloorModifier.None);
                topologies.Add(string.Join(";", layout.Rooms.Select(r => $"{r.Cell}:{r.Kind}")));
                formatRecipes.Add(string.Join(";", layout.Rooms.Select(r => $"{r.Template.Identifier}:{formats[r.Id]}")));
                var seen = new Dictionary<int, string>();
                int raids = 0;
                foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                {
                    var plan = current.GetValue(room.Id);
                    var other = repeat.GetValue(room.Id);
                    string[] actors = Names(plan, "Roster");
                    string[] variants = Names(plan, "Variants");
                    int size = actors.Length;
                    int firstWave = Field<int>(plan, "FirstWaveSize");
                    string style = Field<object>(plan, "Style").ToString();
                    float health = Field<float>(plan, "HealthScale");
                    int budget = Field<int>(plan, "Budget");
                    string where = $"{mode} floor {(second ? 2 : 1)} seed {seed}, room {room.Id}";
                    Assert.That(size, Is.InRange(1, 12), where);
                    Assert.That(variants, Has.Length.EqualTo(size), where);
                    Assert.That(Names(other, "Roster"), Is.EqualTo(actors), where);
                    Assert.That(Names(other, "Variants"), Is.EqualTo(variants), where);
                    Assert.That(Field<int>(other, "FirstWaveSize"), Is.EqualTo(firstWave), where);
                    Assert.That(Field<int>(other, "Budget"), Is.EqualTo(budget), where);
                    Assert.That(Field<object>(other, "Style").ToString(), Is.EqualTo(style), where);
                    // The linked twins and first-room tutorial use the unchanged authored/legacy costs.
                    int Cost(string id) => id == "Twins" ? 2 : costs[id];
                    int spent = actors.Sum(id => firstWave > 0 ? Mathf.CeilToInt(Cost(id) * health) : Cost(id));
                    spent += variants.Sum(v => v == "Elite" ? 2 : v == "None" ? 0 : 1);
                    Assert.That(spent, Is.LessThanOrEqualTo(budget), where);
                    if (room.Depth == 1)
                        Assert.That(Names(legacy.GetValue(room.Id), "Roster"), Is.EqualTo(actors), where);
                    if (firstWave > 0)
                    {
                        raids++;
                        Assert.That(size, Is.InRange(10, 12), where);
                        Assert.That(firstWave, Is.InRange(5, 6), where);
                        Assert.That(size - firstWave, Is.InRange(5, 6), where);
                        Assert.That(room.Depth, Is.GreaterThanOrEqualTo(rules.invasionDepth), where);
                        Vector2 dimensions = Size(room);
                        Assert.That(dimensions.x * dimensions.y, Is.GreaterThanOrEqualTo(rules.invasionArea), where);
                        Assert.That(Mathf.Min(dimensions.x, dimensions.y), Is.GreaterThanOrEqualTo(rules.invasionWidth), where);
                        Assert.That(room.Id, Is.Not.EqualTo(layout.Routes.DangerRoomId), where);
                        Assert.That(Field<object>(plan, "SpaceFallback"), Is.Not.Null);
                        Assert.That(style, Is.EqualTo("Waves"), where);
                        if (raidSeeds.Count < 8) raidSeeds.Add(seed);
                    }
                    else
                    {
                        Vector2 dimensions = Size(room);
                        if (dimensions.x * dimensions.y < rules.confinedArea ||
                            Mathf.Min(dimensions.x, dimensions.y) < rules.confinedWidth)
                            Assert.That(size, Is.LessThanOrEqualTo(rules.confinedCount), where);
                        Assert.That(actors.Count(a => a is "Hollow" or "Reflection" or "Mockery" or "Watcher"),
                            Is.LessThanOrEqualTo(rules.rangedLimit), where);
                    }
                    counts[size]++;
                    total++;
                    combatBudget += budget;
                    string signature = string.Join(",", actors.OrderBy(a => a, StringComparer.Ordinal));
                    signatures.Add(signature);
                    for (int side = 0; side < 4; side++)
                        if (layout.TryGetNeighbor(room, FloorGrid.Direction(side), out var neighbor) &&
                            seen.TryGetValue(neighbor.Id, out string previous))
                        {
                            neighborPairs++;
                            if (previous == signature) repeatedNeighbors++;
                        }
                    seen.Add(room.Id, signature);
                }
                Assert.That(raids, Is.LessThanOrEqualTo(1));
                rosterRecipes.Add(string.Join(";", seen.OrderBy(pair => pair.Key).Select(pair => pair.Value)));
            }

            Assert.That(topologies.Count, Is.GreaterThan(350));
            Assert.That(formatRecipes.Count, Is.GreaterThan(350));
            Assert.That(rosterRecipes.Count, Is.GreaterThan(200));
            Assert.That(signatures.Count, Is.GreaterThan(20));
            Assert.That(counts[1], Is.GreaterThan(total / 4));
            Assert.That(counts[3], Is.GreaterThan(total / 35));
            Assert.That(counts[5], Is.Positive);
            Assert.That(counts.Skip(10).Sum(), Is.InRange(1, total / 25));
            Assert.That(repeatedNeighbors, Is.LessThan(neighborPairs / 10));
            TestContext.WriteLine($"F{(second ? 2 : 1)} {mode}: {total} fights; sizes [{string.Join(",", counts)}]; " +
                $"{topologies.Count} layouts, {formatRecipes.Count} template/format recipes, {rosterRecipes.Count} roster recipes, " +
                $"{signatures.Count} compositions; {repeatedNeighbors}/{neighborPairs} adjacent repeats; " +
                $"mean budget {(float)combatBudget / total:F2}; raid example seeds {string.Join(",", raidSeeds)}.");
        }

        [Test]
        public void ZeroWeightsAndQuietModifierKeepDisabledActorsAndInvasionsOut()
        {
            var cfg = Object.Instantiate(Configuration(false));
            try
            {
                var rules = cfg.ProceduralEncounters;
                rules.invasionChance = 100;
                foreach (var actor in rules.actors)
                    if (actor.id != "Whisper") actor.weight = 0;
                var roster = FirstFloorPrefabs();
                var mode = Resources.Load("Difficulties/Normal");
                for (int seed = 0; seed < 64; seed++)
                {
                    var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.QuietDay, true);
                    Vector2 Size(FloorRoom r) => r.Template.RoomSize;
                    var baseline = Baseline(layout, cfg, roster, mode, Size, false, FloorModifier.QuietDay);
                    var plans = Generate(layout, cfg, baseline, mode, Size, false, FloorModifier.QuietDay);
                    foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                    {
                        var plan = plans.GetValue(room.Id);
                        Assert.That(Field<int>(plan, "FirstWaveSize"), Is.Zero);
                        Assert.That(Names(plan, "Roster"), Is.All.EqualTo("Whisper"));
                    }
                }
            }
            finally { Object.DestroyImmediate(cfg); }
        }

        [TestCase("Normal")]
        [TestCase("Hard")]
        public void MinorRosterAppearsOnlyInVersionTwoAndIsBudgetedOver384Seeds(string mode)
        {
            var cfg = Configuration(false);
            var rules = cfg.ProceduralEncounters;
            var costs = rules.actors.ToDictionary(a=>a.id,a=>a.threat,StringComparer.Ordinal);
            var minors = new HashSet<string>(rules.actors.Where(a=>a.sinceVersion==2).Select(a=>a.id));
            var encounters = minors.ToDictionary(x=>x,x=>new int[3]);
            Assert.That(minors,Is.EquivalentTo(new[] { "Mite", "Fly", "Dustling", "WindUp" }));
            var normal = Resources.Load("Difficulties/"+mode);
            var actors = FirstFloorPrefabs();
            var allowed = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var method = Planner.GetMethod("PlanProceduralWithVersion",Methods);
            int total=0, hordes=0;
            for(int seed=-192;seed<192;seed++)
            {
                var layout=FloorGenerator.Generate(cfg,seed,null,FloorModifier.None,true);
                var formats=RoomFormatPlan.Select(layout,RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room)=>RoomFormatPlan.Size(formats[room.Id],room.Template.RoomSize);
                var baseline=Baseline(layout,cfg,actors,normal,Size,false,FloorModifier.None);
                var args=new object[]{layout,baseline,cfg.Encounters,rules,FloorModifier.None,
                    (Func<FloorRoom,Vector2>)Size,normal,false,allowed,2};
                var plans=(Array)method.Invoke(null,args);
                var repeat=(Array)method.Invoke(null,args);
                args[9]=1;
                var old=(Array)method.Invoke(null,args);
                int raidCount=0;
                foreach(var room in layout.Rooms.Where(room=>room.Kind==RoomKind.Combat))
                {
                    var plan=plans.GetValue(room.Id);
                    string[] group=Names(plan,"Roster");
                    Assert.That(group,Is.EqualTo(Names(repeat.GetValue(room.Id),"Roster")));
                    Assert.That(Names(old.GetValue(room.Id),"Roster").Any(minors.Contains),Is.False);
                    bool invasion=Field<int>(plan,"FirstWaveSize")>0;
                    if(invasion)raidCount++;
                    if(room.Depth==1)Assert.That(group,Is.EqualTo(new[]{"Whisper"}));
                    var variants=Names(plan,"Variants");
                    float scale=Field<float>(plan,"HealthScale");
                    int cost=group.Sum(id=>Mathf.CeilToInt(costs[id]*scale))+
                        variants.Sum(v=>v=="Elite"?2:v=="None"?0:1);
                    Assert.That(cost,Is.LessThanOrEqualTo(Field<int>(plan,"Budget")));
                    foreach(var minor in group.Where(minors.Contains).Distinct())
                    {
                        encounters[minor][0]++;
                        if(group.Length==1)encounters[minor][1]++;
                        if(!invasion&&group.Distinct().Count()>1)encounters[minor][2]++;
                        if(!invasion)Assert.That(group.Count(x=>x==minor),
                            Is.LessThanOrEqualTo(rules.actors.Single(x=>x.id==minor).maxCopies));
                    }
                    total++;
                }
                Assert.That(raidCount,Is.LessThanOrEqualTo(1));
                hordes+=raidCount;
            }
            Assert.That(hordes,Is.InRange(1,total/50));
            foreach(var pair in encounters)
            {
                Assert.That(pair.Value,Is.All.Positive,pair.Key);
                TestContext.WriteLine($"{pair.Key}: {pair.Value[0]} rooms, {pair.Value[1]} solos, {pair.Value[2]} mixed groups.");
            }
            TestContext.WriteLine($"{total} first-floor fights; {hordes} planned invasions.");
        }

        [TestCase("Normal")]
        [TestCase("Hard")]
        public void VersionThreeAddsControlledMinorPacksOver384Seeds(string mode)
        {
            var cfg = Configuration(false);
            var rules = cfg.ProceduralEncounters;
            var costs = rules.actors.ToDictionary(a => a.id, a => a.threat);
            var actors = FirstFloorPrefabs();
            var difficulty = Resources.Load("Difficulties/" + mode);
            var available = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var method = Planner.GetMethod("PlanProceduralWithVersion", Methods);
            var packSeeds = new List<int>();
            var combinations = new HashSet<string>();
            int raids = 0, soloRooms = 0, total = 0;
            for (int seed = -192; seed < 192; seed++)
            {
                var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room) => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                var legacy = Baseline(layout, cfg, actors, difficulty, Size, false, FloorModifier.None);
                var args = new object[] { layout, legacy, cfg.Encounters, rules, FloorModifier.None,
                    (Func<FloorRoom, Vector2>)Size, difficulty, false, available, 3 };
                var plans = (Array)method.Invoke(null, args);
                var repeated = (Array)method.Invoke(null, args);
                args[9] = 2;
                var old = (Array)method.Invoke(null, args);
                int packs = 0;
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    string[] roster = Names(plan, "Roster");
                    total++;
                    if (roster.Length == 1) soloRooms++;
                    if (Field<int>(plan, "FirstWaveSize") != 0) raids++;
                    Assert.That(roster, Is.EqualTo(Names(repeated.GetValue(room.Id), "Roster")));
                    Assert.That(Field<bool>(old.GetValue(room.Id), "IsMinorPack"), Is.False);
                    bool pack = Field<bool>(plan, "IsMinorPack");
                    Assert.That(pack, Is.EqualTo(Field<bool>(repeated.GetValue(room.Id), "IsMinorPack")));
                    if (!pack) continue;
                    packs++;
                    Vector2 size = Size(room);
                    Assert.That(size.x * size.y, Is.GreaterThanOrEqualTo(rules.confinedArea));
                    Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(rules.confinedWidth));
                    Assert.That(room.Depth, Is.GreaterThan(1));
                    Assert.That(room.Id, Is.Not.EqualTo(layout.Routes.DangerRoomId));
                    Assert.That(Field<int>(plan, "FirstWaveSize"), Is.Zero);
                    Assert.That(roster.Length, Is.InRange(3, 4));
                    Assert.That(roster, Is.All.Matches<string>(x => x is "Mite" or "Fly" or "Dustling"));
                    Assert.That(roster.Sum(x => costs[x]), Is.LessThanOrEqualTo(Field<int>(plan, "Budget")));
                    Assert.That(Field<object>(plan, "SpaceFallback"), Is.Not.Null);
                    combinations.Add(string.Join(",", roster));
                }
                Assert.That(packs, Is.LessThanOrEqualTo(1));
                if (packs != 0) packSeeds.Add(seed);
            }
            Assert.That(packSeeds.Count, Is.InRange(192, 369));
            Assert.That(combinations.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(soloRooms, Is.GreaterThan(total / 4));
            Assert.That(raids, Is.InRange(1, total / 40));
            TestContext.WriteLine($"{mode}: {packSeeds.Count}/384 seeds with a planned pack; {combinations.Count} recipes; " +
                $"{soloRooms}/{total} solo rooms; {raids} invasions. Examples {string.Join(",", packSeeds.Where(s => s >= 0).Take(20))}.");
        }

        [TestCase("Normal")]
        [TestCase("Hard")]
        public void VersionFourRunsBudgetedSolosPairsAndMixedRoomsAcrossSeeds(string mode)
        {
            var cfg = Configuration(false);
            var rules = cfg.ProceduralEncounters;
            var costs = rules.actors.ToDictionary(a => a.id, a => a.threat);
            var names = new[] { "Tick", "Spitter", "Popper", "Splitter" };
            var counts = names.ToDictionary(x => x, _ => new int[3]);
            var difficulty = Resources.Load("Difficulties/" + mode);
            var actors = FirstFloorPrefabs();
            var allowed = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var method = Planner.GetMethod("PlanProceduralWithVersion", Methods);
            int total = 0, invasion = 0, solo = 0;
            for (int seed = -192; seed < 192; seed++)
            {
                var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room) => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                var legacy = Baseline(layout, cfg, actors, difficulty, Size, false, FloorModifier.None);
                var args = new object[] { layout, legacy, cfg.Encounters, rules, FloorModifier.None,
                    (Func<FloorRoom, Vector2>)Size, difficulty, false, allowed, 4 };
                var plans = (Array)method.Invoke(null, args);
                var again = (Array)method.Invoke(null, args);
                args[9] = 3;
                var old = (Array)method.Invoke(null, args);
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    string[] group = Names(plan, "Roster");
                    Assert.That(group, Is.EqualTo(Names(again.GetValue(room.Id), "Roster")));
                    Assert.That(Names(old.GetValue(room.Id), "Roster").Intersect(names), Is.Empty);
                    Assert.That(group, Does.Not.Contain("SplitterWhelp"));
                    float scale = Field<float>(plan, "HealthScale");
                    int cost = group.Sum(id => Mathf.CeilToInt(costs[id] * scale)) +
                        Names(plan, "Variants").Sum(v => v == "Elite" ? 2 : v == "None" ? 0 : 1);
                    Assert.That(cost, Is.LessThanOrEqualTo(Field<int>(plan, "Budget")));
                    bool raid = Field<int>(plan, "FirstWaveSize") > 0;
                    if (raid)
                    {
                        invasion++;
                        Assert.That(group.Intersect(names), Is.Empty);
                    }
                    else
                    {
                        Assert.That(group.Length + group.Count(v => v == "Splitter"), Is.LessThanOrEqualTo(5));
                        Assert.That(group.Count(v => v is "Tick" or "Spitter" or "Popper"), Is.LessThanOrEqualTo(2));
                    }
                    if (group.Length == 1) solo++;
                    foreach (string kind in group.Intersect(names))
                    {
                        Assert.That(room.Depth, Is.GreaterThan(1));
                        int category = group.Length == 1 ? 0 : group.All(v => v == kind) ? 1 : 2;
                        counts[kind][category]++;
                    }
                    total++;
                }
            }
            Assert.That(invasion, Is.InRange(1, total / 40));
            Assert.That(solo, Is.GreaterThan(total / 4));
            foreach (var pair in counts)
            {
                Assert.That(pair.Value, Is.All.Positive, pair.Key);
                TestContext.WriteLine($"{mode} {pair.Key}: {string.Join("/", pair.Value)} solo/pure/mixed rooms");
            }
            TestContext.WriteLine($"{mode}: {total} fights; {solo} solos; {invasion} invasions.");
        }

        [TestCase("Normal")]
        [TestCase("Hard")]
        public void RefreshedClassicRoomsMixRolesWithoutCrowdingAcross384Seeds(string mode)
        {
            var cfg = Configuration(false);
            var classic = new[] { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            var costs = cfg.ProceduralEncounters.actors.ToDictionary(a => a.id, a => a.threat);
            var coverage = classic.ToDictionary(x => x, _ => 0);
            var difficulty = Resources.Load("Difficulties/" + mode);
            var actors = FirstFloorPrefabs();
            var allowed = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var method = Planner.GetMethod("PlanProceduralWithVersion", Methods);
            int total = 0, solo = 0, mixed = 0, priorMixed = 0, changed = 0, raids = 0;
            var signatures = new HashSet<string>();
            for (int seed = -192; seed < 192; ++seed)
            {
                var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room) => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                var legacy = Baseline(layout, cfg, actors, difficulty, Size, false, FloorModifier.None);
                var args = new object[] { layout, legacy, cfg.Encounters, cfg.ProceduralEncounters,
                    FloorModifier.None, (Func<FloorRoom, Vector2>)Size, difficulty, false, allowed, 5 };
                var plans = (Array)method.Invoke(null, args);
                var repeat = (Array)method.Invoke(null, args);
                args[9] = 4;
                var earlier = (Array)method.Invoke(null, args);
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    string[] group = Names(plan, "Roster");
                    string[] old = Names(earlier.GetValue(room.Id), "Roster");
                    Assert.That(group, Is.EqualTo(Names(repeat.GetValue(room.Id), "Roster")));
                    Assert.That(Names(plan, "Variants"), Is.EqualTo(Names(repeat.GetValue(room.Id), "Variants")));
                    Assert.That(group, Does.Not.Contain("SplitterWhelp"));
                    if (room.Depth == 1)
                        Assert.That(group, Is.EqualTo(old), "The first-room introduction is preserved");
                    total++;
                    if (!group.SequenceEqual(old)) changed++;
                    if (Field<int>(plan, "FirstWaveSize") > 0) { raids++; continue; }
                    if (group.Length == 1) solo++;
                    Assert.That(group.Length + group.Count(a => a == "Splitter"), Is.LessThanOrEqualTo(5));
                    Assert.That(group.Count(a => a is "Watcher" or "Mockery" or "Spitter"), Is.LessThanOrEqualTo(1));
                    Assert.That(group.Count(a => a is "Toy" or "Mockery" or "Tantrum"), Is.LessThanOrEqualTo(1));
                    int cost = group.Sum(id => costs[id]) +
                        Names(plan, "Variants").Sum(v => v == "Elite" ? 2 : v == "None" ? 0 : 1);
                    Assert.That(cost, Is.LessThanOrEqualTo(Field<int>(plan, "Budget")));
                    if (old.Any(classic.Contains) && old.Any(a => !classic.Contains(a)))
                        priorMixed++;
                    if (!group.Any(classic.Contains) || !group.Any(a => !classic.Contains(a)))
                        continue;
                    mixed++;
                    signatures.Add(string.Join(",", group.OrderBy(x => x)));
                    foreach (string a in group.Intersect(classic))
                        coverage[a]++;
                }
            }
            Assert.That(changed, Is.GreaterThan(total / 8));
            Assert.That(solo, Is.GreaterThan(total / 4));
            Assert.That(raids, Is.InRange(1, total / 40));
            Assert.That(mixed, Is.GreaterThan(priorMixed));
            Assert.That(signatures.Count, Is.GreaterThan(25));
            Assert.That(coverage.Values, Is.All.GreaterThan(1));
            TestContext.WriteLine($"{mode}: {mixed}/{total} mixed old/new (recipe 4: {priorMixed}); " +
                $"{solo} solo, {raids} invasions, {signatures.Count} mixed compositions; " +
                string.Join(", ", coverage.Select(kv => $"{kv.Key}:{kv.Value}")));
        }

        [TestCase("Normal")]
        [TestCase("Hard")]
        public void BalancedFirstFloorAuditAcross256Seeds(string mode)
        {
            var cfg = Configuration(false);
            var rules = cfg.ProceduralEncounters;
            var costs = rules.actors.ToDictionary(a => a.id, a => a.balancedThreat);
            var seen = new HashSet<string>();
            var signatures = new HashSet<string>();
            var difficulty = Resources.Load("Difficulties/" + mode);
            var actors = FirstFloorPrefabs();
            var allowed = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var method = Planner.GetMethod("PlanProceduralWithVersion", Methods);
            int total = 0, early = 0, late = 0, earlyThreat = 0, lateThreat = 0, large = 0;
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room) => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                var legacy = Baseline(layout, cfg, actors, difficulty, Size, false, FloorModifier.None);
                var args = new object[] { layout, legacy, cfg.Encounters, rules, FloorModifier.None,
                    (Func<FloorRoom, Vector2>)Size, difficulty, false, allowed, 6 };
                var plans = (Array)method.Invoke(null, args);
                var repeat = (Array)method.Invoke(null, args);
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    var group = Names(plan, "Roster");
                    Assert.That(group, Is.EqualTo(Names(repeat.GetValue(room.Id), "Roster")));
                    var variants = Names(plan, "Variants");
                    Assert.That(variants, Is.EqualTo(Names(repeat.GetValue(room.Id), "Variants")));
                    if (room.Depth == 1)
                    {
                        Assert.That(group, Is.EqualTo(Names(legacy.GetValue(room.Id), "Roster")));
                        continue;
                    }
                    total++;
                    float scale = Field<float>(plan, "HealthScale");
                    int threat = group.Sum(id => Mathf.CeilToInt(costs[id] * scale)) +
                        variants.Sum(v => v == "Elite" ? 2 : v == "None" ? 0 : 1);
                    Assert.That(threat, Is.LessThanOrEqualTo(Field<int>(plan, "Budget")), $"Seed {seed}, room {room.Id}");
                    var bounds = Size(room);
                    bool restricted = bounds.x * bounds.y < rules.confinedArea ||
                        Mathf.Min(bounds.x, bounds.y) < rules.confinedWidth ||
                        room.Template.EnemySpawns.Length + 1 < 4;
                    if (Field<int>(plan, "FirstWaveSize") > 0)
                    {
                        Assert.That(restricted, Is.False);
                        Assert.That(group.Length, Is.InRange(10, 12));
                        large++;
                        continue;
                    }
                    seen.UnionWith(group);
                    signatures.Add(string.Join(",", group.OrderBy(x => x)));
                    Assert.That(group.Length, Is.LessThanOrEqualTo(Mathf.Clamp(room.Template.EnemySpawns.Length + 1, 2, 5)));
                    Assert.That(group.Length + group.Count(a => a == "Splitter"), Is.LessThanOrEqualTo(restricted ? 3 : 5));
                    Assert.That(group.Count(a => a is "Watcher" or "Mockery" or "Spitter"), Is.LessThanOrEqualTo(1));
                    if (room.Depth == 2 && room.Id != layout.Routes.DangerRoomId) { early++; earlyThreat += threat; }
                    if (room.Depth >= 4 && !restricted) { late++; lateThreat += threat; }
                }
            }
            Assert.That(seen, Is.EquivalentTo(costs.Keys));
            Assert.That(signatures.Count, Is.GreaterThan(30));
            Assert.That(large, Is.LessThan(total / 25));
            Assert.That(late, Is.GreaterThan(0));
            Assert.That(early, Is.GreaterThan(0));
            Assert.That((float)lateThreat / late, Is.GreaterThan((float)earlyThreat / early));
            TestContext.WriteLine($"{mode}: {total} fights; {seen.Count} kinds; {signatures.Count} compositions; {large} invasions. " +
                $"Average threat: {(float)earlyThreat / early:F2} at depth 2, {(float)lateThreat / late:F2} at depth 4+ (open rooms).");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TacticalRecipeAuditAcross200Seeds(bool second)
        {
            var cfg = Configuration(second);
            var rules = cfg.ProceduralEncounters;
            var actors = FirstFloorPrefabs();
            var allowed = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            var planner = Planner.GetMethod("PlanProceduralWithVersion", Methods);
            var threat = Planner.GetMethod("TacticalThreat", Methods);
            int Cost(string id) => (int)threat.Invoke(null, new[] { Enum.Parse(Enemy.GetNestedType("Archetype"), id) });
            var costs = new Dictionary<string, int>();
            foreach (var actor in rules.actors) costs[actor.id] = actor.tacticalThreat > 0 ? actor.tacticalThreat : Cost(actor.id);
            costs["Twins"] = 3;
            var counts = new int[2, 6];
            var budgets = new int[2, 24];
            var total = new int[2];
            var allSpent = new int[2];
            var priorSizes = new int[2,13];
            var loot = new[] { new Dictionary<string,int>(), new Dictionary<string,int>() };
            var distinct = new[] { new HashSet<string>(), new HashSet<string>() };
            for (int seed = -100; seed < 100; seed++)
            {
                var layout = FloorGenerator.Generate(cfg, seed, null, FloorModifier.None, true);
                var formats = RoomFormatPlan.Select(layout, RoomFormatPlan.CurrentVersion);
                Vector2 Size(FloorRoom room) => RoomFormatPlan.Size(formats[room.Id], room.Template.RoomSize);
                // Connectivity of the generated graph; physical clearance is covered by separate PlayMode tests.
                var visited = new HashSet<int> { 0 };
                var queue = new Queue<FloorRoom>();
                queue.Enqueue(layout.Rooms[0]);
                while (queue.Count > 0)
                {
                    var room = queue.Dequeue();
                    for (int side = 0; side < 4; side++)
                        if (layout.TryGetNeighbor(room, FloorGrid.Direction(side), out var next) && visited.Add(next.Id))
                            queue.Enqueue(next);
                }
                Assert.That(layout.Rooms.Where(room => room.Kind is RoomKind.Combat or RoomKind.Boss).All(room => visited.Contains(room.Id)), Is.True);
                for (int mode = 0; mode < 2; mode++)
                {
                    var difficulty = Resources.Load("Difficulties/" + (mode == 0 ? "Normal" : "Hard"));
                    var lootRoll = difficulty.GetType().GetMethod("RollClearReward", Fields);
                    var legacy = Baseline(layout, cfg, actors, difficulty, Size, second, FloorModifier.None);
                    object[] args = { layout, legacy, cfg.Encounters, rules, FloorModifier.None,
                        (Func<FloorRoom, Vector2>)Size, difficulty, second, allowed, 8 };
                    var plans = (Array)planner.Invoke(null, args);
                    var repeat = (Array)planner.Invoke(null, args);
                    var oldArgs = (object[])args.Clone();
                    oldArgs[oldArgs.Length-1] = second ? 7 : 6;
                    var prior = (Array)planner.Invoke(null,oldArgs);
                    foreach (var room in layout.Rooms.Where(r => r.Kind == RoomKind.Combat))
                    {
                        var plan = plans.GetValue(room.Id);
                        var group = Names(plan, "Roster");
                        var variants = Names(plan, "Variants");
                        var other = repeat.GetValue(room.Id);
                        int budget = Field<int>(plan, "Budget");
                        string where = $"F{(second ? 2 : 1)} mode {mode} seed {seed} room {room.Id}";
                        Assert.That(group, Is.EqualTo(Names(other, "Roster")), where);
                        Assert.That(variants, Is.EqualTo(Names(other, "Variants")), where);
                        Assert.That(budget, Is.EqualTo(Field<int>(other, "Budget")), where);
                        Assert.That(budget, Is.InRange(rules.tacticalMinBudget, rules.tacticalMaxBudget), where);
                        Assert.That(group.Length, Is.InRange(1, 5), where);
                        Assert.That(Field<int>(plan, "FirstWaveSize"), Is.Zero, where);
                        Assert.That(Field<float>(plan, "HealthScale"), Is.EqualTo(1f), where);
                        int spent = variants.Contains("Elite") ? 6 : group.Sum(x => costs[x]) + variants.Count(x=>x!="None");
                        Assert.That(spent, Is.LessThanOrEqualTo(budget), where);
                        Assert.That(group.Count(x => x is "Watcher" or "Mockery" or "Spitter" or "Hollow" or "Reflection" or "Viewfinder"), Is.LessThanOrEqualTo(1), where);
                        string drop = lootRoll.Invoke(difficulty, new object[] {
                            FloorRoutePlan.RollForRoom(layout.Seed, room.ContentSeed, 0x7DF512B3u) }).ToString();
                        loot[mode].TryGetValue(drop, out int seen);
                        loot[mode][drop] = seen + 1;
                        if (room.Depth == 1) continue; // Authored introduction.
                        priorSizes[mode, Names(prior.GetValue(room.Id),"Roster").Length]++;
                        counts[mode, group.Length]++;
                        budgets[mode, budget]++;
                        total[mode]++;
                        allSpent[mode] += spent;
                        distinct[mode].Add(string.Join(",", group.OrderBy(x => x)));
                    }
                }
            }
            for (int mode = 0; mode < 2; mode++)
            {
                Assert.That(distinct[mode].Count, Is.GreaterThan(15));
                Assert.That(counts[mode, 2] + counts[mode, 3] + counts[mode, 4] + counts[mode, 5], Is.GreaterThan(total[mode] / 2));
                TestContext.WriteLine($"F{(second ? 2 : 1)} {(mode == 0 ? "Normal" : "Hard")}: {total[mode]} non-tutorial fights, " +
                    $"{distinct[mode].Count} compositions; group sizes {string.Join(",", Enumerable.Range(1,5).Select(i => counts[mode,i]))}; " +
                    $"budget {string.Join(",", Enumerable.Range(rules.tacticalMinBudget,rules.tacticalMaxBudget-rules.tacticalMinBudget+1).Select(i => $"{i}:{budgets[mode,i]}"))}; " +
                    $"previous group sizes {string.Join(",", Enumerable.Range(1,12).Select(i=>priorSizes[mode,i]))}; " +
                    $"mean spent {(float)allSpent[mode]/total[mode]:F2}; seeded loot {string.Join(",", loot[mode].OrderBy(p=>p.Key).Select(p=>$"{p.Key}:{p.Value}"))}.");
                int lootTotal = loot[mode].Values.Sum();
                float healing = (float)(loot[mode].GetValueOrDefault("HalfHeart") + loot[mode].GetValueOrDefault("Heart")) / lootTotal;
                Assert.That(healing, Is.InRange(mode == 0 ? .07f : .03f, mode == 0 ? .15f : .10f));
            }
            Assert.That((float)allSpent[1]/total[1], Is.GreaterThan((float)allSpent[0]/total[0]));
        }

        [Test]
        public void TacticalEconomyTableMatchesConfiguredOddsExactly()
        {
            foreach (string mode in new[] { "Normal", "Hard" })
            {
                var difficulty = Resources.Load("Difficulties/" + mode);
                var roll = difficulty.GetType().GetMethod("RollClearReward", Fields);
                var counts = Enumerable.Range(0,100).Select(i => roll.Invoke(difficulty, new object[] {(uint)i}).ToString())
                    .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
                var expected = mode == "Normal" ? new[] {52,37,8,3} : new[] {65,29,5,1};
                Assert.That(new[] {counts["None"],counts["Coin"],counts["HalfHeart"],counts["Heart"]}, Is.EqualTo(expected));
            }
        }

        private static FloorConfiguration Configuration(bool second) => second
            ? Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor")
            : AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");

        private static Array FirstFloorPrefabs()
        {
            var kinds = new[] { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
            var roster = Array.CreateInstance(Enemy, kinds.Length);
            for (int i = 0; i < kinds.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Game/Prefabs/Characters/Stage02/" + kinds[i] + ".prefab");
                roster.SetValue(prefab.GetComponent(Enemy), i);
            }
            return roster;
        }

        private static Array Baseline(FloorLayout floor, FloorConfiguration cfg, Array roster, Object difficulty,
            Func<FloorRoom, Vector2> size, bool second, FloorModifier modifier) =>
            (Array)Planner.GetMethod(second ? "PlanSecondFloorWithEnvironment" : "PlanFloorForGeometry", Methods)
                .Invoke(null, second ? new object[] { floor, cfg.Encounters, modifier, 0, size, difficulty, true } :
                    new object[] { floor, roster, cfg.Encounters, modifier, 0, size, difficulty });

        private static Array Generate(FloorLayout floor, FloorConfiguration cfg, Array baseline, Object difficulty,
            Func<FloorRoom, Vector2> size, bool second, FloorModifier modifier)
        {
            var available = Expression.Lambda(Expression.Constant(true),
                Expression.Parameter(Enemy.GetNestedType("Archetype"), "actor")).Compile();
            return (Array)Planner.GetMethod("PlanProcedural", Methods).Invoke(null,
                new object[] { floor, baseline, cfg.Encounters, cfg.ProceduralEncounters, modifier, size, difficulty, second, available });
        }

        private static T Field<T>(object target, string field) => (T)target.GetType().GetField(field, Fields).GetValue(target);
        private static string[] Names(object target, string field) =>
            Field<Array>(target, field).Cast<object>().Select(item => item.ToString()).ToArray();
    }
}
