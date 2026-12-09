using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private float expansionDisruptionUntil, expansionDisruptionRate = 1f;

        internal bool HasExpansionDisruption => Time.time < expansionDisruptionUntil && !IsDefeated;
        private float ExpansionImpactClock => HasExpansionDisruption &&
            CurrentState is (State.Chase or State.Idle or State.Recovery or State.Reposition)
            ? expansionDisruptionRate : 1f;

        internal void ApplyExpansionDisruption(float rate, float seconds)
        {
            if (IsDefeated || !activated)
                return;
            rate = Mathf.Clamp(rate, .55f, .95f);
            expansionDisruptionRate = HasExpansionDisruption ? Mathf.Min(expansionDisruptionRate, rate) : rate;
            expansionDisruptionUntil = Mathf.Max(expansionDisruptionUntil, Time.time + Mathf.Clamp(seconds, .05f, 1.3f));
        }

        internal void ClearExpansionDisruption()
        {
            expansionDisruptionUntil = 0f;
            expansionDisruptionRate = 1f;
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
