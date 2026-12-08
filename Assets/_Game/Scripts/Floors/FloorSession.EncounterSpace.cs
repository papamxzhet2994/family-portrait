using System.Collections.Generic;
using FamilyPortrait.Enemies;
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

            internal EncounterSpace(Transform root, FloorRoom room)
            {
                this.root = root;
                this.room = room;
                Vector2 dimensions = room.Template.RoomSize;
                min = -.5f * dimensions + Vector2.one * .63f;
                width = Mathf.Max(1, Mathf.FloorToInt(-min.x * 2f / Step) + 1);
                height = Mathf.Max(1, Mathf.FloorToInt(-min.y * 2f / Step) + 1);
                free = new bool[width * height];
                var blockers = new List<Bounds>();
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
                    blockers.Add(projected);
                }
                for (int i = 0; i < free.Length; i++)
                {
                    Vector3 p = Point(i);
                    free[i] = true;
                    foreach (var bound in blockers)
                        if (p.x > bound.min.x && p.x < bound.max.x && p.z > bound.min.z && p.z < bound.max.z)
                        {
                            free[i] = false;
                            break;
                        }
                }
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
                Vector3 authored = room.Template.EntryPoints[side];
                int index = NearestFree(authored);
                if (index < 0)
                    return authored;
                Vector3 p = Point(index);
                p.y = authored.y;
                return p;
            }

            private bool[] ReachableFrom(Vector3 origin)
            {
                var visited = new bool[free.Length];
                int start = NearestFree(origin);
                if (start < 0)
                    return visited;
                var pending = new Queue<int>();
                pending.Enqueue(start);
                visited[start] = true;
                while (pending.TryDequeue(out int i))
                {
                    if (i % width > 0) Visit(i - 1);
                    if (i % width + 1 < width) Visit(i + 1);
                    if (i >= width) Visit(i - width);
                    if (i + width < free.Length) Visit(i + width);
                }
                return visited;

                void Visit(int i)
                {
                    if (!free[i] || visited[i])
                        return;
                    visited[i] = true;
                    pending.Enqueue(i);
                }
            }

            internal List<Vector3> Select(EnemyEncounter.Plan plan, int entryIndex, float clearance)
            {
                var positions = new List<Vector3>(plan.Roster.Length);
                Vector3 entry = PlayerEntry(entryIndex);
                var connected = ReachableFrom(entry);
                for (int actor = 0; actor < plan.Roster.Length; actor++)
                {
                    bool ranged = EnemyEncounter.Ranged(plan.Roster[actor]);
                    int start = (int)(unchecked((uint)room.ContentSeed + 281u * (uint)actor) % (uint)free.Length);
                    float best = float.NegativeInfinity;
                    int chosen = -1;
                    for (int j = 0; j < free.Length; j++)
                    {
                        int i = (start + j) % free.Length;
                        if (!connected[i])
                            continue;
                        Vector3 candidate = Point(i);
                        float distance = (candidate - entry).magnitude;
                        float minimum = room.Depth == 1 ? clearance : clearance + (ranged ? .85f : 0f);
                        if (distance < minimum || InDoorLane(candidate))
                            continue;
                        float separation = 6f;
                        foreach (Vector3 other in positions)
                            separation = Mathf.Min(separation, (other - candidate).magnitude);
                        if (separation < 1.60f)
                            continue;
                        float authored = 10f;
                        foreach (var anchor in room.Template.EnemySpawns)
                            authored = Mathf.Min(authored, (anchor - candidate).magnitude);
                        float preferredRange = ranged ? 5.8f : 3.9f;
                        float score = -Mathf.Abs(distance - preferredRange) * .75f +
                            separation * .42f - authored * .34f;
                        if (score <= best)
                            continue;
                        best = score;
                        chosen = i;
                    }
                    if (chosen < 0)
                        break;
                    positions.Add(Point(chosen));
                }
                return positions;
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
                    if ((p - room.Template.EntryPoints[side]).sqrMagnitude < 1.72f * 1.72f)
                        return true;
                }
                return false;
            }

            internal Stage02Enemy[] PlaceReinforcements(Stage02Enemy[] enemies, Transform player, float clearance)
            {
                Vector3 actor = root.InverseTransformPoint(player.position);
                actor.y = 0f;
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
                        if (distance >= best || (p - actor).sqrMagnitude < clearance * clearance || InDoorLane(p))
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
    }
}
