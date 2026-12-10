using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;

namespace FamilyPortrait.Editor
{
    internal sealed class CinematicApartment
    {
        private const string OpeningClockAssets =
            InitialPrototypeBuilder.Root + "/Art/Environment/OpeningWallClock/OpeningWallClock";
        private readonly PrototypeArt art;
        private readonly ApartmentSet apartment;

        public Transform Dining { get; private set; }
        public Transform Hall { get; private set; }
        public Transform Bedroom { get; private set; }
        public Transform Door { get; private set; }
        public Transform DoorHandle { get; private set; }
        public Transform PosterWall { get; private set; }
        public Transform DeskComputer { get; private set; }
        public Transform ChildhoodWall { get; private set; }
        public Transform ChildhoodDesk { get; private set; }
        public Transform ChildhoodObjects { get; private set; }
        public Transform Cast { get; private set; }
        public Light BedroomLamp { get; private set; }
        public Light WindowLight { get; private set; }
        public FamilyActor Mother { get; private set; }
        public FamilyActor Father { get; private set; }
        public FamilyActor Aunt { get; private set; }
        public FamilyActor Uncle { get; private set; }

        public CinematicApartment(PrototypeArt art, ApartmentSet apartment)
        {
            this.art = art;
            this.apartment = apartment;
        }

        public CinematicApartment Build()
        {
            Dining = apartment.FurnishedDiningRoom();
            Group(Dining, "Personal items and birthday preparations");
            FurnishDiningRoom();
            FurnishHall();
            FurnishBedroom();

            Cast = Group(null, "Family");
            Mother = FamilyActor.Create(Cast, FamilyActor.Role.Mother, new Vector3(.55f, 0, 1.79f), -7f, art);
            Father = FamilyActor.Create(Cast, FamilyActor.Role.Father, new Vector3(1.54f, 0, 1.79f), 5f, art);
            Aunt = FamilyActor.Create(Cast, FamilyActor.Role.Aunt, new Vector3(2.40f, 0, .62f), 90f, art);
            Uncle = FamilyActor.Create(Cast, FamilyActor.Role.Uncle, new Vector3(1.44f, 0, -.55f), 182f, art);
            return this;
        }

        private void FurnishDiningRoom()
        {
            Transform props = Dining.Find("Personal items and birthday preparations");
            Prop("OpeningWallClock", props, new Vector3(-1.09f, 2.45f, 3.285f)).name = "WallClock";
            Transform clock = Group(props, "Clock mechanism", new Vector3(-1.09f, 2.45f, 3.218f));
            clock.localRotation = Quaternion.Euler(0, 0, 24f);
            var clockMeshes = AssetDatabase.LoadAllAssetsAtPath(OpeningClockAssets + ".fbx")
                .OfType<Mesh>().ToDictionary(mesh => mesh.name);
            Material clockSurface = AssetDatabase.LoadAssetAtPath<Material>(OpeningClockAssets + "_Surface.mat");
            Model(clock, "Second hand", clockMeshes["SecondHand"], clockSurface, new Vector3(0, 0, -.010f), Vector3.one);
            Model(clock, "Pin", clockMeshes["Pin"], clockSurface, new Vector3(0, 0, -.016f), Vector3.one);

            Material brownGlass = IntroArtAssets.Material("Bottle glass", "#564F36", smoothness: .34f);
            Material greenGlass = IntroArtAssets.Material("Olive glass", "#424C36", smoothness: .38f);
            Material blueGlass = IntroArtAssets.Material("Dark sea glass", "#4C605B", smoothness: .37f);
            Bottle(props, new Vector3(1.62f, .819f, .89f), greenGlass, .66f, -23f, true);
            Bottle(props, new Vector3(-.45f, .819f, .32f), blueGlass, .73f, 31f, true);
            Bottle(props, new Vector3(3.43f, .906f, 2.84f), brownGlass, .82f, 13f, false);
            for (int i = 0; i < 3; i++)
            {
                Transform napkin = Box(props, "Paper coaster", .17f + i * .127f, .824f + i * .001f, .19f - i * .029f,
                    .166f, .006f, .153f, i == 2 ? art.Paper : art.Cloth);
                napkin.localRotation = Quaternion.Euler(0, 24f - i * 14f, i);
            }

            Prop("PictureHall", props, new Vector3(-1.34f, 1.16f, 3.278f), 0, .72f);
            Prop("PlasterPeel", props, new Vector3(2.17f, 1.30f, 3.329f), -1f, .57f);
            Prop("Outlet", props, new Vector3(3.93f, .37f, 3.319f), 0, .76f);
            Point(props, "Warm floor bounce", new Vector3(-.28f, .49f, .72f), "#BC9E74", .20f, 3f);
            Point(props, "Soft fill for dinner faces", new Vector3(.75f, 1.75f, .08f), "#E4D2BD", .46f, 4.2f);
            Point(props, "Photo wall bounce", new Vector3(.64f, 2.31f, 2.28f), "#C8AB8B", .27f, 3.7f);
        }

