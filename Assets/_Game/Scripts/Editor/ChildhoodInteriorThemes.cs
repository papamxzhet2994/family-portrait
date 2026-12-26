using System;
using UnityEngine;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private static Finish Dress(string id, Composition c)
        {
            void Wall(string model, float x, float y, float z = 5.94f, float yaw = 0) =>
                c.Put(Slot.WallDecoration, model, x, z, y, yaw);
            void Floor(string model, float x, float z, float yaw = 0) =>
                c.Put(Slot.Floor, model, x, z, yaw: yaw);
            void Furniture(string model, float x, float z, float yaw = 0) =>
                c.Put(Slot.Corner, model, x, z, yaw: yaw);

            switch (id)
            {
                case "hall-shoes":
                    Entry(c, -5.35f, 4.93f);
                    Floor("EntryRunner", 0, -.14f, 90);
                    Wall("WallIntercom", 1.49f, 1.29f);
                    Wall("MountedFamilyPhoto", 3.92f, 1.44f);
                    Furniture("Sideboard", 4.39f, 4.94f);
                    Furniture("ShoeBench", 5.21f, -4.18f, 162);
                    Floor("CanvasShoes", 4.63f, -3.69f, -16);
                    Furniture("HardshellSuitcase", -5.14f, -4.38f, 23);
                    c.Lamp("HallSconce", 4.50f, 5.90f, 2.13f, 2.28f, "FFBF76", 2.5f, 4.7f);
                    return new("HallLinoleum", "BBB6A3", .89f);

                case "hall-clock":
                    Entry(c, 4.66f, 4.92f);
                    Furniture("TallWardrobe", -5.58f, 5.19f, 5);
                    Wall("PendulumClock", -3.32f, 1.46f);
                    Wall("ConduitElbow", 6.43f, 1.31f);
                    Floor("EntryRunner", -.09f, .29f, 0);
                    Floor("BraidedRoundMat", -4.55f, -3.59f);
                    Furniture("FoldingCampChair", -5.18f, -4.64f, 152);
                    Floor("NewspaperSheets", 4.66f, -4.02f, -11);
                    c.Lamp("BulkheadLight", -3.19f, 5.87f, 2.58f, 2.43f, "FFAC64", 2.5f, 4.8f);
                    return new("HallLinoleum", "C4AB83", .82f);

                case "playroom-truck":
                    Play(c, -5.28f, 4.11f, true);
                    Bed(c, 5.71f, 4.59f, 10, false);
                    Wall("SchoolPinboard", -5.24f, 1.17f);
                    c.Put(Slot.Floor, "FoamPlayMat", -3.03f, .89f, yaw: 10, scale: 1.48f);
                    ToyShelf(c, 5.09f, -4.37f, 165);
                    Floor("ToySailboat", -4.91f, -3.67f, -19);
                    c.Lamp("HallSconce", -3.4f, 5.86f, 2.16f, 2.20f, "E8E296", 2.3f, 4.6f);
                    return new("BedroomParquet", "C6DDBA", .98f);

                case "playroom-rabbit":
                    Play(c, 5.28f, 4.11f, false);
                    Bed(c, -5.75f, 4.53f, -12, false);
                    Wall("ChildrensDrawing", -4.36f, 1.27f);
                    Wall("WallCalendar", -6.35f, 1.68f);
                    ToyShelf(c, -4.95f, -4.25f, 155);
                    c.Put(Slot.Floor, "FoamPlayMat", 3.12f, -.58f, yaw: -13, scale: 1.63f);
                    c.Put(Slot.Floor, "TinToyRobot", 3.55f, -.93f, .055f, -38);
                    Furniture("StepStool", 5.76f, -4.04f, 35);
                    Floor("JumpRope", 5.35f, -3.45f, 20);
                    c.Lamp("PleatedFloorLamp", -6.29f, -4.27f, 0, 1.45f, "C5D8F5", 1.45f, 5f);
                    c.Lamp("PleatedFloorLamp", 6.97f, 4.87f, 0, 1.52f, "FFD3A7", 2.25f, 4.6f);
                    return new("MutedMosaic", "B7AFC8", .91f);

                case "toys-corner":
                    Play(c, -5.52f, 4.60f, false);
                    Play(c, 5.45f, -4.50f, true, 171);
                    Furniture("OpenBookcase", 5.62f, 5.04f);
                    Wall("ChildrensDrawing", 6.42f, 1.22f);
                    Floor("FoamPlayMat", .03f, .04f, 23);
                    Floor("ToyDrum", 4.13f, 4.64f);
                    Floor("ToyPiano", 4.90f, 4.52f, 12);
                    c.Put(Slot.Floor, "BraidedRoundMat", -4.67f, -3.5f, yaw: 28, scale: 1.38f);
                    Floor("WindupCar", -4.24f, -3.20f, 31);
                    return new("BedroomParquet", "D6C1A9", .92f);

                case "storage-stacks":
                    Storage(c, -5.62f, 4.73f, false);
                    Storage(c, 5.56f, -4.36f, true, 168);
                    Furniture("TallWardrobe", 5.58f, 4.75f);
                    Wall("FuseBox", -6.04f, 1.62f);
                    Wall("ConduitElbow", -4.60f, 1.72f);
                    Furniture("CanisterVacuum", -5.13f, -4.51f, 30);
                    Floor("EnamelBucket", -4.64f, -3.77f, 6);
                    c.Lamp("BulkheadLight", -4.08f, 5.87f, 2.34f, 2.40f, "E5B480", 2.4f, 5.2f);
                    return new("ColdConcrete", "ABA385", .79f);

                case "storage-paper":
                    Storage(c, 5.18f, 4.73f, true);
                    Furniture("SchoolLocker", -5.75f, 5.05f, 7);
                    Furniture("LaundryHamper", -6.28f, 3.84f, -15);
                    Floor("NewspaperSheets", -4.45f, 2.60f, 15);
                    Floor("NewspaperSheets", 4.23f, -3.77f, 100);
                    Floor("Washboard", 5.76f, -4.73f);
                    Furniture("MilkCrate", -5.27f, -4.10f, 18);
                    Floor("NewspaperSheets", -5.39f, -3.68f, -39);
                    Wall("AirVent", -5.65f, 2.33f);
                    c.Lamp("BulkheadLight", -4.22f, 5.86f, 2.44f, 2.40f, "9DD6C3", 2.1f, 5.2f);
                    return new("WashroomTile", "B3C3A6", .82f);

                case "living-set":
                    Living(c, -5.69f, 4.25f, 0);
                    Television(c, 5.55f, 4.74f, false, 0);
                    Wall("MountedFamilyPhoto", -5.54f, 1.41f);
                    Wall("EmptyPictureFrame", -4.35f, 1.33f);
                    Furniture("Sideboard", 5.34f, -4.49f, 166);
                    c.Put(Slot.Surface, "PottedAloe", 5.64f, -4.51f, .966f, 30);
                    Floor("EntryRunner", -4.42f, -3.37f, 98);
                    c.Lamp("PleatedFloorLamp", -7.10f, 4.49f, 0, 1.53f, "FFB16E", 2.65f, 5.3f);
                    return new("BedroomParquet", "D6AF94", .89f);

                case "living-after":
                    Living(c, 5.72f, 4.15f, 10);
                    Music(c, -5.67f, 4.83f);
                    Dishes(c, -5.70f, -4.45f, 153);
                    Wall("WallCalendar", 4.11f, 1.22f);
                    Furniture("FoldingCampChair", 5.23f, -4.12f, 112);
                    Floor("NewspaperSheets", 4.57f, -3.80f, -33);
                    c.Lamp("PleatedFloorLamp", 7.08f, 4.59f, 0, 1.50f, "FFD291", 2.2f, 4.6f);
                    return new("BedroomParquet", "D0B7A2", .93f);

                case "sonya-stacks":
                    Study(c, -5.34f, 4.88f, 5);
                    Bed(c, 5.65f, 4.12f, -8, false);
                    Music(c, 5.63f, -4.42f, 171);
                    Wall("SchoolPinboard", -5.34f, 1.15f);
                    Wall("MusicPoster", 5.21f, 1.37f);
                    c.Put(Slot.Floor, "BraidedRoundMat", 2.40f, .63f, yaw: 47, scale: 1.56f);
                    SchoolMaterials(c, -5.32f, -4.22f, 168);
                    return new("MutedMosaic", "B3BBCB", .87f);

                case "sonya-window":
                    Study(c, 5.51f, 4.87f, -11);
                    Wall("SashWindow", -4.94f, 1.00f);
                    Wall("WindowCurtain", -4.94f, .88f, 5.75f);
                    Wall("WallRadiator", -4.94f, .14f);
                    Bed(c, -5.66f, -4.41f, 168, false);
                    Vanity(c, -6.48f, 3.56f, -24);
                    c.Put(Slot.Floor, "LivingRoomRug", -2.70f, -.68f, yaw: 10, scale: 1.09f);
                    SchoolMaterials(c, 5.33f, -4.10f, 156);
                    c.Lamp("BulkheadLight", -2.19f, 5.88f, 2.11f, 2.05f, "9CEBF6", 2.0f, 4.2f);
                    return new("BedroomParquet", "A6C0CB", .92f);

                case "photographs-wall":
                    PhotoWall(c, -4.80f, 1.35f);
                    PhotoWall(c, 4.67f, 1.24f);
                    Memory(c, -5.30f, 4.72f);
                    Furniture("CornerDisplayCabinet", 7.13f, 5.21f, -13);
                    c.Put(Slot.Floor, "LivingRoomRug", .02f, .25f, yaw: 6, scale: 1.22f);
                    Living(c, -4.75f, -3.85f, 174);
                    Memory(c, 4.64f, -4.07f);
                    // Keep the fixed camera off the neighboring album on the dresser.
                    c.Put(Slot.Surface, "FilmCamera", 4.67f, -4.10f, .953f, 18);
                    c.Lamp("PleatedFloorLamp", 5.86f, -4.23f, 0, 1.55f, "D0BB91", 1.9f, 5.6f);
                    c.Lamp("HallSconce", 2.40f, 5.87f, 1.96f, 2.13f, "FFE2A9", 2.65f, 5.3f);
                    return new("BedroomParquet", "C5AC93", .87f);

                case "televisions-single":
                    Television(c, 5.29f, 4.73f, false, 0);
                    Furniture("DeepArmchair", 4.62f, -3.82f, 169);
                    Music(c, -5.17f, 4.87f);
                    Wall("AirVent", 4.38f, 2.36f);
                    Floor("EntryRunner", -.21f, .11f, 90);
                    Furniture("Sideboard", -5.47f, -4.20f, 176);
                    c.Put(Slot.Light, "PortableTelevision", -5.34f, -4.22f, .966f, 162);
                    Floor("PowerStrip", -4.55f, -4.22f, 15);
                    return new("ColdConcrete", "91B4AC", .77f);

                case "televisions-twins":
                    Television(c, -5.33f, 4.62f, true, 4);
                    Television(c, 5.55f, -4.10f, false, 161);
                    Furniture("FoldingCampChair", 4.65f, 4.83f, -6);
                    Wall("SwitchPair", 3.12f, 1.10f);
                    Wall("FuseBox", -3.17f, 1.16f);
                    Floor("NewspaperSheets", 4.02f, 2.86f, 28);
                    Furniture("LowDivan", -5.07f, -4.14f, 141);
                    Floor("EntryRunner", -4.33f, -3.09f, 101);
                    return new("ColdConcrete", "96A9BD", .71f);

                case "wardrobes":
                    Bed(c, 5.50f, 4.07f, 8, true);
                    Furniture("LeaningWardrobe", -5.40f, 5.00f, 8);
                    Furniture("TallWardrobe", -6.54f, -3.85f, -30);
                    Wall("SplitPhotoFrame", -3.82f, 1.40f);
                    Wall("EmptyPictureFrame", 3.20f, 1.55f);
                    Floor("EntryRunner", .09f, -.05f, 46);
                    Furniture("HardshellSuitcase", 5.69f, -4.57f, -35);
                    Floor("FoldedBlankets", 4.97f, -3.80f, 20);
                    c.Lamp("BentSconce", -4.04f, 5.81f, 2.02f, 2.19f, "F29378", 2.55f, 4.4f);
                    return new("MutedMosaic", "C5A499", .81f);

                case "gift-room":
                    Bed(c, -5.34f, 4.26f, -20, false);
                    Memory(c, 5.57f, 4.67f);
                    Floor("LivingRoomRug", 0, 0);
                    c.Vary(Slot.Floor, -.97f, 1.18f, 0, 21, null, "WrappedGift", "ToyDrum", "StackingRings");
                    Wall("ChildrensDrawing", 3.47f, 1.63f);
                    ToyShelf(c, -5.30f, -4.38f, -20);
                    c.Lamp("HallSconce", 4.50f, 5.87f, 1.86f, 2.04f, "FFD294", 2.6f, 4.9f);
                    return new("BedroomParquet", "C8AD93", .95f);

                case "keepsake-room":
                    Vanity(c, 5.53f, 4.51f, -12);
                    Memory(c, -5.68f, 4.92f);
                    Floor("BraidedRoundMat", .10f, .12f);
                    Wall("WallCalendar", -3.66f, 1.58f);
                    Wall("MountedFamilyPhoto", -4.75f, 1.50f);
                    SchoolMaterials(c, 5.23f, -4.58f, -6);
                    Floor("NewspaperSheets", -4.86f, -3.52f, 5);
                    return new("MutedMosaic", "CABB96", .92f);

                case "exchange":
                    Dishes(c, -5.71f, 4.63f, 0);
                    Storage(c, 5.43f, 4.74f, false);
                    Furniture("Sideboard", 5.20f, -4.59f, 173);
                    Wall("WallCalendar", -5.61f, 1.27f);
                    Wall("WallIntercom", 3.35f, 1.19f);
                    Floor("EntryRunner", .01f, -.17f, 90);
                    c.Put(Slot.Surface, "BreadToaster", 5.27f, -4.59f, .966f, 159);
                    Furniture("FoldingCampChair", -5.04f, -4.24f, -27);
                    c.Lamp("HallSconce", -3.47f, 5.87f, 2.12f, 2.28f, "EFC89C", 2.5f, 4.8f);
                    return new("HallLinoleum", "C3AC97", .89f);

                case "lost-corner":
                    Furniture("HardshellSuitcase", 5.20f, 4.14f, 26);
                    Wall("AirVent", 5.1f, 1.43f);
                    Wall("SplitPhotoFrame", -4.55f, 1.31f);
                    Wall("EmptyPictureFrame", -5.68f, 1.93f);
                    Floor("NewspaperSheets", -4.78f, 2.37f, -21);
                    Floor("OpenSeamRabbit", 3.71f, -3.46f, 60);
                    c.Vary(Slot.Floor, -5.17f, -4.27f, 0, 25, null, "Flashlight", "RecordSleeve", "OpenDiary");
                    c.Lamp("BentSconce", -4.50f, 5.82f, 2.07f, 2.24f, "AEBEDC", 1.65f, 4.8f);
                    return new("ColdConcrete", "969CB2", .68f);

                case ChallengeId:
                    Furniture("PuppetBooth", -4.55f, 4.81f, -12);
                    Furniture("FoldingCampChair", -5.15f, -3.48f, 174);
                    Furniture("FoldingCampChair", -4.12f, -3.72f, 163);
                    Furniture("FoldingCampChair", 5.38f, -3.27f, 145);
                    Wall("MusicPoster", -2.12f, 1.52f);
                    Wall("SchoolPinboard", 4.26f, 1.45f);
                    c.Put(Slot.Floor, "LivingRoomRug", -4.35f, 3.26f, yaw: -9, scale: 1.02f);
                    c.Put(Slot.Floor, "NewspaperSheets", 4.32f, 3.88f, yaw: 16);
                    c.Put(Slot.Floor, "BoardGame", 4.64f, -3.91f, yaw: -15);
                    c.Lamp("HallSconce", -4.96f, 5.87f, 2.25f, 2.42f, "F8AF78", 3.4f, 4.9f);
                    return new("HallLinoleum", "C5A692", .85f);

                case "photo-event":
                    PhotoWall(c, -3.95f, 1.22f);
                    Memory(c, 5.33f, 4.91f);
                    Wall("SchoolPinboard", 6.77f, 1.37f);
                    Floor("LivingRoomRug", .03f, .01f, 7);
                    Furniture("DeepArmchair", 5.16f, -3.81f, 166);
                    c.Put(Slot.Floor, "NewspaperSheets", -4.35f, -3.78f, yaw: 19, scale: 1.33f);
                    c.Lamp("HallSconce", -3.94f, 5.88f, 2.29f, 2.45f, "FFDAAE", 2.4f, 4.9f);
                    return new("HallLinoleum", "CAD0A8", .88f);

                case "dinner-arena":
                    Furniture("KitchenSpindleChair", -5.63f, 3.49f, 28);
                    Furniture("KitchenSpindleChair", 5.56f, -3.67f, 203);
                    Furniture("Sideboard", -5.67f, 5.07f, 0);
                    Wall("MountedFamilyPhoto", 3.48f, 1.25f);
                    Wall("EmptyPictureFrame", 4.24f, 1.32f);
                    Wall("SplitPhotoFrame", 5.07f, 1.06f);
                    Floor("LivingRoomRug", 0, .30f, 2);
                    Floor("NewspaperSheets", -4.58f, -2.95f, -18);
                    Furniture("KitchenRoundTable", -5.26f, -4.52f, 20);
                    c.Vary(Slot.Surface, -5.26f, -4.52f, .79f, 23, null, "SoupPot", "EnamelKettle", "Thermos");
                    c.Lamp("HallSconce", 4.28f, 5.87f, 2.02f, 2.10f, "F9AA80", 2.7f, 5.2f);
                    return new("BedroomParquet", "C6A19A", .84f);

                default:
                    throw new InvalidOperationException($"Room {id} needs a composition.");
            }
        }

        private static void Entry(Composition c, float x, float z)
        {
            Transform g = c.Group("Вещи у двери", x, z);
            c.Put(Slot.Wall, "ShoeBench", 0, 0, group: g);
            c.Put(Slot.WallDecoration, "WallCoatRack", 0, 5.94f - z, 1.14f, group: g);
            c.Put(Slot.Surface, "CanvasShoes", -.21f, -.015f, .478f, group: g, yaw: -14);
            c.Vary(Slot.Surface, .33f, .005f, .48f, 27, g, "Satchel", "CordlessHandset", "Eyeglasses");
            c.Put(Slot.Floor, "Umbrella", .72f, -.23f, group: g, yaw: 32);
        }

        private static void Play(Composition c, float x, float z, bool truck, float yaw = 0)
        {
            Transform g = c.Group(truck ? "Игра на ковре" : "Игрушки у сундука", x, z, yaw);
            c.Put(Slot.Corner, "ToyTrunk", .67f, .28f, group: g);
            c.Put(Slot.Floor, truck ? "FoamPlayMat" : "BraidedRoundMat", -.40f, -.42f, group: g, yaw: 14);
            c.Put(Slot.Floor, truck ? "ToyDumpTruck" : "SockRabbit", -.52f, -.57f, .025f, 21, g);
            c.Vary(Slot.Floor, -.75f, -.12f, .035f, 21, g, "WoodToyTrain", "TinToyRobot", "PullAlongDuck", "ToySailboat");
            c.Vary(Slot.Surface, .67f, .28f, .493f, -29, g, "StackingRings", "PlushFox", "RagDoll");
            c.Put(Slot.Floor, "WoodBuildingBlocks", -.15f, -.603f, .025f, -17, g);
            c.Put(Slot.Floor, "RockingHorse", -1.21f, .35f, group: g, yaw: 65);
            c.Put(Slot.Floor, "InflatableBall", 1.25f, -.64f, group: g);
        }

        private static void Bed(Composition c, float x, float z, float yaw, bool distorted)
        {
            Transform g = c.Group(distorted ? "Перекошенная кровать" : "Детская кровать", x, z, yaw);
            c.Put(Slot.Corner, distorted ? "TwistedChildBed" : "IronChildBed", .02f, .23f, group: g);
            c.Put(Slot.Corner, "BedsideCabinet", -.91f, .84f, group: g);
            c.Vary(Slot.Surface, -.91f, .84f, .719f, -17, g, "AddressBook", "RotaryTelephone", "PocketRadio");
            c.Put(Slot.Floor, distorted ? "OpenSeamRabbit" : "HairBow", .02f, .06f, .571f, 25, g);
            c.Put(Slot.Floor, "BraidedRoundMat", 0, -.99f, group: g);
            c.Put(Slot.Surface, "Flashlight", -.91f, 1.01f, .719f, 80, g);
        }

        private static void Study(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Рабочее место", x, z, yaw);
            c.Put(Slot.Wall, "WritingDesk", 0, 0, group: g);
            c.Put(Slot.Corner, "DeskSwivelChair", -.19f, -.82f, group: g, yaw: 165);
            c.Put(Slot.Surface, "DesktopMonitor", -.15f, .057f, .795f, 0, g);
            c.Put(Slot.Surface, "TypewriterKeyboard", -.18f, -.245f, .795f, -4, g);
            c.Put(Slot.Surface, "BallMouse", .21f, -.225f, .795f, 83, g);
            c.Put(Slot.Surface, "DesktopTower", .46f, .024f, .795f, 0, g);
            c.Put(Slot.Surface, "PencilCup", -.40f, .13f, .795f, 0, g);
            c.Lamp("AngleDeskLamp", -.54f, -.03f, .795f, 1.29f, "FFC998", 1.85f, 3.5f, g);
            c.Vary(Slot.Surface, .48f, -.215f, .795f, 8, g, "SchoolExerciseBook", "FountainPen", "FilmCamera");
            c.Put(Slot.Floor, "PowerStrip", .73f, .19f, group: g);
        }

        private static void Music(Composition c, float x, float z, float yaw = 0)
        {
            Transform g = c.Group("Музыкальный уголок", x, z, yaw);
            c.Put(Slot.Wall, "Sideboard", 0, 0, group: g);
            c.Put(Slot.Surface, "TapeBoombox", -.20f, .015f, .966f, 6, g);
            c.Put(Slot.Surface, "CassetteRecorder", .30f, -.127f, .966f, -13, g);
            // Fixed sleeve rests beside the recorder without crossing its casing.
            c.Put(Slot.Surface, "RecordSleeve", .56f, .060f, .966f, 20, g);
            c.Put(Slot.Floor, "StereoSpeaker", -.99f, -.045f, yaw: 18, group: g);
            c.Put(Slot.Floor, "StereoSpeaker", .99f, -.02f, yaw: -14, group: g);
            c.Vary(Slot.Surface, .18f, .147f, .966f, -12, g, "CordlessHandset", "PocketRadio", "Eyeglasses");
            c.Put(Slot.Floor, "RecordWallPocket", -1.18f, -.6f, yaw: 24, group: g);
        }

        private static void ToyShelf(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Игрушки у пола", x, z, yaw);
            c.Put(Slot.Corner, "ToyTrunk", 0, 0, group: g);
            c.Vary(Slot.Surface, -.20f, .012f, .493f, 17, g, "ToyPiano", "TinToyRobot", "PlushFox");
            c.Put(Slot.Surface, "ToyDrum", .22f, .012f, .493f, -12, g);
            c.Put(Slot.Floor, "BoardGame", .35f, -.67f, yaw: 21, group: g);
            c.Put(Slot.Floor, "WoodBuildingBlocks", -.39f, -.44f, yaw: -22, group: g);
        }

        private static void SchoolMaterials(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Учебные вещи на комоде", x, z, yaw);
            c.Put(Slot.Corner, "DrawerChest", 0, 0, group: g);
            c.Put(Slot.Surface, "SchoolGlobe", -.33f, .01f, .953f, -28, g);
            c.Put(Slot.Surface, "OpenDiary", .25f, -.03f, .953f, 19, g);
            c.Vary(Slot.Surface, .47f, .12f, .953f, 21, g, "PerfumeBottle", "PencilCup", "FilmCamera");
            c.Put(Slot.Floor, "Satchel", .71f, -.42f, yaw: 42, group: g);
        }

        private static void Television(Composition c, float x, float z, bool distorted, float yaw)
        {
            Transform g = c.Group(distorted ? "Смещённый экран" : "Телевизионный уголок", x, z, yaw);
            c.Put(Slot.Wall, "TelevisionStand", 0, 0, group: g);
            c.Put(Slot.Light, distorted ? "SaggingTelevision" : "WoodTelevision", 0, .016f, .528f, 0, g);
            c.Put(Slot.Surface, "StereoSpeaker", .21f, .033f, .276f, 2, g, .82f);
            c.Put(Slot.Surface, "PocketRadio", -.24f, -.08f, .276f, -8, g, .75f);
            c.Put(Slot.Floor, "PowerStrip", .61f, .05f, group: g, yaw: 12);
            c.Vary(Slot.Floor, -.62f, -.27f, 0, 27, g, "CassetteRecorder", "RecordSleeve", "NewspaperSheets");
            Light glow = Node(g, "Холодный свет экрана", new Vector3(0, .96f, -.62f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = distorted ? new Color(.32f, .55f, .86f) : new Color(.31f, .83f, .92f);
            glow.intensity = 3.4f;
            glow.range = 4.5f;
        }

        private static void Living(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Гостиная · мягкая мебель", x, z, yaw);
            c.Put(Slot.Corner, "LowDivan", -.20f, .48f, group: g);
            c.Put(Slot.Corner, "DeepArmchair", 1.17f, .04f, group: g, yaw: -55);
            c.Put(Slot.Obstacle, "GlassCoffeeTable", -.21f, -.60f, group: g, yaw: 3);
            c.Put(Slot.Floor, "LivingRoomRug", .02f, -.37f, group: g);
            c.Put(Slot.Surface, "EnamelMug", .03f, -.51f, .451f, 21, g);
            c.Vary(Slot.Surface, -.42f, -.62f, .451f, -12, g, "OpenDiary", "FamilyAlbum", "FilmCamera");
        }

        private static void Storage(Composition c, float x, float z, bool laundry, float yaw = 0)
        {
            Transform g = c.Group(laundry ? "Хозяйственный угол" : "Хранение у стены", x, z, yaw);
            c.Put(Slot.Wall, laundry ? "LaundryHamper" : "OpenBookcase", -.31f, .27f, group: g);
            c.Put(Slot.Corner, laundry ? "MilkCrate" : "MetalToolbox", .54f, .03f, group: g, yaw: -12);
            c.Put(Slot.Floor, laundry ? "Washboard" : "HouseBroom", -.90f, .44f, group: g, yaw: -53);
            c.Put(Slot.Floor, "EnamelBucket", .19f, -.46f, group: g);
            c.Put(Slot.Floor, "TinDustpan", -.28f, -.60f, group: g, yaw: 25);
            c.Put(Slot.Surface, laundry ? "FoldedBlankets" : "CanningJars", -.31f, .27f,
                laundry ? .468f : .897f, 0, g);
            c.Vary(Slot.Floor, .72f, -.52f, 0, 21, g, "NewspaperSheets", "ScrewdriverSet", "JumpRope");
        }

        private static void Memory(Composition c, float x, float z)
        {
            Transform g = c.Group("Комод с личными вещами", x, z);
            c.Put(Slot.Wall, "DrawerChest", 0, 0, group: g);
            c.Put(Slot.Surface, "FamilyAlbum", -.23f, -.09f, .953f, -13, g);
            c.Put(Slot.Surface, "WrappedGift", .30f, .069f, .953f, 19, g);
            c.Vary(Slot.Surface, .27f, -.191f, .953f, 20, g, "FilmCamera", "Eyeglasses", "HairBow");
            c.Put(Slot.Surface, "FlowerJar", -.44f, .10f, .953f, 19, g);
        }

        private static void Vanity(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Личные вещи у зеркала", x, z, yaw);
            c.Put(Slot.Wall, "VanityTable", 0, 0, group: g);
            c.Put(Slot.Surface, "PerfumeBottle", -.29f, .091f, .785f, 21, g);
            c.Put(Slot.Surface, "Hairbrush", .22f, -.092f, .785f, 83, g);
            c.Vary(Slot.Surface, -.10f, -.12f, .785f, -20, g, "HandMirror", "SpoolAndThread", "AddressBook");
            c.Put(Slot.Corner, "StepStool", .19f, -.55f, group: g, yaw: 31);
        }

        private static void PhotoWall(Composition c, float x, float y)
        {
            c.Put(Slot.WallDecoration, "MountedFamilyPhoto", x, 5.941f, y, -2, scale: 1.64f);
            c.Put(Slot.WallDecoration, "EmptyPictureFrame", x + .76f, 5.936f, y - .12f, 4, scale: 1.32f);
            c.Put(Slot.WallDecoration, "SplitPhotoFrame", x - .75f, 5.946f, y + .14f, -1, scale: 1.23f);
            c.Vary(Slot.WallDecoration, x - .03f, 5.936f, y - .48f, 4, null,
                "ChildrensDrawing", "WallCalendar", "MountedFamilyPhoto");
        }

        private static void Dishes(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Стол после гостей", x, z, yaw);
            c.Put(Slot.Corner, "KitchenRoundTable", 0, 0, group: g);
            c.Put(Slot.Corner, "KitchenSpindleChair", .91f, -.47f, group: g, yaw: 141);
            c.Put(Slot.Surface, "EnamelKettle", -.22f, .05f, .79f, 51, g);
            c.Put(Slot.Surface, "Thermos", .16f, .19f, .79f, -7, g);
            c.Put(Slot.Surface, "EnamelMug", .27f, -.15f, .79f, 22, g);
            c.Vary(Slot.Surface, -.045f, -.20f, .79f, 17, g, "ToyTeaSet", "SoupPot", "CanningJars");
        }
    }
}
