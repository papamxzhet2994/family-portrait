using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    // Geometry follows the existing hinge and its cutaway variant. Never change the traversal collider.
    internal sealed class PsycheDoor : MonoBehaviour
    {
        private Light spill;
        private float time;

        internal static void Install(RoomOpening opening, ChildhoodIISpecialRoomKind kind, bool reveal)
        {
            if (opening.Door == null || !opening.Door.Leaf || opening.GetComponentInChildren<PsycheDoor>(true))
                return;
            bool warm = kind == ChildhoodIISpecialRoomKind.Consolation;
            string set = warm ? "Quilt" : "Tape";
            var leaf = opening.Door.Leaf;
            var frame = Stage04BossSculpt.Joint(opening.transform, warm ? "Blanket fort" : "Tape jam", Vector3.zero);
            var door = frame.gameObject.AddComponent<PsycheDoor>();
            var cover = PsycheProps.Place(leaf.transform, set + "Leaf", leaf.center, warm);
            cover.localScale = new Vector3(leaf.size.x / 1.578f, leaf.size.y / 2.506f, .69f);
            var portal = PsycheProps.Place(frame, set + "Portal", Vector3.zero, warm);
            bool cut = leaf.size.y < 1f || opening.name == nameof(RoomExits.South);
            if (cut)
            {
                portal.localScale = new Vector3(1f, .16f, 1f);
                portal.localPosition = Vector3.forward * .21f;
            }
            // The threshold stamp is readable on the near wall and with the door swung open.
            var mat = new Vector3(0, .018f, -1.02f);
            PsycheProps.Place(frame, set + "Sill", mat, warm, -opening.transform.eulerAngles.y);
            PsycheProps.Spill(frame, mat, new(3.9f, 3.6f), PsycheProps.Lamp(warm), .8f);
            door.spill = Stage04BossSculpt.Joint(frame, "Light under the door", new(0, .85f, -.72f))
                .gameObject.AddComponent<Light>();
            door.spill.type = LightType.Point;
            door.spill.color = PsycheProps.Lamp(warm);
            door.spill.range = 3.2f;
            door.spill.intensity = 2.4f;
            door.enabled = reveal && AccessibilitySettings.EffectsIntensity > 0;
            if (door.enabled) door.Animate();
        }

        private void Update()
        {
            time += Time.deltaTime;
            Animate();
        }

        private void Animate()
        {
            float t = Mathf.SmoothStep(0f, 1f, time / .68f);
            transform.localScale = new Vector3(.78f + .22f * t, .04f + .96f * t, 1f);
            spill.intensity = 2.4f * t;
            if (t >= 1f) enabled = false;
        }
    }
}
