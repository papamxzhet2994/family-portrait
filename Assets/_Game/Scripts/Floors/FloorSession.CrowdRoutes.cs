using System;
using System.Collections.Generic;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private sealed partial class EncounterSpace
        {
            private bool[] movingPropSpawns;
            private int[] approachDistance, approachQueue;
            private int approachGoal = -1;
            private Vector3 approachTarget;
            private float refreshApproachAt;

            internal void ReserveMovingProps(List<HazardSite> sites)
            {
                foreach (var site in sites)
                {
                    if (site.Kind != ChildhoodIIHazardKind.MovingObstacle)
                        continue;
                    movingPropSpawns ??= new bool[free.Length];
                    var footprint = new HazardFootprint(site.Position, site.Forward, site.Kind);
                    for (int i = 0; i < free.Length; i++)
                        if (free[i] && footprint.Within(Point(i), .44f))
                            movingPropSpawns[i] = true;
                }
            }

            internal Vector3 NextPursuitDirection(Vector3 worldFrom, Vector3 worldGoal)
            {
                Vector3 target = root.InverseTransformPoint(worldGoal);
                Vector3 from = root.InverseTransformPoint(worldFrom);
                target.y = from.y = 0f;
                // All enemies chasing this player share one map. Local steering handles
                // moving obstacles and friendly bodies without invalidating the whole grid.
                if (approachDistance == null ||
                    Time.time >= refreshApproachAt && (target - approachTarget).sqrMagnitude > .37f * .37f)
                {
                    approachTarget = target;
                    refreshApproachAt = Time.time + .16f;
                    int goal = PursuitCell(target);
                    if (approachDistance == null || approachGoal != goal)
                        RebuildApproaches(goal);
                }

                int index = PursuitCell(from);
                if (index < 0 || approachGoal < 0 || approachDistance[index] < 0)
                    return Vector3.zero;
                int next = Downhill(index, from, target);
                if (next == index)
                    return Vector3.zero;
                Vector3 delta = Point(next) - from;
                return root.TransformDirection(delta.normalized);
            }

            private int PursuitCell(Vector3 position)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt((position.x - min.x) / Step), 0, width - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt((position.z - min.y) / Step), 0, height - 1);
                int index = y * width + x;
                return free[index] ? index : NearestFree(position);
            }

            private void RebuildApproaches(int goal)
            {
                approachDistance ??= new int[free.Length];
                approachQueue ??= new int[free.Length];
                Array.Fill(approachDistance, -1);
                approachGoal = goal;
                if (goal < 0)
                    return;
                int head = 0, tail = 0;
                approachDistance[goal] = 0;
                approachQueue[tail++] = goal;
                while (head < tail)
                {
                    int index = approachQueue[head++];
                    int x = index % width, y = index / width;
                    if (x > 0) Visit(index - 1);
                    if (x < width - 1) Visit(index + 1);
                    if (y > 0) Visit(index - width);
                    if (y < height - 1) Visit(index + width);

                    void Visit(int cell)
                    {
                        if (!free[cell] || approachDistance[cell] >= 0)
                            return;
                        approachDistance[cell] = approachDistance[index] + 1;
                        approachQueue[tail++] = cell;
                    }
                }
            }

            private int Downhill(int index, Vector3 from, Vector3 target)
            {
                int x = index % width, y = index / width;
                int best = index;
                float score = float.NegativeInfinity;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0 || x + dx < 0 || x + dx >= width || y + dz < 0 || y + dz >= height)
                        continue;
                    int next = index + dx + dz * width;
                    if (approachDistance[next] < 0 || approachDistance[next] >= approachDistance[index])
                        continue;
                    if (dx != 0 && dz != 0 && (!free[index + dx] || !free[index + dz * width]))
                        continue; // Never cut a diagonally blocked corner.
                    Vector3 point = Point(next);
                    float rank = (approachDistance[index] - approachDistance[next]) /
                        Mathf.Max(Step * .60f, (point - from).magnitude) - .07f * (target - point).magnitude;
                    if (rank > score)
                    {
                        score = rank;
                        best = next;
                    }
                }
                return best;
            }
        }
    }
}
