using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        internal Vector3? FindStoryAnchor(FloorRoom room, Vector3 desired, IReadOnlyList<Vector3> worldOccupied)
        {
            if (!IsSecondFloor || Current != room || instances[room.Id] is not RoomInstance entry)
                return null;

            // Check live authored solids (including furniture displaced by the room format), but
            // never consider visited status, unlocks, consumed rewards or the arrival door as salt.
            var host = entry.Root.transform;
            var space = entry.SpawnSpace ?? new EncounterSpace(host, room, RoomDimensions(room), EntryPointsFor(room));
            space.ExcludeCutouts(RoomCutouts(room));
            space.ProtectEnemyEntrances(entry.Openings);
            var reward = RoomPoint(room, room.Template.RewardPoint);
            var bonus = room.Kind == RoomKind.Combat ? RoomPoint(room, CombatRewardPoint(room.Template)) : reward;
            var active = space.ItemLocation(0, reward + new Vector3(-1.6f, 0, -.55f), reward, bonus);
            var occupied = new List<Vector3>(worldOccupied.Count + entry.Hazards.Length);
            occupied.AddRange(worldOccupied);
            foreach (var hazard in entry.Hazards)
                if (hazard != null) occupied.Add(hazard.transform.position);
            var position = space.StoryLocation(desired, reward, bonus, active, occupied);
            return position.HasValue ? host.TransformPoint(position.Value) : null;
        }

        private sealed partial class EncounterSpace
        {
            internal Vector3? StoryLocation(Vector3 desired, Vector3 reward, Vector3 bonus, Vector3? active,
                IReadOnlyList<Vector3> occupied)
            {
                int side = 0;
                while (side < 3 && (room.Exits & FloorGrid.Direction(side)) == 0)
                    side++;
                var connected = ReachableFrom(PlayerEntry(side));
                var entranceCells = EnemyEntranceCells;
                var reserved = new Vector3[occupied.Count];
                for (int i = 0; i < reserved.Length; i++)
                {
                    reserved[i] = root.InverseTransformPoint(occupied[i]);
                    reserved[i].y = 0f;
                }
                int best = -1;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < connected.Length; i++)
                {
                    if (!connected[i] || entranceCells[i])
                        continue;
                    Vector3 position = Point(i);
                    if (InDoorLane(position))
                        continue;
                    if (room.Kind == RoomKind.Start && position.sqrMagnitude < 2.25f)
                        continue;

                    // Prefer fully separated sites. A small authored room can still use the
                    // least crowded reachable site because story geometry has no collider.
                    float score = (position - desired).sqrMagnitude;
                    score += StoryProximity(position, reward, 1.65f, 12f);
                    score += StoryProximity(position, bonus, 1.65f, 12f);
                    if (active.HasValue)
                        score += StoryProximity(position, active.Value, 1.6f, 16f);
                    foreach (var point in reserved)
                    {
                        float separation = (position - point).sqrMagnitude;
                        // Never stack two interactables in a single grid cell. Keep a strong
                        // preference for more clearance where a narrow room offers a choice.
                        if (separation < .52f * .52f) { score = float.PositiveInfinity; break; }
                        score += StoryProximity(position, point, 2.2f, 80f);
                    }
                    if (score >= bestScore)
                        continue;
                    best = i;
                    bestScore = score;
                }
                return best < 0 ? (Vector3?)null : Point(best);
            }

            private static float StoryProximity(Vector3 point, Vector3 origin, float distance, float weight)
            {
                origin.y = 0f;
                return weight * Mathf.Max(0f, distance - Vector3.Distance(point, origin));
            }
        }
    }
}
