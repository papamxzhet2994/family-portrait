using System;
using System.Collections.Generic;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Enemies;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Floors
{
    internal static partial class EnemyEncounter
    {
        internal const int TacticalProceduralVersion = 8;
        internal const int CurrentProceduralVersion = TacticalProceduralVersion;
        internal const int ChildhoodIIProceduralVersion = 7;
        private const int VariantPrice = 1;
        private const int ElitePrice = 2;

        private readonly struct Pick
        {
            internal readonly Kind Kind;
            internal readonly ProceduralEncounterTuning.Actor Rule;
            private readonly bool balanced, tactical;
            internal Pick(Kind kind, ProceduralEncounterTuning.Actor rule, bool balanced, bool tactical = false)
            { Kind = kind; Rule = rule; this.balanced = balanced; this.tactical = tactical; }
            internal int Cost => tactical
                ? Mathf.Clamp(Rule.tacticalThreat > 0 ? Rule.tacticalThreat : TacticalThreat(Kind), 1, 6)
                : Mathf.Clamp(balanced && Rule.balancedThreat > 0 ? Rule.balancedThreat : Rule.threat, 1, 16);
            internal int Weight(bool raid, bool refresh) => raid ? Rule.invasionWeight :
                balanced && Rule.weight > 0 && Rule.balancedWeight >= 0 ? Rule.balancedWeight :
                refresh && Rule.weight > 0 && Rule.refreshedWeight >= 0 ? Rule.refreshedWeight : Rule.weight;
        }

        // Preserve authored scenarios and tutorial fights from the existing recipe. Only the
        // roster inside ordinary combat nodes is regenerated; routes and hazard IDs stay stable.
        internal static Plan[] PlanProcedural(FloorLayout floor, Plan[] legacy, EncounterTuning tuning,
            ProceduralEncounterTuning rules, FloorModifier modifiers, Func<FloorRoom, Vector2> size,
            DifficultyDefinition difficulty, bool second, Func<Kind, bool> available) =>
            PlanProceduralWithVersion(floor, legacy, tuning, rules, modifiers, size, difficulty, second, available, 1);

        internal static Plan[] PlanProceduralWithVersion(FloorLayout floor, Plan[] legacy, EncounterTuning tuning,
            ProceduralEncounterTuning rules, FloorModifier modifiers, Func<FloorRoom, Vector2> size,
            DifficultyDefinition difficulty, bool second, Func<Kind, bool> available, int version)
        {
            if (rules?.actors == null)
                return legacy;
            bool tactical = version >= TacticalProceduralVersion;
            bool balanced = !second && version >= 6;
            bool secondMinors = second && version >= ChildhoodIIProceduralVersion;
            var pool = new List<Pick>(rules.actors.Length);
            var registered = new HashSet<Kind>();
            foreach (var actor in rules.actors)
                if (actor != null && Enum.TryParse(actor.id, out Kind kind) && Enum.IsDefined(typeof(Kind), kind) &&
                    kind is not (Kind.Twins or Kind.SplitterWhelp or Kind.SeamScrap) &&
                    (!IsSecondMinor(kind) || secondMinors) && actor.sinceVersion <= version && available(kind) && registered.Add(kind))
                    pool.Add(new Pick(kind, actor, balanced, tactical));
            if (pool.Count == 0)
                return legacy;

            bool refresh = !second && version >= 5;
            var result = (Plan[])legacy.Clone();
            var ordered = new List<FloorRoom>();
            foreach (var room in floor.Rooms)
                if (room.Kind == RoomKind.Combat && legacy[room.Id] != null)
                    ordered.Add(room);
            ordered.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Id.CompareTo(b.Id));
            var used = new Dictionary<string, int>(StringComparer.Ordinal);
            var committed = new Dictionary<int, string>();
            int invasions = 0, packs = 0, pairs = 0;
            bool quiet = (modifiers & FloorModifier.QuietDay) != 0;
            bool strange = (modifiers & FloorModifier.BrokenReality) != 0;
            foreach (var room in ordered)
            {
                Plan old = legacy[room.Id];
                var dimensions = size(room);
                float area = dimensions.x * dimensions.y;
                float width = Mathf.Min(dimensions.x, dimensions.y);
                bool confined = area < rules.confinedArea || width < rules.confinedWidth;
                // Authored enemy anchors are also a conservative allowance for furniture-heavy rooms.
                int seats = Mathf.Clamp(room.Template.EnemySpawns.Length + 1, 2, 5);
                bool restricted = (balanced || secondMinors) && (confined || seats < 4);
                bool danger = room.Id == floor.Routes.DangerRoomId;
                uint seed = Mix(unchecked((uint)floor.Seed * 0x9E3779B9u ^ (uint)room.ContentSeed *
                    0x85EBCA6Bu ^ (second ? 0x4ab7195fu : 0x27B61291u)));
                var adjacent = new HashSet<string>(StringComparer.Ordinal);
                for (int side = 0; side < 4; side++)
                    if (floor.TryGetNeighbor(room, FloorGrid.Direction(side), out var neighbor) &&
                        committed.TryGetValue(neighbor.Id, out string signature))
                        adjacent.Add(signature);

                Plan plan = old;
                bool linkedTwins = old.Roster.Length == 2 && old.Roster[0] == Kind.Twins && old.Roster[1] == Kind.Twins;
                if (tactical)
                {
                    int min = Mathf.Clamp(rules.tacticalMinBudget, 1, 23);
                    int max = Mathf.Clamp(rules.tacticalMaxBudget, min, 23);
                    int cramped = Mathf.Clamp(rules.tacticalCrampedBudget, min, max);
                    bool hard = difficulty?.EarlierMixedGroups == true;
                    // Independent deterministic room tiers; progression increases the chance of a hard room,
                    // not every room's size. Hard shifts the distribution without exceeding authored safety caps.
                    int roll = (int)(Mix(seed ^ 0x1B973C17u) % 100);
                    int tier = roll < (hard ? 18 : 34) ? 0 : roll < (hard ? 61 : 79) ? 1 : 2;
                    if (room.Depth <= 2 && !danger) tier = Mathf.Min(tier, 1);
                    int budget = tier == 0 ? min : tier == 1 ? (min + max) / 2 : max;
                    if (hard && tier != 0) budget = Mathf.Min(max, budget + 1);
                    if ((modifiers & FloorModifier.FamilyPressure) != 0 && room.Depth >= 3)
                        budget = Mathf.Min(max, budget + 1);
                    if (danger) budget = max;
                    if (restricted || quiet) budget = Mathf.Min(budget, cramped);
                    int cap = Mathf.Min(seats, restricted ? 3 : second ? 5 : 4);
                    if (quiet) cap = Mathf.Min(cap, 2);
                    if (linkedTwins || room.Depth == 1)
                    {
                        // Keep the authored first tutorial and linked Twins intact.
                        plan = new Plan { Budget = Mathf.Max(min, linkedTwins ? 6 : min),
                            Roster = old.Roster, Style = linkedTwins ? EncounterStyle.Group : old.Style, Variants = linkedTwins ? new EnemyVariant[old.Roster.Length] : old.Variants };
                    }
                    else
                    {
                        var style = old.Style;
                        if (style == EncounterStyle.Elite && (budget < 6 || restricted || quiet))
                            style = EncounterStyle.Group;
                        if (style is EncounterStyle.Waves or EncounterStyle.Ambush) cap = Mathf.Min(cap, 3);
                        plan = Compose(pool, room, area, rules, style, cap, budget, seed, second,
                            strange, quiet, used, adjacent, hard, refresh, balanced, restricted, secondMinors, true);
                        if (plan == null)
                            plan = Compose(pool, room, area, rules, EncounterStyle.Group, cap, budget, seed ^ 331u, second,
                                strange, quiet, used, adjacent, hard, refresh, balanced, restricted, secondMinors, true);
                        // Geometry/availability can exclude all other types. Keep a safe authored fight,
                        // but never introduce a new arbitrary large raid into a narrow room.
                        plan ??= new Plan { Budget = budget, Style = EncounterStyle.Group,
                            Roster = new[] { old.Roster[0] }, Variants = new EnemyVariant[1] };
                    }
                }
                else if (room.Depth > 1 && !linkedTwins)
                {
                    int budget = old.Budget + (!quiet && !confined && room.Depth >= 3
                        ? Mathf.Clamp(rules.lateBudgetBonus, 0, 3) : 0);
                    if (confined && !danger)
                        budget = Mathf.Min(budget, tuning.CrampedBudget);
                    if (balanced && room.Depth == 2 && !danger)
                        budget = Mathf.Min(budget, Mathf.Clamp(rules.balancedOpeningBudget, 3, 8));
                    var style = old.Style;
                    int cap = room.Depth == 2 ? Mathf.Clamp(rules.earlyCount +
                        (difficulty?.EarlierMixedGroups == true && !confined ? 1 : 0), 1, 5) : 5;
                    if (confined)
                        cap = Mathf.Min(cap, Mathf.Clamp(rules.confinedCount, 1, 5));
                    if (balanced || secondMinors)
                    {
                        cap = Mathf.Min(Mathf.Min(cap, seats), restricted ? 3 : room.Depth <= 3 ? 4 : 5);
                        if (!danger && restricted)
                            budget = Mathf.Min(budget, tuning.CrampedBudget);
                    }
                    if (quiet)
                        cap = Mathf.Min(cap, 2);
                    if (style is EncounterStyle.Waves or EncounterStyle.Ambush)
                        cap = Mathf.Clamp(cap, 2, 3);

                    plan = Compose(pool, room, area, rules, style, cap, budget, seed, second,
                        strange, quiet, used, adjacent, difficulty?.EarlierMixedGroups == true, refresh, balanced, restricted, secondMinors);
                    if (plan == null && style != EncounterStyle.Group)
                        plan = Compose(pool, room, area, rules, EncounterStyle.Group, cap, budget, seed ^ 331u, second,
                            strange, quiet, used, adjacent, difficulty?.EarlierMixedGroups == true, refresh, balanced, restricted, secondMinors);
                    plan ??= old;

                    if (!quiet && !danger && !confined && !restricted && style == EncounterStyle.Group &&
                        room.Depth >= rules.invasionDepth && area >= rules.invasionArea && width >= rules.invasionWidth &&
                        invasions < Mathf.Clamp(rules.invasionsPerFloor, 0, 2) &&
                        Mix(seed ^ 0xE34881BCu) % 100u < Mathf.Clamp(rules.invasionChance, 0, 100))
                    {
                        Plan invasion = ComposeInvasion(pool, room, area, rules, seed, plan);
                        if (invasion != null)
                        {
                            plan = invasion;
                            invasions++;
                        }
                    }

                    // A distinct encounter, not several independent low-weight rolls.
                    // Keep the normal roster as the fallback if a cluster cannot fit.
                    if (version >= 3 && !second && !quiet && !danger && !confined && !restricted &&
                        style == EncounterStyle.Group && plan.Style == EncounterStyle.Group &&
                        packs < Mathf.Clamp(rules.packsPerFloor, 0, 2) &&
                        Mix(seed ^ 0xD175E28Bu) % 100u < Mathf.Clamp(rules.packChance, 0, 100))
                    {
                        var pack = ComposeMinorPack(pool, room, area, seed, plan, adjacent, balanced ? cap : 5, balanced);
                        if (pack != null)
                        {
                            plan = pack;
                            packs++;
                        }
                    }

                    if (version >= 4 && !second && !quiet && !danger && !confined && !restricted && room.Depth >= 3 &&
                        style == EncounterStyle.Group && plan.Style == EncounterStyle.Group && !plan.IsMinorPack &&
                        pairs == 0 && Mix(seed ^ 0x918E75D3u) % 100u < Mathf.Clamp(balanced ? rules.balancedDuoChance : rules.sameSpeciesPairChance, 0, 100))
                    {
                        var pair = ComposeSecondWavePair(pool, plan, room, area, seed, adjacent, refresh, balanced);
                        if (pair != null)
                        {
                            plan = pair;
                            pairs++;
                        }
                    }
                }
                string key = Signature(plan.Roster);
                used.TryGetValue(key, out int times);
                used[key] = times + 1;
                committed.Add(room.Id, key);
                result[room.Id] = plan;
            }
            return result;
        }

        private static Plan Compose(List<Pick> pool, FloorRoom room, float area, ProceduralEncounterTuning rules,
            EncounterStyle style, int cap, int budget, uint seed, bool second, bool strange, bool quiet,
            Dictionary<string, int> used, HashSet<string> adjacent, bool preferMixed, bool refresh, bool balanced, bool restricted, bool secondMinors, bool tactical = false)
        {
            int minCount = style is EncounterStyle.Waves or EncounterStyle.Ambush ? 2 : 1;
            if (style == EncounterStyle.Elite)
                cap = 1;
            int reserve = style == EncounterStyle.Elite ? (tactical ? 0 : ElitePrice) : 0;
            if (style == EncounterStyle.Elite)
                pool = pool.FindAll(p => p.Rule.sinceVersion <= 1); // No buffed one-hit pests pretending to be elites.
            int rangedLimit = Mathf.Clamp(rules.rangedLimit, 0, 3);
            // Draw several independent weighted samples, preferring diversity without
            // dropping the selected room size merely to avoid a repeated combination.
            int chosenSize = tactical ? Mathf.Clamp((budget + 1) / 2 + (preferMixed && budget >= 7 ? 1 : 0), minCount, cap)
                : ChooseSize(rules, minCount, cap, seed, balanced, room.Depth, preferMixed);
            // High-budget encounters need not always be the largest crowd; prefer a smaller
            // combination of costly roles on some seeds, especially the upper Hard tier.
            if (tactical && budget >= 8 && chosenSize >= 4 && Mix(seed ^ 0xA745123Du) % 100u < 40u)
                chosenSize--;
            for (int target = chosenSize; target >= minCount; target--)
            {
                Plan best = null;
                int score = int.MinValue;
                for (int sample = 0; sample < (tactical ? 48 : 16); sample++)
                {
                    uint salt = Mix(unchecked(seed + 0x9e3779b9u * (uint)(sample + 1)));
                    var roster = Draw(pool, room, area, target, budget - reserve, rangedLimit, salt, second, 1f, false, refresh);
                    if (roster == null)
                        continue;
                    int cost = 0, offspring = 0, pressure = 0, classic = 0, heavy = 0;
                    foreach (var kind in roster)
                    {
                        cost += Threat(pool, kind);
                        if (kind == Kind.Splitter) offspring++;
                        if (kind is Kind.Spitter or Kind.Popper or Kind.Tick ||
                            refresh && kind is (Kind.Watcher or Kind.Mockery or Kind.Toy or Kind.Tantrum)) pressure++;
                        if (refresh && kind <= Kind.Tantrum) classic++;
                        if (refresh && kind is (Kind.Tantrum or Kind.Toy or Kind.Mockery)) heavy++;
                    }
                    // Low count still matters after a split; don't stack three simultaneous
                    // high-pressure tools in a mixed group, even on Hard.
                    if (roster.Length + offspring > (restricted ? cap : 5) || pressure > 2 || heavy > 1 ||
                        balanced && !FairBalanceRoster(roster, pressure, restricted) ||
                        secondMinors && !FairSecondRoster(roster, cap, restricted))
                        continue;
                    string key = Signature(roster);
                    used.TryGetValue(key, out int repeats);
                    bool mixedRoles = false;
                    foreach (var kind in roster) mixedRoles |= Ranged(kind) != Ranged(roster[0]);
                    int ranking = (int)(Mix(salt ^ 911u) % 45) - repeats * 20 -
                        (adjacent.Contains(key) ? 96 : 0) + (preferMixed && mixedRoles ? 13 : 0) +
                        (target == 1 && room.Depth >= 3 ? cost * 6 : 0);
                    if (refresh && (style is EncounterStyle.Group or EncounterStyle.Waves) && classic > 0 && classic < target)
                        ranking += (balanced ? 27 : 17) + Complement(roster);
                    if (balanced && target > 1 && room.Depth >= 3)
                        ranking += Mathf.Min(8, cost) * 3 +
                            (Array.TrueForAll(roster, k => k == roster[0]) ? -15 : 0);
                    if (secondMinors && target > 1)
                    {
                        int small = Array.FindAll(roster, IsSecondMinor).Length;
                        if (small > 0 && small < target)
                            ranking += 12;
                    }
                    if (tactical)
                    {
                        ranking += cost * 16;
                        if (mixedRoles) ranking += 20;
                        if (target > 1 && Array.TrueForAll(roster, k => k == roster[0])) ranking -= 24;
                        if (style == EncounterStyle.Elite && cost > 4) continue;
                    }
                    if (ranking <= score)
                        continue;
                    score = ranking;
                    var variants = new EnemyVariant[target];
                    if (style == EncounterStyle.Elite)
                        variants[0] = EnemyVariant.Elite;
                    else if (!quiet && style == EncounterStyle.Group && room.Depth >= 3 && budget >= cost + VariantPrice &&
                        Mix(salt ^ 0x4E7u) % 100 < (strange ? 35 : tactical ? (preferMixed ? 18 : 10) : 16))
                    {
                        int slot = (int)(Mix(salt ^ 0x81au) % (uint)target);
                        if (roster[slot] < Kind.Mite)
                            variants[slot] = roster[slot] == Kind.Grudge && !tactical ? EnemyVariant.Armored : EnemyVariant.Aggressive;
                    }
                    best = new Plan { Budget = budget, Style = style, Roster = roster, Variants = variants };
                }
                if (best != null)
                    return best;
            }
            return null;
        }

        private static readonly Kind[][] MinorPacks =
        {
            new[] { Kind.Mite, Kind.Mite, Kind.Mite },
            new[] { Kind.Mite, Kind.Mite, Kind.Dustling },
            new[] { Kind.Mite, Kind.Mite, Kind.Fly },
            new[] { Kind.Dustling, Kind.Dustling, Kind.Mite },
            new[] { Kind.Mite, Kind.Mite, Kind.Fly, Kind.Dustling },
            new[] { Kind.Fly, Kind.Fly, Kind.Mite }
        };

        private static Plan ComposeMinorPack(List<Pick> pool, FloorRoom room, float area, uint seed,
            Plan fallback, HashSet<string> adjacent, int maxCount, bool balanced)
        {
            // Mites lead; a slow Dustling can trail or a Fly approach from the flank.
            // A fourth body is reserved for later rooms that already rolled a large fight.
            int offset = (int)(Mix(seed ^ 0x12BF10D5u) % (uint)MinorPacks.Length);
            for (int i = 0; i < MinorPacks.Length; i++)
            {
                var group = MinorPacks[(i + offset) % MinorPacks.Length];
                if (group.Length > maxCount || group.Length == 4 && (room.Depth < 3 || fallback.Roster.Length < 4))
                    continue;
                int total = 0;
                foreach (var kind in group)
                {
                    int actor = pool.FindIndex(p => p.Kind == kind);
                    if (actor < 0) { total = int.MaxValue; break; }
                    var pick = pool[actor];
                    int copies = 0;
                    foreach (var member in group)
                        if (member == kind) copies++;
                    if ((balanced ? pick.Weight(false, true) : pick.Rule.weight) <= 0 || pick.Rule.firstDepth > room.Depth ||
                        pick.Rule.minArea > area || copies > Mathf.Clamp(pick.Rule.maxCopies, 1, 5))
                    { total = int.MaxValue; break; }
                    total += pick.Cost;
                }
                if (total <= fallback.Budget && !adjacent.Contains(Signature(group)))
                    return new Plan { Budget = fallback.Budget, Style = EncounterStyle.Group,
                        Roster = group, Variants = new EnemyVariant[group.Length], IsMinorPack = true,
                        SpaceFallback = fallback };
            }
            return null;
        }

        private static readonly Kind[][] BalancedDuos =
        {
            new[] { Kind.Tick, Kind.Dustling },
            new[] { Kind.Popper, Kind.Fly },
            new[] { Kind.Splitter, Kind.Mite },
            new[] { Kind.Spitter, Kind.Mite }
        };

        private static Plan ComposeSecondWavePair(List<Pick> pool, Plan fallback, FloorRoom room, float area, uint seed,
            HashSet<string> adjacent, bool refresh, bool balanced)
        {
            if (balanced)
            {
                int start = (int)(Mix(seed ^ 0xC5168097u) % (uint)BalancedDuos.Length);
                for (int i = 0; i < BalancedDuos.Length; i++)
                {
                    var duo = BalancedDuos[(start + i) % BalancedDuos.Length];
                    int a = pool.FindIndex(p => p.Kind == duo[0]);
                    int b = pool.FindIndex(p => p.Kind == duo[1]);
                    bool Eligible(Pick p) => p.Weight(false, true) > 0 &&
                        room.Depth >= p.Rule.firstDepth && area >= p.Rule.minArea;
                    if (a >= 0 && b >= 0 && Eligible(pool[a]) && Eligible(pool[b]) &&
                        pool[a].Cost + pool[b].Cost <= fallback.Budget && !adjacent.Contains(Signature(duo)))
                        return new Plan { Budget = fallback.Budget, Roster = duo, Style = EncounterStyle.Group,
                            Variants = new EnemyVariant[2] };
                }
                return null;
            }
            int offset = (int)(Mix(seed ^ 0xC5168097u) % 4u);
            for (int i = 0; i < 4; i++)
            {
                var wanted = (Kind)((int)Kind.Tick + (offset + i) % 4);
                if (refresh && Ranged(wanted)) continue;
                int at = pool.FindIndex(p => p.Kind == wanted);
                if (at < 0)
                    continue;
                var pick = pool[at];
                if (pick.Rule.weight == 0 || room.Depth < pick.Rule.firstDepth || area < pick.Rule.minArea ||
                    pick.Cost * 2 > fallback.Budget)
                    continue;
                var pair = new[] { wanted, wanted };
                if (!adjacent.Contains(Signature(pair)))
                    return new Plan { Budget = fallback.Budget, Roster = pair, Style = EncounterStyle.Group,
                        Variants = new EnemyVariant[2] };
            }
            return null;
        }

        private static int ChooseSize(ProceduralEncounterTuning rules, int min, int max, uint seed, bool balanced, int depth, bool hard)
        {
            var weights = balanced ? depth == 2 ? rules.balancedEarlySizes :
                hard ? rules.balancedHardSizes : rules.balancedNormalSizes : rules.sizeWeights;
            int Weight(int n) => weights != null && n <= weights.Length
                ? Mathf.Clamp(weights[n - 1], 0, 1000) : 1;
            int total = 0;
            for (int n = min; n <= max; n++) total += Weight(n);
            if (total == 0) return min;
            int roll = (int)(Mix(seed ^ 0x967ac3u) % (uint)total);
            for (int n = min; n <= max; n++)
                if ((roll -= Weight(n)) < 0) return n;
            return min;
        }

        private static Plan ComposeInvasion(List<Pick> pool, FloorRoom room, float area,
            ProceduralEncounterTuning rules, uint seed, Plan fallback)
        {
            int min = Mathf.Clamp(rules.invasionMin, 10, 12);
            int max = Mathf.Clamp(rules.invasionMax, min, 12);
            int desired = min + (int)(Mix(seed ^ 0x1aba245cu) % (uint)(max - min + 1));
            int budget = Mathf.Clamp(rules.invasionBudget, 10, 24);
            float health = Mathf.Clamp(rules.invasionHealth, .25f, .8f);
            for (int count = desired; count >= min; count--)
            {
                int firstCount = count / 2;
                uint salt = Mix(seed ^ (uint)count);
                var first = Draw(pool, room, area, firstCount, budget * firstCount / count, 0, salt, false, health, true);
                if (first == null)
                    continue;
                int spent = 0;
                foreach (var kind in first) spent += RaidCost(Threat(pool, kind), health);
                var second = Draw(pool, room, area, count - firstCount, budget - spent, 0,
                    salt ^ 0x52BA1u, false, health, true);
                if (second == null)
                    continue;
                var all = new Kind[count];
                first.CopyTo(all, 0);
                second.CopyTo(all, firstCount);
                return new Plan { Budget = budget, Style = EncounterStyle.Waves, Roster = all,
                    Variants = new EnemyVariant[count], FirstWaveSize = firstCount, HealthScale = health,
                    SpaceFallback = fallback };
            }
            return null;
        }

        private static Kind[] Draw(List<Pick> pool, FloorRoom room, float area, int count, int budget,
            int rangedLimit, uint seed, bool second, float health, bool invasion, bool refresh = false)
        {
            bool Eligible(Pick p) => p.Weight(invasion, refresh) > 0 &&
                p.Rule.firstDepth <= room.Depth && p.Rule.minArea <= area;
            int Price(Pick p) => invasion ? RaidCost(p.Cost, health) : p.Cost;
            int minCost = int.MaxValue;
            foreach (var p in pool)
                if (Eligible(p) && (rangedLimit > 0 || !Ranged(p.Kind)))
                    minCost = Mathf.Min(minCost, Price(p));
            if (minCost == int.MaxValue || minCost * count > budget)
                return null;
            var result = new Kind[count];
            int backline = 0;
            for (int slot = 0; slot < count; slot++)
            {
                int limit = budget - minCost * (count - slot - 1);
                int Weight(Pick p)
                {
                    if (!Eligible(p) || Price(p) > limit || Ranged(p.Kind) && backline >= rangedLimit)
                        return 0;
                    int copies = 0;
                    for (int i = 0; i < slot; i++)
                        if (result[i] == p.Kind) copies++;
                    if (copies >= (invasion ? count : Mathf.Clamp(p.Rule.maxCopies, 1, 5)))
                        return 0;
                    int weight = Mathf.Clamp(p.Weight(invasion, refresh), 0, 100) * 4;
                    if (!invasion && Favored(room.Template.Identifier, p.Kind, second))
                        weight += weight / 2;
                    return weight / (copies + 1);
                }
                int total = 0;
                foreach (var p in pool) total += Weight(p);
                if (total == 0) return null;
                int roll = (int)(Mix(unchecked(seed + 0x85ebca6bu * (uint)(slot + 1))) % (uint)total);
                foreach (var p in pool)
                {
                    if ((roll -= Weight(p)) >= 0)
                        continue;
                    result[slot] = p.Kind;
                    budget -= Price(p);
                    if (Ranged(p.Kind)) backline++;
                    break;
                }
            }
            return result;
        }

        internal static int TacticalThreat(Kind kind) => kind switch
        {
            Kind.Mite or Kind.Fly or Kind.Dustling or Kind.ButtonEye => 1,
            Kind.Whisper or Kind.Puppet => 2,
            Kind.Splitter or Kind.SeamDoll or Kind.PullCord => 4,
            Kind.SplitterWhelp or Kind.SeamScrap => 1,
            _ => 3
        };

        private static bool IsSecondMinor(Kind kind) => kind is Kind.ButtonEye or Kind.JackSpring or Kind.TinSkate
            or Kind.Viewfinder or Kind.SeamDoll or Kind.PullCord;

        private static bool FairSecondRoster(Kind[] roster, int cap, bool restricted)
        {
            int small = 0, split = 0, chargers = 0, support = 0, ranged = 0;
            foreach (var kind in roster)
            {
                if (IsSecondMinor(kind)) small++;
                if (kind == Kind.SeamDoll) split++;
                if (kind == Kind.PullCord) support++;
                if (kind is Kind.JackSpring or Kind.TinSkate or Kind.BrokenDoll) chargers++;
                if (Ranged(kind)) ranged++;
            }

            // A SeamDoll adds one net body on death; save that space upfront. Support
            // needs a partner and must not stack with itself. Keep dash/ranged pressure
            // from closing off the single escape lane in tight layouts.
            return roster.Length + split <= cap && small + split <= (restricted ? 2 : 3) &&
                split <= 1 && support <= 1 && (support == 0 || roster.Length > 1) &&
                chargers <= (restricted ? 1 : 2) && (!restricted || chargers + ranged <= 1);
        }

        private static bool FairBalanceRoster(Kind[] roster, int pressure, bool restricted)
        {
            // In a tight route, leave a lane open rather than asking Adam to evade
            // two simultaneous hazards. No two explosive bodies in ordinary sampling.
            if (restricted && pressure > 1)
                return false;
            bool Has(Kind kind) => Array.IndexOf(roster, kind) >= 0;
            if (Has(Kind.Popper) && (Has(Kind.Tantrum) || Has(Kind.Toy) || Has(Kind.Tick)))
                return false;
            int poppers = 0, splitters = 0, chargers = 0;
            foreach (var kind in roster)
            {
                if (kind == Kind.Popper) poppers++;
                if (kind == Kind.Splitter) splitters++;
                if (kind is Kind.WindUp or Kind.Tick or Kind.Tantrum or Kind.Toy) chargers++;
            }
            return poppers <= 1 && splitters <= 1 && chargers <= 1;
        }

        private static int Complement(Kind[] roster)
        {
            // Give Adam two different movement decisions rather than redundant attacks.
            bool Has(Kind kind) => Array.IndexOf(roster, kind) >= 0;
            if ((Has(Kind.Watcher) || Has(Kind.Mockery)) &&
                (Has(Kind.Mite) || Has(Kind.Dustling))) return 10;
            if ((Has(Kind.Toy) || Has(Kind.Tantrum)) &&
                (Has(Kind.Fly) || Has(Kind.Dustling))) return 10;
            if ((Has(Kind.Whisper) || Has(Kind.Crawler)) &&
                (Has(Kind.Spitter) || Has(Kind.Splitter))) return 10;
            return 0;
        }

        private static int RaidCost(int cost, float health) => Mathf.Max(1, Mathf.CeilToInt(cost * health));
        private static int Threat(List<Pick> pool, Kind kind)
        {
            foreach (var p in pool)
                if (p.Kind == kind) return p.Cost;
            return 16;
        }

        private static string Signature(Kind[] actors)
        {
            var sorted = (Kind[])actors.Clone();
            Array.Sort(sorted);
            return string.Join(",", sorted);
        }

        private static bool Favored(string id, Kind kind, bool second) => second ? Featured(id) == kind :
            id.StartsWith("televisions-", StringComparison.Ordinal) ? kind is Kind.Watcher or Kind.Mockery :
            id.StartsWith("storage-", StringComparison.Ordinal) || id == "wardrobes" ? kind is Kind.Crawler or Kind.Toy :
            id.StartsWith("playroom-", StringComparison.Ordinal) || id.StartsWith("toys-", StringComparison.Ordinal) ?
                kind is Kind.Toy or Kind.Tantrum :
            id.StartsWith("hall-", StringComparison.Ordinal) && kind is Kind.Whisper or Kind.Crawler;
    }
}
