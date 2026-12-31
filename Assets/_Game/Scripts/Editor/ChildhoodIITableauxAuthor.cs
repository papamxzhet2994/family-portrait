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
        private static Mesh chip;
        private static Material Wood => Mat("RoomSurfaces/Washed ash veneer");
        private static Material Metal => Mat("Materials/Cold cast iron");
        private static Material Rust => Mat("Materials/Rust under paint");
        private static Material Paper => Mat("RoomSurfaces/School paper and chalk");
        private static Material Fabric => Mat("RoomSurfaces/Threadbare green fabric");
        private static Material Enamel => Mat("RoomSurfaces/Chipped enamel");
        private static Material Glass => Mat("Materials/Window silver");
        private static Material Soot => Mat("Materials/Tarnished black");
        private static Material Wrap => Mat("SetDressing/Silver nitrate contact sheet");

        [MenuItem("Family Portrait/CHILDHOOD II/Bake environmental tableaux")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Sets.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Tableaux");
            chip = ChippedPrism();
            BakeProps();
            var active = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var authored = Plan();
            if (active == null || !active.Templates.Select(t => t.Identifier).ToHashSet().SetEquals(authored.Keys))
                throw new InvalidOperationException("The authored dressing pass must account for every active second-floor room.");
            foreach (var template in active.Templates)
                BakeRoom(AssetDatabase.GetAssetPath(template.Environment), authored[template.Identifier]);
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
                    P("Service shutters",-3.15f,4.9f,0,1.02f),P("Rail and keys",4.25f,2.8f,0,.93f),
                    P("Water path",2.84f,-1.7f,138,1.36f),P("Torn insulation",-5.2f,-1.95f,15f,1.07f)),
                ["ch2-crooked-gallery"]=R(evening,3.4f,3.3f,
                    P("Pressing boards",4.5f,4.1f,0,1.14f),P("Drying negatives",-3.45f,4.78f,0,.93f),
                    P("Folded floorcloth",3.32f,-2.16f,-28,1.27f),P("Torn insulation",-3.1f,-2.04f,73,.88f)),
                ["ch2-linen-canyon"]=R(worn,-3.25f,3.36f,
                    P("Laundry frame",-2.8f,4.55f,0,1.06f),P("Laundry frame",2.8f,-3.3f,0,.84f),
                    P("Folded floorcloth",-3.07f,-2.1f,53,1.19f),P("Loose cabinet fronts",3.8f,1.85f,-25f,.88f)),
                ["ch2-nursery-after"]=R(tungsten,3.9f,2.95f,
                    P("Collapsed puppet booth",3.15f,4.7f,0,.95f),P("Spool railway",-3.26f,-2.43f,-16,1.22f),
                    P("Folded floorcloth",3.25f,-2.15f,0,.99f),P("School wall pieces",-3.3f,5.05f,0,.82f)),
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
                    P("Drying negatives",3.38f,3.64f,7,1.24f),P("Pressing boards",-3.95f,3.17f,-8,.85f),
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
                    P("Laundry frame",4.3f,-3.05f,0,1.21f),P("School wall pieces",-2.85f,5.05f,0,.95f),
                    P("Ribbon crate",-5.6f,-1.9f,-10f,.97f),P("Letter remnants",4.2f,-2.1f,43f,.78f)),
                ["ch2-overgrown-frames"]=R(worn,-3.34f,3.04f,
                    P("Drying negatives",4.85f,3.1f,0,1.0f),P("Mirror repair stall",-3.9f,-2.8f,0,.76f),
                    P("Pressing boards",3.3f,-3.15f,0,.8f),P("Letter remnants",-3.45f,-1.6f,-53f,1.18f)),
                ["ch2-stretched-hall"]=R(tube,3.31f,3.35f,
                    P("Service shutters",3f,4.1f,0,.80f),P("Rail and keys",-4f,3f,0,1.1f),
                    P("Torn insulation",-3.09f,-2.07f,42,1.08f),P("Water path",2.95f,-1.82f,101,1.17f)),
                ["ch2-turning-table"]=R(worn,-3.1f,2.78f,
                    P("Loose cabinet fronts",-4.45f,4.65f,0,1.14f),P("Laundry frame",4.7f,-3.3f,0,.8f),
                    P("Pressing boards",3f,-3.15f,0,.81f),P("Folded floorcloth",-4.3f,1f,-29f,.94f)),
                ["ch2-drawing-wall"]=R(worn,3.11f,3.22f,
                    P("School wall pieces",4.5f,3.55f,0,1.19f),P("Letter remnants",-3.45f,1.5f,12f,1.38f),
                    P("Spool railway",-3.68f,-2.49f,17,1.03f),P("Folded floorcloth",4.75f,-2.65f,16f,.94f)),
                ["ch2-crooked-clockwall"]=R(evening,-3.35f,3.43f,
                    P("Clockmaker bench",-3.8f,3f,0,1.09f),P("Mirror repair stall",3.51f,3.63f,-9,.91f),
                    P("Letter remnants",-3.3f,-2.14f,76,.82f),P("Rail and keys",5.2f,-3f,0,.75f)),
                ["ch2-unwound-toyroom"]=R(tungsten,3.76f,3.17f,
                    P("Collapsed puppet booth",4.65f,4.65f,0,.81f),P("Spool railway",-3.35f,2.2f,0,1.4f),
                    P("Ribbon crate",-4.9f,-4.35f,-16f,.92f),P("Loose cabinet fronts",3.72f,-2.2f,-50,.74f)),
            };
        }

        private static void BakeProps()
        {
            MakeFittedNativeTableau("Service shutters", "ServiceShutters");
            Make("Open plumbing",p =>
            {
                for(int i=0;i<3;i++)
                {
                    float x=-.85f+i*.48f;
                    Tube(p,"Exposed supply line",i==1?Rust:Metal,.047f,new(x,.04f,.11f),new(x,.65f,.11f),
                        new(x+.27f,.85f,.10f),new(x+.35f,1.13f,.10f),new(x+.35f,1.42f,.02f));
                    for(int t=0;t<3;t++)
                        Part(p,"Pipe clamp",x,.30f+t*.18f,.12f,.13f,.064f,.14f,Enamel);
                }
                Tube(p,"Cut drain pipe",Metal,.076f,new(-1.19f,.17f,-.14f),new(-.13f,.22f,-.14f),
                    new(.26f,.18f,-.43f),new(.94f,.18f,-.45f));
            });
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
            Make("School wall pieces",p =>
            {
                Part(p,"Bent schoolboard",-0.02f,.24f,0f,1.93f,1.22f,.096f,Wood,-7);
                for(int i=0;i<7;i++)
                {
                    float x=-.82f+i*.269f; float y=.50f+i%3*.14f;
                    Part(p,"Paper pinned to bent board",x,y,-.066f,.32f,.47f+i%2*.15f,.031f,i%4==0?Wrap:Paper, i*9-29);
                    Tube(p,"Loose pin",Metal,.008f,new(x,y+.34f,-.09f),new(x+.035f,y+.41f,-.10f));
                }
                Part(p,"Low bowed ledge",.04f,.38f,-.15f,1.57f,.10f,.29f,Enamel,4);
            });
            Make("Rail and keys",p =>
            {
                Tube(p,"Incomplete rail",Metal,.031f,new(-.94f,.02f,.04f),new(-.90f,.83f,.02f),new(-.70f,.97f,.04f),
                    new(.64f,.98f,.03f),new(.86f,.86f,.02f),new(.83f,.51f,.02f));
                for(int i=0;i<5;i++)
                {
                    var x=-.55f+i*.27f;
                    Tube(p,"Wire hook",Rust,.013f,new(x,.96f,.03f),new(x,.91f,-.07f),new(x+.03f,.71f-i%2*.083f,-.095f),
                        new(x+.095f,.69f-i%2*.083f,-.092f));
                    Part(p,"Loose stamped tab",x+.027f,.59f-i%2*.083f,-.093f,.092f,.145f,.018f,Paper,5+i*10);
                }
                Part(p,"Shoe rack support",0,.023f,.12f,1.35f,.078f,.36f,Wood);
            });
            MakeRibbonCrate();
            Make("Loose cabinet fronts",p =>
            {
                for(int i=0;i<4;i++)
                {
                    float x=-.82f+i*.48f;
                    Part(p,"Half removed front",x,.01f+i%2*.019f,.027f*i,.51f,.079f,.67f+i%3*.12f,
                        i%2==0?Enamel:Wood,i*16-27);
                    Tube(p,"Bent drawer pull",Metal,.014f,new(x-.12f,.096f,-.05f),new(x+.025f,.15f,-.06f),
                        new(x+.13f,.10f,-.05f));
                }
            });
            Make("Spool railway",p =>
            {
                for(int i=0;i<8;i++)
                {
                    float x=-.98f+i*.27f,z=.35f*Mathf.Sin(i*.49f);
                    Part(p,"Bent wooden sleeper",x,.013f,z,.18f,.048f,.41f,Wood,i*7-10);
                    if (i%2==0) Part(p,"Split spool",x,.05f,z+.14f,.13f,.098f,.14f,Rust,i*15);
                }
                Tube(p,"Raised rail",Metal,.014f,new(-.99f,.058f,-.12f),new(-.63f,.065f,.07f),new(-.07f,.077f,.20f),new(.48f,.04f,.05f),new(.99f,.064f,-.09f));
                Tube(p,"Broken inner rail",Metal,.013f,new(-.97f,.065f,.19f),new(-.50f,.079f,.38f),new(.14f,.062f,.43f),new(.28f,.036f,.38f));
            });
            Make("Signal bundle",p =>
            {
                for (int i=0;i<3;i++)
                {
                    float ofs=i*.11f;
                    Tube(p,"Snaked antenna lead",i==1?Metal:Soot,.019f,new(-1.32f,.02f,-.39f+ofs),
                        new(-.79f,.033f,-.27f+ofs),new(-.52f,.018f,.12f+ofs),new(.03f,.034f,.24f+ofs),
                        new(.32f,.025f,-.12f+ofs),new(.77f,.024f,-.03f+ofs),new(1.21f,.025f,.40f+ofs));
                }
                Part(p,"Ceramic junction cover",-.51f,.02f,.11f,.32f,.083f,.28f,Enamel,12);
                Part(p,"Loose black terminal",1.17f,.021f,.43f,.23f,.075f,.15f,Metal,7);
            });
            Make("Torn insulation",p =>
            {
                for(int i=0;i<5;i++)
                    Part(p,"Twisted veneer offcut",-.57f+i*.27f,.013f,i%3*.16f,.21f+i%2*.16f,.022f,
                        .32f+i%3*.14f,i%2==0?Wood:Enamel,i*19-33);
            });
            Make("Folded floorcloth",p =>
            {
                Patch(p,"Uneven cloth outline",Fabric,new(0f,.020f,0f),
                    new(-.88f,-.48f),new(-.33f,-.58f),new(.62f,-.47f),new(.79f,-.31f),
                    new(.87f,.30f),new(.33f,.51f),new(-.55f,.49f),new(-.82f,.21f));
                for (int i=0;i<5;i++)
                    Part(p,"Bunched hem",-.68f+i*.28f,.018f,-.44f,.225f,.038f,.098f,Fabric,i*7-15);
            });
            Make("Letter remnants",p =>
            {
                for(int i=0;i<7;i++)
                {
                    float x=-.74f+i*.24f, z=.23f*Mathf.Sin(i*2.7f);
                    Part(p,"Loose contact card",x,.012f+i%2*.009f,z,.22f+i%3*.067f,.026f,.37f,
                        i%3==0?Wrap:Paper,i*24-18);
                }
            });
            Make("Water path",p =>
            {
                // Dark stain at ground height; it cannot be confused with a bright combat telegraph.
                Patch(p,"Old tide trace",Mat("Materials/Watermarked parquet"),new(0,.011f,0),
                    new(-1.19f,-.24f),new(-.61f,-.45f),new(.08f,-.32f),new(.69f,-.15f),
                    new(1.29f,.19f),new(.91f,.38f),new(.20f,.25f),new(-.68f,.13f));
                Tube(p,"Split edge of lifted floor",Soot,.011f,new(-1.19f,.022f,-.22f),new(-.60f,.020f,-.42f),
                    new(.12f,.023f,-.25f),new(.68f,.024f,-.15f),new(1.25f,.021f,.18f));
            });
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

        private static void Make(string name,Action<Transform> author)
        {
            var obj=new GameObject(name);
            try
            {
                author(obj.transform);
                Consolidate(obj.transform,name);
                AddFootprint(obj,name);
                Props[name]=PrefabUtility.SaveAsPrefabAsset(obj,Sets+name+".prefab");
            }
            finally{Object.DestroyImmediate(obj);}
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
        private static void Consolidate(Transform root,string name)
        {
            var sources=root.GetComponentsInChildren<MeshRenderer>().ToArray();
            foreach (var surfaces in sources.GroupBy(r=>r.sharedMaterial))
            {
                var material=surfaces.Key;
                string path=Sets+name+"-"+material.name+".asset";
                var mesh=new Mesh{name=name+" / "+material.name};
                mesh.CombineMeshes(surfaces.Select(r=>new CombineInstance {
                    mesh=r.GetComponent<MeshFilter>().sharedMesh,subMeshIndex=0,transform=root.worldToLocalMatrix*r.localToWorldMatrix
                }).ToArray(),true,true);
                // The shared parquet uses a tangent-space normal map. This one
                // consolidated mesh needs tangents just like the imported shell.
                if (material.name == "Watermarked parquet") mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(stored==null){AssetDatabase.CreateAsset(mesh,path);stored=mesh;}
                else { EditorUtility.CopySerialized(mesh,stored); Object.DestroyImmediate(mesh); }
                var obj=new GameObject(material.name);
                obj.transform.SetParent(root,false);
                obj.AddComponent<MeshFilter>().sharedMesh=stored;
                var render=obj.AddComponent<MeshRenderer>();render.sharedMaterial=material;
                render.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(var source in sources)
            {
                var mesh=source.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(source.gameObject);
                if(mesh!=null && !AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
            }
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

        private static void Rack(Transform p,float w,float h,float z,Material frame,Material board)
        {
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                Part(p,"Buckled upright",i*w*.42f,0,j*z*.39f,.075f,h,.080f,frame,i*j*13);
            Part(p,"Upper warped board",0,h*.85f,0,w,.079f,z,board,-3);
            Part(p,"Lower off-centre shelf",.032f,.16f,0,w*.89f,.073f,z*.93f,board,3);
        }
        private static void Part(Transform p,string name,float x,float y,float z,float sx,float sy,float sz,Material m,float yaw=0)
        {
            var go=Geometry(p,name,chip,m);
            go.localPosition=new(x,y,z);go.localScale=new(sx,sy,sz);go.localRotation=Quaternion.Euler(0,yaw,0);
        }
        private static Transform Geometry(Transform parent,string name,Mesh mesh,Material mat)
        {
            var o=new GameObject(name);o.transform.SetParent(parent,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return o.transform;
        }
        private static Mesh ChippedPrism()
        {
            string path=Sets+"Chipped joint profile.asset";
            var found=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(found!=null)return found;
            var loop=new Vector2[]{new(-.50f,-.39f),new(-.43f,-.50f),new(.42f,-.47f),new(.50f,-.33f),
                new(.48f,.38f),new(.34f,.49f),new(-.39f,.49f),new(-.48f,.32f)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            Vector3 Pt(int i,int h)
            {
                var pt=loop[i];float s=h==0?.93f:h==1?1f:.94f;
                return new(pt.x*s+h*.022f, h==0?0:h==1?.10f:1f+i%3*.023f,pt.y*s);
            }
            for(int h=0;h<2;h++) for(int i=0;i<8;i++)
            {
                int n=(i+1)%8,b=v.Count;
                v.AddRange(new[]{Pt(i,h),Pt(i,h+1),Pt(n,h+1),Pt(n,h)});
                uv.AddRange(new Vector2[]{new(0,0),new(0,1),new(1,1),new(1,0)});
                ix.AddRange(new[]{b,b+1,b+3,b+3,b+1,b+2});
            }
            for(int h=0;h<=2;h+=2)
            {
                var o=v.Count;v.Add(new(0,h==0?0f:1f,0));uv.Add(new(.5f,.5f));
                for(int i=0;i<8;i++){var pt=Pt(i,h);v.Add(pt);uv.Add(new(pt.x+.5f,pt.z+.5f));}
                for(int i=0;i<8;i++)
                {
                    int a=o+1+i,b=o+1+(i+1)%8;
                    ix.AddRange(h==0?new[]{o,a,b}:new[]{o,b,a});
                }
            }
            var mesh=MeshOf("Chipped joint profile",v,uv,ix);
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        private static void Tube(Transform p,string name,Material mat,float radius,params Vector3[] line)
        {
            const int N=7;
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int i=0;i<line.Length;i++)
            {
                var forward=(line[Math.Min(i+1,line.Length-1)]-line[Math.Max(i-1,0)]).normalized;
                var tangent=Vector3.ProjectOnPlane(Mathf.Abs(forward.y)>.9f?Vector3.right:Vector3.up,forward).normalized;
                var cross=Vector3.Cross(forward,tangent).normalized;
                for(int s=0;s<=N;s++)
                {
                    float theta=s*Mathf.PI*2/N;
                    v.Add(line[i]+radius*(Mathf.Cos(theta)*tangent+Mathf.Sin(theta)*cross));
                    uv.Add(new((float)s/N,(float)i/(line.Length-1)));
                    if(i==0 || s==0)continue;
                    int d=v.Count-1,b=d-(N+1),a=b-1,c=d-1;
                    ix.AddRange(new[]{a,b,c,b,d,c});
                }
            }
            Geometry(p,name,MeshOf(name,v,uv,ix),mat);
        }
        private static void Cloth(Transform p,string name,Vector3 start,float width,float height,Material mat,float yaw)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            const int w=7,h=4;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=(float)x/(w-1),k=(float)y/(h-1);
                v.Add(new((u-.48f)*width-.06f*k,-height*k+.06f*k*Mathf.Sin(10*u),.065f*Mathf.Cos(13*u+.8f*k)*k));
                uv.Add(new(u,1-k));
                if(x==0||y==0)continue;
                int d=v.Count-1,c=d-1,b=d-w,a=b-1;
                ix.AddRange(new[]{a,b,c,b,d,c});
            }
            // Separate normals for the two faces, so old cloth still picks up the room light.
            int front=v.Count;
            var backVertices=v.ToArray();var backUv=uv.ToArray();var faces=ix.ToArray();
            v.AddRange(backVertices);uv.AddRange(backUv);
            for (int i=0;i<faces.Length;i+=3)
                ix.AddRange(new[]{front+faces[i+2],front+faces[i+1],front+faces[i]});
            var o=Geometry(p,name,MeshOf(name,v,uv,ix),mat);
            o.SetLocalPositionAndRotation(start,Quaternion.Euler(0,yaw,0));
        }
        private static void Patch(Transform p,string name,Material material,Vector3 at,params Vector2[] edge)
        {
            var v=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{new(.5f,.5f)};var ix=new List<int>();
            for(int i=0;i<edge.Length;i++)
            {
                var e=edge[i]; v.Add(new(e.x,.004f*(i%3),e.y));uv.Add(new(.5f+e.x*.36f,.5f+e.y*.72f));
                ix.AddRange(new[]{0, (i+1)%edge.Length+1,i+1});
            }
            Geometry(p,name,MeshOf(name,v,uv,ix),material).localPosition=at;
        }
        private static Mesh MeshOf(string name,List<Vector3> coords,List<Vector2> uv,List<int> faces)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(coords);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}