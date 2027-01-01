using System.Buffers;
using System.Collections.Generic;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private sealed partial class EncounterSpace
        {
            private const float Step = .48f;
            private readonly Transform root;
            private readonly FloorRoom room;
            private readonly int width, height;
            private readonly Vector2 min;
            private readonly bool[] free;
            private readonly Vector3[] doorEntries;
            private readonly bool seededVariation;
            private readonly Vector3 schoolAnchorScale;
            private bool[] enemyEntranceCells;
            private RoomOpening[] arrivalOpenings;
            private readonly Vector3?[] resolvedArrivals = new Vector3?[4];

            internal EncounterSpace(Transform root, FloorRoom room, Vector2? roomSize = null, Vector3[] entryPoints = null, bool seededVariation = true)
            {
                this.root = root;
                this.room = room;
                this.seededVariation = seededVariation;
                doorEntries = entryPoints ?? room.Template.EntryPoints.ToArray();
                Vector2 dimensions = roomSize ?? room.Template.RoomSize;
                schoolAnchorScale = room.Template.SchoolFormatEnvironment && dimensions != room.Template.RoomSize
                    ? new Vector3(dimensions.x / room.Template.RoomSize.x, 1f, dimensions.y / room.Template.RoomSize.y)
                    : Vector3.one;
                min = -.5f * dimensions + Vector2.one * .63f;
                width = Mathf.Max(1, Mathf.FloorToInt(-min.x * 2f / Step) + 1);
                height = Mathf.Max(1, Mathf.FloorToInt(-min.y * 2f / Step) + 1);
                free = new bool[width * height];
                System.Array.Fill(free, true);
                int solid = LayerMask.NameToLayer("EnvironmentSolid");
                foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                {
                    if (collider == null || !collider.enabled || collider.isTrigger ||
                        collider.gameObject.layer != solid || !AuthoredActive(collider.transform))
                        continue;
                    Bounds local;
                    if (collider is BoxCollider box)
                        local = new Bounds(box.center, box.size);
                    else if (collider is MeshCollider mesh && mesh.sharedMesh != null)
                        local = mesh.sharedMesh.bounds;
                    else if (collider is CapsuleCollider capsule)
                    {
                        Vector3 size = Vector3.one * (capsule.radius * 2f);
                        size[capsule.direction] = Mathf.Max(capsule.height, size[capsule.direction]);
                        local = new Bounds(capsule.center, size);
                    }
                    else if (collider is SphereCollider sphere)
                        local = new Bounds(sphere.center, Vector3.one * (sphere.radius * 2f));
                    else
                        continue;
                    Matrix4x4 toRoom = root.worldToLocalMatrix * collider.transform.localToWorldMatrix;
                    var projected = new Bounds(toRoom.MultiplyPoint3x4(local.center), Vector3.zero);
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Vector3 e = local.extents;
                        projected.Encapsulate(toRoom.MultiplyPoint3x4(local.center + new Vector3(
                            (corner & 1) == 0 ? -e.x : e.x, (corner & 2) == 0 ? -e.y : e.y,
                            (corner & 4) == 0 ? -e.z : e.z)));
                    }
                    if (projected.max.y < .17f || projected.min.y > 1.42f)
                        continue;
                    projected.Expand(new Vector3(.92f, 0f, .92f));
                    // Rasterize each blocker once. Keep the same strict comparisons
                    // at the edges as Point() so a seed retains its walkable cells.
                    Vector3 low = projected.min, high = projected.max;
                    int first = 0, last = width - 1;
                    while (first < width && min.x + first * Step <= low.x) first++;
                    while (last >= first && min.x + last * Step >= high.x) last--;
                    if (last < first) continue;
                    for (int row = 0; row < height; row++)
                    {
                        float z = min.y + row * Step;
                        if (z >= high.z) break;
                        if (z > low.z) System.Array.Clear(free, row * width + first, last - first + 1);
                    }
                }
            }

            internal void ExcludeCutouts(System.ReadOnlySpan<Vector4> cutouts)
            {
                if (cutouts.IsEmpty) return;
                // The physical floor and recessed walls enforce real boundaries;
                // also reserve voids explicitly so all grid-based placement is safe
                // even if an inactive render/collider has not awakened yet.
                for (int i = 0; i < free.Length; i++)
                    if (free[i] && RoomTemplate.IsShapeVoid(Point(i), cutouts, .46f))
                        free[i] = false;
            }

            private bool AuthoredActive(Transform node)
            {
                for (; node != null && node != root; node = node.parent)
                    if (!node.gameObject.activeSelf)
                        return false;
                return true; // The generated room root is intentionally dormant during assembly.
            }

            private Vector3 Point(int index) => new(min.x + index % width * Step, 0f, min.y + index / width * Step);

            private int NearestFree(Vector3 origin)
            {
                int nearest = -1;
                float best = float.PositiveInfinity;
                origin.y = 0f;
                for (int i = 0; i < free.Length; i++)
                {
                    if (!free[i])
                        continue;
                    float distance = (Point(i) - origin).sqrMagnitude;
                    if (distance >= best)
                        continue;
                    best = distance;
                    nearest = i;
                }
                return nearest;
            }

            internal Vector3 PlayerEntry(int side)
            {
                Vector3 authored = doorEntries[side];
                int index = NearestFree(authored);
                if (index < 0)
                    return authored;
                if (resolvedArrivals[side] is Vector3 cached)
                    return cached;

                Vector3 p = Point(index);
                p.y = authored.y;
                RoomDoor door = arrivalOpenings?[side]?.Door;
                if (door != null && !door.ClearsArrival(root.TransformPoint(p)))
                {
                    var connected = ReachableFrom(p);
                    float best = 2.25f * 2.25f;
                    for (int i = 0; i < connected.Length; i++)
                    {
                        if (!connected[i])
                            continue;
                        Vector3 candidate = Point(i);
                        candidate.y = authored.y;
                        float distance = (candidate - authored).sqrMagnitude;
                        if (distance >= best || !door.ClearsArrival(root.TransformPoint(candidate)))
                            continue;
                        p = candidate;
                        best = distance;
                    }
                }
                resolvedArrivals[side] = p;
                return p;
            }

            internal void SetArrivalOpenings(RoomOpening[] openings)
            {
                arrivalOpenings = openings;
                System.Array.Clear(resolvedArrivals, 0, resolvedArrivals.Length);
            }

            private bool[] ReachableFrom(Vector3 origin)
            {
                var visited = new bool[free.Length];
                int start = NearestFree(origin);
                if (start < 0)
                    return visited;
                var pending = ArrayPool<int>.Shared.Rent(free.Length);
                int head = 0, tail = 0;
                try
                {
                    pending[tail++] = start;
                    visited[start] = true;
                    while (head < tail)
                    {
                        int i = pending[head++];
                        if (i % width > 0) Visit(i - 1);
                        if (i % width + 1 < width) Visit(i + 1);
                        if (i >= width) Visit(i - width);
                        if (i + width < free.Length) Visit(i + width);
                    }
                    return visited;
                }
                finally
                {
                    ArrayPool<int>.Shared.Return(pending);
                }

                void Visit(int i)
                {
                    if (!free[i] || visited[i])
                        return;
                    visited[i] = true;
                    pending[tail++] = i;
                }
            }

            // Reserve newly introduced static scenery in the existing navigation map.
            // Special station/offer and arrival cells were selected before scenic dressing.
            // Preserve their exact nearest cells, and never split the formerly reachable
            // walkable region. The caller tests candidates before committing one.
            internal bool TryReserveScenicBody(Bounds body, Vector3 reward, Vector3? interaction, bool commit, List<Vector3> protectedActors = null)
            {
                int side = -1;
                for (int i = 0; i < doorEntries.Length; i++)
                    if ((room.Exits & FloorGrid.Direction(i)) != 0) { side = i; break; }
                if (side < 0) return false;
                Vector3 origin = PlayerEntry(side);
                var previous = ReachableFrom(origin);
                int rewardCell = NearestFree(reward);
                int actionCell = interaction.HasValue ? NearestFree(interaction.Value) : -1;
                var arrivals = new List<int>();
                for (int i = 0; i < doorEntries.Length; i++)
                    if ((room.Exits & FloorGrid.Direction(i)) != 0)
                        arrivals.Add(NearestFree(PlayerEntry(i)));
                // Same horizontal margin as the constructor's EnvironmentSolid rasterization.
                body.Expand(new Vector3(.92f, 0f, .92f));
                var changed = new List<int>();
                var protectedEntries = EnemyEntranceCells;
                if (protectedActors != null)
                    foreach (var actor in protectedActors)
                        if (actor.x > body.min.x && actor.x < body.max.x && actor.z > body.min.z && actor.z < body.max.z) return false;
                for (int i = 0; i < free.Length; i++)
                {
                    if (!free[i]) continue;
                    Vector3 p = Point(i);
                    if (p.x > body.min.x && p.x < body.max.x && p.z > body.min.z && p.z < body.max.z)
                        changed.Add(i);
                }
                if (changed.Contains(rewardCell) || changed.Contains(actionCell) ||
                    arrivals.Exists(changed.Contains)) return false;
                foreach (int i in changed) if (protectedEntries[i]) return false;
                if (protectedActors != null)
                    foreach (var actor in protectedActors)
                        if (changed.Contains(NearestFree(actor))) return false;
                foreach (int i in changed) free[i] = false;
                bool keep = false;
                try
                {
                    var current = ReachableFrom(origin);
                    for (int i = 0; i < free.Length; i++)
                        if (free[i] && previous[i] && !current[i]) return false;
                    if (!HasUsableDoorRoutes()) return false;
                    keep = commit;
                    return true;
                }
                finally
                {
                    if (!keep) foreach (int i in changed) free[i] = true;
                }
            }

            private readonly struct SpawnCell
            {
                internal readonly bool Available;
                internal readonly Vector3 Point;
                internal readonly float Distance, AnchorDistance;

                internal SpawnCell(Vector3 point, float distance, float anchorDistance)
                {
                    Available = true;
                    Point = point;
                    Distance = distance;
                    AnchorDistance = anchorDistance;
                }
            }

            internal List<Vector3> Select(EnemyEncounter.Plan plan, int entryIndex, float clearance, uint variationSalt = 0)
            {
                Vector3 entry = PlayerEntry(entryIndex);
                float fallback = Mathf.Max(3.8f, clearance);
                clearance = Mathf.Max(4.5f, fallback);
                var reserved = EnemyEntranceCells;
                var connected = ReachableFrom(entry);
                var candidates = ArrayPool<SpawnCell>.Shared.Rent(connected.Length);
                try
                {
                    // Door lanes, distance from entry and distance to authored spawn anchors do
                    // not change between actors or retries. Keep these out of the roster loop.
                    for (int i = 0; i < connected.Length; i++)
                    {
                        candidates[i] = default;
                        if (!connected[i])
                            continue;
                        Vector3 point = Point(i);
                        float distance = (point - entry).magnitude;
                        if (distance < fallback || reserved[i] || movingPropSpawns != null && movingPropSpawns[i])
                            continue;
                        float authored = 10f;
                        foreach (var anchor in room.Template.EnemySpawns)
                            authored = Mathf.Min(authored, (Vector3.Scale(anchor, schoolAnchorScale) - point).magnitude);
                        candidates[i] = new SpawnCell(point, distance, authored);
                    }
                    if (plan.IsMinorPack)
                        return SelectPack(plan.Roster.Length, entryIndex, clearance, entry, candidates, connected.Length);
                    var preferred = ScoreSpawns(plan, entryIndex, clearance, entry, candidates, connected.Length, variationSalt);
                    if (preferred.Count == plan.Roster.Length || fallback >= clearance)
                        return preferred;

                    // Tight rooms may still use the nearer legal cells. Don't relax
                    // the all-exit reserve or silently lose a whole group to the preference.
                    var compact = ScoreSpawns(plan, entryIndex, fallback, entry, candidates, connected.Length, variationSalt);
                    return compact.Count > preferred.Count ? compact : preferred;
                }
                finally
                {
                    ArrayPool<SpawnCell>.Shared.Return(candidates);
                }
            }

            private List<Vector3> SelectPack(int size, int side, float clearance, Vector3 entry,
                SpawnCell[] cells, int count)
            {
                uint seed = Mix(unchecked((uint)room.ContentSeed ^ ((uint)side + 1u) * 0x69E2C415u));
                var towardRoom = new Vector3(-entry.x, 0f, -entry.z).normalized;
                var across = Vector3.Cross(Vector3.up, towardRoom);
                var cluster = new List<Vector3>(size);
                // Vary the anchor, while keeping the group in one open patch rather than
                // merely on close points separated by a sofa or wall.
                for (int trial = 0; trial < 8; trial++)
                {
                    var focus = Focus(entry, 5.85f, Mix(unchecked(seed + (uint)trial * 0x85EBCA6Bu)));
                    cluster.Clear();
                    for (int slot = 0; slot < size; slot++)
                    {
                        int pick = -1;
                        float high = float.NegativeInfinity;
                        float mirror = (seed & 1u) != 0 ? 1f : -1f;
                        Vector3 want = slot == 0 ? focus : cluster[0] +
                            across * (slot == 1 ? 1.28f : slot == 2 ? -1.18f : .07f) * mirror +
                            towardRoom * (slot == 1 ? .35f : slot == 2 ? .72f : 1.42f);
                        for (int i = 0; i < count; i++)
                        {
                            ref readonly var cell = ref cells[i];
                            if (!cell.Available || cell.Distance < clearance) continue;
                            float score = -(cell.Point - want).sqrMagnitude;
                            if (score <= high) continue;
                            bool clear = true;
                            foreach (var prior in cluster)
                            {
                                float gap = (cell.Point - prior).sqrMagnitude;
                                if (gap < 1f || gap > 2.45f * 2.45f || !OpenPackSegment(prior, cell.Point))
                                { clear = false; break; }
                            }
                            if (!clear) continue;
                            high = score;
                            pick = i;
                        }
                        if (pick < 0) break;
                        cluster.Add(cells[pick].Point);
                    }
                    if (cluster.Count == size) return cluster;
                }
                cluster.Clear();
                return cluster;
            }

            private bool OpenPackSegment(Vector3 a, Vector3 b)
            {
                int samples = Mathf.CeilToInt((a - b).magnitude / (Step * .5f));
                for (int i = 1; i < samples; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / samples);
                    int x = Mathf.Clamp(Mathf.RoundToInt((p.x - min.x) / Step), 0, width - 1);
                    int z = Mathf.Clamp(Mathf.RoundToInt((p.z - min.y) / Step), 0, height - 1);
                    if (!free[z * width + x]) return false;
                }
                return true;
            }

            private List<Vector3> ScoreSpawns(EnemyEncounter.Plan plan, int entryIndex, float clearance,
                Vector3 entry, SpawnCell[] candidates, int count, uint variationSalt)
            {
                // Preserve both the authored tutorial and the exact search order and score
                // arithmetic of generated encounters, including ties.
                bool tutorial = room.Depth == 1;
                bool vary = seededVariation && !tutorial;
                uint seed = Mix(unchecked((uint)room.ContentSeed ^ ((uint)entryIndex + 1u) * 0x9E3779B9u ^ variationSalt));
                List<Vector3> best = null;
                int attempts = vary ? 4 : 1;
                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    uint salt = Mix(unchecked(seed + (uint)attempt * 0x85EBCA6Bu));
                    var positions = new List<Vector3>(plan.Roster.Length);
                    for (int actor = 0; actor < plan.Roster.Length; actor++)
                    {
                        bool ranged = EnemyEncounter.Ranged(plan.Roster[actor]);
                        uint actorSeed = Mix(unchecked(salt + (uint)actor * 0x27D4EB2Du));
                        float minDistance = tutorial ? clearance : clearance + (ranged ? .85f : 0f);
                        float preferredRange = ranged ? 6.75f : 5.35f;
                        if (vary)
                            preferredRange += (Unit(actorSeed ^ 0x9BAEE041u) - .35f) * 3.15f;
                        Vector3 focus = vary ? Focus(entry, preferredRange, actorSeed) : default;
                        int current = -1;
                        float highScore = float.NegativeInfinity;
                        int i = vary ? 0 :
                            (int)(unchecked((uint)room.ContentSeed + 281u * (uint)actor) % (uint)count);
                        for (int cursor = 0; cursor < count; cursor++)
                        {
                            ref readonly var cell = ref candidates[i];
                            int index = i;
                            if (++i == count)
                                i = 0;
                            if (!cell.Available || cell.Distance < minDistance)
                                continue;
                            Vector3 candidate = cell.Point;
                            float separation = 6f;
                            foreach (Vector3 other in positions)
                                separation = Mathf.Min(separation, (other - candidate).magnitude);
                            if (separation < 1.60f)
                                continue;
                            float score = -Mathf.Abs(cell.Distance - preferredRange) * .75f + separation * .42f;
                            if (!vary)
                                score -= cell.AnchorDistance * .34f;
                            else
                                score -= (focus - candidate).magnitude * .85f + cell.AnchorDistance * .08f;
                            if (score <= highScore)
                                continue;
                            highScore = score;
                            current = index;
                        }
                        if (current < 0)
                            break;
                        positions.Add(candidates[current].Point);
                    }
                    if (positions.Count == plan.Roster.Length)
                        return positions;
                    if (best == null || positions.Count > best.Count)
                        best = positions;
                }
                return best;
            }

            private static Vector3 Focus(Vector3 entry, float radius, uint seed)
            {
                Vector3 forward = new Vector3(-entry.x, 0f, -entry.z).normalized;
                if (forward.sqrMagnitude < .01f)
                    forward = Vector3.forward;
                float angle = (Unit(seed ^ 0xB5297A4Du) * 2f - 1f) * 1.06f;
                Vector3 lateral = new Vector3(forward.z, 0f, -forward.x);
                Vector3 target = entry + (Mathf.Cos(angle) * forward + Mathf.Sin(angle) * lateral) * radius;
                target.y = 0f;
                return target;
            }

            private static float Unit(uint value) => (Mix(value) >> 8) * (1f / 16777216f);

            private static uint Mix(uint value)
            {
                unchecked
                {
                    value ^= value >> 16;
                    value *= 0x7FEB352Du;
                    value ^= value >> 15;
                    value *= 0x846CA68Bu;
                    return value ^ value >> 16;
                }
            }

            internal Vector3? ItemLocation(int actualEntry, Vector3 desired, Vector3 first, Vector3 second)
            {
                // Pick the position from a stable entry, independent of discovery/Continue order.
                int side = 0;
                for (; side < 4; side++)
                    if ((room.Exits & FloorGrid.Direction(side)) != 0)
                        break;
                if (side >= 4)
                    side = Mathf.Clamp(actualEntry, 0, 3);
                var connected = ReachableFrom(PlayerEntry(side));
                int chosen = -1;
                float bestDistance = float.PositiveInfinity;
                for (int i = 0; i < connected.Length; i++)
                {
                    if (!connected[i])
                        continue;
                    Vector3 p = Point(i);
                    float distance = (p - desired).sqrMagnitude;
                    if (distance >= bestDistance || InDoorLane(p) ||
                        (p - first).sqrMagnitude < 2.45f || (p - second).sqrMagnitude < 2.45f)
                        continue;
                    bestDistance = distance;
                    chosen = i;
                }
                return chosen < 0 ? (Vector3?)null : Point(chosen);
            }

            private bool InDoorLane(Vector3 p)
            {
                for (int side = 0; side < 4; side++)
                {
                    if ((room.Exits & FloorGrid.Direction(side)) == 0)
                        continue;
                    if ((p - doorEntries[side]).sqrMagnitude < 1.72f * 1.72f)
                        return true;
                }
                return false;
            }

            private bool[] EnemyEntranceCells
            {
                get
                {
                    if (enemyEntranceCells == null)
                        ProtectEnemyEntrances(null);
                    return enemyEntranceCells;
                }
            }

            internal void ProtectEnemyEntrances(RoomOpening[] openings)
            {
                SetArrivalOpenings(openings);
                // All exits count, not just the door Adam used. Take the actual threshold
                // after room-format scaling and also protect the nav-adjusted arrival point.
                var lanes = new List<EnemyEntranceLane>(4);
                for (int side = 0; side < doorEntries.Length; side++)
                {
                    RoomExits exit = FloorGrid.Direction(side);
                    if ((room.Exits & exit) == 0)
                        continue;
                    Vector2Int outward = FloorGrid.Offset(exit);
                    Vector3 inward = new(-outward.x, 0f, -outward.y);
                    Vector3 authored = doorEntries[side];
                    Vector3 resolved = PlayerEntry(side);
                    Vector3 threshold = openings != null && side < openings.Length && openings[side] != null
                        ? root.InverseTransformPoint(openings[side].transform.position)
                        : authored - inward * 1.35f;
                    lanes.Add(new EnemyEntranceLane(threshold, inward, authored, resolved));
                }

                enemyEntranceCells = new bool[free.Length];
                for (int i = 0; i < free.Length; i++)
                {
                    if (!free[i])
                        continue;
                    Vector3 point = Point(i);
                    foreach (var lane in lanes)
                        if (lane.Contains(point))
                        {
                            enemyEntranceCells[i] = true;
                            break;
                        }
                }
            }

            internal List<Vector3> SplitChildren(Vector3 death, Vector3 target, Stage02Enemy[] live,
                System.Func<Vector3, bool> allowed)
            {
                Vector3 centre = root.InverseTransformPoint(death);
                Vector3 player = root.InverseTransformPoint(target);
                centre.y = player.y = 0f;
                Vector3 tangent = Vector3.Cross(Vector3.up, (centre - player).normalized);
                if (tangent.sqrMagnitude < .01f) tangent = Vector3.right;
                var reachable = ReachableFrom(player);
                var reserved = EnemyEntranceCells;
                int solid = 1 << LayerMask.NameToLayer("EnvironmentSolid");
                var positions = new List<Vector3>(2);
                for (int side = -1; side <= 1; side += 2)
                {
                    int best = -1;
                    float score = float.PositiveInfinity;
                    Vector3 desired = centre + tangent * (.67f * side);
                    for (int i = 0; i < reachable.Length; i++)
                    {
                        if (!reachable[i] || reserved[i] || movingPropSpawns != null && movingPropSpawns[i]) continue;
                        Vector3 p = Point(i);
                        float rank = (p - desired).sqrMagnitude;
                        if (rank >= score || (p - player).sqrMagnitude < 1.36f * 1.36f ||
                            positions.Count != 0 && (p - positions[0]).sqrMagnitude < .82f * .82f ||
                            allowed != null && !allowed(p))
                            continue;
                        var world = root.TransformPoint(p);
                        bool occupied = false;
                        foreach (var other in live)
                            if (other != null && !other.IsDefeated && other.isActiveAndEnabled &&
                                (world - other.transform.position).sqrMagnitude < .78f * .78f)
                            {
                                occupied = true;
                                break;
                            }
                        if (occupied || Physics.CheckSphere(world + Vector3.up * .25f, .20f, solid, QueryTriggerInteraction.Ignore))
                            continue;
                        best = i;
                        score = rank;
                    }
                    if (best >= 0) positions.Add(Point(best));
                }
                return positions;
            }

            internal Stage02Enemy[] PlaceReinforcements(Stage02Enemy[] enemies, Transform player, float clearance,
                System.Func<Vector3, bool> allowed = null)
            {
                Vector3 actor = root.InverseTransformPoint(player.position);
                actor.y = 0f;
                clearance = Mathf.Max(3.65f, clearance);
                var reserved = EnemyEntranceCells;
                bool[] connected = ReachableFrom(actor);
                var used = new List<Vector3>(enemies.Length);
                var placed = new List<Stage02Enemy>(enemies.Length);
                foreach (var enemy in enemies)
                {
                    Vector3 original = enemy.transform.localPosition;
                    int chosen = -1;
                    float best = float.PositiveInfinity;
                    for (int i = 0; i < connected.Length; i++)
                    {
                        if (!connected[i])
                            continue;
                        Vector3 p = Point(i);
                        float distance = (p - original).sqrMagnitude;
                        if (distance >= best || (p - actor).sqrMagnitude < clearance * clearance || reserved[i] ||
                            allowed != null && !allowed(p))
                            continue;
                        bool overlaps = false;
                        foreach (Vector3 spot in used)
                            overlaps |= (p - spot).sqrMagnitude < 1.55f * 1.55f;
                        if (overlaps)
                            continue;
                        best = distance;
                        chosen = i;
                    }
                    if (chosen < 0)
                        continue;
                    enemy.transform.localPosition = Point(chosen);
                    used.Add(enemy.transform.localPosition);
                    placed.Add(enemy);
                }
                return placed.ToArray();
            }
        }

        // Separate from the short item/passage clearance. Room rewards and door traversal
        // keep their old rules, while an enemy body needs room to stay clear of the doorway.
        internal readonly struct EnemyEntranceLane
        {
            private readonly Vector3 threshold, inward, sideways, authored, resolved;
            private readonly float depth;

            internal EnemyEntranceLane(Vector3 threshold, Vector3 inward, Vector3 authored, Vector3 resolved)
            {
                this.threshold = Flat(threshold);
                this.inward = Flat(inward).normalized;
                sideways = Vector3.Cross(Vector3.up, this.inward);
                this.authored = Flat(authored);
                this.resolved = Flat(resolved);
                depth = Mathf.Max(3.90f, Mathf.Max(Vector3.Dot(this.authored - this.threshold, this.inward),
                    Vector3.Dot(this.resolved - this.threshold, this.inward)) + 2.55f);
            }

            internal bool Contains(Vector3 point)
            {
                point = Flat(point);
                Vector3 delta = point - threshold;
                float down = Vector3.Dot(delta, inward);
                return (down >= -.35f && down <= depth && Mathf.Abs(Vector3.Dot(delta, sideways)) <= 1.55f) ||
                    delta.sqrMagnitude <= 1.85f * 1.85f ||
                    (point - authored).sqrMagnitude <= 2.10f * 2.10f ||
                    (point - resolved).sqrMagnitude <= 2.10f * 2.10f;
            }

            private static Vector3 Flat(Vector3 value) => new(value.x, 0f, value.z);
        }
    }
}
