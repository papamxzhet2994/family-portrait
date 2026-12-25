using System;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class RoomDressing : MonoBehaviour
    {
        public enum SlotKind { Wall, Corner, Floor, Surface, WallDecoration, Obstacle, Light }

        [Serializable]
        private struct Slot
        {
            public SlotKind kind;
            public Transform anchor;
            public Vector3 limit;
            public GameObject[] choices;
        }

        [SerializeField] private Slot[] slots = Array.Empty<Slot>();
        [SerializeField, Range(.5f, 1.2f)] private float fill = 1f;

        public float Fill => fill;

        public void Apply(int contentSeed, string fixedPropName = null)
        {
            // Each slot has a separate stream. An extra slot cannot change its neighbors.
            foreach (Slot slot in slots)
            {
                if (slot.anchor == null || slot.choices == null || slot.choices.Length < 2)
                    continue;
                uint state = 0xC62A2147u ^ unchecked((uint)contentSeed);
                foreach (char character in slot.anchor.name)
                    state = unchecked((state ^ character) * 16777619u);
                for (Transform part = slot.anchor; part != null && part != transform; part = part.parent)
                {
                    Vector3 position = part.localPosition;
                    state = MixCoordinate(state, position.x);
                    state = MixCoordinate(state, position.y);
                    state = MixCoordinate(state, position.z);
                }
                state ^= state >> 16;
                state = unchecked(state * 0x7FEB352Du);
                state ^= state >> 15;
                int choice = (int)(state % (uint)slot.choices.Length);
                if (fixedPropName != null)
                {
                    int fixedChoice = Array.FindIndex(slot.choices,
                        candidate => candidate != null && candidate.name == fixedPropName);
                    if (fixedChoice >= 0)
                        choice = fixedChoice;
                }
                for (int i = 0; i < slot.choices.Length; i++)
                    slot.choices[i].SetActive(i == choice);
            }
        }

        // Call only from CHILDHOOD I after seed-based variant selection and
        // layout resizing. The room root may be prewarmed while inactive.
        internal void InstallChildhoodIFurniture()
        {
            foreach (Slot slot in slots)
            {
                if (slot.anchor == null || slot.choices == null ||
                    (slot.kind != SlotKind.Corner && slot.kind != SlotKind.Wall))
                    continue;
                foreach (GameObject choice in slot.choices)
                    if (choice != null && choice.activeSelf)
                        ChildhoodIFurnitureArt.TryInstall(choice);
            }
        }

        private static uint MixCoordinate(uint state, float metres) =>
            unchecked((state ^ (uint)Mathf.RoundToInt(metres * 100f)) * 16777619u);
    }
}
