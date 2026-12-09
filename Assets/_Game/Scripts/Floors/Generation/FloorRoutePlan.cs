using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    /// <summary>A bidirectional topology edge. FirstSide is the opening in FirstRoomId.</summary>
    public readonly struct FloorRouteLink
    {
        public int FirstRoomId { get; }
        public int SecondRoomId { get; }
        public RoomExits FirstSide { get; }

        internal FloorRouteLink(int firstRoomId, int secondRoomId, RoomExits firstSide)
        {
            FirstRoomId = firstRoomId;
            SecondRoomId = secondRoomId;
            FirstSide = firstSide;
        }

        public bool Includes(int sourceId, int destinationId) =>
            sourceId == FirstRoomId && destinationId == SecondRoomId ||
            sourceId == SecondRoomId && destinationId == FirstRoomId;
    }

    /// <summary>
    /// Pure seed-derived metadata for optional routes. A negative room ID indicates that an optional
    /// feature cannot be placed safely with the current template catalog and is not present.
    /// </summary>
    public sealed class FloorRoutePlan
    {
        public const int CurrentVersion = 1;

        public static uint RollForRoom(int seed, int contentSeed, uint salt) =>
            FloorModifierRules.Mix(unchecked((uint)seed ^ ((uint)contentSeed * 2654435761u) ^ salt));
        public static FloorRoutePlan Empty { get; } = new(null, null, -1, -1, -1, -1, -1);
        public FloorRouteLink? AlternateLink { get; }
        public FloorRouteLink? SecretShortcut { get; }
        public int DangerRoomId { get; }
        public int GatedRoomId { get; }
        public int ConditionalRoomId { get; }
        public int RareEventRoomId { get; }
        public int PostBossRoomId { get; }

        internal FloorRoutePlan(FloorRouteLink? alternateLink, FloorRouteLink? secretShortcut, int dangerRoomId,
            int gatedRoomId, int conditionalRoomId, int rareEventRoomId, int postBossRoomId)
        {
            AlternateLink = alternateLink;
            SecretShortcut = secretShortcut;
            DangerRoomId = dangerRoomId;
            GatedRoomId = gatedRoomId;
            ConditionalRoomId = conditionalRoomId;
            RareEventRoomId = rareEventRoomId;
            PostBossRoomId = postBossRoomId;
        }

        internal static FloorLayout AddTo(FloorLayout baseline, FloorConfiguration config, Predicate<RoomTemplate> allowedBoss,
            FloorModifier initialModifiers)
        {
            var builder = new Builder(baseline, config, allowedBoss, initialModifiers);
            return builder.Build();
        }

        private sealed class Builder
        {
            private readonly FloorLayout baseline;
            private readonly FloorConfiguration config;
            private readonly Predicate<RoomTemplate> allowedBoss;
            private readonly List<FloorRoom> rooms;
            private readonly Dictionary<Vector2Int, int> occupied = new();
            private readonly int boss;
            private readonly FloorModifier initialModifiers;
            private readonly Queue<int> pathPending = new();
            private int[] pathParents = Array.Empty<int>();

            internal Builder(FloorLayout baseline, FloorConfiguration config, Predicate<RoomTemplate> allowedBoss,
                FloorModifier initialModifiers)
            {
                this.baseline = baseline;
                this.config = config;
                this.allowedBoss = allowedBoss;
                this.initialModifiers = initialModifiers;
                rooms = new List<FloorRoom>(baseline.Rooms);
                boss = -1;
                foreach (var room in rooms)
                {
                    occupied.Add(room.Cell, room.Id);
                    if (room.Kind == RoomKind.Boss)
                        boss = room.Id;
                }
            }

            internal FloorLayout Build()
            {
                int spineLength = boss < 0 ? 0 : FindPathLength(0, boss);
                if (spineLength == 0)
                    return baseline;

                int[] spine = new int[spineLength];
                int id = boss;
                for (int i = spineLength - 1; i >= 0; i--)
                {
                    spine[i] = id;
                    id = pathParents[id];
                }
                var alternate = AddDetour(spine, out int danger);
                var secret = AddShortcut();
                bool strange = (initialModifiers & FloorModifier.StrangeBirthday) != 0;
                bool memories = (initialModifiers & FloorModifier.GoodMemories) != 0;
                uint postBossChance = strange ? 36u : 28u;
                int postBoss = danger >= 0 && Rank(0xB173291Fu, baseline.Seed, 0) % 100u < postBossChance
                    ? AddLeaf(RoomKind.Abandoned, 0xD6E45821u, id => id == boss) : -1;
                int coin = config.AllowPaidDoors ? AddLeaf(RoomKind.Abandoned, 0xC25E6431u,
                    id => rooms[id].Kind == RoomKind.Combat && id < baseline.Rooms.Count && rooms[id].Depth >= 2) : -1;
                int conditional = AddLeaf(RoomKind.Challenge, 0xB34F703Bu,
                    id => rooms[id].Kind == RoomKind.Combat && id < baseline.Rooms.Count && rooms[id].Depth >= 2);
                uint rareChance = 18u + (strange ? 12u : 0u) + (memories ? 10u : 0u);
                bool rare = Rank(0x399B4DD3u, baseline.Seed, 0) % 100u < rareChance;
                int rareEvent = rare ? AddLeaf(RoomKind.Event, 0xAE145C6Du,
                    id => rooms[id].Kind == RoomKind.Combat && id < baseline.Rooms.Count && rooms[id].Depth >= 2) : -1;
                var routes = new FloorRoutePlan(alternate, secret, danger, coin, conditional, rareEvent, postBoss);
                return new FloorLayout(baseline.Seed, baseline.UsedFallback, rooms.ToArray(), routes);
            }

            private FloorRouteLink? AddDetour(int[] spine, out int danger)
            {
                var ready = new List<(int first, int last, RoomExits across, Vector2Int one, Vector2Int two, uint rank)>();
                for (int i = 1; i + 1 < spine.Length; i++)
                {
                    var first = rooms[spine[i]];
                    var last = rooms[spine[i + 1]];
                    if (!CanHostDetour(first) || !CanHostDetour(last, allowBoss: true))
                        continue;
                    RoomExits towardsBoss = Side(last.Cell - first.Cell);
                    for (int sideIndex = 0; sideIndex < 4; sideIndex++)
                    {
                        RoomExits across = FloorGrid.Direction(sideIndex);
                        if (across == towardsBoss || across == FloorGrid.Opposite(towardsBoss))
                            continue;
                        Vector2Int shift = FloorGrid.Offset(across);
                        Vector2Int one = first.Cell + shift;
                        Vector2Int two = last.Cell + shift;
                        if (occupied.ContainsKey(one) || occupied.ContainsKey(two) ||
                            Pick(first.Kind, first.Exits | across, first.ContentSeed, first.Template) == null ||
                            Pick(last.Kind, last.Exits | across, last.ContentSeed, last.Template) == null ||
                            Pick(RoomKind.Combat, FloorGrid.Opposite(across) | towardsBoss, first.ContentSeed) == null ||
                            Pick(RoomKind.Combat, FloorGrid.Opposite(across) | FloorGrid.Opposite(towardsBoss),
                                last.ContentSeed) == null)
                            continue;
                        uint rank = (Rank(0x309A2E3Bu, first.ContentSeed, (int)across) >> 2) +
                            (last.Kind == RoomKind.Combat ? (1u << 31) : 0u) +
                            (first.Depth >= 2 ? (1u << 30) : 0u);
                        ready.Add((first.Id, last.Id, across, one, two, rank));
                    }
                }
                ready.Sort((a, b) => { int rank = b.rank.CompareTo(a.rank); return rank != 0 ? rank : a.first.CompareTo(b.first); });
                if (ready.Count != 0)
                {
                    var c = ready[0];
                    var first = rooms[c.first];
                    var last = rooms[c.last];
                    RoomExits along = Side(last.Cell - first.Cell);
                    Widen(first, c.across);
                    Widen(last, c.across);
                    int entry = AddRoom(c.one, RoomKind.Combat, FloorGrid.Opposite(c.across) | along,
                        first.Depth + 1, 0xF38F8291u);
                    danger = AddRoom(c.two, RoomKind.Combat, FloorGrid.Opposite(c.across) | FloorGrid.Opposite(along),
                        last.Depth + 1, 0xBF947A25u);
                    return new FloorRouteLink(first.Id, entry, c.across);
                }

                // Dense shapes sometimes occupy both sides of every suitable spine edge. An empty-cell
                // detour around one edge still offers a genuine return to that same main route.
                for (int i = spine.Length - 2; i >= 1; i--)
                {
                    FloorRoom first = rooms[spine[i]], last = rooms[spine[i + 1]];
                    if (!CanHostDetour(first) || !CanHostDetour(last, allowBoss: true) ||
                        !TryEmptyDetour(first, last, out var cells))
                        continue;
                    RoomExits exit = Side(cells[0] - first.Cell);
                    Widen(first, exit);
                    Widen(last, Side(cells[^1] - last.Cell));
                    int stepId = rooms.Count;
                    for (int j = 0; j < cells.Count; j++)
                    {
                        var previous = j == 0 ? first.Cell : cells[j - 1];
                        var next = j + 1 == cells.Count ? last.Cell : cells[j + 1];
                        AddRoom(cells[j], RoomKind.Combat, Side(previous - cells[j]) | Side(next - cells[j]),
                            first.Depth + Math.Min(j + 1, 2), 0x93AC5FB3u);
                    }
                    danger = rooms.Count - 1;
                    return new FloorRouteLink(first.Id, stepId, exit);
                }

                danger = -1;
                return null;
            }

            // These are pre-existing main-spine rooms, never the newly gated leaves.
            private static bool CanHostDetour(FloorRoom room, bool allowBoss = false) =>
                room.Kind is RoomKind.Combat or RoomKind.Treasure or RoomKind.Shop ||
                allowBoss && room.Kind == RoomKind.Boss;

            private bool TryEmptyDetour(FloorRoom first, FloorRoom last, out List<Vector2Int> cells)
            {
                cells = null;
                var seen = new HashSet<Vector2Int> { first.Cell };
                var queue = new Queue<List<Vector2Int>>();
                queue.Enqueue(new List<Vector2Int> { first.Cell });
                int rotation = (int)(Rank(0x29BD68C7u, first.ContentSeed, last.ContentSeed) & 3u);
                while (queue.TryDequeue(out var path))
                {
                    var tip = path[^1];
                    for (int index = 0; index < 4; index++)
                    {
                        RoomExits direction = FloorGrid.Direction((index + rotation) & 3);
                        var next = tip + FloorGrid.Offset(direction);
                        if (next == last.Cell && path.Count >= 3)
                        {
                            var ending = FloorGrid.Opposite(direction);
                            if (Pick(last.Kind, last.Exits | ending, last.ContentSeed, last.Template) == null)
                                continue;
                            var answer = path.GetRange(1, path.Count - 1);
                            bool compatible = true;
                            for (int j = 0; j < answer.Count; j++)
                            {
                                var before = j == 0 ? first.Cell : answer[j - 1];
                                var after = j + 1 == answer.Count ? last.Cell : answer[j + 1];
                                var exits = Side(before - answer[j]) | Side(after - answer[j]);
                                compatible &= Pick(RoomKind.Combat, exits, first.ContentSeed) != null;
                            }
                            if (compatible)
                            {
                                cells = answer;
                                return true;
                            }
                        }
                        if (path.Count >= 7 || occupied.ContainsKey(next) || seen.Contains(next))
                            continue;
                        if (path.Count == 1 && Pick(first.Kind, first.Exits | direction, first.ContentSeed, first.Template) == null)
                            continue;
                        seen.Add(next);
                        var extended = new List<Vector2Int>(path) { next };
                        queue.Enqueue(extended);
                    }
                }
                return false;
            }

            private FloorRouteLink? AddShortcut()
            {
                int firstId = -1, lastId = -1, bestDistance = 0;
                uint bestRank = 0;
                RoomExits chosen = RoomExits.None;
                foreach (FloorRoom first in baseline.Rooms)
                {
                    if (first.Kind != RoomKind.Combat || first.Depth < 2)
                        continue;
                    for (int i = 0; i < 4; i++)
                    {
                        var side = FloorGrid.Direction(i);
                        if ((rooms[first.Id].Exits & side) != 0 ||
                            !occupied.TryGetValue(first.Cell + FloorGrid.Offset(side), out int last) ||
                            last >= baseline.Rooms.Count || last <= first.Id ||
                            rooms[last].Kind != RoomKind.Combat || rooms[last].Depth < 2)
                            continue;
                        int oldLength = FindPathLength(first.Id, last);
                        if (oldLength < 4 ||
                            Pick(first.Kind, rooms[first.Id].Exits | side, first.ContentSeed, rooms[first.Id].Template) == null ||
                            Pick(rooms[last].Kind, rooms[last].Exits | FloorGrid.Opposite(side), rooms[last].ContentSeed,
                                rooms[last].Template) == null)
                            continue;
                        uint rank = Rank(0x35BBE0A1u, first.ContentSeed, rooms[last].ContentSeed);
                        if (oldLength < bestDistance || oldLength == bestDistance && rank <= bestRank)
                            continue;
                        bestDistance = oldLength;
                        bestRank = rank;
                        firstId = first.Id;
                        lastId = last;
                        chosen = side;
                    }
                }
                if (firstId < 0)
                    return null;
                Widen(rooms[firstId], chosen);
                Widen(rooms[lastId], FloorGrid.Opposite(chosen));
                return new FloorRouteLink(firstId, lastId, chosen);
            }

            private int AddLeaf(RoomKind kind, uint salt, Predicate<int> canHost)
            {
                FloorRoom chosen = null;
                RoomExits edge = RoomExits.None;
                uint best = 0;
                foreach (FloorRoom room in rooms)
                {
                    if (!canHost(room.Id))
                        continue;
                    for (int i = 0; i < 4; i++)
                    {
                        var side = FloorGrid.Direction(i);
                        if (occupied.ContainsKey(room.Cell + FloorGrid.Offset(side)) ||
                            Pick(room.Kind, room.Exits | side, room.ContentSeed, room.Template) == null ||
                            Pick(kind, FloorGrid.Opposite(side), room.ContentSeed) == null)
                            continue;
                        var rank = Rank(salt, room.ContentSeed, i);
                        if (chosen != null && rank <= best)
                            continue;
                        chosen = room;
                        edge = side;
                        best = rank;
                    }
                }
                if (chosen == null)
                    return -1;
                Widen(chosen, edge);
                return AddRoom(chosen.Cell + FloorGrid.Offset(edge), kind, FloorGrid.Opposite(edge),
                    chosen.Depth + 1, salt);
            }

            private void Widen(FloorRoom original, RoomExits added)
            {
                var exits = original.Exits | added;
                var template = Pick(original.Kind, exits, original.ContentSeed, original.Template);
                rooms[original.Id] = new FloorRoom(original.Id, original.Cell, original.Kind, exits, original.Depth,
                    template, original.ContentSeed);
            }

            private int AddRoom(Vector2Int cell, RoomKind kind, RoomExits exits, int depth, uint salt)
            {
                int content = unchecked((int)Rank(salt, cell.x, cell.y));
                var template = Pick(kind, exits, content, preferUnused: config.PreferDistinctCombatTemplates && kind == RoomKind.Combat);
                int id = rooms.Count;
                rooms.Add(new FloorRoom(id, cell, kind, exits, depth, template, content));
                occupied.Add(cell, id);
                return id;
            }

            private RoomTemplate Pick(RoomKind kind, RoomExits exits, int content, RoomTemplate preferred = null, bool preferUnused = false)
            {
                if (preferred != null && preferred.Supports(kind, exits))
                    return preferred;
                RoomTemplate chosen = null;
                uint best = 0;
                int index = 0;
                foreach (var template in config.TemplateSpan)
                {
                    ++index;
                    if (!template.Supports(kind, exits) || kind == RoomKind.Boss &&
                        allowedBoss != null && !allowedBoss(template))
                        continue;
                    uint rank = Rank(0x4DC41097u, content, index);
                    if (preferUnused)
                    {
                        bool alreadyUsed = false;
                        foreach (var existing in rooms)
                            if (existing.Kind == RoomKind.Combat && existing.Template == template)
                            {
                                alreadyUsed = true;
                                break;
                            }
                        rank = (rank >> 1) | (alreadyUsed ? 0u : 1u << 31);
                    }
                    if (chosen == null || rank > best)
                    {
                        best = rank;
                        chosen = template;
                    }
                }
                return chosen;
            }

            // All candidates use the same search order. Only the main spine needs the path itself.
            private int FindPathLength(int start, int end)
            {
                if (pathParents.Length < rooms.Count)
                    pathParents = new int[rooms.Count];
                Array.Fill(pathParents, -1, 0, rooms.Count);
                pathPending.Clear();
                pathPending.Enqueue(start);
                pathParents[start] = start;
                while (pathPending.TryDequeue(out int id) && pathParents[end] < 0)
                {
                    var room = rooms[id];
                    for (int i = 0; i < 4; i++)
                    {
                        var side = FloorGrid.Direction(i);
                        if ((room.Exits & side) == 0 ||
                            !occupied.TryGetValue(room.Cell + FloorGrid.Offset(side), out int next) ||
                            pathParents[next] >= 0 || rooms[next].Kind == RoomKind.Secret)
                            continue;
                        pathParents[next] = id;
                        pathPending.Enqueue(next);
                    }
                }
                if (pathParents[end] < 0)
                    return 0;
                int length = 1;
                for (int id = end; id != start; id = pathParents[id])
                    length++;
                return length;
            }

            private uint Rank(uint salt, int one, int two) => FloorModifierRules.Mix(
                unchecked((uint)baseline.Seed ^ salt ^ (uint)one * 0x51673F4Bu ^ (uint)two * 0x85EBCA6Bu));

            private static RoomExits Side(Vector2Int difference)
            {
                for (int i = 0; i < 4; i++)
                {
                    var side = FloorGrid.Direction(i);
                    if (FloorGrid.Offset(side) == difference)
                        return side;
                }
                throw new ArgumentOutOfRangeException(nameof(difference), difference, "Expected adjacent room cells.");
            }
        }
    }
}
