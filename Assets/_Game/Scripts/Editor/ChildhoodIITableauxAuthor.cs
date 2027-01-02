using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    // Bakes authored prop groups to ordinary room prefabs. No player-side generator.
    internal static class ChildhoodIITableauxAuthor
    {
        private const string Root = "Assets/_Game/Floors/ChildhoodII/";
        private const string Sets = Root + "Tableaux/";
        private const string GroupName = "Childhood II – traces of use";
        private static readonly Dictionary<string, GameObject> Props = new();
        private static readonly Dictionary<string, Material> Surfaces = new();
        private static Material Wood => Mat("RoomSurfaces/Washed ash veneer");
        private static Material Metal => Mat("Materials/Cold cast iron");
        private static Material Wrap => Mat("SetDressing/Silver nitrate contact sheet");

        [MenuItem("Family Portrait/CHILDHOOD II/Bake environmental tableaux")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Sets.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Tableaux");
            var active = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var authored = Plan();
            if (active == null || authored.Keys.Except(active.Templates.Select(t => t.Identifier)).Any() ||
                active.Templates.Any(t => !authored.ContainsKey(t.Identifier) && t.RoomKinds != RoomKind.Boss))
                throw new InvalidOperationException("The tableau plan doesn't match the second-floor catalog.");
            // The newer boss arenas supply their own dressing.
            BakeProps();
            foreach (var template in active.Templates)
                if (authored.TryGetValue(template.Identifier, out var recipe))
                    BakeRoom(AssetDatabase.GetAssetPath(template.Environment), recipe);
            AssetDatabase.SaveAssets();
            Debug.Log($"CHILDHOOD II tableaux: {authored.Count} rooms, {Props.Count} reusable sets.");
        }

        public static void BuildAndCapture()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the visual proof in a separate Unity batch process.");
            Build();
            ChildhoodIIArtReview.Capture();
        }

        private readonly struct Place
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly float Yaw, Scale;
            public Place(string name, float x, float z, float yaw = 0, float scale = 1, float y = 0)
            { Name=name; Position=new Vector3(x,y,z); Yaw=yaw; Scale=scale; }
        }

        private sealed class Recipe
        {
            public readonly Place[] Placements;
            public readonly Color Light;
            public readonly Vector3 Focus;
            public Recipe(Color light, Vector3 focus, Place[] placements)
            { Light=light; Focus=focus; Placements=placements; }
        }
        private static Place P(string n,float x,float z,float yaw=0,float scale=1,float y=0) => new(n,x,z,yaw,scale,y);
        private static Recipe R(Color c,float x,float z,params Place[] p) => new(c,new Vector3(x,1.95f,z),p);

        private static Dictionary<string,Recipe> Plan()
        {
            Color tube=new(.51f,.83f,.85f), tungsten=new(1f,.68f,.39f), evening=new(.70f,.76f,.99f), worn=new(.83f,.72f,.60f);
            return new()
            {
                ["ch2-landing"]=R(tube,-3.9f,3.8f,
                    P("Service shutters",-3.15f,4.9f,0,1.02f),P("Rail and keys",2.55f,3.33f,0,.93f),
                    P("Water path",2.84f,-1.7f,138,1.36f),P("Torn insulation",-5.2f,-1.95f,15f,1.07f)),
                ["ch2-crooked-gallery"]=R(evening,3.4f,3.3f,
                    P("Pressing boards",4.5f,4.1f,0,1.14f),P("Drying negatives",-3.45f,4.78f,0,.93f),
                    P("Folded floorcloth",3.32f,-2.16f,-28,1.27f),P("Torn insulation",-3.1f,-2.04f,73,.88f)),
                ["ch2-linen-canyon"]=R(worn,-3.25f,3.36f,
                    P("Laundry frame",-2.8f,4.55f,0,1.06f),P("Laundry frame",2.8f,-3.3f,0,.84f),
                    P("Folded floorcloth",-3.31f,-.89f,53,.86f),P("Loose cabinet fronts",3.8f,1.85f,-25f,.88f)),
                ["ch2-nursery-after"]=R(tungsten,3.9f,2.95f,
                    P("Collapsed puppet booth",3.15f,4.7f,0,.95f),P("Spool railway",-3.26f,-2.43f,-16,1.22f),
                    P("Folded floorcloth",2.96f,-1.96f,0,.99f),P("School wall pieces",-2.59f,4.35f,0,.82f)),
                ["ch2-sideways-kitchen"]=R(tube,3.95f,3.68f,
                    P("Open plumbing",4.8f,4.85f,0,1.07f),P("Laundry frame",-4.5f,-2.72f,33,.81f),
                    P("Loose cabinet fronts",3.15f,-3.45f,0,1.05f),P("Water path",-2.87f,2.23f,101,.92f)),
                ["ch2-television-tide"]=R(tube,-3.53f,2.97f,
                    P("Repair cart",-3f,2.85f,0,.95f),P("Signal bundle",4.35f,2.01f,75f,1.25f),
                    P("Water path",-4.45f,-2.08f,70f,1.2f),P("Torn insulation",4.65f,-0.55f,-24f,.72f)),
                ["ch2-unclaimed-gifts"]=R(tungsten,3.05f,3.1f,
                    P("Ribbon crate",3.5f,2.1f,0,1.19f),P("Ribbon crate",-4.36f,-2.3f,46,.78f),
                    P("Folded floorcloth",2.7f,-1.9f,44,1.1f),P("Letter remnants",-3.1f,2.03f,18,.92f)),
                ["ch2-supply-counter"]=R(worn,-3.77f,3.64f,
                    P("Supply workshop",-4.64f,3.19f,11,1.0f),P("Rail and keys",4.25f,3.48f,-8,.9f),
                    P("Ribbon crate",3.68f,-2.21f,29,.91f),P("Letter remnants",-3.11f,-1.85f,-61,.98f)),
                ["ch2-folded-luggage"]=R(worn,-3.46f,2.55f,
                    P("Pressing boards",-3.6f,2.6f,0,.87f),P("Loose cabinet fronts",4.6f,1.65f,7f,1.15f),
                    P("Folded floorcloth",-3.22f,-2.03f,62,1.02f),P("Rail and keys",3.98f,-2.31f,-35,.7f)),
                ["ch2-negative-darkroom"]=R(tube,3.6f,3.10f,
                    P("Drying negatives",3.38f,2.19f,7,1.24f),P("Pressing boards",-3.95f,3.17f,-8,.85f),
                    P("Letter remnants",3.18f,-1.96f,112,1.04f),P("Water path",-3.25f,-1.93f,-34,1.13f)),
                ["ch2-faded-projection"]=R(worn,3.49f,3.19f,
                    P("Drying negatives",6.15f,2.25f,0,.91f),P("Reel shelves",-4.15f,3.62f,-6,1.09f),
                    P("Letter remnants",-3.04f,-1.8f,24,1.22f),P("Torn insulation",3.2f,-1.8f,-17,.92f)),
                ["ch2-empty-stage"]=R(tungsten,-3.9f,3.03f,
                    P("Collapsed puppet booth",-4.15f,3.88f,3,1.36f),P("Ribbon crate",4.53f,3.32f,-17,.87f),
                    P("Folded floorcloth",-3.22f,-2.16f,51,1.19f),P("Spool railway",3.66f,-2.34f,75,.78f)),
                ["ch2-mirror-seam"]=R(evening,3.18f,2.75f,
                    P("Mirror repair stall",3.88f,3.31f,8,1.07f),P("Torn insulation",-2.85f,2.19f,-17,1.03f),
                    P("Loose cabinet fronts",-4.15f,-2.54f,61,.96f),P("Letter remnants",2.93f,-2.18f,-36,.85f)),
                ["ch2-disconnected-room"]=R(evening,3.02f,2.86f,
                    P("Signal bundle",4.8f,1.95f,83f,1.18f),P("School wall pieces",3.65f,4f,0,1.14f),
                    P("Repair cart",-4.8f,2.8f,0,.71f),P("Letter remnants",-3.42f,-2.19f,2,1.06f)),
                ["ch2-static-archive"]=R(tube,-3.82f,2.93f,
                    P("Service shutters",-4.85f,3.83f,8,.95f),P("Repair cart",4.77f,3.32f,-11,1.06f),
                    P("Signal bundle",-3.13f,-2.18f,-22,1.18f),P("Signal bundle",3.38f,-2.52f,174,1.05f)),
                ["ch2-nursery-stage"]=R(tungsten,3.65f,3.11f,
                    P("Collapsed puppet booth",3.46f,3.86f,-8,1.12f),P("Laundry frame",-4.32f,3.60f,17,.94f),
                    P("Spool railway",-3.3f,-2.2f,-25,.92f),P("Ribbon crate",3.78f,-2.33f,3,.94f)),
                ["ch2-missing-water"]=R(tube,-3.87f,3.30f,
                    P("Open plumbing",-2.9f,4.95f,0,1.04f),P("Supply workshop",4.65f,-2.7f,0,.89f),
                    P("Water path",-4.45f,1.45f,90f,1.27f),P("Folded floorcloth",4.9f,2.25f,4f,.85f)),
                ["ch2-double-bedroom"]=R(evening,-3.70f,3.11f,
                    P("Laundry frame",4.3f,-3.05f,0,1.21f),P("School wall pieces",-2.65f,4.46f,0,.95f),
                    P("Ribbon crate",-5.6f,-1.9f,-10f,.97f),P("Letter remnants",4.2f,-2.1f,43f,.78f)),
                ["ch2-overgrown-frames"]=R(worn,-3.34f,3.04f,
                    P("Drying negatives",4.85f,3.1f,0,1.0f),P("Mirror repair stall",-3.9f,-2.8f,0,.76f),
                    P("Pressing boards",3.3f,-3.15f,0,.8f),P("Letter remnants",-3.45f,-1.6f,-53f,1.18f)),
                ["ch2-stretched-hall"]=R(tube,3.31f,3.35f,
                    P("Service shutters",3f,4.1f,0,.80f),P("Rail and keys",-4f,3f,0,1.1f),
                    P("Torn insulation",-5.72f,-1.84f,42,1.08f),P("Water path",2.95f,-1.82f,101,1.17f)),
                ["ch2-turning-table"]=R(worn,-3.1f,2.78f,
                    P("Loose cabinet fronts",-4.45f,4.65f,0,1.14f),P("Laundry frame",4.7f,-3.3f,0,.8f),
                    P("Pressing boards",3f,-3.15f,0,.81f),P("Folded floorcloth",-4.3f,1f,-29f,.94f)),
                ["ch2-drawing-wall"]=R(worn,3.11f,3.22f,
                    P("School wall pieces",4.5f,3.55f,0,1.19f),P("Letter remnants",-3.45f,1.5f,12f,1.38f),
                    P("Spool railway",-3.68f,-2.49f,17,1.03f),P("Folded floorcloth",3.47f,-2.61f,16f,.94f)),
                ["ch2-crooked-clockwall"]=R(evening,-3.35f,3.43f,
                    P("Clockmaker bench",-3.8f,3f,0,1.09f),P("Mirror repair stall",3.51f,3.63f,-9,.91f),
                    P("Letter remnants",-3.3f,-2.14f,76,.82f),P("Rail and keys",5.2f,-3f,0,.75f)),
                ["ch2-unwound-toyroom"]=R(tungsten,3.76f,3.17f,
                    P("Collapsed puppet booth",4.65f,4.65f,0,.81f),P("Spool railway",-2.6f,2.33f,0,1.24f),
                    P("Ribbon crate",-4.9f,-4.35f,-16f,.92f),P("Loose cabinet fronts",3.72f,-2.2f,-50,.74f)),
            };
        }

        private static void BakeProps()
        {
            MakeFittedNativeTableau("Service shutters", "ServiceShutters");
            MakeLaundryFrame();
            MakeRepairCart();
            // Keep the approved five-renderer workshop; baking must not recreate its old prism art.
            {
                var workshop = AssetDatabase.LoadAssetAtPath<GameObject>(Sets + "Supply workshop.prefab");
                if (!workshop) throw new InvalidOperationException("Missing approved Supply workshop.");
                {
                    var child = workshop.transform.Find("Washed ash veneer");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Sets + "SupplyWorkshopArt/WalnutFrameAndTrays.asset");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/DrawerChest/FPR_DrawerChest.mat");
                    if (!child || !mesh || !mat || child.GetComponent<MeshFilter>().sharedMesh != mesh ||
                        child.GetComponent<MeshRenderer>().sharedMaterial != mat)
                        throw new InvalidOperationException("Supply workshop visual reference missing: Washed ash veneer.");
                }
                {
                    var child = workshop.transform.Find("Chipped enamel");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Sets + "SupplyWorkshopArt/EnamelShelvesAndTins.asset");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/EnamelBucket/FPR_EnamelBucket.mat");
                    if (!child || !mesh || !mat || child.GetComponent<MeshFilter>().sharedMesh != mesh ||
                        child.GetComponent<MeshRenderer>().sharedMaterial != mat)
                        throw new InvalidOperationException("Supply workshop visual reference missing: Chipped enamel.");
                }
                {
                    var child = workshop.transform.Find("Cold cast iron");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Sets + "SupplyWorkshopArt/ForgedHardwareAndTrays.asset");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/MetalToolbox/FPR_MetalToolbox.mat");
                    if (!child || !mesh || !mat || child.GetComponent<MeshFilter>().sharedMesh != mesh ||
                        child.GetComponent<MeshRenderer>().sharedMaterial != mat)
                        throw new InvalidOperationException("Supply workshop visual reference missing: Cold cast iron.");
                }
                {
                    var child = workshop.transform.Find("Rust under paint");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Sets + "SupplyWorkshopArt/OxidizedTins.asset");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Resources/ChildhoodIFurniture/MetalToolbox/FPR_MetalToolbox.mat");
                    if (!child || !mesh || !mat || child.GetComponent<MeshFilter>().sharedMesh != mesh ||
                        child.GetComponent<MeshRenderer>().sharedMaterial != mat)
                        throw new InvalidOperationException("Supply workshop visual reference missing: Rust under paint.");
                }
                {
                    var child = workshop.transform.Find("School paper and chalk");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Sets + "SupplyWorkshopArt/CurvedTinLabels.asset");
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Floors/ChildhoodII/RoomSurfaces/School paper and chalk.mat");
                    if (!child || !mesh || !mat || child.GetComponent<MeshFilter>().sharedMesh != mesh ||
                        child.GetComponent<MeshRenderer>().sharedMaterial != mat)
                        throw new InvalidOperationException("Supply workshop visual reference missing: School paper and chalk.");
                }
                Props["Supply workshop"] = workshop;
            }
            MakeFittedNativeTableau("Clockmaker bench", "ClockmakerBench");
            MakeFittedNativeTableau("Mirror repair stall", "MirrorRepairStall");
            MakeFittedNativeTableau("Reel shelves", "ReelShelves");
            // The six original contact sheets are already baked. Keep their mesh, UVs,
            // transforms and material intact; only the two physical frame meshes changed.
            RegisterDryingNegatives();

            void RegisterDryingNegatives()
            {
                const string name = "Drying negatives";
                const string art = Sets + "DryingNegativesArt/";
                var rack = AssetDatabase.LoadAssetAtPath<GameObject>(Sets + name + ".prefab");
                if (rack == null)
                    throw new InvalidOperationException("Missing authored Drying negatives prefab");

                Require("Cold cast iron", art + "WireClips.asset", Metal);
                Require("Washed ash veneer", art + "AshFrame.asset", Wood);
                Require("Silver nitrate contact sheet", Sets + name + "-Silver nitrate contact sheet.asset", Wrap);
                Props[name] = rack;

                void Require(string childName, string meshPath, Material material)
                {
                    var child = rack.transform.Find(childName);
                    var filter = child != null ? child.GetComponent<MeshFilter>() : null;
                    var render = child != null ? child.GetComponent<MeshRenderer>() : null;
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (mesh == null || material == null || filter == null || render == null ||
                        filter.sharedMesh != mesh || render.sharedMaterials.Length != 1 ||
                        render.sharedMaterial != material)
                        throw new InvalidOperationException("Missing or altered Drying negatives visual: " + childName);
                }
            }

            MakeFittedNativeTableau("Pressing boards", "PressingBoards");
            MakeCollapsedBooth();
            MakeRibbonCrate();

            // These editable prefabs contain the authored meshes, floor stain and fitted wiring.
            // Rebuilding a room must not replace them with generated placeholder geometry.
            foreach (string name in new[]
            {
                "Rail and keys", "School wall pieces", "Spool railway", "Loose cabinet fronts",
                "Open plumbing", "Folded floorcloth", "Letter remnants", "Torn insulation",
                "Water path", "Signal bundle"
            })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Sets + name + ".prefab");
                if (!prefab || !prefab.GetComponentInChildren<MeshFilter>(true))
                    throw new InvalidOperationException("Missing authored tableau: " + name);
                Props[name] = prefab;
            }
        }

        private static void BakeRoom(string path, Recipe recipe)
        {
            if (!path.StartsWith(Root + "Rooms/", StringComparison.Ordinal))
                throw new InvalidOperationException("Only authored second-floor prefabs may receive this pass.");
            var room=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old=room.transform.Find(GroupName);
                if (old!=null) Object.DestroyImmediate(old.gameObject);
                var set = new GameObject(GroupName).transform;
                set.SetParent(room.transform,false);
                foreach(var placement in recipe.Placements)
                {
                    var prop=(GameObject)PrefabUtility.InstantiatePrefab(Props[placement.Name],set);
                    prop.transform.localPosition=placement.Position;
                    prop.transform.localRotation=Quaternion.Euler(0,placement.Yaw,0);
                    prop.transform.localScale=Vector3.one*placement.Scale;
                }
                var existing=room.GetComponentsInChildren<Light>(true).Count(l=>l.enabled && l.gameObject.activeSelf);
                if(existing<4)
                {
                    var light=new GameObject("Local reading light").AddComponent<Light>();
                    light.transform.SetParent(set,false);
                    light.transform.localPosition=recipe.Focus;light.type=LightType.Point;
                    light.intensity=2.2f;light.range=5.1f;light.color=recipe.Light;
                    light.shadows=LightShadows.None;
                }
                if (path == Root + "Rooms/ch2-landing.prefab")
                    ApplyLandingStairs(room);
                if (path == Root + "Rooms/ch2-landing.prefab" || path == Root + "Rooms/ch2-sideways-kitchen.prefab")
                    ApplyPaintedSupplyPipes(room);
                if (path == Root + "Rooms/ch2-nursery-after.prefab")
                    ApplyNurserySplitToyBlocks(room);
                ApplyFrayedRunnerReuse(room, path);
                PrefabUtility.SaveAsPrefabAsset(room,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(room);}
        }

        // Preserve the eight existing decorative toy locations, transforms and lack of
        // colliders. Each adapted native mesh contains the grounded version of a real
        // existing rounded wooden letter block from the first floor.
        // Preserve the seven original walkable floor-cloth transforms and collision policy.
        // Each mesh reuses the approved first-floor hem, fabric UV and existing texture maps.
        internal static void ApplyFrayedRunnerReuse(GameObject room, string path)
        {
            const string modelRoot = "Assets/_Game/Art/Environment/ChildhoodII/FrayedRunnerReuse/";
            if (!path.StartsWith(Root, StringComparison.Ordinal)) return;
            (string mesh, string material) = path.Substring(Root.Length) switch
            {
                "Rooms/ch2-crooked-gallery.prefab" => ("FrayedRunnerLong", "FP_CH2_EntryRunner_BlueGray"),
                "Rooms/ch2-landing.prefab" => ("FrayedRunnerLong", "FP_CH2_EntryRunner_SageGreen"),
                "Rooms/ch2-linen-canyon.prefab" => ("FrayedRunnerLong", "FP_CH2_EntryRunner_BlueGray"),
                "Rooms/ch2-empty-stage.prefab" => ("FrayedRugHorizontal", "FP_CH2_LivingRoomRug_BlueGray"),
                "Rooms/ch2-nursery-after.prefab" => ("FrayedRugHorizontal", "FP_CH2_LivingRoomRug_BlueGray"),
                "Rooms/ch2-nursery-stage.prefab" => ("FrayedRugHorizontal", "FP_CH2_LivingRoomRug_SageGreen"),
                "Rooms/ch2-unclaimed-gifts.prefab" => ("FrayedRugHorizontal", "FP_CH2_LivingRoomRug_SageGreen"),
                _ => (null, null)
            };
            if (mesh == null) return;
            var parts = room.GetComponentsInChildren<MeshFilter>(true)
                .Where(x => x.gameObject.name == "Frayed runner").ToArray();
            var model = AssetDatabase.LoadAssetAtPath<Mesh>(modelRoot + mesh + "Native.asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(modelRoot + material + ".mat");
            if (parts.Length != 1 || model == null || model.subMeshCount != 1 || mat == null ||
                parts[0].GetComponent<MeshRenderer>() == null || parts[0].GetComponent<Collider>() != null)
                throw new InvalidOperationException("Bake approved runner mesh and material first: " + path);
            parts[0].sharedMesh = model;
            parts[0].GetComponent<MeshRenderer>().sharedMaterial = mat;
            ChildhoodIIFinalSurfaceAuthor.HideObsoleteFringe(room);
        }

        internal static void ApplyNurserySplitToyBlocks(GameObject room)
        {
            const string modelRoot = "Assets/_Game/Art/Environment/ChildhoodII/NurserySplitToyBlocks/";
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks/FPR_WoodBuildingBlocks.mat");
            var parts = room.GetComponentsInChildren<MeshFilter>(true)
                .Where(x => x.gameObject.name == "Split toy block").ToArray();
            Vector3[] positions = {
                new Vector3(2.95f, 0.13f, 2.1f),
                new Vector3(3.72f, 0.165f, 2.48f),
                new Vector3(4.52f, 0.2f, 1.97f),
                new Vector3(5.34f, 0.13f, 2.43f),
                new Vector3(4.54f, 0.165f, 2.57f),
                new Vector3(5.25f, 0.2f, 3.04f),
                new Vector3(-3.47f, 0.13f, 1.59f),
                new Vector3(-3.92f, 0.165f, 1.63f)
            };
            if (material == null || parts.Length != positions.Length)
                throw new InvalidOperationException("Original nursery wooden block placement changed.");
            for (int i = 0; i < positions.Length; ++i)
            {
                var part = parts.SingleOrDefault(x =>
                    (x.transform.localPosition - positions[i]).sqrMagnitude < 0.000001f);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                    modelRoot + "SplitToyBlock_" + i.ToString("D2") + "Native.asset");
                var renderer = part != null ? part.GetComponent<MeshRenderer>() : null;
                if (part == null || mesh == null || mesh.subMeshCount != 1 || renderer == null ||
                    part.GetComponent<Collider>() != null)
                    throw new InvalidOperationException("Bake approved native wooden toy block first: " + i);
                part.sharedMesh = mesh;
                renderer.sharedMaterial = material;
            }
        }

        // Preserve the original wall pipe positions, rotations and scales, especially the
        // negative-X return; install only the three imported native mesh archetypes.
        internal static void ApplyPaintedSupplyPipes(GameObject room)
        {
            const string modelRoot = "Assets/_Game/Art/Environment/ChildhoodII/PaintedSupplyPipeSystem/";
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Resources/ChildhoodIServiceRiser/FPR_ChildhoodIServiceRiser.mat");
            if (material == null)
                throw new InvalidOperationException("The existing approved service-riser material is missing.");
            Apply("Painted supply pipe", "PaintedSupplyPipe", 3);
            Apply("Old pipe collar", "OldPipeCollar", 3);
            Apply("Low pipe return", "LowPipeReturn", 1);
            void Apply(string originalName, string meshName, int count)
            {
                var parts = room.GetComponentsInChildren<MeshFilter>(true)
                    .Where(x => x.gameObject.name == originalName).ToArray();
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(modelRoot + meshName + "Native.asset");
                if (parts.Length != count || mesh == null || mesh.subMeshCount != 1)
                    throw new InvalidOperationException("Bake approved native supply-pipe mesh first: " + meshName);
                foreach (var part in parts)
                {
                    if (part.GetComponent<Collider>() != null ||
                        (originalName == "Low pipe return" && part.transform.localScale.x >= 0f))
                        throw new InvalidOperationException("Original decorative supply-pipe placement changed.");
                    var renderer = part.GetComponent<MeshRenderer>();
                    if (renderer == null)
                        throw new InvalidOperationException("Original supply-pipe renderer missing.");
                    part.sharedMesh = mesh;
                    renderer.sharedMaterial = material;
                }
            }
        }

        // Preserve the original room object hierarchy, transforms and collision geometry.
        internal static void ApplyLandingStairs(GameObject room)
        {
            const string modelRoot = "Assets/_Game/Art/Environment/ChildhoodII/LandingStairs/";
            Apply("Compressed landing tread", "LandingTread_", 6, true);
            Apply("Bent stair baluster", "LandingBaluster_", 4, false);
            Apply("Handrail out of line", "LandingHandrail", 1, false);

            void Apply(string originalName, string filePrefix, int count, bool solid)
            {
                var parts = room.GetComponentsInChildren<MeshFilter>(true)
                    .Where(x => x.gameObject.name == originalName)
                    .OrderBy(x => x.transform.localPosition.x).ToArray();
                if (parts.Length != count)
                    throw new InvalidOperationException("Unexpected original landing structure: " + originalName);
                for (int i = 0; i < count; ++i)
                {
                    var part = parts[i];
                    var collider = part.GetComponent<BoxCollider>();
                    if (solid && (collider == null || collider.center != Vector3.zero ||
                        collider.size != Vector3.one || !collider.enabled))
                        throw new InvalidOperationException("Original landing tread collider changed.");
                    if (!solid && collider != null)
                        throw new InvalidOperationException("Original decorative landing rail acquired a collider.");
                    string name = count == 1 ? filePrefix : filePrefix + i.ToString("D2");
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(modelRoot + name + "Native.asset");
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelRoot + name + ".fbx");
                    var source = model != null ? model.GetComponentInChildren<MeshRenderer>(true) : null;
                    var renderer = part.GetComponent<MeshRenderer>();
                    if (mesh == null || source == null || renderer == null ||
                        source.sharedMaterials.Length != mesh.subMeshCount)
                        throw new InvalidOperationException("Bake approved native landing mesh first: " + name);
                    part.sharedMesh = mesh;
                    renderer.sharedMaterials = source.sharedMaterials;
                }
            }
        }

        // Use the approved sculpt rather than letting a later Bake regenerate the old rack.
        // Keep the exact existing name and footprint; these meshes are visual only.
        private static void MakeCollapsedBooth()
        {
            const string name = "Collapsed puppet booth";
            const string art = Sets + "CollapsedBoothArt/";
            const string approvedMaterial = "Assets/_Game/Resources/ChildhoodIFurniture/PuppetBooth/FPR_PuppetBooth.mat";
            var obj = new GameObject(name);
            try
            {
                Install("Wood and curtains", art + "WoodAndCurtains.asset", approvedMaterial);
                Install("Printed cloth backdrop", art + "Backdrop.asset", art + "FPR_CollapsedBooth_Backdrop.mat");
                AddFootprint(obj, name);
                Props[name] = PrefabUtility.SaveAsPrefabAsset(obj, Sets + name + ".prefab");
            }
            finally { Object.DestroyImmediate(obj); }

            void Install(string childName, string meshPath, string materialPath)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (mesh == null || material == null)
                    throw new InvalidOperationException("Missing approved collapsed puppet booth art: " + childName);
                var visual = new GameObject(childName);
                visual.transform.SetParent(obj.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                var render = visual.AddComponent<MeshRenderer>();
                render.sharedMaterial = material;
                render.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // This legacy tableau is decorative. Preserve the existing no-collider contract.
        private static void MakeLaundryFrame()
        {
            const string name = "Laundry frame";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Environment/ChildhoodII/LaundryFrame/LaundryFrame.fbx");
            if (asset == null) throw new InvalidOperationException("Missing authored Laundry frame FBX");
            var obj = new GameObject(name);
            try
            {
                var source = asset.GetComponentInChildren<MeshFilter>(true);
                var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
                if (source == null || renderer == null || source.sharedMesh == null)
                    throw new InvalidOperationException("Laundry frame must contain one authored mesh");
                var visual = new GameObject("LaundryFrame");
                visual.transform.SetParent(obj.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Environment/ChildhoodII/LaundryFrame/LaundryFrameNative.asset") ?? throw new InvalidOperationException("Bake LaundryFrame native mesh first.");
                visual.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Props[name] = PrefabUtility.SaveAsPrefabAsset(obj, Sets+name+".prefab");
            }
            finally { Object.DestroyImmediate(obj); }
        }

        // This gift tableau is purely decorative, as in the original room recipes.
        private static void MakeRibbonCrate()
        {
            const string name = "Ribbon crate";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Environment/ChildhoodII/RibbonCrate/RibbonCrate.fbx");
            if (asset == null) throw new InvalidOperationException("Missing authored Ribbon crate FBX");
            var obj = new GameObject(name);
            try
            {
                var source = asset.GetComponentInChildren<MeshFilter>(true);
                var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
                if (source == null || renderer == null || source.sharedMesh == null)
                    throw new InvalidOperationException("Ribbon crate must contain one authored mesh");
                var visual = new GameObject("RibbonCrate");
                visual.transform.SetParent(obj.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                    "Assets/_Game/Art/Environment/ChildhoodII/RibbonCrate/RibbonCrateNative.asset")
                    ?? throw new InvalidOperationException("Bake RibbonCrate native mesh first.");
                visual.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Props[name] = PrefabUtility.SaveAsPrefabAsset(obj, Sets+name+".prefab");
            }
            finally { Object.DestroyImmediate(obj); }
        }

        // Preserve the established solid footprint; approved native FBX supplies only the visual.
        private static void MakeFittedNativeTableau(string name, string model)
        {
            string root = "Assets/_Game/Art/Environment/ChildhoodII/" + model + "/" + model;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(root + ".fbx");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(root + "Native.asset");
            string[] guids = model switch
            {
                "MirrorRepairStall" => new[]{"7c77aa42a9b0576d8515e9d2f9a68049","095baa6b43bc5f86b6db190603ce571d","2c1cf37ca6985696937f7f56306f46d2","803628d13a06505b8b7bf1573ddac10f","207a32d4bca85d38962cecaff048416a","446fd71e0710544daccfa8a83da22e05","4f6779e2b0eb5de88bae73a521fa76e1","d330456ce5ae5ceb9cfe8f49c5b5d11d","d9e51fa3eec65b72ac1d9656de1d67f3"},
                "ServiceShutters" => new[]{"ad0e6935daf5a06119f4d29cb5ea2968"},
                "ClockmakerBench" => new[]{"f7b9104a4200597faa8ee872f266514e","ec69b1bfd43b54c28f599d5c5f70c9a1","fe980c49549853099eb4dd25b7d210db","9d5a2fc4a2865103ae711c9316272ec2","73e750a466a954d29ed527d0152d638c","3a2f67268b6953158691197787429b27","5e5e399d83fd5df193f00577fad52f75","cb95b39f15625f59bdfcf1acefa51a47","203574d2b5b25ede824ffd536d59c44f","2af304c761ac535a85527f4e34d18a7a"},
                "ReelShelves" => new[]{"bc7eb5e680794f3b9d4c8cd614dcb2c8","02caa0aa86c55ad7a74581df892b4a6a","cd1d97c19a6a55218abe02e9806195c9","21540185d3ed58739239215ec5040b02","c55d031fdd7d55ce980934e1296f5d6e","36498be951645c53b3e362730c3291ba"},
                "PressingBoards" => new[]{"d05a3279db255998b68a8de20e141a92","03085b4eff345e97b65871b8c94a55b8","20440076e5725b26948456837b2a25b3","f4a1a19a547555c4932e2e959501f7fe","c87001a6a58b520cafd86c2d5eb4c2b4","df8bba88308b534db77a0a7c3363bdcd","37a2ccd9b36853999ce7eac6c96cc992"},
                _ => throw new InvalidOperationException("Unknown approved native tableau: " + model)
            };
            var mapped = guids.Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            var source = asset != null ? asset.GetComponentInChildren<MeshRenderer>(true) : null;
            if (!mesh || !source || mapped.Length != mesh.subMeshCount || mapped.Any(m => !m))
                throw new InvalidOperationException("Bake approved " + name + " mesh/materials first.");
            var obj = new GameObject(name);
            try
            {
                var visual = new GameObject(model);
                visual.transform.SetParent(obj.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                visual.AddComponent<MeshRenderer>().sharedMaterials = mapped;
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                AddFootprint(obj, name);
                Props[name] = PrefabUtility.SaveAsPrefabAsset(obj, Sets+name+".prefab");
            }
            finally { Object.DestroyImmediate(obj); }
        }

        // Preserve the established solid footprint; authored FBX supplies only the visual.
        private static void MakeRepairCart()
        {
            const string name = "Repair cart";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Environment/ChildhoodII/RepairCart/RepairCart.fbx");
            if (asset == null) throw new InvalidOperationException("Missing authored Repair cart FBX");
            var obj = new GameObject(name);
            try
            {
                var source = asset.GetComponentInChildren<MeshFilter>(true);
                var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
                if (source == null || renderer == null || source.sharedMesh == null)
                    throw new InvalidOperationException("Repair cart must contain one authored mesh");
                var visual = new GameObject("RepairCart");
                visual.transform.SetParent(obj.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Environment/ChildhoodII/RepairCart/RepairCartNative.asset") ?? throw new InvalidOperationException("Bake RepairCart native mesh first.");
                visual.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                visual.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                AddFootprint(obj, name);
                Props[name] = PrefabUtility.SaveAsPrefabAsset(obj, Sets+name+".prefab");
            }
            finally { Object.DestroyImmediate(obj); }
        }

        private static void AddFootprint(GameObject obj,string name)
        {
            // Reserve contact only for bulky furniture. Small paper, cables and cloth stay walkable.
            Vector2 size=name switch {
                "Repair cart" => new(1.40f,.48f), "Supply workshop" => new(1.76f,.60f),
                "Clockmaker bench" => new(1.82f,.47f), "Mirror repair stall" => new(1.52f,.54f),
                "Reel shelves" => new(1.44f,.42f), "Pressing boards" => new(1.25f,.54f),
                "Collapsed puppet booth" => new(1.57f,.60f), "Service shutters" => new(2.62f,.34f),
                _ => Vector2.zero
            };
            if(size==Vector2.zero)return;
            obj.layer=LayerMask.NameToLayer("EnvironmentSolid");
            var collider=obj.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,.35f,0);collider.size=new Vector3(size.x,.70f,size.y);
        }

        private static Material Mat(string path)
        {
            if (!Surfaces.TryGetValue(path,out var material))
            {
                material=AssetDatabase.LoadAssetAtPath<Material>(Root+path+".mat");
                if(material==null)throw new InvalidOperationException(path+" missing");
                Surfaces[path]=material;
            }
            return material;
        }
    }
}