        private void FurnishHall()
        {
            Hall = apartment.Hall();
            Transform photographs = Group(Hall, "Pictures along the corridor");
            Prop("PictureHall", photographs, new Vector3(5.11f, 1.62f, .782f), 0, .77f)
                .localRotation = Quaternion.Euler(0, 0, -4f);
            Prop("PictureFamily", photographs, new Vector3(5.70f, 1.88f, .781f), 0, .60f)
                .localRotation = Quaternion.Euler(0, 0, 3f);
            Prop("PictureFamily", photographs, new Vector3(7.43f, 1.57f, .789f), 0, .61f)
                .localRotation = Quaternion.Euler(0, 0, 6f);
            Prop("PictureHall", photographs, new Vector3(7.93f, 1.91f, .778f), 0, .62f)
                .localRotation = Quaternion.Euler(0, 0, -2f);
            Prop("PlasterPeel", Hall, new Vector3(6.39f, .93f, .792f), 0f, .47f);
            Prop("Outlet", Hall, new Vector3(7.62f, .28f, .783f), 0, .78f);
            Prop("Rug", Hall, new Vector3(6.18f, .003f, .01f), 1f).localScale = new Vector3(.41f, .33f, .29f);
            PlaceCoat(new Vector3(6.33f, 1.69f, .656f), art.Charcoal, -4f);
            PlaceCoat(new Vector3(6.83f, 1.695f, .656f), art.Olive, 7f);
        }

