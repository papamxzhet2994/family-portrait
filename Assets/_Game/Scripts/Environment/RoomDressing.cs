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

        // A dedicated first-floor path includes shared boss arenas without
        // applying the rest of the ordinary furniture catalog to those arenas.
        // The three approved small visual-only models use their exact authored
        // slots here, including the seam rabbit in the three legacy boss arenas.
        internal void InstallChildhoodITelevisions()
        {
            foreach (Slot slot in slots)
            {
                if (slot.anchor == null || slot.choices == null) continue;
                foreach (GameObject choice in slot.choices)
                {
                    if (!choice || !choice.activeSelf) continue;
                    bool television = (slot.kind is SlotKind.Light or SlotKind.Corner) &&
                        ChildhoodIFurnitureArt.IsTelevision(choice.name);
                    bool portableOrLamp = slot.kind == SlotKind.Light &&
                        (choice.name is "PortableTelevision" or "BulkheadLight");
                    bool rabbit = (slot.kind is SlotKind.Floor or SlotKind.Surface) && choice.name == "OpenSeamRabbit";
                    if (television || portableOrLamp || rabbit)
                        ChildhoodIFurnitureArt.TryInstall(choice);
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
                    bool solidObstacle = slot.kind == SlotKind.Obstacle &&
                        (choice.name is "GlassCoffeeTable" or "KenneyBathtub" or "KenneyTableclothTable" or "SlideProjectorCart");
                    bool wallDecoration = slot.kind == SlotKind.WallDecoration &&
                        (choice.name == "WallRadiator" || choice.name == "WallCoatRack");
                    bool smallProp = ChildhoodIFurnitureArt.IsElectronic(choice.name) ||
                        ChildhoodIFurnitureArt.IsToy(choice.name) || ChildhoodIFurnitureArt.IsHousehold(choice.name) ||
                        ChildhoodIFurnitureArt.IsPersonal(choice.name) || ChildhoodIFurnitureArt.IsPaperAndFabric(choice.name) ||
                        ChildhoodIFurnitureArt.IsUtilityFlexible(choice.name);
                    bool smallPropSlot = slot.kind == SlotKind.Surface || slot.kind == SlotKind.Floor ||
                        (choice.name == "PortableTelevision" && slot.kind == SlotKind.Light);
                    bool lamp = ChildhoodIFurnitureArt.IsLamp(choice.name);
                    bool wallArt = ChildhoodIFurnitureArt.IsWallArt(choice.name) ||
                        ChildhoodIFurnitureArt.IsPersonalWall(choice.name);
                    // Preserve authored sibling point lights: replace only the inert model
                    // in the exact existing Light/WallDecoration slot.
                    bool thinFloor = ChildhoodIFurnitureArt.IsThinFloor(choice.name);
                    bool thinSurface = ChildhoodIFurnitureArt.IsThinSurface(choice.name);
                    bool storageBox = ChildhoodIFurnitureArt.IsStorageBox(choice.name);
                    bool utilityFloor = ChildhoodIFurnitureArt.IsUtilityFloor(choice.name) ||
                        ChildhoodIFurnitureArt.IsFloorBody(choice.name);
                    bool utilitySurface = ChildhoodIFurnitureArt.IsUtilitySurface(choice.name);
                    // A storage-room ClosedBox is the intact child of a breakable anchor.
                    // Install below the selected child, not on its parent collider or debris.
                    if (lamp ? slot.kind == SlotKind.Light :
                        wallArt ? slot.kind == SlotKind.WallDecoration :
                        thinFloor || storageBox || utilityFloor ? slot.kind == SlotKind.Floor :
                        thinSurface || utilitySurface ? slot.kind == SlotKind.Surface :
                        smallProp ? smallPropSlot : furniture || solidObstacle || wallDecoration)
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

        // Narrow first-floor north/south corridors keep the original furniture scale.
        // ApplyRoomFormat moves the *composition origins* proportionally, so its
        // unchanged outermost armchairs/cabinets may protrude through the new side walls.
        // Work after the fitted art is installed; keep every sibling surface item,
        // interaction, and original collider attached to its authored composition.
        internal int FitChildhoodICorridorFurniture(Transform frame, float width, Func<bool> routesClear)
        {
            const float edgeMargin = .08f;
            const float penetrationTolerance = .002f;
            float half = width * .5f;
            var groups = new System.Collections.Generic.List<Transform>();
            foreach (Slot slot in slots)
            {
                if (slot.kind is not (SlotKind.Wall or SlotKind.Corner or SlotKind.Obstacle) ||
                    !slot.anchor || slot.choices == null || !ActiveBelow(slot.anchor, transform))
                    continue;
                Transform group = FurnitureGroup(slot.anchor);
                if (!groups.Contains(group)) groups.Add(group);
            }

            int moved = 0;
            foreach (Transform group in groups)
            {
                // A composition containing a deliberate wall decoration/window
                // is outside this floor-furniture pass; never drag it inward.
                bool wallMounted = false, penetrates = false, haveBounds = false;
                Bounds footprint = default;
                foreach (Slot slot in slots)
                {
                    if (!slot.anchor || slot.choices == null ||
                        FurnitureGroup(slot.anchor) != group || !ActiveBelow(slot.anchor, transform))
                        continue;
                    if (slot.kind == SlotKind.WallDecoration)
                    {
                        wallMounted = true;
                        break;
                    }
                    foreach (GameObject choice in slot.choices)
                    {
                        if (!choice || !choice.activeSelf) continue;
                        // Detached wall lamps/window fixtures are not furniture.
                        if (choice.name is "HallSconce" or "BentSconce" or "BulkheadLight" or
                            "WallRadiator" or "WallCoatRack" or "SashWindow" or "WindowCurtain")
                        {
                            wallMounted = true;
                            break;
                        }

                        bool hasPhysical = false;
                        foreach (BoxCollider box in choice.GetComponentsInChildren<BoxCollider>(true))
                        {
                            if (!box.enabled || box.isTrigger || box.gameObject.layer != LayerMask.NameToLayer("EnvironmentSolid") ||
                                !ActiveBelow(box.transform, choice.transform))
                                continue;
                            hasPhysical = true;
                            Bounds local = new Bounds(box.center, box.size);
                            Matrix4x4 toFrame = frame.worldToLocalMatrix * box.transform.localToWorldMatrix;
                            Bounds physical = ProjectBounds(local, toFrame);
                            Include(physical);
                            penetrates |= Outside(physical);
                        }
                        if (VisibleBounds(choice.transform, frame, out Bounds visual))
                        {
                            Include(visual);
                            if (hasPhysical) penetrates |= Outside(visual);
                        }
                    }
                    if (wallMounted) break;
                }
                // Clamp only an actual solid furniture penetration, not a rug,
                // or an otherwise legal prop already close to the side wall.
                if (wallMounted || !penetrates || !haveBounds || footprint.size.x > width - 2f * edgeMargin)
                    continue;
                float low = -half + edgeMargin - footprint.min.x;
                float high = half - edgeMargin - footprint.max.x;
                if (low > high) continue;
                float delta = Mathf.Clamp(0f, low, high);
                Vector3 previous = group.localPosition;
                group.position += frame.TransformVector(new Vector3(delta, 0f, 0f));
                if (routesClear != null && !routesClear())
                    group.localPosition = previous;
                else
                    moved++;

                bool Outside(Bounds box) => box.min.x < -half - penetrationTolerance ||
                    box.max.x > half + penetrationTolerance;
                void Include(Bounds box)
                {
                    if (!haveBounds) { footprint = box; haveBounds = true; }
                    else footprint.Encapsulate(box);
                }
            }

            return moved;

            Transform FurnitureGroup(Transform anchor)
            {
                while (anchor.parent && anchor.parent != transform)
                    anchor = anchor.parent;
                return anchor;
            }

            static Bounds ProjectBounds(Bounds local, Matrix4x4 matrix)
            {
                Bounds result = new Bounds(matrix.MultiplyPoint3x4(local.center), Vector3.zero);
                for (int c = 0; c < 8; c++)
                    result.Encapsulate(matrix.MultiplyPoint3x4(new Vector3(
                        (c & 1) == 0 ? local.min.x : local.max.x,
                        (c & 2) == 0 ? local.min.y : local.max.y,
                        (c & 4) == 0 ? local.min.z : local.max.z)));
                return result;
            }
        }


        // Ordinary domestic fixture on floor I only, including its legacy boss arenas.
        // Leave the original slot, root, light sibling and all authored gameplay intact.
        internal void InstallOrdinaryChildhoodISconces()
        {
            foreach (Slot slot in slots)
            {
                if (slot.kind != SlotKind.Light || slot.anchor == null || slot.choices == null ||
                    !ActiveBelow(slot.anchor, transform))
                    continue;
                foreach (GameObject choice in slot.choices)
                    if (choice != null && choice.activeSelf && choice.name == "BentSconce")
                        ChildhoodIFurnitureArt.TryInstall(choice);
            }
        }

        // Upgrade both normal and formerly bent first-floor wall fixtures after
        // the complete lighting rig and wall dressings have been installed.
        internal void InstallVisibleChildhoodISconces(Transform room, string template, Vector2 dimensions)
        {
            Light[] lights = GetComponentsInChildren<Light>(true);
            foreach (Slot slot in slots)
            {
                if (slot.kind != SlotKind.Light || slot.anchor == null || slot.choices == null ||
                    !ActiveBelow(slot.anchor, transform))
                    continue;
                foreach (GameObject choice in slot.choices)
                {
                    if (!choice || !choice.activeSelf ||
                        choice.name is not ("HallSconce" or "BentSconce"))
                        continue;
                    Light source = null;
                    float best = .85f * .85f;
                    foreach (var light in lights)
                    {
                        if (!light || !light.name.StartsWith(choice.name + " ", System.StringComparison.Ordinal))
                            continue;
                        float distance = (light.transform.position - slot.anchor.position).sqrMagnitude;
                        if (distance >= best) continue;
                        source = light;
                        best = distance;
                    }
                    if (source)
                        ChildhoodWallSconce.Install(choice.transform, slot.anchor, source, room, template, dimensions);
                }
            }
        }

        // Only objects with a meaningful physical footprint should obstruct walking.
        // Overhead cabinets, curtains above the floor, glass, pictures and loose clutter
        // stay decorative. Work with the selected, fitted mesh, not a prefab's stale bounds.
        internal void InstallChildhoodICollisions(System.Collections.Generic.List<GameObject> groups, bool bossArena = false)
        {
            foreach (Slot slot in slots)
            {
                if (!slot.anchor || slot.choices == null || !ActiveBelow(slot.anchor, transform))
                    continue;
                foreach (GameObject choice in slot.choices)
                {
                    if (!choice || !choice.activeSelf) continue;
                    bool lamp = choice.name == "PleatedFloorLamp";
                    bool plant = choice.name == "KenneyFicus";
                    bool radiator = choice.name == "WallRadiator";
                    bool vessel = choice.name is "EnamelBucket" or "KenneyWasteBasket";
                    bool television = ChildhoodIFurnitureArt.IsTelevision(choice.name);
                    // In boss arenas add only the peripheral floor CRT. Leave all older
                    // arena props and battle movement clearances unchanged.
                    if (bossArena && !television) continue;
                    bool floorProp = choice.name is "RockingHorse" or "KenneyOpenBox" or "KenneyClosedBox" or
                        "DesktopTower" or "StereoSpeaker";
                    if (!lamp && !plant && !radiator && !floorProp && !vessel && !television) continue;
                    if (choice.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        HasPhysicalOwner(choice.transform, transform))
                        continue;
                    Transform model = television ? choice.transform.Find("Authored family CRT visual") : choice.transform;
                    if (!model || !VisibleBounds(model, slot.anchor, out Bounds box)) continue;
                    // Inactive room prewarm has empty Collider.bounds; use local mesh geometry.
                    float baseY = transform.InverseTransformPoint(slot.anchor.TransformPoint(
                        new Vector3(box.center.x, box.min.y, box.center.z))).y;
                    if (baseY > (radiator ? .45f : .16f) || baseY < -.25f) continue;
                    if (box.size.x < .20f || box.size.z < .15f || box.size.y < .18f) continue;
                    var group = NewCollisionGroup(slot.anchor, "Physical footprint · " + choice.name);
                    if (lamp)
                    {
                        // The shade is broad but suspended; the base and stem, not a
                        // rectangular column the width of the entire shade, occupy the floor.
                        Vector3 size = box.size;
                        AddFootBox(group, new Bounds(new Vector3(box.center.x, box.min.y + .10f, box.center.z),
                            new Vector3(size.x*.69f, .20f, size.z*.69f)));
                        float stem = size.y*.78f;
                        AddFootBox(group, new Bounds(new Vector3(box.center.x, box.min.y+stem*.5f, box.center.z),
                            new Vector3(size.x*.11f, stem, size.z*.11f)));
                    }
                    else if (vessel)
                    {
                        // The wire handle and rim are not barriers. Use the actual fitted
                        // lower vessel, with conservative inset for its tapered round sides.
                        float height = box.size.y * (choice.name == "EnamelBucket" ? .65f : .78f);
                        AddFootBox(group, new Bounds(new Vector3(box.center.x, box.min.y + height*.5f, box.center.z),
                            new Vector3(box.size.x*.78f, height, box.size.z*.78f)));
                    }
                    else if (plant)
                    {
                        // Leaves are non-rigid. Only the flowerpot is solid.
                        float pot = Mathf.Min(.36f, box.size.y*.32f);
                        AddFootBox(group, new Bounds(new Vector3(box.center.x, box.min.y+pot*.5f, box.center.z),
                            new Vector3(box.size.x*.54f, pot, box.size.z*.54f)));
                    }
                    else
                    {
                        // Mild inset prevents empty bevel corners from snagging Adam.
                        box.size = new Vector3(box.size.x*.92f, box.size.y, box.size.z*.92f);
                        AddFootBox(group, box);
                    }
                    groups.Add(group);
                }
            }
        }

        internal static void InstallChildhoodCurtainCollisions(Transform environment,
            System.Collections.Generic.List<GameObject> groups)
        {
            foreach (Transform wall in environment.GetComponentsInChildren<Transform>(true))
            {
                string name = wall.name.Replace("(Clone)", "");
                if (name is not ("Port velvet" or "Teal velvet") || !ActiveBelow(wall, environment))
                    continue;
                // Two independent cloth hems, not a wall across the opening. The authored
                // curtain mesh reaches the floor near x=±.61..2.99, z=-.43..-.64.
                // Keep the new physical proxies separate from the optical window subtree.
                for (int side = -1; side <= 1; side += 2)
                {
                    var group = NewCollisionGroup(wall.parent, "Physical curtain hem " + (side < 0 ? "left" : "right"));
                    group.transform.SetLocalPositionAndRotation(wall.localPosition, wall.localRotation);
                    group.transform.localScale = wall.localScale;
                    AddFootBox(group, new Bounds(new Vector3(side*1.80f, .33f, -.53f),
                        new Vector3(2.30f, .58f, .25f)));
                    groups.Add(group);
                }
            }
        }

        private static bool ActiveBelow(Transform part, Transform root)
        {
            for (; part && part != root; part = part.parent)
                if (!part.gameObject.activeSelf) return false;
            return part == root;
        }

        private static bool HasPhysicalOwner(Transform part, Transform root)
        {
            for (; part && part != root; part = part.parent)
                if (part.TryGetComponent<Collider>(out _) ||
                    part.TryGetComponent<FamilyPortrait.Combat.BreakableTarget>(out _) ||
                    part.TryGetComponent<FamilyPortrait.Combat.Health>(out _))
                    return true;
            return false;
        }

        private static GameObject NewCollisionGroup(Transform parent, string name)
        {
            var group = new GameObject(name);
            group.layer = LayerMask.NameToLayer("EnvironmentSolid");
            group.transform.SetParent(parent, false);
            return group;
        }

        private static void AddFootBox(GameObject group, Bounds bounds)
        {
            var collider = group.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        private static bool VisibleBounds(Transform choice, Transform frame, out Bounds box)
        {
            box = default;
            bool found = false;
            foreach (var mesh in choice.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mesh.sharedMesh || !mesh.TryGetComponent<MeshRenderer>(out var renderer) ||
                    !renderer.enabled || renderer.forceRenderingOff || !ActiveBelow(mesh.transform, choice))
                    continue;
                Matrix4x4 toFrame = frame.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
                Bounds bounds = mesh.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 p = toFrame.MultiplyPoint3x4(new Vector3(
                        (c & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (c & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (c & 4) == 0 ? bounds.min.z : bounds.max.z));
                    if (!found) { box = new Bounds(p, Vector3.zero); found = true; }
                    else box.Encapsulate(p);
                }
            }
            return found;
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
