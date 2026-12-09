using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private float directDisruptionUntil, directDisruptionRate = 1f;
        private float carriedDisruptionUntil, carriedDisruptionRate = 1f;

        internal bool HasExpansionDisruption => Time.time < Mathf.Max(directDisruptionUntil, carriedDisruptionUntil) &&
            !IsDefeated;
        private float ExpansionImpactClock => HasExpansionDisruption &&
            CurrentState is (State.Chase or State.Idle or State.Recovery or State.Reposition)
            ? Mathf.Min(Time.time < directDisruptionUntil ? directDisruptionRate : 1f,
                Time.time < carriedDisruptionUntil ? carriedDisruptionRate : 1f) : 1f;

        internal void ApplyExpansionDisruption(float rate, float seconds, bool carried)
        {
            if (IsDefeated || !activated)
                return;
            rate = Mathf.Clamp(rate, .55f, .95f);
            float until = Time.time + Mathf.Clamp(seconds, .05f, 1.3f);
            // The softer slow carried by a vortex must not refresh the original hard slow.
            // Each has its own expiration, and the strongest still-active one wins.
            if (carried)
            {
                carriedDisruptionRate = rate;
                carriedDisruptionUntil = Mathf.Max(carriedDisruptionUntil, until);
            }
            else
            {
                directDisruptionRate = rate;
                directDisruptionUntil = Mathf.Max(directDisruptionUntil, until);
            }
        }

        internal void ClearExpansionDisruption()
        {
            directDisruptionUntil = carriedDisruptionUntil = 0f;
            directDisruptionRate = carriedDisruptionRate = 1f;
        }

        internal void PullExpansionImpact(Vector3 toward)
        {
            if (IsDefeated || body == null || !activated || Committed || CurrentState == State.Death)
                return;
            Vector3 displacement = Vector3.ProjectOnPlane(toward - transform.position, Vector3.up);
            float distance = displacement.magnitude;
            const float reserve = .31f;
            if (distance <= reserve + .025f)
                return;

            // Leave a physical margin at the vortex. Body.Move uses the existing controller and
            // knockback decay; near furniture or an ally we do not force a positional teleport.
            Vector3 direction = displacement / distance;
            float clear = body.DashClearance(direction, Mathf.Min(.66f, distance - reserve));
            if (clear <= .06f || !body.HasGround(transform.position + direction * Mathf.Min(.35f, clear)))
                return;
            body.Shove(direction * Mathf.Min(4.65f, clear * 12f), 4.65f);
        }
    }
}
