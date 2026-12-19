using System;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private Stage02Enemy[] crowdPeers;
        private int crowdSlot;
        private bool minorPack, coordinatedPack;
        private float paceVariation = 1f, restVariation = 1f, shoulder;
        private Func<Vector3, Vector3, Vector3> crowdRoute;
        private Func<bool> crowdActionsReady;

        // Movement can cross the floor after the recovery check but before contact damage.
        private bool HostileActionsReady => !body.BelowFloor && (crowdActionsReady == null || crowdActionsReady());
        internal bool OccupiesAttackLane => counterFiresAt > 0f || CurrentState is State.Telegraph or State.Attack;
        private float LocomotionPace => paceVariation;
        private float AttackRestVariation => restVariation;

        internal void SetCrowdContext(Stage02Enemy[] peers, int slot, int seed,
            Func<Vector3, Vector3, Vector3> spaceRoute, Func<bool> actionsReady)
        {
            crowdPeers = peers;
            crowdSlot = slot;
            crowdRoute = spaceRoute;
            crowdActionsReady = actionsReady;
            uint key = unchecked((uint)seed + (uint)(slot + 1) * 0x9E3779B9u);
            paceVariation = Mathf.Lerp(.94f, 1.06f, CrowdNoise(key));
            restVariation = Mathf.Lerp(.91f, 1.11f, CrowdNoise(key ^ 0xD23662BDu));
            shoulder = slot == 0 ? 0f : ((slot & 1) == 0 ? -1f : 1f) *
                Mathf.Lerp(.15f, .32f, CrowdNoise(key ^ 0x942FBE31u));
        }

        internal void EnableMinorPackApproach(bool coordinatePace = false)
        {
            minorPack = true;
            coordinatedPack = coordinatePace;
        }

        private Vector3 SteerCrowd(Vector3 intent, Vector3 toward, float distance)
        {
            if (crowdPeers == null || intent.sqrMagnitude < .01f)
                return body.Steer(intent);

            Vector3 here = transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            Vector3 wanted = intent.normalized;
            bool routed = false;
            // Keep each enemy's authored approach when it has a clear line. Use the
            // shared floor grid only if pursuing around a physical barrier.
            if (crowdRoute != null && distance > 1.2f &&
                (Vector3.Dot(wanted, toward) > .20f || CombatBackline) &&
                !body.Sight(here, toward, Mathf.Min(distance - .15f, 6f)))
            {
                Vector3 detour = crowdRoute(here, player.position);
                if (detour.sqrMagnitude > .5f)
                {
                    wanted = detour;
                    routed = true;
                }
            }

            Vector3 separation = Vector3.zero;
            int nearAdam = 0;
            float packLag = 0f;
            // Only compress the open approach. Detours, close combat and recovery must
            // keep their own tempo, even if a member is stuck behind furniture.
            bool matchPace = coordinatedPack && !routed && CurrentState == State.Chase &&
                distance > 3.2f && distance < 8f && Vector3.Dot(wanted, toward) > .65f;
            foreach (var other in crowdPeers)
            {
                if (other == null || other == this || !other.activated || !other.isActiveAndEnabled || other.IsDefeated)
                    continue;
                if (!other.CombatBackline && Flatten(other.transform.position - player.position).sqrMagnitude < 2.25f * 2.25f)
                    nearAdam++;
                Vector3 gap = Flatten(here - other.transform.position);
                if (matchPace && other.coordinatedPack && other.CurrentState == State.Chase)
                {
                    float reach = PackPaceLink(gap.sqrMagnitude);
                    if (reach > 0f)
                    {
                        // Positive when this actor leads the approach. Ignore laterally
                        // separated peers rather than rubber-banding everybody to a line.
                        float behind = Vector3.Dot(gap, toward);
                        packLag = Mathf.Max(packLag, behind * reach);
                    }
                }
                float personal = body.Radius + other.body.Radius + .55f;
                float squared = gap.sqrMagnitude;
                if (squared >= personal * personal)
                    continue;
                if (squared < .0001f)
                    gap = side * (crowdSlot > other.crowdSlot ? 1f : -1f) * .01f;
                float length = gap.magnitude;
                Vector3 away = gap / length;
                float overlap = 1f - length / personal;
                separation += away * (overlap * overlap * 2.65f);
            }

            if (!CombatBackline && !routed && distance > 1.55f && distance < 8f)
            {
                // Keep the long approach of a pack readable as one loose group;
                // fan out near Adam rather than steering every member into the same spot.
                float shape = minorPack ? Mathf.Lerp(.32f, 1.24f, Mathf.InverseLerp(6f, 2.85f, distance)) : 1f;
                wanted += side * (shoulder * shape * Mathf.Clamp01((distance - 1.55f) / 1.45f));
            }
            // Don't turn every follower into a third body filling the player's escape lane.
            // Close actors can still commit their original attacks; extra followers peel aside.
            if (!CombatBackline && distance < 2.65f && nearAdam >= 2 && Vector3.Dot(wanted, toward) > 0f)
                wanted = Vector3.Lerp(wanted, (shoulder < 0f ? -side : side) - toward * .22f,
                    Mathf.Lerp(.80f, .24f, Mathf.InverseLerp(1.35f, 2.65f, distance)));

            if (!HostileActionsReady && distance < 1.48f && Vector3.Dot(wanted, toward) > 0f)
                wanted = (shoulder < 0f ? -side : side) - toward * .22f;

            Vector3 combined = wanted + Vector3.ClampMagnitude(separation, 1.15f);
            // Give allies space but don't reverse a sensible path in a narrow corridor.
            if (routed && Vector3.Dot(combined, wanted) < .24f)
                combined = wanted + Vector3.ClampMagnitude(separation, .55f);
            Vector3 chosen = body.Steer(combined.normalized);
            if (chosen.sqrMagnitude <= .01f)
                chosen = body.Steer(wanted.normalized);
            return matchPace && Vector3.Dot(chosen, toward) > .65f
                ? chosen * PackApproachPace(distance, packLag) : chosen;
        }

        private static float PackPaceLink(float gapSquared) =>
            1f - Mathf.InverseLerp(2.6f * 2.6f, 4.3f * 4.3f, gapSquared);

        private static float PackApproachPace(float distance, float lag)
        {
            float approach = Mathf.InverseLerp(3.2f, 5f, distance) *
                (1f - Mathf.InverseLerp(6.7f, 8f, distance));
            // Don't pull stragglers forward. The lead simply holds back a little,
            // then resumes its ordinary speed as the group fans out near Adam.
            return 1f - .29f * approach * Mathf.InverseLerp(.48f, 1.65f, lag);
        }

        private static float CrowdNoise(uint key)
        {
            unchecked
            {
                key ^= key >> 16;
                key *= 0x7FEB352Du;
                key ^= key >> 15;
                key *= 0x846CA68Bu;
                return ((key ^ (key >> 16)) >> 8) * (1f / 16777216f);
            }
        }
    }
}
