using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private const float BacklineTooClose = 2.65f;
        private const float BacklineProbeInterval = .20f;
        private float nextCoverProbe;
        private Vector3 coverStep;
        private bool roomRoleEnabled;

        private bool UsesRoomRoles => roomRoleEnabled || UsesFirstFloorPressure || IsChildhoodII;
        internal void EnableRoomRoles() => roomRoleEnabled = true;

        private bool TryBacklinePeel(Vector3 toward, float distance, out Vector3 step)
        {
            step = Vector3.zero;
            if (distance >= BacklineTooClose || toward.sqrMagnitude < .5f)
                return false;

            // Retreat only if the complete step fits. A cornered shooter can still shoot;
            // it won't repeatedly walk into the wall or pause with no move available.
            Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
            Vector3 preferred = (-toward + side * .56f).normalized;
            Vector3 alternate = (-toward - side * .56f).normalized;
            const float length = .84f;
            if (body.DashClearance(preferred, length) >= length)
                step = preferred;
            else if (body.DashClearance(alternate, length) >= length)
                step = alternate;
            else if (body.DashClearance(-toward, length) >= length)
                step = -toward;
            return step.sqrMagnitude > .5f;
        }

        private Vector3 BacklineWithCover(Vector3 toward, float distance, Vector3 fallback)
        {
            if (distance < BacklineTooClose || distance > 7.1f || toward.sqrMagnitude < .5f)
            {
                coverStep = Vector3.zero;
                return fallback;
            }

            if (Time.time >= nextCoverProbe)
            {
                nextCoverProbe = Time.time + BacklineProbeInterval;
                coverStep = Vector3.zero;
                Vector3 here = transform.position;
                float directLength = Mathf.Max(.1f, distance - .25f);
                float direct = body.Clearance(here, toward, directLength, .11f);
                if (direct < directLength - .09f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, toward) * orbitDirection;
                    float best = .12f;
                    TrySide(side, .025f);
                    TrySide(-side, 0f);

                    void TrySide(Vector3 lateral, float preference)
                    {
                        Vector3 direction = (lateral + toward * .22f).normalized;
                        const float stepLength = 1.24f;
                        if (body.DashClearance(direction, stepLength) < stepLength)
                            return;
                        Vector3 from = here + direction * stepLength;
                        Vector3 target = here + toward * distance - from;
                        float length = Mathf.Max(.1f, target.magnitude - .25f);
                        float ahead = body.Clearance(from, target.normalized, length, .11f);
                        float score = ahead / length - direct / directLength + preference;
                        if (score <= best)
                            return;
                        best = score;
                        coverStep = direction;
                    }
                }
            }

            return coverStep.sqrMagnitude > .5f && body.HasStepClearance(coverStep) ? coverStep : fallback;
        }

        internal static Vector3 DollCutoffDirection(Vector3 toward, Vector3 heroVelocity, float distance)
        {
            if (distance < 1.85f || toward.sqrMagnitude < .5f)
                return toward;

            // Only sideways movement is led; walking straight at the doll or straight
            // away keeps the existing aim. Turning when the circle appears still works.
            Vector3 flat = Flatten(heroVelocity);
            Vector3 cross = flat - toward * Vector3.Dot(flat, toward);
            if (cross.sqrMagnitude < 1.21f)
                return toward;
            Vector3 offset = Vector3.ClampMagnitude(cross * .23f, .92f);
            return (toward * distance + offset).normalized;
        }

        internal static bool MatchesDollLanding(Vector3 announced, Vector3 actual) =>
            Flatten(actual - announced).sqrMagnitude <= .48f * .48f;
    }
}