        private void FurnishBedroom()
        {
            Bedroom = Group(null, "Apartment · adult bedroom");
            Box(Bedroom, "Linoleum continuous from the corridor", 10.63f, -.10f, 0, 4.64f, .20f, 4.70f, art.Floor);
            Box(Bedroom, "Low ceiling", 10.63f, 2.89f, 0, 4.64f, .15f, 4.70f, art.Plaster);
            foreach (float z in new[] { -2.33f, 2.33f })
            {
                Box(Bedroom, "Peeling painted wallpaper", 10.63f, 1.42f, z, 4.64f, 2.84f, .15f, art.HallPaint);
                Box(Bedroom, "Skirting", 10.63f, .086f, z * .961f, 4.54f, .17f, .08f, art.Wood);
                Box(Bedroom, "Paint lip under ceiling", 10.63f, 2.798f, z * .963f, 4.58f, .069f, .038f, art.Cream);
            }
            Box(Bedroom, "Wall beside bed", 12.94f, 1.42f, 0, .15f, 2.84f, 4.72f, art.HallPaint);
            Box(Bedroom, "Entrance wall north", 8.31f, 1.42f, 1.586f, .15f, 2.84f, 1.49f, art.HallPaint);
            Box(Bedroom, "Entrance wall south", 8.31f, 1.42f, -1.586f, .15f, 2.84f, 1.49f, art.HallPaint);
            Box(Bedroom, "Entrance overdoor", 8.31f, 2.54f, 0, .15f, .60f, 1.69f, art.HallPaint);
            apartment.SideDoorFrame(Bedroom, 8.31f, 0, .785f, 2.205f);
            MakeBedroomDoor();

            Prop("Bed", Bedroom, new Vector3(11.62f, 0, -1.38f), 89f, .70f);
            Prop("Nightstand", Bedroom, new Vector3(12.40f, 0, -.46f), 69f, .73f);
            Prop("Books", Bedroom, new Vector3(12.41f, .72f, -.46f), 14f, .88f);
            Prop("Wardrobe", Bedroom, new Vector3(8.92f, 0, 1.68f), -90f, .74f);
            Prop("Desk", Bedroom, new Vector3(11.51f, 0, 1.78f), -3f, .79f);
            Prop("Chair", Bedroom, new Vector3(11.62f, 0, .92f), 170f, .75f);
            Prop("Lamp", Bedroom, new Vector3(12.03f, .858f, 1.80f), 11f, .72f);
            Prop("DeskItems", Bedroom, new Vector3(11.97f, .862f, 1.57f), 7f, .59f);
            Prop("Books", Bedroom, new Vector3(11.01f, .861f, 1.77f), 12f, .82f);
            Prop("PictureFamily", Bedroom, new Vector3(12.22f, 1.73f, 2.235f), 0, .69f)
                .localRotation = Quaternion.Euler(0, 0, -3f);
            Prop("PlasterPeel", Bedroom, new Vector3(12.63f, 1.28f, 2.236f), 0f, .64f);
            Prop("Outlet", Bedroom, new Vector3(10.73f, .32f, 2.236f), 0, .83f);
            Prop("Rug", Bedroom, new Vector3(10.71f, .003f, -.18f), -4f).localScale = new Vector3(.44f, .53f, .41f);
            Prop("LooseWire", Bedroom, new Vector3(11.43f, .019f, 1.33f), 23f, .72f);
            Prop("Window", Bedroom, new Vector3(12.841f, 1.81f, -.39f), 90f, .69f);
            Prop("Curtain", Bedroom, new Vector3(12.716f, 2.41f, -.99f), 90f, .66f);
            Prop("Radiator", Bedroom, new Vector3(12.73f, 0, -.44f), 90f, .68f);
            Prop("Books", Bedroom, new Vector3(10.48f, .035f, -1.68f), 16f, .92f);
            Prop("CardboardBoxes", Bedroom, new Vector3(9.27f, 0, -1.82f), 13f, .66f);

            MakeRoomInserts();
            MakeDiscs();
            PlaceFoldedClothing();

            BedroomLamp = Point(Bedroom, "Desk lamp · tungsten", new Vector3(12.03f, 1.26f, 1.54f), "#FFD6A3", 1.64f, 3.25f, true);
            BedroomLamp.shadows = LightShadows.Soft;
            WindowLight = Point(Bedroom, "Window · washed evening blue", new Vector3(12.61f, 1.60f, -.30f), "#87A5CB", 1.21f, 4.25f);
            Point(Bedroom, "Bed bounce", new Vector3(10.40f, 1.16f, -1.13f), "#B6A498", .62f, 3.10f);
            Point(Bedroom, "Subtle doorway fill", new Vector3(8.84f, 1.42f, .28f), "#BE9C77", .59f, 3.2f);
        }

        private void MakeBedroomDoor()
        {
            Door = Group(Bedroom, "Bedroom door hinge", new Vector3(8.395f, 0, -.721f));
            DoorHandle = Group(Door, "Lever and latch height", new Vector3(0, 1.081f, 1.315f));
            Box(Door, "Walnut door slab", 0, 1.092f, .708f, .079f, 2.142f, 1.417f, art.Wood);
            foreach (int side in new[] { -1, 1 })
            {
                Box(Door, "Upper panel", side * .041f, 1.511f, .708f, .022f, .98f, 1.123f, art.Bakelite);
                Box(Door, "Lower panel", side * .041f, .475f, .708f, .022f, .717f, 1.123f, art.Bakelite);
                Box(DoorHandle, "Scratched latch plate", side * .055f, -.017f, 0, .024f, .168f, .075f, art.Aluminum);
                Segment(DoorHandle, "Handle spindle", new Vector3(side * .056f, 0, 0),
                    new Vector3(side * .135f, 0, 0), .031f, art.Aluminum);
                Segment(DoorHandle, "Door lever", new Vector3(side * .13f, 0, 0),
                    new Vector3(side * .13f, -.005f, -.158f), .027f, art.Aluminum);
            }
            Door.localRotation = Quaternion.Euler(0, 83f, 0);
        }

