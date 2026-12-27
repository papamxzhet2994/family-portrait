using UnityEngine;

namespace FamilyPortrait.Environment
{
    // SCHOOL I has its own restrained fluorescent light. Configure the existing
    // three static, shadowless sources while the room is still dormant; no new
    // lights, scene effects, materials, geometry or collisions are installed.
    internal static class SchoolInteriorLighting
    {
        private readonly struct Profile
        {
            internal readonly float x, z, height, range, boost;
            internal Profile(float x, float z, float height, float range, float boost)
            {
                this.x = x; this.z = z; this.height = height;
                this.range = range; this.boost = boost;
            }
        }

        internal static void Configure(Transform room, Light fill, string id, Vector2 dimensions)
        {
            // Preserve the temporary boss's deliberately staged light and reward cues.
            if (!room || !fill || id == null || !id.StartsWith("school1-", System.StringComparison.Ordinal) ||
                id == "school1-assembly-hall") return;

            Light left = null, right = null;
            int authored = 0;
            foreach (Light lamp in room.GetComponentsInChildren<Light>(true))
            {
                if (!lamp.enabled || lamp.name != "Fluorescent spill" || lamp.type != LightType.Point) continue;
                ++authored;
                if (!left || room.InverseTransformPoint(lamp.transform.position).x <
                    room.InverseTransformPoint(left.transform.position).x)
                    left = lamp;
                if (!right || room.InverseTransformPoint(lamp.transform.position).x >
                    room.InverseTransformPoint(right.transform.position).x)
                    right = lamp;
            }
            // Do not guess on a future special prefab with another light arrangement.
            if (authored != 2 || !left || !right || left == right) return;

            // Match the school authors' room use rather than the old identical
            // opposite-corner light coordinates. Long passageways receive broader
            // side pools; reading and wash rooms receive slightly deeper pools.
            Profile profile = id switch
            {
                "school1-vestibule" or "school1-long-corridor" or "school1-returning-corridor" or
                    "school1-glass-corridor" or "school1-back-stairs" or "school1-cloakroom" =>
                    new(4.5f, 2.1f, 2.9f, 8.5f, 1.25f),
                "school1-classroom" or "school1-two-blackboards" or "school1-biology" or "school1-staff-room" or
                    "school1-computer-lab" or "school1-chemistry" or "school1-workshop" =>
                    new(4.25f, 2.4f, 2.8f, 8.5f, 1.3f),
                "school1-canteen" or "school1-counter" or "school1-gym" or "school1-gym-trial" =>
                    new(4.5f, 2.5f, 3f, 8.5f, 1.3f),
                "school1-reading-room" or "school1-locked-library" or "school1-yearbook" or "school1-principal" or
                    "school1-mirror" or "school1-medical" or "school1-toilets" =>
                    new(4.1f, 2.8f, 2.9f, 8.5f, 1.4f),
                _ => new(4.4f, 2.35f, 2.9f, 8.7f, 1.28f)
            };
            float sx = dimensions.x / 16f, sz = dimensions.y / 12f;
            Move(left, -1f);
            Move(right, 1f);
            // The authored pair already distinguishes the blue laboratories,
            // green classrooms and warmer paper archives. Let that palette lead
            // the overall fill instead of the unrelated four-colour template cycle.
            fill.color = Color.Lerp(fill.color, Color.Lerp(left.color, right.color, .5f), .7f);

            void Move(Light lamp, float side)
            {
                lamp.transform.position = room.TransformPoint(new Vector3(side * profile.x * sx,
                    profile.height, -side * profile.z * sz));
                lamp.range = Mathf.Min(9f, profile.range * Mathf.Max(1f, Mathf.Max(sx, sz)));
                lamp.intensity = Mathf.Min(4f, lamp.intensity * profile.boost);
                lamp.shadows = LightShadows.None;
            }
        }
    }
}
