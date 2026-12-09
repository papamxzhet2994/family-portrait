using System;
using System.Collections.Generic;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private readonly struct HazardSite
        {
            public readonly ChildhoodIIHazardKind Kind;
            public readonly Vector3 Position, Forward;
            public readonly Transform Source;

            public HazardSite(ChildhoodIIHazardKind kind, Vector3 position, Vector3 forward, Transform source)
            {
                Kind = kind;
                Position = position;
                Forward = forward;
                Source = source;
            }
        }

        // Every model comes from an existing second-floor room already referenced by the floor catalog.
        // Exact names keep ordinary props such as reward chests out of this list.
        private static readonly string[][] HazardModels =
        {
            new[] { "Signal bundle" },
            new[] { "Rounded CRT with mute dial" },
            new[] { "Wonky armoire", "Tall pendulum cabinet" },
            new[] { "Wall mirror splinter" },
            Array.Empty<string>(), // Painted on the actual floor, no duplicate floor geometry.
            new[] { "Toy wind-up snail", "Soft toy loop" },
            new[] { "Chair without back", "Hollow nightstand" },
            new[] { "Long tuning receiver", "Hall sequence meter" }
        };

        private static readonly Vector3[] HazardHeadings =
        {
            Vector3.forward, new(.7071068f, 0f, .7071068f), Vector3.right,
            new(.7071068f, 0f, -.7071068f), Vector3.back, new(-.7071068f, 0f, -.7071068f),
            Vector3.left, new(-.7071068f, 0f, .7071068f)
        };

        private List<HazardSite> BuildHazardSites(FloorRoom room, RoomInstance result, Transform environment,
            bool needsTrigger, bool shifting)
        {
            var sites = new List<HazardSite>(shifting ? 2 : 1);
            if (!IsSecondFloor || room.Kind != RoomKind.Combat || result.SpawnSpace == null || environment == null)
                return sites;

            uint key = HazardMix(unchecked((uint)room.ContentSeed) ^ 0x18b74bcdu);
            // Ordinary rooms are not all trap rooms. Scripted scenarios still look for their device.
            if (!needsTrigger && !shifting && key % 100u >= 77u)
                return sites;

            var reserved = new List<Vector3>(4)
            {
                RoomPoint(room, room.Template.RewardPoint),
                RoomPoint(room, CombatRewardPoint(room.Template))
            };
            // Reserve a deterministic active-offer anchor whether or not an item is currently unlocked.
            // Thus progress, already-taken pickups and entry side cannot move a saved hazard.
            Vector3? item = result.SpawnSpace.ItemLocation(0, reserved[0] + new Vector3(-1.6f, 0f, -.55f),
                reserved[0], reserved[1]);
            if (item.HasValue)
                reserved.Add(item.Value);

            var order = new List<ChildhoodIIHazardKind>(8);
            if (needsTrigger)
            {
                if ((key & 1u) == 0u) Add(ChildhoodIIHazardKind.Toy, ChildhoodIIHazardKind.Explosive);
                else Add(ChildhoodIIHazardKind.Explosive, ChildhoodIIHazardKind.Toy);
            }
            else if (shifting)
                Add(ChildhoodIIHazardKind.MovingObstacle, ChildhoodIIHazardKind.Floor);
            else
            {
                switch (room.Template.Identifier)
                {
                    case "ch2-television-tide":
                    case "ch2-static-archive":
                    case "ch2-disconnected-room":
                        Add(ChildhoodIIHazardKind.Television, ChildhoodIIHazardKind.Wire, ChildhoodIIHazardKind.Explosive);
                        break;
                    case "ch2-mirror-seam":
                    case "ch2-overgrown-frames":
                    case "ch2-crooked-clockwall":
                        Add(ChildhoodIIHazardKind.Mirror, ChildhoodIIHazardKind.Furniture);
                        break;
                    case "ch2-nursery-after":
                    case "ch2-nursery-stage":
                    case "ch2-unwound-toyroom":
                    case "ch2-double-bedroom":
                        Add(ChildhoodIIHazardKind.Toy, ChildhoodIIHazardKind.Furniture);
                        break;
                    case "ch2-folded-luggage":
                    case "ch2-turning-table":
                    case "ch2-supply-counter":
                        Add(ChildhoodIIHazardKind.Furniture, ChildhoodIIHazardKind.Explosive, ChildhoodIIHazardKind.MovingObstacle);
                        break;
                    case "ch2-missing-water":
                    case "ch2-stretched-hall":
                    case "ch2-negative-darkroom":
                        Add(ChildhoodIIHazardKind.Floor, ChildhoodIIHazardKind.Wire);
                        break;
                    default:
                        Add((ChildhoodIIHazardKind)(key >> 12 & 7u));
                        break;
                }
                // Rotate thematic alternatives so the same room doesn't always contain the same trap.
                if (order.Count > 1 && (key >> 5) % 4u == 0u)
                {
                    var first = order[0];
                    order.RemoveAt(0);
                    order.Add(first);
                }
                for (uint i = 0; i < 8; i++)
                    Add((ChildhoodIIHazardKind)((i + (key >> 20)) & 7u));
            }

            // One primary device per ordinary fight. A changing room can add one distinct
            // device after the first phase, only if both complete footprints leave a bypass.
            foreach (ChildhoodIIHazardKind kind in order)
                if (TryAddSite(kind, null))
                    break;

            if (shifting && sites.Count == 1)
            {
                var first = sites[0];
                var blocked = new HazardFootprint(first.Position, first.Forward, first.Kind);
                if (first.Kind == ChildhoodIIHazardKind.MovingObstacle)
                {
                    if (!TryAddSite(ChildhoodIIHazardKind.Wire, blocked))
                        TryAddSite(ChildhoodIIHazardKind.Floor, blocked);
                }
                else if (!TryAddSite(ChildhoodIIHazardKind.Furniture, blocked))
                    TryAddSite(ChildhoodIIHazardKind.MovingObstacle, blocked);
            }
            return sites;

            bool TryAddSite(ChildhoodIIHazardKind kind, HazardFootprint? current)
            {
                var source = HazardModel(kind, environment);
                if (source == null && kind != ChildhoodIIHazardKind.Floor)
                    return false;
                if (!result.SpawnSpace.TryHazardSite(kind, source, result.Openings, reserved,
                    HazardMix(unchecked(key ^ ((uint)kind + 1u) * 0x9e3779b9u)), current, out var site))
                    return false;
                sites.Add(site);
                return true;
            }

            void Add(params ChildhoodIIHazardKind[] kinds)
            {
                foreach (ChildhoodIIHazardKind kind in kinds)
                    if (!order.Contains(kind))
                        order.Add(kind);
            }
        }

        private Transform HazardModel(ChildhoodIIHazardKind kind, Transform environment)
        {
            var names = HazardModels[(int)kind];
            if (names.Length == 0)
                return null;
            var local = NamedModel(environment, names);
            if (local != null || configuration == null)
                return local;
            foreach (var template in configuration.Templates)
                if (template != null && template.Environment != null &&
                    NamedModel(template.Environment.transform, names) is Transform source && source != null)
                    return source;
            return null;

            static Transform NamedModel(Transform scope, string[] candidates)
            {
                Transform[] nodes = scope.GetComponentsInChildren<Transform>(true);
                foreach (string name in candidates)
                    foreach (var child in nodes)
                    {
                        if (child.name != name)
                            continue;
                        bool active = true;
                        for (Transform node = child; node != scope && active; node = node.parent)
                            active = node.gameObject.activeSelf;
                        if (active && child.GetComponentInChildren<MeshFilter>(true) != null)
                            return child;
                    }
                return null;
            }
        }

        private static uint HazardMix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }

        private readonly struct HazardFootprint
        {
            public readonly Vector3 A, B;
            public readonly float Padding;

            public HazardFootprint(Vector3 point, Vector3 forward, ChildhoodIIHazardKind kind)
            {
                float reach = ChildhoodIIHazard.ReachFor(kind);
                float radius = ChildhoodIIHazard.RadiusFor(kind);
                float halfWidth = ChildhoodIIHazard.HalfWidthFor(kind);
                A = point;
                B = kind is ChildhoodIIHazardKind.MovingObstacle or ChildhoodIIHazardKind.Television or
                    ChildhoodIIHazardKind.Furniture ? point + forward * reach : point;
                // Extra half a cell for the grid proof, and a body-width buffer around a solid obstacle.
                Padding = (kind is ChildhoodIIHazardKind.MovingObstacle or ChildhoodIIHazardKind.Television or
                    ChildhoodIIHazardKind.Furniture ? Mathf.Max(radius, halfWidth) : radius) +
                    (kind == ChildhoodIIHazardKind.MovingObstacle ? .56f : .26f);
            }

            public bool Crowds(HazardFootprint other)
            {
                float margin = Padding + .90f;
                int count = Mathf.Max(1, Mathf.CeilToInt((B - A).magnitude / .20f));
                for (int i = 0; i <= count; i++)
                    if (other.Within(Vector3.Lerp(A, B, i / (float)count), margin))
                        return true;
                return false;
            }

            public bool Within(Vector3 point, float margin = 0f)
            {
                point.y = 0f;
                Vector3 segment = B - A;
                float squared = segment.sqrMagnitude;
                float t = squared > .00001f ? Mathf.Clamp01(Vector3.Dot(point - A, segment) / squared) : 0f;
                float distance = Padding + margin;
                return (point - (A + segment * t)).sqrMagnitude <= distance * distance;
            }
        }

        private sealed partial class EncounterSpace
        {
            internal bool TryHazardSite(ChildhoodIIHazardKind kind, Transform source, RoomOpening[] openings,
                List<Vector3> reserved, uint key, HazardFootprint? prior, out HazardSite site)
            {
                site = default;
                int firstDoor = -1;
                for (int i = 0; i < doorEntries.Length; i++)
                    if ((room.Exits & FloorGrid.Direction(i)) != 0)
                    {
                        firstDoor = i;
                        break;
                    }

                if (firstDoor < 0)
                    return false;
                Vector3 start = PlayerEntry(firstDoor);
                bool[] connected = ReachableFrom(start);
                var protectedEntries = new List<Vector3>(16);
                for (int i = 0; i < doorEntries.Length; i++)
                {
                    Vector3 entry = doorEntries[i];
                    protectedEntries.Add(entry);
                    protectedEntries.Add(PlayerEntry(i));
                    // Protect the direct step-in line, not merely the spawn marker.
                    protectedEntries.Add(entry - new Vector3(entry.x, 0f, entry.z).normalized * .78f);
                    if (openings[i] != null)
                        protectedEntries.Add(root.InverseTransformPoint(openings[i].transform.position));
                }
                // Seed picks a cardinal/diagonal quadrant. Good candidates remain reachable
                // irrespective of which entrance is used to instantiate the room.
                int head = (int)(key % (uint)HazardHeadings.Length);
                int startIndex = (int)((key >> 8) % (uint)free.Length);
                var candidates = new List<(float score, int index, int heading)>();
                for (int step = 0; step < free.Length; step++)
                {
                    int index = (startIndex + step) % free.Length;
                    if (!connected[index])
                        continue;
                    Vector3 p = Point(index);
                    float radius = p.magnitude;
                    // Sample the central playable area first, then the edges; avoid all door shelves.
                    float variation = (HazardMix(unchecked(key + (uint)index * 0x85ebca6bu)) >> 8) *
                        (1f / 16777216f);
                    float score = Mathf.Abs(radius - 3.32f) * .32f - variation * 1.47f;
                    int headings = kind is ChildhoodIIHazardKind.Television or ChildhoodIIHazardKind.Furniture or
                        ChildhoodIIHazardKind.MovingObstacle ? HazardHeadings.Length : 1;
                    for (int h = 0; h < headings; h++)
                    {
                        int heading = (head + h) % HazardHeadings.Length;
                        var footprint = new HazardFootprint(p, HazardHeadings[heading], kind);
                        if (!FitsRoom(footprint) || prior.HasValue && footprint.Crowds(prior.Value) || IntersectsProtected(footprint, protectedEntries, reserved) ||
                            !HasFreeCenterline(footprint, connected))
                            continue;
                        candidates.Add((score + h * .021f, index, heading));
                    }
                }

                candidates.Sort((a, b) => a.score != b.score ? a.score.CompareTo(b.score) :
                    a.index != b.index ? a.index.CompareTo(b.index) : a.heading.CompareTo(b.heading));
                // Cap expensive connectivity probes on heavily furnished/reshaped rooms.
                // Ranked candidates are distributed by seed; refusal is safer than a forced placement.
                int count = Mathf.Min(72, candidates.Count);
                var passed = new bool[free.Length];
                var blocked = new bool[free.Length];
                var queue = new int[free.Length];
                for (int i = 0; i < count; i++)
                {
                    var candidate = candidates[i];
                    Vector3 point = Point(candidate.index);
                    Vector3 forward = HazardHeadings[candidate.heading];
                    var footprint = new HazardFootprint(point, forward, kind);
                    if (!HazardLeavesRoutes(start, connected, reserved, footprint, prior, passed, blocked, queue))
                        continue;
                    site = new HazardSite(kind, point, forward, source);
                    return true;
                }

                return false;
            }

            private bool FitsRoom(HazardFootprint shape)
            {
                // Grid's min is already inset 0.63 m. Keep the full dangerous shape
                // or moving volume within the wall line, with an additional wall safety margin.
                Vector2 limit = -min + Vector2.one * .21f;
                float edge = shape.Padding;
                return Mathf.Max(Mathf.Abs(shape.A.x), Mathf.Abs(shape.B.x)) + edge <= limit.x &&
                    Mathf.Max(Mathf.Abs(shape.A.z), Mathf.Abs(shape.B.z)) + edge <= limit.y;
            }

            private static bool IntersectsProtected(HazardFootprint shape, List<Vector3> entrances, List<Vector3> reserved)
            {
                foreach (Vector3 entry in entrances)
                    if (shape.Within(entry, 1.35f))
                        return true;
                foreach (Vector3 reward in reserved)
                    if (shape.Within(reward, .66f))
                        return true;
                return false;
            }

            private bool HasFreeCenterline(HazardFootprint shape, bool[] connected)
            {
                int checks = Mathf.Max(1, Mathf.CeilToInt((shape.B - shape.A).magnitude / (Step * .53f)));
                Vector3 sideways = Vector3.Cross(Vector3.up, shape.B - shape.A).normalized;
                if (sideways.sqrMagnitude == 0f)
                    sideways = Vector3.right;
                float edge = Mathf.Max(.12f, shape.Padding - .63f);
                for (int i = 0; i <= checks; i++)
                {
                    Vector3 p = Vector3.Lerp(shape.A, shape.B, i / (float)checks);
                    if (!Connected(p, connected))
                        return false;
                    // No hidden damage or solid motion through cupboards: prove clearance immediately
                    // either side of the line as well. Grid obstacles are already inflated for actors.
                    if (!Connected(p + sideways * edge, connected) || !Connected(p - sideways * edge, connected))
                        return false;
                }

                return true;
            }

            private bool Connected(Vector3 point, bool[] cells)
            {
                int x = Mathf.RoundToInt((point.x - min.x) / Step);
                int z = Mathf.RoundToInt((point.z - min.y) / Step);
                return x >= 0 && x < width && z >= 0 && z < height && cells[z * width + x];
            }

            private bool HazardLeavesRoutes(Vector3 start, bool[] reachable, List<Vector3> reserved, HazardFootprint shape,
                HazardFootprint? prior, bool[] passed, bool[] excluded, int[] queue)
            {
                int entrance = NearestFree(start);
                if (entrance < 0 || shape.Within(Point(entrance)))
                    return false;
                Array.Clear(passed, 0, passed.Length);
                int head = 0, tail = 0, outside = 0;
                for (int i = 0; i < reachable.Length; i++)
                {
                    if (!reachable[i])
                        continue;
                    Vector3 p = Point(i);
                    excluded[i] = shape.Within(p) || prior.HasValue && prior.Value.Within(p);
                    if (!excluded[i])
                        outside++;
                }

                Visit(entrance);
                while (head < tail)
                {
                    int i = queue[head++];
                    if (i % width > 0) Visit(i - 1);
                    if (i % width + 1 < width) Visit(i + 1);
                    if (i >= width) Visit(i - width);
                    if (i + width < free.Length) Visit(i + width);
                }

                // Reaching every uncovered cell preserves each existing route, not merely one
                // door-to-door connection. Treat the whole sweep as blocked at once for proof.
                if (tail != outside || tail < 24)
                    return false;
                foreach (Vector3 point in reserved)
                {
                    int choice = NearestFree(point);
                    if (choice >= 0 && reachable[choice] && !passed[choice])
                        return false;
                }
                for (int i = 0; i < doorEntries.Length; i++)
                    if ((room.Exits & FloorGrid.Direction(i)) != 0)
                    {
                        int next = NearestFree(doorEntries[i]);
                        if (next < 0 || !passed[next])
                            return false;
                    }
                return true;

                void Visit(int i)
                {
                    if (!reachable[i] || excluded[i] || passed[i])
                        return;
                    passed[i] = true;
                    queue[tail++] = i;
                }
            }
        }
    }
}