        private void MakeRoomInserts()
        {
            PosterWall = Group(Bedroom, "Wall insert · music posters");
            Poster(PosterWall, "Quarry 09", new Vector3(10.20f, 1.93f, 2.242f), .65f, .82f, -5f);
            Poster(PosterWall, "Low Ceiling", new Vector3(10.85f, 2.13f, 2.239f), .46f, .57f, 2f);
            ChildhoodWall = Group(Bedroom, "Wall insert · childhood drawings");
            Prop("DrawingPeople", ChildhoodWall, new Vector3(10.20f, 1.93f, 2.241f), 0, 1.32f)
                .localRotation = Quaternion.Euler(0, 0, -5f);
            Prop("DrawingHouse", ChildhoodWall, new Vector3(10.81f, 2.10f, 2.239f), 0, 1.10f)
                .localRotation = Quaternion.Euler(0, 0, 4f);
            Prop("DrawingPeople", ChildhoodWall, new Vector3(10.60f, 1.54f, 2.243f), 0, .69f)
                .localRotation = Quaternion.Euler(0, 0, 8f);
            ChildhoodWall.gameObject.SetActive(false);

            DeskComputer = Group(Bedroom, "Desk insert · computer", new Vector3(11.49f, .859f, 1.83f));
            DeskComputer.localRotation = Quaternion.Euler(0, -7f, 0);
            Material oldScreen = IntroArtAssets.Material("Idle music player", "#A9BCC0", Print("Idle display"), unlit: true);
            Box(DeskComputer, "Flat monitor case", 0, .33f, .041f, .53f, .333f, .060f, art.Charcoal);
            Box(DeskComputer, "Bezel", 0, .332f, .008f, .504f, .302f, .019f, art.Black);
            Box(DeskComputer, "Idle computer screen", 0, .341f, -.004f, .465f, .256f, .010f, oldScreen);
            Box(DeskComputer, "Stand neck", 0, .127f, .058f, .09f, .202f, .083f, art.Bakelite);
            Box(DeskComputer, "Stand plate", 0, .014f, .058f, .268f, .031f, .208f, art.Charcoal);
            Box(DeskComputer, "Keyboard tray", -.025f, .018f, -.365f, .425f, .035f, .133f, art.Black)
                .localRotation = Quaternion.Euler(0, 3f, 0);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 12; col++)
                Box(DeskComputer, "Key", -.21f + .034f * col, .038f, -.405f + row * .040f,
                    .031f, .014f, .028f, col == 11 ? art.Aluminum : art.Charcoal);
            Box(DeskComputer, "Mouse body", .29f, .024f, -.350f, .069f, .042f, .103f, art.Bakelite)
                .localRotation = Quaternion.Euler(0, -9f, 0);
            Box(DeskComputer, "Tower", .763f, -.575f, .04f, .209f, .568f, .438f, art.Charcoal);
            Box(DeskComputer, "Tower front", .763f, -.575f, -.184f, .193f, .547f, .024f, art.Black);
            Box(DeskComputer, "Optical drive", .764f, -.409f, -.198f, .153f, .040f, .008f, art.Aluminum);
            Box(DeskComputer, "Sleep LED", .733f, -.475f, -.204f, .015f, .012f, .005f, oldScreen);
            Point(DeskComputer, "Computer glow", new Vector3(0, .35f, -.050f), "#85A9AB", .28f, 1.7f);

            ChildhoodDesk = Group(Bedroom, "Desk insert · childhood television", new Vector3(11.49f, .859f, 1.83f));
            Prop("Television", ChildhoodDesk, Vector3.zero, -4f, .48f);
            Prop("TelevisionScreen", ChildhoodDesk, Vector3.zero, -4f, .48f);
            Prop("ToyTruck", ChildhoodDesk, new Vector3(-.39f, .004f, -.16f), -12f, .65f);
            Point(ChildhoodDesk, "CRT glow", new Vector3(-.065f, .31f, -.28f), "#8BBB9F", .46f, 1.95f);
            ChildhoodDesk.gameObject.SetActive(false);

