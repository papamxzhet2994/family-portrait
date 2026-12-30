using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Environment
{
    // Visual-only substitutions for the fitted Stage04 furniture roots. The original
    // prefab, authored slot, collider, seed selection and gameplay identity stay intact.
    internal static class ChildhoodIFurnitureArt
    {
        private const string Root = "ChildhoodIFurniture/";
        internal const string VisualName = "Authored furniture visual";
        internal const string ElectronicsVisualName = "Authored electronics visual";
        internal const string ToyVisualName = "Authored toy visual";
        internal const string HouseholdVisualName = "Authored household visual";
        internal const string OrdinarySconceVisualName = "Ordinary wall sconce visual";
        internal const string DecorVisualName = "Authored lighting and wall visual";
        internal const string PersonalVisualName = "Authored personal visual";
        internal const string ThinPropVisualName = "Authored textile and small detail visual";
        internal const string StoragePropVisualName = "Authored storage and paper visual";
        internal const string FloorBodyVisualName = "Authored floor body visual";
        internal const string UtilityVisualName = "Authored utility visual";
        // Stage04's legacy single-mesh roots use Z-up geometry under a -90° X
        // import rotation. Convert the normal Unity Y-up imported asset into that
        // parent's local basis, keeping the authored slot's yaw and world position.
        private static readonly Quaternion IntoLegacyBasis = Quaternion.Euler(90f, 0f, 0f);

        internal static string ModelPath(string name) => name switch
        {
            "WoodTelevision" or "SaggingTelevision" => Root + "FamilyCRT/Model",
            "LowDivan" or "DeepArmchair" or "WritingDesk" or "DrawerChest" or
            "KenneyFridge" or "KenneyBunkBed" or "PuppetBooth" or
            "KenneyKitchenSink" or "KenneyKitchenDrawers" or "KenneyStove" or
            "KenneyBathtub" or "KenneyWasher" or "KenneyWashbasin" or
            "KenneyTableclothTable" or "KenneyLowBookcase" or "KenneyLowBench" or
            "HardshellSuitcase" or "SlideProjectorCart" or "CanisterVacuum" or "FamilySlideScreen" or "MetalToolbox" or "TapeEditingConsole" or "MilkCrate" or "LeaningWardrobe" or
            "IronChildBed" or "BedsideCabinet" or "KitchenRoundTable" or "KitchenSpindleChair" or
            "OpenBookcase" or "Sideboard" or "TelevisionStand" or "DeskSwivelChair" or
            "TallWardrobe" or "ToyTrunk" or "GlassCoffeeTable" or "WallRadiator" or
            "ShoeBench" or "VanityTable" or "StepStool" or "FoldingCampChair" or
            "CornerDisplayCabinet" or "SchoolLocker" or "WallCoatRack" or
            "PocketRadio" or "FilmCamera" or "StereoSpeaker" or "CassetteRecorder" or
            "RotaryTelephone" or "TapeBoombox" or "DesktopMonitor" or "DesktopTower" or
            "TypewriterKeyboard" or "BallMouse" or "PortableTelevision" or
            "WoodBuildingBlocks" or "TinToyRobot" or "ToyDrum" or "ToyPiano" or "PlushFox" or "StackingRings" or
            "RagDoll" or "SockRabbit" or "OpenSeamRabbit" or "WoodToyTrain" or "ToyDumpTruck" or "BoardGame" or
            "EnamelKettle" or "SoupPot" or "LaundryHamper" or "PottedAloe" or "EnamelMug" or
            "PleatedFloorLamp" or "AngleDeskLamp" or "BulkheadLight" or "MountedFamilyPhoto" or "PendulumClock" or "WallCalendar" or
            "FamilyAlbum" or "OpenDiary" or "Satchel" or "SplitPhotoFrame" or "EmptyPictureFrame" or
            "BraidedRoundMat" or "LivingRoomRug" or "EntryRunner" or "NewspaperSheets" or "Eyeglasses" or
            "KenneyOpenBox" or "KenneyClosedBox" or "KenneySchoolbooks" or "HairBow" or "RecordSleeve" or
            "PowerStrip" or "FoldedBlankets" or "FlowerJar" or "AddressBook" or "Flashlight" => Root + name + "/Model",
            "KenneyFicus" or "KenneyWasteBasket" or "RockingHorse" or "EnamelBucket" => Root + name + "/Model",
            "TwistedChildBed" => Root + "IronChildBed/Model",
            "BentSconce" => Root + "HallSconce/Model",
            _ => null
        };

        internal static bool IsElectronic(string name) =>
            name is "PocketRadio" or "FilmCamera" or "StereoSpeaker" or "CassetteRecorder" or
                "RotaryTelephone" or "TapeBoombox" or "DesktopMonitor" or "DesktopTower" or
                "TypewriterKeyboard" or "BallMouse" or "PortableTelevision";

        internal static bool IsToy(string name) =>
            name is "WoodBuildingBlocks" or "TinToyRobot" or "ToyDrum" or "ToyPiano" or "PlushFox" or "StackingRings" or
                "RagDoll" or "SockRabbit" or "OpenSeamRabbit" or "WoodToyTrain" or "ToyDumpTruck" or "BoardGame";

        internal static bool IsHousehold(string name) =>
            name is "EnamelKettle" or "SoupPot" or "PottedAloe" or "EnamelMug";

        internal static bool IsLamp(string name) =>
            name is "PleatedFloorLamp" or "AngleDeskLamp" or "BulkheadLight";

        internal static bool IsWallArt(string name) =>
            name is "MountedFamilyPhoto" or "PendulumClock" or "WallCalendar";

        internal static bool IsPersonal(string name) =>
            name is "FamilyAlbum" or "OpenDiary" or "Satchel";

        internal static bool IsPersonalWall(string name) =>
            name is "SplitPhotoFrame" or "EmptyPictureFrame";

        internal static bool IsThinFloor(string name) =>
            name is "BraidedRoundMat" or "LivingRoomRug" or "EntryRunner" or "NewspaperSheets";

        internal static bool IsThinSurface(string name) => name == "Eyeglasses";

        internal static bool IsStorageBox(string name) =>
            name is "KenneyOpenBox" or "KenneyClosedBox";

        internal static bool IsPaperAndFabric(string name) =>
            name is "KenneySchoolbooks" or "HairBow" or "RecordSleeve";

        internal static bool IsFloorBody(string name) =>
            name is "KenneyFicus" or "KenneyWasteBasket" or "RockingHorse" or "EnamelBucket";

        internal static bool IsUtilityFloor(string name) => name == "PowerStrip";

        internal static bool IsUtilitySurface(string name) => name is "FlowerJar" or "AddressBook";

        internal static bool IsUtilityFlexible(string name) => name is "FoldedBlankets" or "Flashlight";

        // The record sleeve is genuinely 19 mm thick; explicitly permit 15 mm
        // for it alone. These five other props measure 23–42 mm in depth.
        // The 31 mm wall calendar has the same existing explicit exception.
        internal static float MinimumExtent(string name) =>
            name == "RecordSleeve" ? .015f :
            name is "WallCalendar" or "PowerStrip" or "AddressBook" ||
            IsThinFloor(name) || IsThinSurface(name) ? .02f : .05f;

        internal static bool TryInstall(GameObject original)
        {
            if (original == null || !original.activeSelf)
                return false;
            if (IsTelevision(original.name))
                return TryInstallFamilyCrt(original);
            string path = ModelPath(original.name);
            if (path == null)
                return false;
            Transform legacy = original.transform;
            bool electronics = IsElectronic(original.name);
            bool toy = IsToy(original.name);
            bool household = IsHousehold(original.name);
            bool ordinarySconce = original.name == "BentSconce";
            bool decor = ordinarySconce || IsLamp(original.name) || IsWallArt(original.name);
            bool personal = IsPersonal(original.name) || IsPersonalWall(original.name);
            bool thin = IsThinFloor(original.name) || IsThinSurface(original.name);
            bool storage = IsStorageBox(original.name) || IsPaperAndFabric(original.name);
            bool utility = IsUtilityFloor(original.name) || IsUtilitySurface(original.name) || IsUtilityFlexible(original.name);
            // These legacy floor roots are visual-only; their collision proxies
            // are authored independently from the fitted mesh after replacement.
            bool floorBody = IsFloorBody(original.name);
            bool smallProp = electronics || toy || household || decor || personal || thin || storage || utility || floorBody;
            string visualName = floorBody ? FloorBodyVisualName : electronics ? ElectronicsVisualName : toy ? ToyVisualName :
                household ? HouseholdVisualName : ordinarySconce ? OrdinarySconceVisualName : decor ? DecorVisualName : personal ? PersonalVisualName :
                thin ? ThinPropVisualName : storage ? StoragePropVisualName : utility ? UtilityVisualName : VisualName;
            if (legacy.Find(visualName) != null)
                return true;

            Bounds target;
            if (!smallProp && original.TryGetComponent(out BoxCollider box) && box.enabled && !box.isTrigger)
                target = new Bounds(box.center, box.size);
            // Explicit wall-decoration and small prop assets are non-solid.
            // Only these approved names may use the existing mesh as a fit target.
            else if ((smallProp || original.name == "WallRadiator" || original.name == "WallCoatRack") &&
                original.GetComponentsInChildren<Collider>(true).Length == 0 &&
                TryBounds(legacy, out Bounds decorationBounds))
                target = decorationBounds;
            else
                return false;

            // Keep the original CRT envelope: native Sideboard support is 0.5 mm below its old visual feet.
            var asset = Resources.Load<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"CHILDHOOD I: missing furniture art {path}; keeping the original model.", original);
                return false;
            }

            GameObject holder = null;
            try
            {
                var oldRenderers = original.GetComponentsInChildren<MeshRenderer>(true);
                holder = new GameObject(visualName);
                holder.layer = original.layer;
                holder.transform.SetParent(legacy, false);
                // Validate only inert meshes, then fit to the original collider (or
                // a specifically approved non-solid prop mesh).
                if (!Populate(holder, asset, out Bounds imported) ||
                    !TryFitWithMinimumExtent(imported, target, MinimumExtent(original.name),
                        out Vector3 scale, out Vector3 position))
                {
                    Discard(holder);
                    Debug.LogWarning($"CHILDHOOD I: invalid replacement for {original.name}; keeping the original model.", original);
                    return false;
                }

                holder.transform.localScale = scale;
                holder.transform.localPosition = position;
                // No legacy renderer is touched until the new asset was validated.
                foreach (var renderer in oldRenderers)
                    renderer.enabled = false;
                return true;
            }
            catch (Exception problem)
            {
                Discard(holder);
                Debug.LogWarning($"CHILDHOOD I: furniture replacement skipped for {original.name}: {problem.Message}", original);
                return false;
            }
        }

        internal static bool IsTelevision(string name) =>
            name is "WoodTelevision" or "SaggingTelevision";

        // The intro CRT is referenced directly, including its mesh/material GUIDs.
        // Unlike the other replacements it has no aerials and different proportions,
        // so fit uniformly inside the old footprint, align front and base, not XYZ stretch.
        private static bool TryInstallFamilyCrt(GameObject original)
        {
            Transform legacy = original.transform;
            const string name = "Authored family CRT visual";
            if (legacy.Find(name) != null)
                return true;
            if (!TryBounds(legacy, out Bounds target))
                return false;
            var asset = Resources.Load<GameObject>(Root + "FamilyCRT/Model");
            if (asset == null)
                return false;
            GameObject holder = null;
            try
            {
                var oldRenderers = original.GetComponentsInChildren<MeshRenderer>(true);
                holder = new GameObject(name);
                holder.layer = original.layer;
                holder.transform.SetParent(legacy, false);
                if (!Populate(holder, asset, out _))
                {
                    Discard(holder);
                    return false;
                }

                MeshRenderer glass = null, cabinet = null;
                foreach (var renderer in holder.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.name == "ScreenGlass") glass = renderer;
                    if (renderer.name == "Cabinet") cabinet = renderer;
                }
                if (glass == null || cabinet == null ||
                    glass.transform.parent == null || glass.transform.parent != cabinet.transform.parent ||
                    !glass.TryGetComponent(out MeshFilter glassFilter) ||
                    !cabinet.TryGetComponent(out MeshFilter cabinetFilter) ||
                    glassFilter.sharedMesh == null || cabinetFilter.sharedMesh == null)
                {
                    Discard(holder);
                    return false;
                }
                // The exact intro asset actually points +Z in its imported Unity
                // mesh basis. Match IntroVintageCrt's orientation rule, before
                // uniform fitting, so its physical glass always faces legacy +Y.
                bool facePositive = glassFilter.sharedMesh.bounds.center.z > cabinetFilter.sharedMesh.bounds.center.z;
                if (facePositive)
                    glass.transform.parent.localRotation *= Quaternion.Euler(0f, 180f, 0f);
                if (!TryBounds(holder.transform, out Bounds imported) ||
                    !TryFitTelevision(imported, target, out Vector3 scale, out Vector3 position))
                {
                    Discard(holder);
                    return false;
                }
                holder.transform.localScale = scale;
                holder.transform.localPosition = position;
                Vector3 pane = legacy.InverseTransformPoint(glass.transform.TransformPoint(glassFilter.sharedMesh.bounds.center));
                Vector3 shell = legacy.InverseTransformPoint(cabinet.transform.TransformPoint(cabinetFilter.sharedMesh.bounds.center));
                if (pane.y <= shell.y)
                {
                    Discard(holder);
                    return false;
                }

                var television = legacy.parent ? legacy.parent.GetComponent<ChildhoodTelevision>() : null;
                // Keep the existing interactive picture GameObject and its original shader,
                // using the real curved screen mesh and original UVs instead of a flat quad.
                if (glass == null || (television != null && !television.TryConfigurePictureGlass(glass)))
                {
                    Discard(holder);
                    return false;
                }
                foreach (var renderer in oldRenderers)
                    renderer.enabled = false;
                return true;
            }
            catch (Exception problem)
            {
                Discard(holder);
                Debug.LogWarning($"CHILDHOOD I: Family CRT skipped for {original.name}: {problem.Message}", original);
                return false;
            }
        }

        internal static bool TryFitTelevision(Bounds source, Bounds target, out Vector3 scale, out Vector3 position)
        {
            scale = Vector3.one;
            position = Vector3.zero;
            if (!Finite(source.size) || !Finite(target.size) ||
                !Finite(source.center) || !Finite(target.center) ||
                Mathf.Min(source.size.x, Mathf.Min(source.size.y, source.size.z)) < .05f ||
                Mathf.Min(target.size.x, Mathf.Min(target.size.y, target.size.z)) < .05f)
                return false;
            float factor = Mathf.Min(target.size.x / source.size.x,
                Mathf.Min(target.size.y / source.size.y, target.size.z / source.size.z));
            if (factor < .5f || factor > 2.5f || float.IsNaN(factor) || float.IsInfinity(factor))
                return false;
            scale = Vector3.one * factor;
            position = new Vector3(target.center.x - source.center.x * factor,
                target.max.y - source.max.y * factor,
                target.min.z - source.min.z * factor);
            return true;
        }

        // A genuine opened view uses the same legacy pivot and the same fit as
        // its corresponding closed furniture. The protruding lid/door intentionally
        // remains visual-only (do not shrink it to the closed collider).
        internal static bool TryShowAlternate(Transform original, string resource)
        {
            if (original == null)
                return false;
            bool wardrobe = original.name == "TallWardrobe" && resource == "TallWardrobeOpen";
            bool trunk = original.name == "ToyTrunk" && resource == "ToyTrunkOpen";
            bool album = original.name == "FamilyAlbum" && resource == "FamilyAlbumOpen";
            if (!wardrobe && !trunk && !album)
                return false;
            Transform closed = original.Find(album ? PersonalVisualName : VisualName);
            if (closed == null)
                return false; // Other floors and legacy fallback keep their current behavior.
            if (original.Find(resource) != null)
                return true;
            var asset = Resources.Load<GameObject>(Root + original.name + "/Open");
            if (asset == null)
                return false;

            // The authored open model is compared to the physical extents of the
            // existing open resource, re-imported in Blender in the legacy Z-up basis.
            Vector3 min = album ? new Vector3(-.245f, -.1415f, .000499977f) :
                wardrobe ? new Vector3(-.750f, -.320f, 0f) : new Vector3(-.445f, -.26672217f, .005f);
            Vector3 max = album ? new Vector3(.245f, .1415f, .056500006f) :
                wardrobe ? new Vector3(.750f, .93424368f, 2.110f) : new Vector3(.445f, .3022812f, .92829955f);
            var expected = new Bounds((min + max) * .5f, max - min);
            GameObject holder = null;
            try
            {
                var oldRenderers = original.GetComponentsInChildren<Renderer>(true);
                holder = new GameObject(resource);
                holder.layer = original.gameObject.layer;
                holder.transform.SetParent(original, false);
                if (!Populate(holder, asset, out Bounds imported) ||
                    !TryFit(imported, expected, out _, out _))
                {
                    Discard(holder);
                    return false;
                }
                holder.transform.localPosition = closed.localPosition;
                holder.transform.localScale = closed.localScale;
                foreach (var renderer in oldRenderers)
                    renderer.enabled = false;
            }
            catch (Exception problem)
            {
                Discard(holder);
                Debug.LogWarning($"CHILDHOOD I: opened furniture visual skipped for {original.name}: {problem.Message}", original);
                return false;
            }
            // Failure to tidy optional decor must not make an already valid opened
            // mesh disappear or call the old fallback after hiding the closed view.
            if (trunk)
            {
                try { original.GetComponentInParent<RoomDressing>(true)?.HideOpenedToyTrunkLidDressing(original); }
                catch (Exception problem)
                {
                    Debug.LogWarning($"CHILDHOOD I: toy chest decoration could not be hidden: {problem.Message}", original);
                }
            }
            return true;
        }

        private static bool Populate(GameObject holder, GameObject asset, out Bounds imported)
        {
            imported = default;
            var model = Object.Instantiate(asset, holder.transform, false);
            model.name = "Imported furniture geometry";
            model.transform.localPosition = IntoLegacyBasis * asset.transform.localPosition;
            model.transform.localRotation = IntoLegacyBasis * asset.transform.localRotation;
            model.transform.localScale = asset.transform.localScale;
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = holder.layer;
            return model.GetComponentsInChildren<Collider>(true).Length == 0 &&
                model.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 &&
                model.GetComponentsInChildren<Light>(true).Length == 0 &&
                TryBounds(holder.transform, out imported);
        }

        // Measurements are in the direct legacy-local, Z-up coordinate space.
        // Tight extent matching also keeps existing objects resting on desks/chests.
        // A bad unit conversion or axis swap must fall back, not distort furniture.
        internal static bool TryFit(Bounds source, Bounds target, out Vector3 scale, out Vector3 position) =>
            TryFitWithMinimumExtent(source, target, .05f, out scale, out position);

        // Keep the existing rejection tolerance for ordinary assets; only approved
        // thin source geometry uses a lower minimum. Scale/axis checks are unchanged.
        private static bool TryFitWithMinimumExtent(Bounds source, Bounds target, float minimumExtent,
            out Vector3 scale, out Vector3 position)
        {
            scale = Vector3.one;
            position = Vector3.zero;
            Vector3 a = source.size, b = target.size;
            if (!Finite(a) || !Finite(b) || !Finite(source.center) || !Finite(target.center) ||
                Mathf.Min(a.x, Mathf.Min(a.y, a.z)) < minimumExtent ||
                Mathf.Min(b.x, Mathf.Min(b.y, b.z)) < minimumExtent)
                return false;
            Vector3 ratio = new Vector3(b.x / a.x, b.y / a.y, b.z / a.z);
            if (!Finite(ratio) || ratio.x < .90f || ratio.x > 1.10f ||
                ratio.y < .90f || ratio.y > 1.10f ||
                ratio.z < .90f || ratio.z > 1.10f ||
                (source.center - target.center).sqrMagnitude > .20f * .20f)
                return false;
            scale = ratio;
            position = target.center - Vector3.Scale(source.center, scale);
            return true;
        }

        internal static bool TryBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.forceRenderingOff ||
                    !ActiveWithin(renderer.transform, root) ||
                    !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                var mesh = filter.sharedMesh;
                var mats = renderer.sharedMaterials;
                if (mats.Length < mesh.subMeshCount || mats.Length == 0)
                    return false;
                foreach (var mat in mats)
                    if (mat == null || mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                        return false;
                Matrix4x4 toRoot = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Bounds local = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = toRoot.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z));
                    if (!Finite(point))
                        return false;
                    if (!found)
                        bounds = new Bounds(point, Vector3.zero);
                    else
                        bounds.Encapsulate(point);
                    found = true;
                }
            }
            return found;
        }

        private static bool ActiveWithin(Transform node, Transform root)
        {
            for (Transform current = node; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                    return false;
                if (current == root)
                    return true;
            }
            return false;
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);

        private static void Discard(GameObject holder)
        {
            if (holder == null)
                return;
            holder.name = "Rejected furniture visual";
            holder.SetActive(false);
            if (Application.isPlaying)
                Object.Destroy(holder);
            else
                Object.DestroyImmediate(holder);
        }
    }
}
