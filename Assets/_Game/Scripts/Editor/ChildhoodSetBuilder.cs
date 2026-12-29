using System;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodSetBuilder
    {
        private const string Root = "Assets/_Game/Art/Environment/ChildhoodRooms/";
        private static Material finish;

        [MenuItem("Family Portrait/Детство/Собрать интерьеры первого этажа")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Root.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Game/Art/Environment","ChildhoodRooms");
            var look = ApartmentLookBuilder.Library();
            finish = Timber();
            var curtains = Window("Port velvet", Wine);
            var blue = Window("Teal velvet", Teal);
            var shelf = Cabinet("High library", false);
            var toys = Cabinet("Doll street", true);
            var conduit = Wiring();
            var photos = Clothesline("Contact prints", false);
            var stars = Clothesline("Faded bunting", true);
            var leads = Cable();
            var chair = Set("Reading chair", .984f, 1.09f, .89f, g =>
                g.Put("DeepArmchair", scale: 1.17f));
            var tea = Set("Cold tea", 1.33f, .53f, .65f, g =>
            {
                float top = g.Put("GlassCoffeeTable", scale: 1.14f);
                g.Put("NewspaperSheets", -.19f, .02f, top, -11);
                g.Put("EnamelMug", .41f, .07f, top, 37, 1.12f);
                g.Put("Eyeglasses", .24f, -.15f, top, 16);
            });
            var desk = Set("Last page", 1.39f, .85f, .65f, g =>
            {
                float top = g.Put("WritingDesk");
                g.Put("AngleDeskLamp", -.47f, .12f, top, -21);
                g.Put("OpenDiary", .018f, -.09f, top, 11, 1.14f);
                g.Put("KenneySchoolbooks", .43f, .08f, top, -8);
                g.Lamp(-.36f, top+.354f, -.067f, .93f);
            });
            var bench = Set("Left at the door", 1.26f, .63f, .54f, g =>
            {
                float top = g.Put("ShoeBench", scale: 1.25f);
                g.Put("Satchel", -.29f, .018f, top, -12, 1.22f);
                g.Put("AddressBook", .31f, -.05f, top, -21);
                g.Put("NewspaperSheets", .11f, -.33f, .011f, -23, .79f);
            });
            var linen = Set("Laundry day", 1.15f, .78f, .63f, g =>
            {
                g.Put("LaundryHamper", -.265f, 0, 0, 2, 1.25f);
                float top = g.Put("StepStool", .312f, .01f, 0, -8, 1.1f);
                g.Put("FoldedBlankets", .295f, .02f, top, -16, 1.06f);
            });
            var chest = Set("Forgotten play", 1.12f, .7f, .69f, g =>
            {
                float top = g.Put("ToyTrunk", scale: 1.26f);
                g.Put("WoodBuildingBlocks", .25f, -.111f, top, 3, 1.05f);
                g.Put("SockRabbit", -.284f, .06f, top, -24);
            });
            var play = Set("Toy orchestra", 1.03f, .69f, .5f, g =>
            {
                float top = g.Put("ShoeBench");
                g.Put("ToyPiano", .181f, -.025f, top, -7, 1.17f);
                g.Put("TinToyRobot", -.278f, .023f, top, 18);
                g.Put("ToyDrum", -.27f, -.32f, .009f, 3);
            });
            var supper = Set("Uncleared supper", 1.04f, .71f, 1.04f, g =>
            {
                float top = g.Put("KitchenRoundTable", scale: .88f);
                g.Put("EnamelKettle", -.175f, .086f, top, -29);
                g.Put("EnamelMug", .24f, -.123f, top, 18);
                g.Put("EnamelMug", -.09f, -.29f, top, -63);
                g.Put("FlowerJar", .191f, .245f, top, 5);
            });
            var carton = Set("Packed away", 1.23f, .82f, .64f, g =>
            {
                float top = g.Put("KenneyClosedBox", .317f, 0, 0, 0, 1.94f);
                g.Put("KenneySchoolbooks", .292f, .02f, top, -11, 1.16f);
                g.Put("KenneyOpenBox", -.305f, -.052f, 0, -9, 1.15f);
            });
            var archive = Set("Contact sheets", 1.24f, .97f, .57f, g =>
            {
                float top = g.Put("DrawerChest");
                g.Put("FamilyAlbum", -.25f, -.024f, top, -16, 1.28f);
                g.Put("FilmCamera", .39f, -.042f, top, 23, 1.25f);
                g.Put("NewspaperSheets", .047f, -.465f, .012f, 31, .87f);
            });
            var record = Set("Side B", 1.22f, .83f, .55f, g =>
            {
                float top = g.Put("TelevisionStand", -.18f);
                g.Put("TapeBoombox", -.18f, .03f, top, -6);
                g.Put("StereoSpeaker", .435f, -.03f, 0, 6);
                g.Put("RecordSleeve", -.146f, -.413f, .009f, 29);
            });
            var screen = Set("Off the air", 1.04f, 1.14f, .64f, g =>
            {
                float top = g.Put("TelevisionStand", scale: 1.22f);
                g.Put("DesktopMonitor", 0, .047f, top, 3, .94f);
                g.Put("PowerStrip", -.53f, -.354f, .011f, 66);
            });
            var bedside = Set("Wakeful hours", .79f, .9f, .71f, g =>
            {
                float top = g.Put("BedsideCabinet", scale: 1.34f);
                g.Put("AngleDeskLamp", -.173f, .134f, top, -39);
                g.Put("AddressBook", .168f, -.136f, top, 21, 1.21f);
                g.Lamp(-.087f, top+.369f, -.069f, .88f);
            });
            var ruby = Carpet("Pomegranate",0);
            var peacock = Carpet("Peacock",1);
            var circus = Carpet("Carousel",2);
            var flax = Carpet("Threadbare",3);
            var entry = Sill();
            var kit = AssetDatabase.LoadAssetAtPath<ChildhoodInterior>(Root+"Apartment.asset");
            if (!kit)
            {
                kit = ScriptableObject.CreateInstance<ChildhoodInterior>();
                AssetDatabase.CreateAsset(kit,Root+"Apartment.asset");
            }
            kit.threshold = entry;
            kit.windowBackdrop = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Environment/IntroNight/Night street.png");
            ChildhoodInterior.Furnishing At(GameObject prefab, float x, float z, float yaw) =>
                new() { prefab = prefab, position = new Vector2(x, z), yaw = yaw };
            ChildhoodInterior.Arrangement Plan(string id,GameObject left,GameObject right,GameObject line,
                GameObject rug,float width,float depth,float tilt,float x,float z,
                params ChildhoodInterior.Furnishing[] furniture) =>
                new() { room=id,left=left,right=right,hanging=line,textile=rug,carpetSize=new(width,depth),
                    angle=tilt,carpetOffset=new Vector2(x,z), furniture=furniture };
            kit.rooms = new[]
            {
                Plan("living-after",curtains,shelf,null,ruby,6.6f,4.62f,-6,-.63f,.31f,
                    At(chair,-1.58f,1.26f,-24), At(tea,1.74f,-1.06f,11)),
                Plan("living-set",null,curtains,photos,null,0,0,0,0,0,
                    At(supper,1.61f,1.17f,-12), At(chair,-1.73f,-1.11f,-118)),
                Plan("hall-clock",null,null,null,flax,8.52f,1.83f,-1,.21f,-.35f,
                    At(bench,-2.16f,1.26f,-8)),
                Plan("hall-shoes",null,shelf,null,null,0,0,0,0,0,
                    At(linen,-1.71f,-1.01f,12)),
                Plan("playroom-truck",blue,toys,stars,circus,4.93f,3.98f,-9,.82f,.085f,
                    At(chest,1.83f,1.15f,13), At(play,-1.49f,-1.06f,-17)),
                Plan("playroom-rabbit",toys,null,stars,null,0,0,0,0,0,
                    At(chair,-1.55f,1.22f,-18), At(chest,1.79f,-1.126f,8)),
                Plan("toys-corner",null,toys,null,null,0,0,0,0,0,At(play,1.74f,-1.14f,23)),
                Plan("sonya-stacks",shelf,null,null,peacock,4.42f,3.24f,6,-.92f,1,
                    At(desk,-1.84f,1.18f,-8), At(chair,1.61f,-1.16f,34)),
                Plan("sonya-window",blue,null,null,null,0,0,0,0,0,
                    At(bedside,1.7f,1.25f,16), At(linen,-1.76f,-1.04f,-12)),
                Plan("storage-stacks",shelf,null,null,null,0,0,0,0,0,
                    At(carton,-1.97f,-1.02f,-8), At(linen,1.89f,1.18f,9)),
                Plan("storage-paper",null,shelf,null,null,0,0,0,0,0,
                    At(archive,1.64f,1.19f,9), At(carton,-1.63f,-1.2f,-11)),
                Plan("wardrobes",null,null,null,null,0,0,0,0,0,At(linen,1.65f,-1.01f,11)),
                Plan("televisions-single",conduit,null,leads,null,0,0,0,0,0,At(record,1.88f,1.05f,14)),
                Plan("televisions-twins",null,conduit,leads,null,0,0,0,0,0,
                    At(screen,1.76f,1.27f,17), At(record,-1.69f,-1.04f,-23)),
                Plan("photographs-wall",null,null,photos,null,0,0,0,0,0,At(archive,-1.88f,1.03f,-9)),
                Plan("exchange",shelf,null,null,flax,7.44f,2.14f,1,.21f,.54f),
                Plan("gift-room",toys,null,stars,circus,4.35f,3.82f,-5,.24f,0),
                Plan("keepsake-room",shelf,blue,null,peacock,5.1f,3.84f,1,0,0),
                Plan("challenge-rehearsal",curtains,curtains,null,ruby,6.94f,4.5f,1,0,.24f),
                Plan("curse-faded-mirror",null,blue,null,null,0,0,0,0,0),
                Plan("lost-corner",conduit,null,null,null,0,0,0,0,0),
                Plan("photo-event",null,curtains,photos,null,0,0,0,0,0)
            };

            look.interior=kit;
            EditorUtility.SetDirty(kit);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
        }

        private static GameObject Save(string name, Geometry geometry, Material surface=null, bool solid=false)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+name+".asset");
            if (!mesh)
            {
                mesh=new Mesh();
                AssetDatabase.CreateAsset(mesh,Root+name+".asset");
            }
            geometry.Write(mesh,name);
            EditorUtility.SetDirty(mesh);
            var item = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            try
            {
                item.GetComponent<MeshFilter>().sharedMesh=mesh;
                item.GetComponent<MeshRenderer>().sharedMaterial=surface ? surface : finish;
                if (solid)
                {
                    item.layer=LayerMask.NameToLayer("EnvironmentSolid");
                    var box=item.AddComponent<BoxCollider>();
                    box.center=new Vector3(0,.565f,0);
                    box.size=new Vector3(1.39f,1.13f,.87f);
                }
                else item.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return PrefabUtility.SaveAsPrefabAsset(item,Root+name+".prefab");
            }
            finally { Object.DestroyImmediate(item); }
        }
    }
}