            ChildhoodObjects = Group(Bedroom, "Floor insert · childhood toys");
            Prop("ToyRabbit", ChildhoodObjects, new Vector3(10.38f, 0, -.92f), 24f, .91f);
            Prop("ToyTruck", ChildhoodObjects, new Vector3(9.40f, 0, .61f), -27f, .79f);
            Prop("DrawingHouse", ChildhoodObjects, new Vector3(8.409f, .86f, 1.23f), -90f, .69f)
                .localRotation = Quaternion.Euler(0, -90f, -7f);
            ChildhoodObjects.gameObject.SetActive(false);
        }

        private void Poster(Transform root, string title, Vector3 position, float width, float height, float angle)
        {
            Transform poster = Group(root, title, position);
            poster.localRotation = Quaternion.Euler(0, 0, angle);
            Material print = IntroArtAssets.Material(title, "#EEEEDE", Print(title));
            Box(poster, "Printed paper", 0, 0, 0, width, height, .008f, print)
                .localRotation = Quaternion.Euler(0, 0, 180f);
            for (int corner = -1; corner <= 1; corner += 2)
            {
                Box(poster, "Masking tape", width * .425f * corner, height * .465f, -.011f,
                    .057f, .101f, .008f, art.Paper).localRotation = Quaternion.Euler(0, 0, -12f * corner);
            }
        }

        private static Texture2D Print(string name)
        {
            string path = $"{InitialPrototypeBuilder.Root}/Art/Textures/Intro/{name}.png";
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                ?? throw new FileNotFoundException($"The opening requires the original image {name}.", path);
        }

        private void MakeDiscs()
        {
            Material disc = IntroArtAssets.Material("Compact disc", "#899E99", smoothness: .65f);
            Transform shelf = Group(Bedroom, "Compact discs and notebook", new Vector3(11.43f, .863f, 1.425f));
            Transform notebook = Box(shelf, "Marked notebook cover", -.29f, .012f, -.043f, .198f, .032f, .245f, art.Burgundy);
            notebook.localRotation = Quaternion.Euler(0, -23f, 0);
            Box(notebook, "Yellowed pages", 0, 0, -.06f, .95f, .66f, .82f, art.Paper);
            Box(notebook, "Handwritten label", -.02f, .52f, .08f, .54f, .03f, .22f, art.Paper);
            for (int i = 0; i < 3; i++)
            {
                Transform caseRoot = Group(shelf, "Thin jewel case", new Vector3(.25f + i * .014f, .013f + i * .012f, -.07f + i * .021f));
                caseRoot.localRotation = Quaternion.Euler(0, 14f * i - 11f, 0);
                Box(caseRoot, "Scuffed plastic", 0, 0, 0, .141f, .011f, .123f, art.Bakelite);
                Box(caseRoot, "Sleeve print", .003f, .006f, .003f, .126f, .003f, .111f, i % 2 == 0 ? art.Olive : art.Paper);
            }
            Mesh discMesh = IntroArtAssets.Mesh("Compact disc ring", () => FamilyActor.Rings(18,
                (0f, .009f, .009f, 0f, 0f), (0f, .059f, .059f, 0f, 0f),
                (.0022f, .059f, .059f, 0f, 0f), (.0022f, .009f, .009f, 0f, 0f),
                (0f, .009f, .009f, 0f, 0f)));
            Model(shelf, "Loose compact disc", discMesh, disc, new Vector3(.42f, .008f, -.04f), Vector3.one);
        }

        private void PlaceFoldedClothing()
        {
            Transform clothes = Group(Bedroom, "Discarded clothes", new Vector3(10.72f, .018f, -1.36f));
            clothes.localRotation = Quaternion.Euler(0, 28f, 0);
            Mesh mesh = IntroArtAssets.Mesh("Discarded jersey cloth", () => FamilyActor.Rings(9,
                (0f, .19f, .16f, 0f, 0f), (.018f, .24f, .19f, .015f, .018f),
                (.040f, .21f, .17f, -.012f, .024f), (.071f, .105f, .07f, .009f, -.016f),
                (.074f, 0f, 0f, .006f, -.018f)));
            Model(clothes, "Crumpled shirt", mesh, art.HeroFabric, Vector3.zero, Vector3.one);
            Transform jeans = Model(clothes, "Twisted denim", mesh, art.Charcoal,
                new Vector3(-.27f, 0, -.19f), new Vector3(1.4f, .76f, .42f));
            jeans.localRotation = Quaternion.Euler(0, 61f, 0);
        }

