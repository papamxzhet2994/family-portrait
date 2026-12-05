using System;
using System.IO;
using FamilyPortrait.Audio;
using FamilyPortrait.Characters;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ChildhoodAssets;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodShowcaseBuilder
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public const string RoomPath = Rooms + "/ChildhoodRoom_01.prefab";
        public const string ScenePath = Root + "/Scenes/Development/ChildhoodShowcase.unity";

        [MenuItem("Family Portrait/Setup/Create Childhood Showcase")]
        private static void CreateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ChildhoodAssets.Build();
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPath);
            if (room == null)
                room = CreateRoom();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(room, scene);
            var camera = InitialPrototypeBuilder.CameraFor("Childhood · orthographic camera", new Vector3(6, 18, -12),
                new Vector3(0, .70f, 0), 39f);
            camera.backgroundColor = PrototypeArt.Hex("#171B19");
            camera.allowHDR = true;
            camera.farClipPlane = 64f;
            Transform hero = PlaceHero(camera);
            var frame = camera.gameObject.AddComponent<RoomCameraFrame>();
            InitialPrototypeBuilder.Configure(frame, ("follow", hero));
            frame.Fit();
            SetupSceneLight();
            InitialPrototypeBuilder.PostProcessing(AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath));
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer);
            InitialPrototypeBuilder.Configure(instance.AddComponent<AudioPreferences>(), ("mixer", mixer));
            CreateControls(instance);
            camera.transform.SetAsFirstSibling();
            Selection.activeGameObject = instance;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}");
            AssetDatabase.SaveAssets();
            Debug.Log("Family Portrait: created the playable Childhood showcase and the reusable room.");
        }

        private static GameObject CreateRoom()
        {
            Transform root = Node(null, "ChildhoodRoom_01");
            try
            {
                LayoutEnvelope(root);
                var (curtain, screen) = Furnish(root);
                Atmosphere(root, curtain, screen);
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, RoomPath) ??
                    throw new IOException($"Could not save {RoomPath}");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        internal static void LayoutEnvelope(Transform root)
        {
            Transform floor = Node(root, "Floor · 16 × 12 m", layer: Solid);
            Box(floor, new Vector3(0, -.09f, 0), new Vector3(16f, .18f, 12f));
            for (int x = -7; x <= 7; x += 2)
            for (int z = -5; z <= 5; z += 2)
                Module("FloorTile", floor, new Vector3(x, 0, z)).GetComponent<BoxCollider>().enabled = false;

            Transform walls = Node(root, "Walls and openings");
            Wall(walls, "North", new Vector3(0, 0, 6.11f), 0f, 8f, false, DoorState.Blocked);
            Wall(walls, "South", new Vector3(0, 0, -6.11f), 180f, 8f, true, DoorState.Closed);
            Wall(walls, "West", new Vector3(-8.11f, 0, 0), -90f, 6f, false, DoorState.Closed);
            Wall(walls, "East", new Vector3(8.11f, 0, 0), 90f, 6f, true, DoorState.Closed);

            foreach (float x in new[] { -8.11f, 8.11f })
            foreach (float z in new[] { -6.11f, 6.11f })
                Module(x < 0 && z > 0 ? "WallCorner" : "WallCornerCut", walls, new Vector3(x, 0, z));
        }

        private static void Wall(Transform walls, string direction, Vector3 position, float yaw,
            float span, bool cut, DoorState initial)
        {
            string suffix = cut ? "Cut" : "";
            Transform wall = Node(walls, direction, position);
            wall.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (float sign in new[] { -1f, 1f })
            {
                for (float end = 2f; end < span; end += 2f)
                    Module($"WallStraight{suffix}", wall, new Vector3(sign * end, 0, 0));
                Transform terminator = Module($"WallStraight{suffix}", wall, new Vector3(sign * (span - .5f), 0, 0));
                terminator.localScale = new Vector3(.5f, 1f, 1f);
            }

            Transform doorway = Node(wall, "Doorway and recess");
            Module($"WallWithDoor{suffix}", doorway);
            Module("DoorSill", doorway);
            Module($"DoorRecess{suffix}", doorway);
            Transform door = Module($"Door{suffix}", doorway);
            var behavior = door.GetComponent<RoomDoor>();
            var fields = new SerializedObject(behavior);
            fields.FindProperty("state").enumValueIndex = (int)initial;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(behavior);
            if (initial == DoorState.Blocked)
                ((GameObject)fields.FindProperty("lockIndicator").objectReferenceValue).SetActive(true);

            Transform infill = Module($"WallStraight{suffix}", wall);
            infill.name = "Wall infill";
            infill.gameObject.SetActive(false);
            var opening = wall.gameObject.AddComponent<RoomOpening>();
            InitialPrototypeBuilder.Configure(opening, ("doorway", doorway.gameObject), ("wall", infill.gameObject), ("door", behavior));
        }

        private static (Transform curtain, Renderer television) Furnish(Transform root)
        {
            Transform architecture = Node(root, "Furnishings · architecture");
            Prop("Window", architecture, new Vector3(-4.37f, 1.938f, 5.889f));
            var curtain = Prop("Curtain", architecture, new Vector3(-5.28f, 2.778f, 5.637f), -3f);
            Prop("Radiator", architecture, new Vector3(-3.92f, 0, 5.60f));
            Prop("Outlet", architecture, new Vector3(5.89f, .31f, 5.967f));
            Prop("Outlet", architecture, new Vector3(-7.968f, .34f, -3.50f), -90f);
            Module("CeilingDecoration", architecture, new Vector3(-1.88f, 3.13f, 5.28f));
            Prop("PlasterPeel", architecture, new Vector3(1.46f, 1.50f, 5.993f)).localScale = new Vector3(.84f, 1.35f, 1f);
            Prop("PlasterPeel", architecture, new Vector3(-7.994f, 1.47f, 3.56f), -90f).localScale = new Vector3(1.24f, 1.41f, 1f);
            Prop("PlasterPeel", architecture, new Vector3(6.91f, 2.09f, 5.995f), 1f).localScale = Vector3.one * .55f;

            Transform bedroom = Node(root, "Furnishings · bed and wardrobe");
            Prop("Wardrobe", bedroom, new Vector3(-7.04f, 0, 4.65f), -88f);
            Prop("Bed", bedroom, new Vector3(-4.70f, 0, 3.41f), -5f);
            Prop("Nightstand", bedroom, new Vector3(-3.08f, 0, 4.56f), 6f);
            Prop("ToyRabbit", bedroom, new Vector3(-5.26f, .586f, 4.29f), -12f);
            Prop("Books", bedroom, new Vector3(-3.18f, .988f, 4.62f), -18f);
            Prop("PictureFamily", bedroom, new Vector3(-2.95f, 1.71f, 5.969f), -3f);
            Prop("DrawingPeople", bedroom, new Vector3(-2.35f, 2.30f, 5.962f)).localRotation = Quaternion.Euler(0, 0, 4f);
            Prop("DrawingHouse", bedroom, new Vector3(-1.78f, 1.97f, 5.972f)).localRotation = Quaternion.Euler(0, 0, -6f);
            Prop("PictureHall", bedroom, new Vector3(-7.964f, 1.94f, 2.23f), -90f);
            Prop("Poster", bedroom, new Vector3(-7.968f, 1.98f, -1.96f), -90f);
            Prop("DrawingHouse", bedroom, new Vector3(-7.963f, 1.47f, -3.05f), -91f);

            Transform study = Node(root, "Furnishings · desk and television");
            Prop("Desk", study, new Vector3(3.83f, 0, 4.87f), 2f);
            Prop("Chair", study, new Vector3(3.31f, 0, 3.75f), 162f);
            Prop("Lamp", study, new Vector3(3.28f, 1.084f, 4.86f));
            Prop("DeskItems", study, new Vector3(3.87f, 1.085f, 4.64f));
            Prop("Books", study, new Vector3(4.53f, 1.085f, 4.91f), 12f);
            Prop("WallClock", study, new Vector3(5.92f, 2.373f, 5.963f));
            Prop("Poster", study, new Vector3(2.71f, 2.15f, 5.967f)).localRotation = Quaternion.Euler(0, 0, -5f);
            Prop("PictureFamily", study, new Vector3(3.53f, 1.86f, 5.966f)).localRotation = Quaternion.Euler(0, 0, 2f);
            Prop("DrawingPeople", study, new Vector3(4.27f, 2.16f, 5.964f)).localRotation = Quaternion.Euler(0, 0, 6f);
            var stand = Node(study, "Television cabinet assembly", new Vector3(6.23f, 0, 2.73f));
            stand.localRotation = Quaternion.Euler(0, -22f, 0);
            Prop("TVStand", stand, Vector3.zero);
            Prop("Television", stand, new Vector3(0, .69f, 0));
            var screen = Prop("TelevisionScreen", stand, new Vector3(0, .69f, 0)).GetComponentInChildren<MeshRenderer>();
            Prop("WireDrop", stand, new Vector3(.54f, 0, .32f));
            Prop("LooseWire", study, new Vector3(6.75f, 0, 3.16f), -76f);
            Prop("LooseWire", study, new Vector3(4.80f, 0, 5.23f), -17f);

            Transform floor = Node(root, "Furnishings · play area");
            Prop("Rug", floor, new Vector3(-.26f, 0, -.91f), 2f);
            Prop("Obstacle", floor, new Vector3(-5.44f, 0, -2.63f), -11f);
            Prop("DecorativeProp", floor, new Vector3(-5.48f, .613f, -2.65f), 29f);
            Prop("CardboardBoxes", floor, new Vector3(6.10f, 0, -3.24f), -17f);
            Prop("ToyTruck", floor, new Vector3(3.3f, 0, -3.25f), 21f);
            Prop("Books", floor, new Vector3(-6.02f, 0, -1.95f), 40f);
            Prop("ToyRabbit", floor, new Vector3(-6.97f, 0, .99f), -70f).localScale = Vector3.one * .72f;
            return (curtain, screen);
        }

        private static void Atmosphere(Transform root, Transform curtain, Renderer screen)
        {
            Transform atmosphere = Node(root, "Atmosphere and room lights");
            Light fill = Module("RoomLight", atmosphere, new Vector3(.38f, 3.57f, -1.78f)).GetComponent<Light>();
            TuneCenterFill(fill);
            Light lamp = Spot(atmosphere, "Desk · tungsten", new Vector3(3.30f, 1.61f, 4.78f),
                new Vector3(3.66f, .67f, 4.37f), "#FFC181", 4.7f, 5.8f, 97f);
            Spot(atmosphere, "Window · cold falloff", new Vector3(-4.38f, 2.61f, 5.68f),
                new Vector3(-3.70f, .26f, .10f), "#B6D7E5", 4.5f, 8.9f, 75f);
            Spot(atmosphere, "CRT · phosphor", new Vector3(6.06f, 1.255f, 2.048f),
                new Vector3(4.45f, .02f, .11f), "#84C7BE", 2.85f, 5.8f, 83f);
            Dust(atmosphere);

            Sound(atmosphere, "Apartment tone", Vector3.zero, "Ambience/Refrigerator and pipes.wav", "Ambience", .24f, true, true, 0f);
            Sound(atmosphere, "Television static", new Vector3(6.11f, 1.21f, 2.45f),
                "Ambience/Distant television.wav", "Ambience", .17f, true, true, .76f);
            Sound(atmosphere, "Muted string motif", Vector3.zero, "Music/Detuned strings.wav", "Music", .083f, true, true, 0f);
            var creak = Sound(atmosphere, "Building shifts", new Vector3(-7.64f, 2.6f, 4.8f),
                "SFX/Dry door hinge.wav", "Ambience", .15f, false, false, .62f);
            creak.pitch = .64f;
            var voices = Sound(atmosphere, "Through the wall", new Vector3(.12f, 1.30f, 7.12f),
                "Voice/Indistinct family murmurs.wav", "Voice", .10f, false, false, .68f);
            var motion = atmosphere.gameObject.AddComponent<RoomAtmosphere>();
            InitialPrototypeBuilder.Configure(motion, ("lamp", lamp), ("curtain", curtain), ("television", screen),
                ("building", creak), ("distantVoices", voices));
        }

        private static Light Spot(Transform group, string name, Vector3 position, Vector3 target,
            string color, float intensity, float range, float cone)
        {
            var light = Node(group, name, position).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = cone;
            light.innerSpotAngle = cone * .48f;
            light.range = range;
            light.intensity = intensity;
            light.color = PrototypeArt.Hex(color);
            light.transform.localRotation = Quaternion.LookRotation(target - position);
            return light;
        }

        private static void Dust(Transform atmosphere)
        {
            var item = Node(atmosphere, "Dust in window light", new Vector3(-4.12f, 1.90f, 3.91f));
            var particles = item.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 13f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSize = new ParticleSystem.MinMaxCurve(.014f, .041f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.014f, .037f);
            main.startColor = new Color(.93f, .89f, .78f, .45f);
            main.maxParticles = 48;
            var emission = particles.emission;
            emission.rateOverTime = 3.5f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.23f, 1.41f, 2.92f);
            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = .091f;
            noise.frequency = .29f;
            noise.scrollSpeed = .074f;
            var renderer = item.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = DustMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public static void TuneCenterFill(Light fill)
        {
            fill.name = "Center bounce";
            fill.intensity = 2.45f;
            fill.color = PrototypeArt.Hex("#B9D2D1");
        }

        private static Transform PlaceHero(Camera camera)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.GameplayPath);
            if (prefab == null)
                throw new FileNotFoundException("The optimized Young Man prefab is required.", YoungManHeroBuilder.GameplayPath);
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(prefab, camera.gameObject.scene);
            hero.transform.SetPositionAndRotation(new Vector3(-.58f, .008f, -.68f), Quaternion.Euler(0, 151f, 0));
            hero.transform.localScale = Vector3.one * (1.75f / 1.80f);
            Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            hero.AddComponent<AudioListener>();
            InitialPrototypeBuilder.Configure(hero.GetComponent<GameplayHeroMotor>(), ("view", camera.transform));
            return hero.transform;
        }

        private static void SetupSceneLight()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = PrototypeArt.Hex("#818D8B");
            RenderSettings.ambientEquatorColor = PrototypeArt.Hex("#59655E");
            RenderSettings.ambientGroundColor = PrototypeArt.Hex("#51463E");
            var key = Node(null, "Daylight · high window").gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(48f, 162f, 0);
            key.intensity = 1.12f;
            key.color = PrototypeArt.Hex("#C6D9E3");
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .72f;
            RenderSettings.sun = key;
        }

        private static void CreateControls(GameObject room)
        {
            var ui = new PrototypeUI();
            RectTransform canvas = ui.CanvasFor("Childhood controls");
            Label(canvas, "Room name", "ДЕТСКАЯ", new Vector2(0, 1), new Vector2(32, -40), new Vector2(246, 40), 26, FontStyle.Bold);
            Label(canvas, "Control help", "WASD / стик — движение   ·   Shift / L3 — бег   ·   E / Y — крик",
                new Vector2(0, 1), new Vector2(32, -74), new Vector2(630, 26), 15, FontStyle.Normal);

            string[] names = { "North", "West", "South", "East" };
            string[] captions = { "Север", "Запад", "Юг", "Восток" };
            var openings = room.GetComponentsInChildren<RoomOpening>();
            for (int i = 0; i < names.Length; i++)
            {
                var opening = Array.Find(openings, item => item.name == names[i]);
                Button button = ui.Button(canvas, captions[i], new Vector2(.5f, 0), new Vector2((i - 1.5f) * 167f, 31f), 160f);
                ((RectTransform)button.transform).sizeDelta = new Vector2(160f, 39f);
                Text caption = button.GetComponentInChildren<Text>();
                caption.fontSize = 17;
                caption.text = $"{captions[i]} · {(i == 0 ? "заперта" : "закрыта")}";
                var preview = button.gameObject.AddComponent<DoorPreviewButton>();
                InitialPrototypeBuilder.Configure(preview, ("opening", opening), ("caption", caption), ("direction", captions[i]));
                UnityEventTools.AddPersistentListener(button.onClick, preview.Cycle);
            }
        }

        private static void Label(RectTransform canvas, string name, string text, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, FontStyle style)
        {
            var caption = PrototypeUI.Region(canvas, name, anchor, position, size).gameObject.AddComponent<Text>();
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontSize = fontSize;
            caption.fontStyle = style;
            caption.alignment = TextAnchor.MiddleLeft;
            caption.color = PrototypeArt.Hex("#E1D2B5");
            caption.text = text;
            caption.raycastTarget = false;
        }
    }
}
