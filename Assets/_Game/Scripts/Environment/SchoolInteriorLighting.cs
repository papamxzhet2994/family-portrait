using UnityEngine;

namespace FamilyPortrait.Environment
{
    // SCHOOL I has its own restrained fluorescent optical palette. The shared
    // rig supplies projected light in the normal campaign. Configure below is
    // retained as a safe point-only fallback if the optical library is absent.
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

        // Lighting follows the actual use of a room. Keep those looks distinct
        // without changing the shared optical library or the gameplay RNG.
        internal enum Mood { Passage, Classroom, Laboratory, Archive, Hall, Stage, Service }

        internal static Mood MoodFor(string id) => id switch
        {
            "school1-vestibule" or "school1-long-corridor" or "school1-returning-corridor" or
                "school1-glass-corridor" or "school1-back-stairs" or "school1-cloakroom" => Mood.Passage,
            "school1-classroom" or "school1-two-blackboards" or "school1-staff-room" => Mood.Classroom,
            "school1-computer-lab" or "school1-chemistry" or "school1-biology" or
                "school1-medical" or "school1-toilets" => Mood.Laboratory,
            "school1-reading-room" or "school1-locked-library" or "school1-yearbook" or
                "school1-principal" or "school1-records-cage" or "school1-mirror" => Mood.Archive,
            "school1-canteen" or "school1-counter" or "school1-gym" or "school1-gym-trial" => Mood.Hall,
            "school1-assembly-hall" => Mood.Stage,
            _ => Mood.Service
        };

        // A school scheme deliberately carries no apartment wall material or
        // hanging. Its cookie comes from the already-loaded optical library and
        // its two colours come from the room's authored fluorescent fixtures.
        internal static ApartmentLook.Scheme VolumeScheme(ApartmentLook library, string id, Light[] fixtures)
        {
            if (!library || library.rooms == null || !TryGetSpills(fixtures, out Light first, out Light second))
                return null;
            var (reference, exposure) = id switch
            {
                "school1-vestibule" or "school1-long-corridor" or "school1-returning-corridor" or
                    "school1-glass-corridor" or "school1-back-stairs" or "school1-cloakroom" => ("hall-clock", .90f),
                "school1-classroom" or "school1-two-blackboards" or "school1-biology" or "school1-staff-room" =>
                    ("bedroom", .94f),
                "school1-computer-lab" or "school1-chemistry" => ("televisions-single", .92f),
                "school1-medical" or "school1-toilets" => ("bedroom", .92f),
                "school1-canteen" or "school1-counter" or "school1-gym" or "school1-gym-trial" => ("bedroom", .94f),
                "school1-reading-room" or "school1-locked-library" or "school1-yearbook" or "school1-principal" or
                    "school1-mirror" => ("photographs-wall", .90f),
                "school1-assembly-hall" => ("mr-cuddles-arena", .96f),
                _ => ("storage-paper", .88f)
            };
            Texture2D cookie = null;
            foreach (var item in library.rooms)
            {
                if (item == null || !item.window) continue;
                if (!cookie) cookie = item.window;
                if (item.room == reference) { cookie = item.window; break; }
            }
            // Keep the room-only cookies in SCHOOL resources. A demo never loads or packs them.
            Texture2D schoolCookie = id switch
            {
                "school1-computer-lab" => Resources.Load<Texture2D>("SchoolI/LightCookies/Lab shutters"),
                "school1-gym" => Resources.Load<Texture2D>("SchoolI/LightCookies/Gym panes"),
                _ => null
            };
            if (schoolCookie) cookie = schoolCookie;
            if (!cookie) return null;
            Color cooler = first.color, warmer = second.color;
            if (warmer.b - warmer.r > cooler.b - cooler.r)
                (cooler, warmer) = (warmer, cooler);
            // Stable art variation only; never consume the run's procedural RNG.
            uint salt = 2166136261;
            unchecked { foreach (char symbol in id) salt = (salt ^ symbol) * 16777619; }
            float side = (salt & 1u) == 0 ? -1f : 1f;
            float offset = ((salt >> 1) % 3u - 1f) * .45f;
            Mood mood = MoodFor(id);
            var (key, accent, depth, focus, height) = mood switch
            {
                Mood.Passage => (new Color(.44f,.72f,.91f), new Color(.91f,.65f,.38f), 4.25f, -.70f, 5.85f),
                Mood.Classroom => (new Color(.52f,.76f,.97f), new Color(.98f,.80f,.53f), 2.85f, .65f, 6.15f),
                Mood.Laboratory => (new Color(.46f,.81f,.82f), new Color(.77f,.90f,.69f), 2.15f, .20f, 6.05f),
                Mood.Archive => (new Color(.52f,.67f,.90f), new Color(1f,.68f,.39f), 3.65f, .90f, 5.95f),
                Mood.Hall => (new Color(.55f,.76f,.94f), new Color(.99f,.79f,.50f), 4.1f, 1.10f, 6.55f),
                Mood.Stage => (new Color(.46f,.64f,.94f), new Color(1f,.65f,.36f), 4.6f, 1.65f, 6.5f),
                _ => (new Color(.48f,.72f,.76f), new Color(.91f,.73f,.45f), 2.45f, .25f, 5.7f)
            };
            if (mood == Mood.Stage) side = -1f;
            return new ApartmentLook.Scheme
            {
                room = id,
                window = cookie,
                daylight = Color.Lerp(cooler, key, .58f),
                lamp = Color.Lerp(warmer, accent, .63f),
                source = new Vector3(side * 8.15f, height, depth + offset),
                focus = new Vector2(-side * (mood == Mood.Passage ? 1.2f : .65f), focus),
                exposure = exposure
            };
        }

        internal static void RetireFluorescentSpills(Light[] fixtures)
        {
            if (!TryGetSpills(fixtures, out Light first, out Light second)) return;
            first.enabled = second.enabled = false;
        }

        private static bool TryGetSpills(Light[] fixtures, out Light first, out Light second)
        {
            first = second = null;
            int count = 0;
            foreach (Light lamp in fixtures)
            {
                if (!lamp || !lamp.enabled || lamp.name != "Fluorescent spill" || lamp.type != LightType.Point) continue;
                if (++count == 1) first = lamp;
                else if (count == 2) second = lamp;
            }
            return count == 2;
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
