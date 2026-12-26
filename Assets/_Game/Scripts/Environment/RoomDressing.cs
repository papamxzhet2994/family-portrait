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

        // Keep small mats at the edge of the room. Skip only the decorative floor
        // choices that would protrude through the new central textile.
        internal void ClearUnderCarpet(Transform carpet)
        {
            foreach (Slot slot in slots)
            {
                if (slot.kind != SlotKind.Floor || !slot.anchor || slot.choices == null) continue;
                foreach (GameObject choice in slot.choices)
                {
                    if (!choice || !choice.activeSelf ||
                        choice.name is not ("LivingRoomRug" or "EntryRunner" or "BraidedRoundMat" or "FoamPlayMat"))
                        continue;
                    Vector3 local = carpet.InverseTransformPoint(choice.transform.position);
                    float edge = choice.name is "EntryRunner" or "LivingRoomRug" ? 1.5f : .85f;
                    Vector3 scale = carpet.lossyScale;
                    if ((Mathf.Abs(local.x) - .5f) * scale.x < edge &&
                        (Mathf.Abs(local.z) - .5f) * scale.z < edge)
                        choice.SetActive(false);
                }
            }
        }

        // Call only from CHILDHOOD I after seed-based variant selection and
        // layout resizing. The room root may be prewarmed while inactive.
        internal void InstallChildhoodIFurniture()
        {
            foreach (Slot slot in slots)
            {
                if (slot.anchor == null || slot.choices == null)
                    continue;
                foreach (GameObject choice in slot.choices)
                {
                    if (choice == null || !choice.activeSelf)
                        continue;
                    bool furniture = slot.kind == SlotKind.Corner || slot.kind == SlotKind.Wall;
                    bool coffeeTable = slot.kind == SlotKind.Obstacle && choice.name == "GlassCoffeeTable";
                    bool wallDecoration = slot.kind == SlotKind.WallDecoration &&
                        (choice.name == "WallRadiator" || choice.name == "WallCoatRack");
                    bool smallProp = ChildhoodIFurnitureArt.IsElectronic(choice.name) ||
                        ChildhoodIFurnitureArt.IsToy(choice.name) || ChildhoodIFurnitureArt.IsHousehold(choice.name) ||
                        ChildhoodIFurnitureArt.IsPersonal(choice.name) || ChildhoodIFurnitureArt.IsPaperAndFabric(choice.name) ||
                        ChildhoodIFurnitureArt.IsUtilityFlexible(choice.name);
                    bool smallPropSlot = slot.kind == SlotKind.Surface || slot.kind == SlotKind.Floor;
                    bool lamp = ChildhoodIFurnitureArt.IsLamp(choice.name);
                    bool wallArt = ChildhoodIFurnitureArt.IsWallArt(choice.name) ||
                        ChildhoodIFurnitureArt.IsPersonalWall(choice.name);
                    // Preserve authored sibling point lights: replace only the inert model
                    // in the exact existing Light/WallDecoration slot.
                    bool thinFloor = ChildhoodIFurnitureArt.IsThinFloor(choice.name);
                    bool thinSurface = ChildhoodIFurnitureArt.IsThinSurface(choice.name);
                    bool storageBox = ChildhoodIFurnitureArt.IsStorageBox(choice.name);
                    bool utilityFloor = ChildhoodIFurnitureArt.IsUtilityFloor(choice.name);
                    bool utilitySurface = ChildhoodIFurnitureArt.IsUtilitySurface(choice.name);
                    // A storage-room ClosedBox is the intact child of a breakable anchor.
                    // Install below the selected child, not on its parent collider or debris.
                    if (lamp ? slot.kind == SlotKind.Light :
                        wallArt ? slot.kind == SlotKind.WallDecoration :
                        thinFloor || storageBox || utilityFloor ? slot.kind == SlotKind.Floor :
                        thinSurface || utilitySurface ? slot.kind == SlotKind.Surface :
                        smallProp ? smallPropSlot : furniture || coffeeTable || wallDecoration)
                        ChildhoodIFurnitureArt.TryInstall(choice);
                }
            }

            // The hand-authored electrical fault owns its own warning/discharge
            // renderer and all gameplay timing. Replace only the named, inert child
            // model, never the hazard host or its mesh/filter, audio or lights.
            Transform fault = transform.Find("Damaged extension cord");
            if (fault != null && fault.gameObject.activeSelf &&
                fault.TryGetComponent<ChildhoodElectricalFault>(out _))
            {
                Transform strip = fault.Find("PowerStrip");
                if (strip != null)
                    ChildhoodIFurnitureArt.TryInstall(strip.gameObject);
            }

            // The first-floor rehearsal bell is a hand-authored drummer prop,
            // not a randomized dressing slot. Replace only its original child;
            // the ChallengeBell component, light and interaction anchor stay intact.
            Transform rehearsal = transform.Find("Rehearsal drum");
            if (rehearsal != null && rehearsal.gameObject.activeSelf &&
                rehearsal.TryGetComponent<FamilyPortrait.Childhood.ChallengeBell>(out _))
            {
                Transform drum = rehearsal.Find("ToyDrum");
                if (drum != null)
                    ChildhoodIFurnitureArt.TryInstall(drum.gameObject);
            }
        }

        // The themed chest's loose toys sit on the closed lid. Once the chest opens,
        // its authored open model contains the toys instead. Hide only that lid's
        // decorative surface props; do not touch any floor toys, rewards, rigid bodies
        // or other slots. This is purely visual and also applies when loading a save.
        internal void HideOpenedToyTrunkLidDressing(Transform trunk)
        {
            if (trunk == null || trunk.name != "ToyTrunk" || trunk.parent == null ||
                !trunk.TryGetComponent(out BoxCollider box))
                return;
            Transform group = trunk.parent.parent;
            Bounds footprint = new Bounds(box.center, box.size);
            foreach (Slot slot in slots)
            {
                if (slot.kind != SlotKind.Surface || slot.anchor == null || slot.anchor.parent != group || slot.choices == null)
                    continue;
                Vector3 point = trunk.InverseTransformPoint(slot.anchor.position);
                if (point.x < footprint.min.x - .02f || point.x > footprint.max.x + .02f ||
                    point.y < footprint.min.y - .02f || point.y > footprint.max.y + .02f ||
                    Mathf.Abs(point.z - footprint.max.z) > .035f)
                    continue;
                foreach (GameObject prop in slot.choices)
                {
                    if (prop == null || prop.name is not ("StackingRings" or "PlushFox" or "RagDoll" or
                        "ToyPiano" or "TinToyRobot" or "ToyDrum") ||
                        prop.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        prop.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                        continue;
                    foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true))
                        renderer.enabled = false;
                }
            }
        }

        private static uint MixCoordinate(uint state, float metres) =>
            unchecked((state ^ (uint)Mathf.RoundToInt(metres * 100f)) * 16777619u);
    }
}
