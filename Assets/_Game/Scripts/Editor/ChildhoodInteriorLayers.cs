using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private static void LayerInterior(string id, Composition c)
        {
            switch (id)
            {
                case "hall-shoes":
                    WaitingBench(c, -5.40f, 1.96f, 19);
                    c.Put(Slot.Floor, "KenneyClosedBox", 4.48f, -2.72f, yaw: -19);
                    break;
                case "hall-clock":
                    WaitingBench(c, 5.22f, -2.01f, -28);
                    c.Put(Slot.Floor, "KenneyFicus", -4.59f, 2.45f);
                    break;
                case "playroom-truck":
                    PlayTable(c, 5.23f, -2.06f, -12);
                    c.Put(Slot.Floor, "KenneyTeddy", -3.81f, 1.17f, .061f, -31);
                    Accent(c, -4.10f, 3.75f, "C5DDAE", true);
                    break;
                case "playroom-rabbit":
                    PlayTable(c, -4.74f, -2.04f, 12);
                    c.Put(Slot.Floor, "LivingRoomRug", -4.74f, -2.18f, yaw: -8, scale: 1.15f);
                    c.Put(Slot.Floor, "BoardGame", -2.74f, -1.36f, yaw: -15);
                    c.Put(Slot.Floor, "WoodBuildingBlocks", -2.30f, -1.12f, yaw: 32);
                    c.Put(Slot.Floor, "KenneyOpenBox", 4.53f, -2.69f, yaw: -33);
                    Accent(c, -4.30f, -1.96f, "B2AFCD", true);
                    break;
                case "toys-corner":
                    PlayTable(c, 5.15f, 2.15f, 18);
                    c.Put(Slot.Corner, "KenneyBunkBed", 6.42f, -3.55f, yaw: 16);
                    c.Put(Slot.Floor, "KenneyClosedBox", -4.82f, 2.07f);
                    break;
                case "storage-stacks":
                    Utility(c, 5.52f, 2.27f, 5);
                    Boxes(c, -4.90f, -2.75f);
                    Accent(c, 4.96f, 2.15f, "D5B993", false);
                    break;
                case "storage-paper":
                    Washroom(c, 5.33f, 2.16f);
                    Boxes(c, -4.97f, -2.75f);
                    Accent(c, 5.15f, 2.15f, "93C6B9", true);
                    break;
                case "living-set":
                    Reading(c, 5.25f, -2.06f, 158);
                    c.Put(Slot.Floor, "KenneyFicus", -4.33f, 1.48f);
                    Accent(c, -5.33f, 3.24f, "D9B081", false);
                    break;
                case "living-after":
                    Kitchen(c, -5.91f, 2.18f, 8);
                    c.Put(Slot.Floor, "KenneyOpenBox", 4.75f, -2.22f);
                    Accent(c, -5.60f, 2.24f, "FFD6A0", false);
                    break;
                case "sonya-stacks":
                    Reading(c, -5.29f, -2.18f, 155);
                    c.Put(Slot.Floor, "KenneySchoolbooks", 4.86f, 2.55f, yaw: 15);
                    Accent(c, -4.95f, 2.52f, "A5B9CF", true);
                    break;
                case "sonya-window":
                    Reading(c, 5.33f, 2.30f, -24);
                    c.Put(Slot.Floor, "KenneyFicus", -4.39f, 4.20f);
                    Accent(c, -4.81f, 3.15f, "9ABFDA", true);
                    break;
                case "photographs-wall":
                    MemoryTable(c, 5.13f, 2.18f, -17);
                    Reading(c, -5.26f, 2.35f, 27);
                    c.Put(Slot.Floor, "KenneyFicus", 6.12f, -2.51f);
                    c.Put(Slot.Floor, "NewspaperSheets", -4.12f, 2.25f, yaw: 23);
                    Accent(c, 4.80f, 2.49f, "DFBA93", true);
                    break;
                case "televisions-single":
                    WaitingBench(c, -5.20f, -2.04f, 37);
                    c.Put(Slot.Floor, "KenneyOpenBox", 4.31f, 2.38f);
                    Accent(c, 5.20f, 2.47f, "81BECD", true);
                    break;
                case "televisions-twins":
                    WaitingBench(c, -4.93f, 2.14f, 152);
                    Boxes(c, 5.23f, -2.23f);
                    Accent(c, -4.92f, 2.33f, "8DA5D6", false);
                    break;
                case "wardrobes":
                    Reading(c, -5.41f, 2.05f, 18);
                    Boxes(c, 5.08f, -2.05f);
                    Accent(c, -4.93f, 2.58f, "CBA193", true);
                    break;
                case "gift-room":
                    PlayTable(c, 5.40f, -2.13f, -7);
                    c.Put(Slot.Floor, "KenneyTeddy", -2.57f, -.62f, yaw: 45);
                    break;
                case "keepsake-room":
                    MemoryTable(c, -5.26f, 2.08f, 10);
                    c.Put(Slot.Floor, "KenneyFicus", 4.70f, -2.68f);
                    break;
                case "exchange":
                    Kitchen(c, 5.80f, 2.22f, -5);
                    Boxes(c, -5.46f, -2.36f);
                    break;
                case "lost-corner":
                    Boxes(c, -5.28f, -2.67f);
                    c.Put(Slot.Floor, "KenneyOpenBox", 4.58f, 2.34f, yaw: 28);
                    Accent(c, -4.91f, -2.63f, "9DA8C1", true);
                    break;
                case "photo-event":
                    MemoryTable(c, -5.20f, 2.11f, 18);
                    c.Put(Slot.Floor, "KenneySchoolbooks", 4.73f, -2.32f, yaw: 15);
                    break;
                case "dinner-arena":
                    MemoryTable(c, 5.28f, 2.10f, -10);
                    c.Put(Slot.Floor, "KenneyClosedBox", -5.13f, -2.09f, yaw: -19);
                    Accent(c, 5.23f, 2.20f, "DBA681", false);
                    break;
            }
        }

        private static void WaitingBench(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Скамья у прохода", x, z, yaw);
            c.Put(Slot.Corner, "KenneyLowBench", 0, 0, group: g);
            c.Vary(Slot.Surface, -.20f, -.015f, .471f, 16, g, "KenneySchoolbooks", "OpenDiary", "FoldedBlankets");
            c.Put(Slot.Floor, "KenneyFicus", .84f, .10f, group: g);
            c.Put(Slot.Floor, "KenneyWasteBasket", -.66f, -.05f, group: g);
        }

        private static void PlayTable(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Стол с игрушками", x, z, yaw);
            c.Put(Slot.Obstacle, "KenneyTableclothTable", 0, 0, group: g);
            c.Put(Slot.Surface, "KenneyTeddy", -.55f, .205f, .753f, 22, g);
            c.Put(Slot.Surface, "WoodBuildingBlocks", .05f, .10f, .753f, -22, g);
            c.Vary(Slot.Surface, .57f, -.13f, .753f, 22, g, "ToyPiano", "TinToyRobot", "KenneySchoolbooks");
            c.Put(Slot.Floor, "KenneyOpenBox", -.77f, -.78f, yaw: 18, group: g);
        }

        private static void Reading(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Низкая полка с книгами", x, z, yaw);
            c.Put(Slot.Wall, "KenneyLowBookcase", 0, 0, group: g);
            c.Put(Slot.Surface, "KenneySchoolbooks", -.19f, .05f, .89f, 7, g);
            c.Vary(Slot.Surface, .22f, -.04f, .89f, -13, g, "PottedAloe", "PocketRadio", "ToyDrum");
            c.Put(Slot.Floor, "KenneyClosedBox", .55f, -.42f, yaw: -18, group: g);
        }

        private static void MemoryTable(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Скатерть и оставленные вещи", x, z, yaw);
            c.Put(Slot.Obstacle, "KenneyTableclothTable", 0, 0, group: g);
            c.Put(Slot.Surface, "FamilyAlbum", -.48f, -.08f, .753f, -15, g);
            c.Put(Slot.Surface, "EnamelMug", .09f, -.17f, .753f, 29, g);
            c.Put(Slot.Surface, "FlowerJar", .58f, .19f, .753f, 15, g);
            c.Vary(Slot.Surface, .48f, -.20f, .753f, 13, g, "FilmCamera", "CassetteRecorder", "Eyeglasses");
            c.Put(Slot.Floor, "KenneyOpenBox", .69f, -.65f, yaw: 21, group: g);
        }

        private static void Boxes(Composition c, float x, float z)
        {
            Transform g = c.Group("Картон и бумага", x, z);
            c.Put(Slot.Floor, "KenneyOpenBox", -.28f, .10f, yaw: -22, group: g);
            c.Put(Slot.Floor, "KenneyClosedBox", .34f, .15f, yaw: 15, group: g);
            c.Put(Slot.Floor, "NewspaperSheets", .05f, -.34f, yaw: -33, group: g);
        }

        private static void Utility(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Место для стирки", x, z, yaw);
            c.Put(Slot.Corner, "KenneyWasher", 0, 0, group: g);
            c.Put(Slot.Surface, "FoldedBlankets", -.12f, .056f, .873f, -12, g);
            c.Put(Slot.Floor, "KenneyWasteBasket", .61f, -.23f, group: g);
            c.Put(Slot.Floor, "Washboard", -.56f, -.14f, yaw: 15, group: g);
        }

        private static void Washroom(Composition c, float x, float z)
        {
            Transform g = c.Group("Старая ванная", x, z, 7);
            c.Put(Slot.Obstacle, "KenneyBathtub", .13f, .12f, group: g);
            c.Put(Slot.Corner, "KenneyWashbasin", 1.16f, -.38f, group: g);
            c.Put(Slot.Floor, "EnamelBucket", -.52f, -.56f, group: g);
            c.Put(Slot.Floor, "TinDustpan", .05f, -.66f, group: g);
        }

        private static void Kitchen(Composition c, float x, float z, float yaw)
        {
            Transform g = c.Group("Кухонная линия", x, z, yaw);
            c.Put(Slot.Wall, "KenneyFridge", -1.24f, .14f, group: g);
            c.Put(Slot.Wall, "KenneyKitchenDrawers", -.34f, .025f, group: g);
            c.Put(Slot.Wall, "KenneyStove", .53f, -.10f, group: g);
            c.Put(Slot.Wall, "KenneyKitchenSink", 1.44f, -.08f, group: g);
            c.Put(Slot.Surface, "SoupPot", .60f, -.19f, .89f, 17, g);
            c.Put(Slot.Surface, "CanningJars", -.32f, .031f, .88f, 4, g);
            c.Put(Slot.Floor, "KenneyWasteBasket", 1.30f, -.67f, group: g);
        }

        private static void Accent(Composition c, float x, float z, string tint, bool dust)
        {
            Transform group = c.Group("Боковой свет", x, z);
            var light = Node(group, "Рассеянный свет", new Vector3(.20f, 3.02f, .84f)).gameObject.AddComponent<Light>();
            ColorUtility.TryParseHtmlString("#" + tint, out Color color);
            light.type = LightType.Spot;
            light.color = color;
            light.range = 6.5f;
            light.spotAngle = 83f;
            light.innerSpotAngle = 28f;
            light.intensity = 1.15f;
            light.transform.localRotation = Quaternion.LookRotation(new Vector3(-.84f, -2.85f, -1.72f));
            if (!dust)
                return;

            var particles = Node(group, "Пыль в свете", new Vector3(-.32f, 1.15f, -.60f))
                .gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.duration = 8f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.025f, .09f);
            main.startSize = new ParticleSystem.MinMaxCurve(.018f, .038f);
            main.startColor = new Color(.90f, .85f, .72f, .42f);
            main.maxParticles = 24;
            var emission = particles.emission;
            emission.rateOverTime = 3.0f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.45f, 1.72f, 2.65f);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ExistingMaterials + "Dust.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