        private void PlaceCoat(Vector3 position, Material fabric, float tilt)
        {
            Mesh cloth = IntroArtAssets.Mesh("Hanging coat folds", () => FamilyActor.Rings(9,
                (-.81f, .202f, .044f, .045f, .04f), (-.70f, .214f, .064f, .02f, .038f),
                (-.43f, .155f, .070f, -.025f, .025f), (-.122f, .196f, .072f, -.015f, .018f),
                (-.055f, .097f, .053f, -.01f, .01f), (0f, 0f, 0f, 0f, 0f)));
            Transform coat = Model(Hall, "Coat hanging from hook", cloth, fabric, position, Vector3.one);
            coat.localRotation = Quaternion.Euler(0, 0, tilt);
        }

        private static Transform Prop(string name, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            string path = $"{InitialPrototypeBuilder.Root}/Prefabs/Environment/Props/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new FileNotFoundException($"The cinematic apartment requires {name}.", path);

            Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            item.localScale = Vector3.one * scale;
            return item;
        }

        private void Bottle(Transform parent, Vector3 position, Material glass, float scale, float yaw, bool label)
        {
            Mesh mesh = IntroArtAssets.Mesh("Empty bottle", () => FamilyActor.Rings(11,
                (0f, 0f, 0f, 0f, 0f), (0f, .060f, .060f, 0f, 0f),
                (.028f, .067f, .065f, 0f, 0f), (.192f, .066f, .065f, 0f, 0f),
                (.233f, .060f, .061f, 0f, 0f), (.270f, .026f, .027f, .001f, 0f),
                (.335f, .021f, .022f, .001f, 0f), (.340f, .027f, .028f, .001f, 0f),
                (.354f, .026f, .027f, .001f, 0f), (.354f, .017f, .018f, .001f, 0f),
                (.335f, .016f, .017f, .001f, 0f), (.266f, .015f, .016f, .001f, 0f)));
            Transform bottle = Model(parent, "Empty glass bottle", mesh, glass, position, Vector3.one * scale);
            bottle.localRotation = Quaternion.Euler(0, yaw, 0);
            if (label)
            {
                Mesh labelMesh = IntroArtAssets.Mesh("Bottle label", () => FamilyActor.Rings(11,
                    (.063f, .067f, .066f, 0f, 0f), (.142f, .067f, .066f, 0f, 0f)));
                Model(bottle, "Stained label", labelMesh, art.Paper, Vector3.zero, Vector3.one);
            }
        }
    }

    internal static class IntroArtAssets
    {
        private const string Root = InitialPrototypeBuilder.Root;
        private const string MeshPath = Root + "/Art/Models/Intro Geometry.asset";
        private static readonly Dictionary<string, Mesh> Meshes = new();

        public static Mesh Mesh(string name, Func<Mesh> create)
        {
            if (Meshes.TryGetValue(name, out Mesh mesh) && mesh != null)
                return mesh;

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(MeshPath))
            {
                if (asset is Mesh candidate && candidate.name == name)
                {
                    Meshes[name] = candidate;
                    return candidate;
                }
            }

            mesh = create();
            mesh.name = name;
            if (AssetDatabase.GetMainAssetTypeAtPath(MeshPath) == null)
                AssetDatabase.CreateAsset(mesh, MeshPath);
            else
                AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            Meshes[name] = mesh;
            return mesh;
        }

        public static Material Material(string name, string color, Texture texture = null, float smoothness = .12f, bool unlit = false)
        {
            const string parent = Root + "/Art/Materials";
            const string folder = parent + "/Intro";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(parent, "Intro");

            string path = $"{folder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var material = new Material(shader);
            material.SetColor("_BaseColor", PrototypeArt.Hex(color));
            material.SetTexture("_BaseMap", texture);
            if (!unlit)
                material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
