using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Art;
using FamilyPortrait.Characters;
using FamilyPortrait.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ApartmentSet;

namespace FamilyPortrait.Editor
{
    internal static class CharacterShowcaseBuilder
    {
        private const string ScenePath = InitialPrototypeBuilder.Root + "/Scenes/CharacterShowcase.unity";
        private static readonly Color Ink = PrototypeArt.Hex("#171B19");
        private static readonly Color Text = PrototypeArt.Hex("#E1D8C6");
        private static readonly Color QuietText = PrototypeArt.Hex("#AAA894");
        private static readonly Color Rust = PrototypeArt.Hex("#CE866D");

        [MenuItem("Family Portrait/Setup/Create Character Showcase")]
        private static void CreateFromMenu()
        {
            if (File.Exists(ScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Create();
        }

        public static void Create()
        {
            if (File.Exists(ScenePath))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = PrototypeArt.Hex("#999A91");
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.14f;
            var art = new PrototypeArt();
            Stage(art);

            GameObject prefab = HeroAssetsBuilder.LoadOrCreate();
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var hero = actor.GetComponent<HeroRig>();

            Camera camera = InitialPrototypeBuilder.CameraFor("Showcase camera", new Vector3(1.7f, 1.49f, 2.45f),
                new Vector3(0, .955f, 0), 42f);
            camera.orthographic = true;
            camera.orthographicSize = 1.12f;
            camera.backgroundColor = PrototypeArt.Hex("#212622");
            camera.rect = new Rect(.237f, 0, .763f, 1);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            InitialPrototypeBuilder.PostProcessing(art.Profile("Character Showcase Look", 0.12f, 0.13f));

            Transform marks = Group(null, "Orthographic viewpoints");
            (Transform, float)[] poses =
            {
                (Mark(marks, "Front", new Vector3(0, 1.19f, 2.65f), new Vector3(0, .93f, 0)), 1.1f),
                (Mark(marks, "Rear", new Vector3(0, 1.24f, -2.44f), new Vector3(0, .93f, 0)), 1.1f),
                (Mark(marks, "Profile", new Vector3(2.62f, 1.24f, 0), new Vector3(0, .93f, 0)), 1.1f),
                (Mark(marks, "Three quarter", new Vector3(1.7f, 1.49f, 2.45f), new Vector3(0, .955f, 0)), 1.12f),
                (Mark(marks, "Face", new Vector3(.18f, 1.67f, 2.06f), new Vector3(-.004f, 1.563f, .039f)), 0.337f),
                (Mark(marks, "Gameplay · 60°", new Vector3(2.0f, 7.83f, 3.8f), new Vector3(0, .40f, 0)), 3.12f)
            };
            var wave = CreateWave();
            ConfigureView(new PrototypeUI(), hero, camera, wave, poses);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            Debug.Log("Family Portrait: standalone character showcase and hero prefab created.");
        }

        private static void Stage(PrototypeArt art)
        {
            Transform stage = Group(null, "Practice room");
            Box(stage, "Concrete slab", 0, -.16f, 0, 6.7f, .32f, 5.85f, art.CorridorPaint);
            for (int i = 0; i < 12; i++)
            {
                float x = -3.1f + i * .56f;
                Box(stage, "Scuffed floorboard", x, -.011f, 0, .546f, .024f, 5.70f, i % 4 == 0 ? art.Wood : art.Floor);
                float z = -.95f + .61f * (i % 4);
                Box(stage, "Board seam", x, .002f, z, .51f, .006f, .009f, art.Bakelite);
            }

            Box(stage, "Back wall · faded wallpaper", 0, 1.34f, -2.78f, 6.7f, 2.68f, .12f, art.Wallpaper);
            Box(stage, "Left wall · damp plaster", -3.26f, 1.34f, 0, .14f, 2.68f, 5.6f, art.HallPaint);
            Box(stage, "Right wall · exposed plaster", 3.24f, 1.34f, -1.32f, .13f, 2.68f, 2.8f, art.Plaster);
            Box(stage, "Back paint line", 0, .42f, -2.695f, 6.55f, .77f, .025f, art.HallPaint);
            Box(stage, "Back dado", 0, .81f, -2.67f, 6.53f, .084f, .091f, art.Wood);
            Box(stage, "Back skirting", 0, .093f, -2.67f, 6.53f, .15f, .081f, art.Wood);
            Box(stage, "Left skirting", -3.155f, .11f, 0, .13f, .17f, 5.56f, art.Wood);

            Transform mirror = Group(stage, "Desilvered mirror", new Vector3(-1.27f, 1.49f, -2.61f));
            mirror.localRotation = Quaternion.Euler(0, 4f, -2.4f);
            Box(mirror, "Walnut frame", 0, 0, -.03f, .91f, 1.37f, .115f, art.Wood);
            Box(mirror, "Old glass", 0, 0, .038f, .76f, 1.23f, .036f, art.MirrorBack);
            for (int i = 0; i < 5; i++)
            {
                Box(mirror, "Lost silver near edge", -.343f + i * .033f, -.34f + i * .154f, .059f,
                    .066f, .32f, .008f, i % 2 == 0 ? art.Aluminum : art.DullGlass)
                    .localRotation = Quaternion.Euler(0, 0, 24f + i * 6f);
            }
            Box(mirror, "Scratched glass", .21f, -.2f, .060f, .007f, .71f, .008f, art.Aluminum)
                .localRotation = Quaternion.Euler(0, 0, 19f);

            Transform desk = Group(stage, "Radio desk", new Vector3(1.85f, 0, -2.16f));
            Box(desk, "Desk top", 0, .82f, 0, 1.42f, .12f, .59f, art.Wood);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(desk, "Desk leg", x * .61f, .39f, z * .225f, .094f, .79f, .089f, art.Wood);
            Box(desk, "Receiver", -.35f, 1.00f, -.08f, .55f, .24f, .25f, art.Bakelite);
            Box(desk, "Receiver face", -.35f, 1.01f, .059f, .506f, .18f, .04f, art.Aluminum);
            Box(desk, "Receiver dial", -.37f, 1.065f, .085f, .30f, .044f, .016f, art.Screen);
            for (int i = 0; i < 3; i++)
            {
                Box(desk, "Cassette case", .32f, .91f + i * .043f, -.031f, .26f, .037f, .172f,
                    i == 1 ? art.Burgundy : art.Bakelite).localRotation = Quaternion.Euler(0, i * 12 - 9, 0);
            }
            Box(desk, "Radio wire pitch", -.64f, .96f, -.066f, .025f, .21f, .019f, art.Black)
                .localRotation = Quaternion.Euler(0, 0, -21f);

            Transform stool = Group(stage, "Old stool", new Vector3(-1.83f, 0, .81f));
            stool.localRotation = Quaternion.Euler(0, -13f, 0);
            Box(stool, "Seat", 0, .465f, 0, .45f, .085f, .42f, art.Wood);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(stool, "Stool leg", x * .167f, .236f, z * .16f, .058f, .46f, .058f, art.Wood);
            Box(stool, "Folded newspaper", .016f, .517f, -.038f, .283f, .023f, .226f, art.Paper);
            Box(stage, "Floor mat", 1.96f, .014f, .48f, .83f, .021f, 1.29f, art.Charcoal)
                .localRotation = Quaternion.Euler(0, -12f, 0);

            Transform key = Group(stage, "Window key and hard shadow", new Vector3(2.0f, 3.38f, 2.96f));
            key.rotation = Quaternion.LookRotation(new Vector3(0f, .85f, 0f) - key.position);
            Light directional = key.gameObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.color = PrototypeArt.Hex("#F3D5BC");
            directional.intensity = 1.34f;
            directional.shadows = LightShadows.Hard;
            directional.shadowStrength = .69f;
            Point(stage, "Cool plaster bounce", new Vector3(-1.65f, 2.65f, .4f), "#BDCAC3", 2.15f, 5.5f);
            Point(stage, "Cold silhouette rim", new Vector3(.48f, 2.12f, -1.36f), "#A4C6CA", 2.2f, 4.65f);
            Point(stage, "Desk practical", new Vector3(1.47f, 1.42f, -1.77f), "#E9AE7A", .82f, 2.3f);
        }

        private static ScreamWavePreview CreateWave()
        {
            string path = InitialPrototypeBuilder.Root + "/Art/Materials/Hero/Scream Ribbon.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("FamilyPortrait/ScreamRibbon"));
                AssetDatabase.CreateAsset(material, path);
            }

            var wave = Group(null, "Pressure ribbon preview").gameObject.AddComponent<ScreamWavePreview>();
            var renderer = wave.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return wave;
        }

        private static Transform Mark(Transform parent, string name, Vector3 position, Vector3 at)
        {
            Transform view = Group(parent, name, position);
            view.rotation = Quaternion.LookRotation(at - position);
            return view;
        }

        private static void ConfigureView(PrototypeUI ui, HeroRig hero, Camera camera, ScreamWavePreview wave,
            (Transform turn, float size)[] poses)
        {
            RectTransform canvas = ui.CanvasFor("Character showcase controls");
            RectTransform backing = PrototypeUI.Region(canvas, "Side panel", Vector2.zero, Vector2.zero, Vector2.zero);
            backing.anchorMax = new Vector2(.237f, 1f);
            backing.offsetMin = backing.offsetMax = Vector2.zero;
            Image background = backing.gameObject.AddComponent<Image>();
            background.color = Ink;
            background.raycastTarget = false;
            var column = PrototypeUI.Region(canvas, "Controls", new Vector2(0, .5f), new Vector2(27, 0), Vector2.zero);
            Label(column, "Главный герой", 31, 388, Text, 40);
            Label(column, "РАКУРС", 15, 322, Rust);
            var viewButtons = Grid(ui, column, new[] { "Спереди", "Сзади", "Сбоку", "Три четверти", "Лицо", "Игровая 60°" }, 282);
            Label(column, "ДВИЖЕНИЕ", 15, 142, Rust);
            var motionButtons = Grid(ui, column, new[] { "Покой", "Шаг", "Бег", "Крик", "Удар", "Падение" }, 105);
            Label(column, "ВЫРАЖЕНИЕ", 15, -33, Rust);
            var expressionButtons = Grid(ui, column, new[] { "Нейтральное", "Моргание", "Страх", "Злость", "Крик (лицо)", "Боль" }, -70);
            Label(column, "ФОРМА ИМПУЛЬСА", 15, -209, Rust);
            var waveButtons = Grid(ui, column, new[] { "Дуги", "Разлом", "Резонанс" }, -245, 3, 93);
            Button headphones = MakeButton(ui, column, "Наушники", 0, -304, 145);
            Label(column, "Крик работает во время шага и бега.", 15, -365, QuietText, 32);

            var controls = canvas.gameObject.AddComponent<CharacterShowcase>();
            InitialPrototypeBuilder.Configure(controls, ("hero", hero), ("previewCamera", camera), ("wave", wave),
                ("headphonesButton", headphones));
            var serialized = new SerializedObject(controls);
            SerializedProperty views = serialized.FindProperty("views");
            views.arraySize = poses.Length;
            for (int i = 0; i < poses.Length; i++)
            {
                SerializedProperty value = views.GetArrayElementAtIndex(i);
                value.FindPropertyRelative("pose").objectReferenceValue = poses[i].turn;
                value.FindPropertyRelative("orthographicSize").floatValue = poses[i].size;
            }

            Wire(serialized.FindProperty("viewButtons"), viewButtons, controls.SelectView);
            Wire(serialized.FindProperty("motionButtons"), motionButtons, controls.SelectMotion);
            Wire(serialized.FindProperty("expressionButtons"), expressionButtons, controls.SelectExpression);
            Wire(serialized.FindProperty("waveButtons"), waveButtons, controls.SelectWave);
            UnityEventTools.AddPersistentListener(headphones.onClick, controls.ToggleHeadphones);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Wire(SerializedProperty references, Button[] buttons, UnityEngine.Events.UnityAction<int> action)
        {
            references.arraySize = buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
            {
                references.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                UnityEventTools.AddIntPersistentListener(buttons[i].onClick, action, i);
            }
        }

        private static Button[] Grid(PrototypeUI ui, RectTransform column, string[] titles, int top, int columns = 2,
            int width = 145)
        {
            return titles.Select((title, i) => MakeButton(ui, column, title, (i % columns) * (width + 8),
                top - 46 * (i / columns), width)).ToArray();
        }

        private static Button MakeButton(PrototypeUI ui, RectTransform column, string title, int x, int y, int width)
        {
            Button button = ui.Button(column, title, new Vector2(0, .5f), new Vector2(x, y), width);
            ((RectTransform)button.transform).sizeDelta = new Vector2(width, 38);
            var caption = button.GetComponentInChildren<Text>();
            caption.fontSize = 17;
            ((RectTransform)caption.transform).sizeDelta = new Vector2(width - 20, 33);
            button.targetGraphic.color = PrototypeArt.Hex("#272B25");
            return button;
        }

        private static void Label(RectTransform column, string text, int size, int y, Color color, int height = 29)
        {
            RectTransform row = PrototypeUI.Region(column, text, new Vector2(0, .5f),
                new Vector2(0, y), new Vector2(304, height));
            var label = row.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.raycastTarget = false;
        }
    }
}
