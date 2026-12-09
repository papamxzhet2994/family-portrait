using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed class FloorGenerationException : InvalidOperationException
    {
        public int Seed { get; }

        internal FloorGenerationException(int seed, string reason)
            : base($"Floor generator v{FloorGenerator.Version}, seed {seed}: {reason}")
        {
            Seed = seed;
        }
    }

    public static class FloorGenerator
    {
        public const int Version = 1;

        private sealed class Node
        {
            public Vector2Int Cell;
            public int Depth;
            public RoomExits Exits;
            public RoomKind Kind = RoomKind.Combat;
        }

        private readonly struct Opening
        {
            public readonly Node Parent;
            public readonly RoomExits Side;
            public readonly Vector2Int Cell;

            public Opening(Node parent, RoomExits side)
            {
                Parent = parent;
                Side = side;
                Cell = parent.Cell + FloorGrid.Offset(side);
            }
        }

        private struct Sequence
        {
            private uint state;

            public Sequence(int seed) => state = unchecked((uint)seed);

            public uint NextBits()
            {
                unchecked
                {
                    uint value = state += 0x9E3779B9u;
                    value = (value ^ (value >> 16)) * 0x21F0AAADu;
                    value = (value ^ (value >> 15)) * 0x735A2D97u;
                    return value ^ (value >> 15);
                }
            }

            public int Index(int count) => (int)(((ulong)NextBits() * (uint)count) >> 32);
        }

        public static int NewSeed() => Guid.NewGuid().GetHashCode();

        public static FloorLayout Generate(FloorConfiguration config, int seed, Predicate<RoomTemplate> allowedBoss = null) =>
            Generate(config, seed, allowedBoss, FloorModifier.None);

        // These are the immutable starting modifiers, not the current room effects.
        public static FloorLayout Generate(FloorConfiguration config, int seed, Predicate<RoomTemplate> allowedBoss,
            FloorModifier initialModifiers) =>
            Generate(config, seed, allowedBoss, initialModifiers, false);

        public static FloorLayout Generate(FloorConfiguration config, int seed, Predicate<RoomTemplate> allowedBoss,
            FloorModifier initialModifiers, bool enableRoutes)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            ValidateCatalog(config, seed);
            var sequence = new Sequence(seed);

            for (int attempt = 0; attempt < config.GenerationAttempts; attempt++)
            {
                int count = config.MinRooms + sequence.Index(config.MaxRooms - config.MinRooms + 1);
                int depth = Math.Min(count - 3, config.MinimumBossDistance + sequence.Index(3));
                var nodes = Shape(count, depth, false, ref sequence);
                if (nodes != null && SelectRooms(config, nodes, seed, false, ref sequence, out var layout, allowedBoss, initialModifiers))
                    return enableRoutes ? FloorRoutePlan.AddTo(layout, config, allowedBoss, initialModifiers) : layout;
            }

            var fallback = Shape(config.MinRooms, config.MinimumBossDistance, true, ref sequence);
            if (fallback != null && SelectRooms(config, fallback, seed, true, ref sequence, out var safeLayout, allowedBoss, FloorModifier.None))
                return safeLayout;

            throw new FloorGenerationException(seed, "No compatible templates for the rooms in the reserve layout.");
        }

        private static void ValidateCatalog(FloorConfiguration config, int seed)
        {
            var identifiers = new HashSet<string>(StringComparer.Ordinal);
            foreach (RoomTemplate template in config.TemplateSpan)
                if (template == null || string.IsNullOrWhiteSpace(template.Identifier) ||
                    !identifiers.Add(template.Identifier))
                    throw new FloorGenerationException(seed, "The catalog contains a missing template or a duplicate identifier.");

            if (!HasTemplate(config, RoomKind.Start, RoomExits.West))
                throw new FloorGenerationException(seed, "A start template with a west exit is required.");
        }

        private static List<Node> Shape(int count, int depth, bool reserve, ref Sequence sequence)
        {
            var root = new Node { Cell = Vector2Int.zero, Kind = RoomKind.Start };
            var nodes = new List<Node>(count) { root };
            var occupied = new HashSet<Vector2Int> { root.Cell };
            var openings = new List<Opening>(count * 4);
            Node tip = Attach(new Opening(root, RoomExits.West), nodes, occupied);

            while (tip.Depth < depth)
            {
                openings.Clear();
                GatherSides(tip, occupied, openings);
                if (openings.Count == 0)
                    return null;
                var opening = reserve ? new Opening(tip, RoomExits.West) : openings[sequence.Index(openings.Count)];
                tip = Attach(opening, nodes, occupied);
            }

            // The first extra room branches off an interior node of the spine.
            openings.Clear();
            for (int i = 1; i < nodes.Count - 1; i++)
                GatherSides(nodes[i], occupied, openings);
            if (openings.Count == 0)
                return null;
            Attach(openings[reserve ? 0 : sequence.Index(openings.Count)], nodes, occupied);

            while (nodes.Count < count)
            {
                openings.Clear();
                for (int i = 1; i < nodes.Count; i++)
                    GatherSides(nodes[i], occupied, openings);
                if (openings.Count == 0)
                    return null;
                Attach(openings[reserve ? 0 : sequence.Index(openings.Count)], nodes, occupied);
            }
            return nodes;
        }

        private static void GatherSides(Node node, HashSet<Vector2Int> occupied, List<Opening> openings)
        {
            for (int i = 0; i < 4; i++)
            {
                var opening = new Opening(node, FloorGrid.Direction(i));
                if (!occupied.Contains(opening.Cell))
                    openings.Add(opening);
            }
        }

        private static Node Attach(Opening opening, List<Node> nodes, HashSet<Vector2Int> occupied)
        {
            Node room = new Node
            {
                Cell = opening.Cell,
                Depth = opening.Parent.Depth + 1,
                Exits = FloorGrid.Opposite(opening.Side)
            };
            opening.Parent.Exits |= opening.Side;
            nodes.Add(room);
            occupied.Add(room.Cell);
            return room;
        }

        private static bool SelectRooms(FloorConfiguration config, List<Node> nodes, int seed, bool reserve,
            ref Sequence sequence, out FloorLayout layout, Predicate<RoomTemplate> allowedBoss, FloorModifier initialModifiers)
        {
            layout = null;
            Node boss = null;
            foreach (Node node in nodes)
                if (node.Depth >= config.MinimumBossDistance && IsLeaf(node) &&
                    (boss == null || node.Depth > boss.Depth) && HasTemplate(config, RoomKind.Boss, node.Exits, allowedBoss))
                    boss = node;
            if (boss == null)
                return false;
            boss.Kind = RoomKind.Boss;

            var choices = new List<Node>();
            if (!Place(config, nodes, RoomKind.Treasure, false, choices, ref sequence))
                return false;

            bool memories = (initialModifiers & FloorModifier.GoodMemories) != 0;
            bool birthday = (initialModifiers & FloorModifier.StrangeBirthday) != 0;
            int eventChance = AdjustChance(config.EventChance, (memories ? 24 : 0) + (birthday ? 16 : 0));
            int secretChance = AdjustChance(config.SecretChance, birthday ? 24 : 0);
            int challengeChance = AdjustChance(config.ChallengeChance, birthday ? 21 : memories ? -25 : 0);
            int choiceChance = AdjustChance(config.ChoiceChance, birthday ? 18 : memories ? -18 : 0);
            int sonyaChance = AdjustChance(config.SonyaChance, memories ? 46 : 0);
            int abandonedChance = AdjustChance(config.AbandonedChance, birthday ? 19 : 0);

            // Reserve enough encounters even if all optional room rolls succeed.
            int optionalSlots = nodes.Count - 6;
            if (sequence.Index(100) < config.ShopChance && Place(config, nodes, RoomKind.Shop, false, choices, ref sequence))
                optionalSlots--;
            if (optionalSlots > 0 && sequence.Index(100) < secretChance &&
                Place(config, nodes, RoomKind.Secret, true, choices, ref sequence))
                optionalSlots--;
            if (optionalSlots > 0 && sequence.Index(100) < eventChance &&
                Place(config, nodes, RoomKind.Event, false, choices, ref sequence))
                optionalSlots--;
            if (birthday && optionalSlots > 0 && eventChance > 0)
            {
                var secondEvent = new Sequence(unchecked(seed ^ (int)0xD29AD327));
                if (secondEvent.Index(100) < 70)
                    Place(config, nodes, RoomKind.Event, true, choices, ref secondEvent);
            }

            var rooms = new FloorRoom[nodes.Count];
            var usedCombat = config.PreferDistinctCombatTemplates ? new HashSet<RoomTemplate>() : null;
            Predicate<RoomTemplate> unused = usedCombat != null ? template => !usedCombat.Contains(template) : null;
            for (int i = 0; i < nodes.Count; i++)
            {
                Node node = nodes[i];
                int rank = Mathf.Min(3, node.Depth * 4 / (boss.Depth + 1));
                var filter = node.Kind == RoomKind.Boss ? allowedBoss : node.Kind == RoomKind.Combat ? unused : null;
                var template = PickTemplate(config, node, rank, ref sequence, filter);
                // A custom catalog may only have one fit for a particular door mask.
                if (template == null && node.Kind == RoomKind.Combat && unused != null)
                    template = PickTemplate(config, node, rank, ref sequence);
                if (template == null)
                    return false;
                if (node.Kind == RoomKind.Combat)
                    usedCombat?.Add(template);
                rooms[i] = new FloorRoom(i, node.Cell, node.Kind, node.Exits, node.Depth, template,
                    unchecked((int)sequence.NextBits()));
            }
            // An optional event leaf may become a challenge. Keep all normal draws unchanged.
            if (!reserve && challengeChance > 0)
            {
                var challenge = new Sequence(unchecked(seed ^ (int)0x48A5C3DF));
                if (challenge.Index(100) < challengeChance)
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        if (nodes[i].Kind != RoomKind.Event || !IsLeaf(nodes[i]))
                            continue;
                        Node candidate = nodes[i];
                        candidate.Kind = RoomKind.Challenge;
                        var template = PickTemplate(config, candidate, 2, ref challenge);
                        if (template != null)
                        {
                            FloorRoom old = rooms[i];
                            rooms[i] = new FloorRoom(old.Id, old.Cell, RoomKind.Challenge, old.Exits,
                                old.Depth, template, old.ContentSeed);
                        }
                        break;
                    }
            }
            // The mirror replaces only an optional shop leaf, without rerolling normal rooms.
            if (!reserve && config.CurseChance > 0)
            {
                var bargain = new Sequence(unchecked(seed ^ (int)0x1B6DC24A));
                if (bargain.Index(100) < config.CurseChance)
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        if (nodes[i].Kind != RoomKind.Shop || !IsLeaf(nodes[i]))
                            continue;
                        Node candidate = nodes[i];
                        candidate.Kind = RoomKind.Curse;
                        var template = PickTemplate(config, candidate, 1, ref bargain);
                        if (template != null)
                        {
                            FloorRoom old = rooms[i];
                            rooms[i] = new FloorRoom(old.Id, old.Cell, RoomKind.Curse, old.Exits,
                                old.Depth, template, old.ContentSeed);
                        }
                        break;
                    }
            }
            if (!reserve)
            {
                ReplaceLeaf(config, rooms, seed ^ 0x174C2B95, choiceChance, RoomKind.Event, RoomKind.Choice);
                ReplaceLeaf(config, rooms, seed ^ 0x61481253, abandonedChance, RoomKind.Secret, RoomKind.Abandoned);
                int combats = 0;
                foreach (var room in rooms)
                    if (room.Kind == RoomKind.Combat)
                        combats++;
                if (combats > 3)
                    ReplaceLeaf(config, rooms, seed ^ 0x2F18D567, sonyaChance, RoomKind.Combat, RoomKind.Sonya,
                        room => room.Depth >= (memories ? 2 : 3) && (memories || config.CanReplaceWithSonya(room.Template)));
            }
            layout = new FloorLayout(seed, reserve, rooms);
            return true;
        }

        // A zero in the authored catalog explicitly disables that optional room type.
        private static int AdjustChance(int configured, int delta) =>
            configured == 0 ? 0 : Math.Clamp(configured + delta, 0, 100);

        private static void ReplaceLeaf(FloorConfiguration config, FloorRoom[] rooms, int seed, int chance,
            RoomKind source, RoomKind replacement, Predicate<FloorRoom> filter = null)
        {
            if (chance == 0)
                return;
            var roll = new Sequence(seed);
            if (roll.Index(100) >= chance)
                return;
            foreach (var old in rooms)
            {
                int exits = (int)old.Exits;
                if (old.Kind != source || old.Depth < 2 || exits == 0 || (exits & (exits - 1)) != 0 ||
                    filter != null && !filter(old))
                    continue;
                var node = new Node { Kind = replacement, Exits = old.Exits, Depth = old.Depth };
                var template = PickTemplate(config, node, 1, ref roll);
                if (template == null)
                    continue;
                rooms[old.Id] = new FloorRoom(old.Id, old.Cell, replacement, old.Exits,
                    old.Depth, template, old.ContentSeed);
                return;
            }
        }

        private static bool Place(FloorConfiguration config, List<Node> nodes, RoomKind kind, bool leafOnly,
            List<Node> choices, ref Sequence sequence)
        {
            choices.Clear();
            foreach (Node node in nodes)
                if (node.Kind == RoomKind.Combat && node.Depth >= 2 && IsLeaf(node) && HasTemplate(config, kind, node.Exits))
                    choices.Add(node);

            if (choices.Count == 0 && !leafOnly)
                foreach (Node node in nodes)
                    if (node.Kind == RoomKind.Combat && node.Depth >= 2 && HasTemplate(config, kind, node.Exits))
                        choices.Add(node);

            if (choices.Count == 0)
                return false;
            choices[sequence.Index(choices.Count)].Kind = kind;
            return true;
        }

        private static bool IsLeaf(Node node)
        {
            int mask = (int)node.Exits;
            return mask != 0 && (mask & (mask - 1)) == 0;
        }

        private static bool HasTemplate(FloorConfiguration config, RoomKind kind, RoomExits exits, Predicate<RoomTemplate> allowed = null)
        {
            foreach (RoomTemplate template in config.TemplateSpan)
                if (template.Supports(kind, exits) && (allowed == null || allowed(template)))
                    return true;
            return false;
        }

        private static RoomTemplate PickTemplate(FloorConfiguration config, Node node, int rank, ref Sequence sequence,
            Predicate<RoomTemplate> allowed = null)
        {
            int total = 0;
            foreach (RoomTemplate template in config.TemplateSpan)
                if (template.Supports(node.Kind, node.Exits) && (allowed == null || allowed(template)))
                    total += WeightedDifficulty(template, rank);
            if (total == 0)
                return null;

            int roll = sequence.Index(total);
            foreach (RoomTemplate template in config.TemplateSpan)
            {
                if (!template.Supports(node.Kind, node.Exits) || allowed != null && !allowed(template))
                    continue;
                roll -= WeightedDifficulty(template, rank);
                if (roll < 0)
                    return template;
            }
            return null;
        }

        private static int WeightedDifficulty(RoomTemplate template, int rank) =>
            Math.Clamp(template.Weight, 1, 100) * (4 - Math.Abs(rank - Math.Clamp(template.Difficulty, 0, 3)));
    }
}
