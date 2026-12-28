using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Audio;
using FamilyPortrait.Interaction;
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
    internal static class InitialPrototypeBuilder
    {
        public const string Root = "Assets/_Game";
        public const string MenuScene = Root + "/Scenes/MainMenu.unity";
        public const string IntroScene = Root + "/Scenes/Intro.unity";
        public const string PrototypeScene = Root + "/Scenes/GameplayPrototype.unity";
        private static readonly string[] ScenePaths = { MenuScene, IntroScene, IntroSequenceBuilder.ArrivalScene, PrototypeScene };

        [MenuItem("Family Portrait/Setup/Build Initial Prototype")]
        private static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Family Portrait", "Создать отсутствующие сцены и ассеты и обновить общий список сцен Build Profiles?",
                    "Собрать прототип", "Отмена"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SceneSetup[] current = EditorSceneManager.GetSceneManagerSetup();
            Build();
            if (current.Length > 0 && current.All(scene => !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(current);

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
        }

        public static void Build()
        {
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("Set a Universal Render Pipeline asset before generating the prototype.");

            string[] folders =
            {
                "Art/Models", "Art/Materials", "Art/Textures", "Art/Animations", "Art/Shaders", "Art/VFX",
                "Audio/Music", "Audio/SFX", "Audio/Ambience", "Audio/Voice", "Audio/Mixers",
                "Prefabs/Characters", "Prefabs/Environment", "Prefabs/UI", "Prefabs/Cinematics", "Scenes",
                "Scripts/Core", "Scripts/UI", "Scripts/Audio", "Scripts/Cinematics", "Scripts/Interaction",
                "Scripts/Editor", "Settings", "Tests"
            };

            foreach (string folder in folders)
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            var art = new PrototypeArt();
            var set = new ApartmentSet(art);
            var sound = new PrototypeSound();
            var ui = new PrototypeUI();

            CreateScene(MenuScene, () => BuildMenu(art, set, sound, ui));
            CreateScene(IntroScene, () => IntroStage.Build(art, set, sound, ui));
            CreateScene(PrototypeScene, () => BuildPrototypeRoom(art, set, sound, ui));

            var current = EditorBuildSettings.globalScenes.Where(scene => !ScenePaths.Contains(scene.path)).ToArray();
            foreach (EditorBuildSettingsScene scene in current)
            {
                if (scene.path == "Assets/Scenes/SampleScene.unity")
                    scene.enabled = false;
            }

            var buildScenes = ScenePaths.Where(File.Exists).Select(path => new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.globalScenes = buildScenes.Concat(current).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Family Portrait: gameplay scenes registered in the global Build Profiles scene list.");
        }

        private static void CreateScene(string path, Action populate)
        {
            if (File.Exists(path))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = PrototypeArt.Hex("#73695B");
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            populate();
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException($"Could not save {path}.");
        }

        private static void BuildMenu(PrototypeArt art, ApartmentSet set, PrototypeSound sound, PrototypeUI ui)
        {
            set.FurnishedDiningRoom();
            Box(null, "Hall shadow", 4.85f, 1.15f, 0, 0.18f, 2.4f, 1.75f, art.Black);
            CameraFor("Menu camera", new Vector3(-3.22f, 1.91f, -2.83f), new Vector3(-0.74f, 1.24f, 1.35f), 54f);
            PostProcessing(art.Profile("Dining Room Look", 0.16f, 0.27f));

            Transform audio = Group(null, "Apartment sound");
            var audioSettings = AddSettings(audio, sound);
            var hum = sound.Source(audio, "Mains and pipes", "Ambience", sound.Hum, 0.55f);
            var tv = sound.Source(audio, "Television static", "Ambience", sound.Tv, 0.24f);
            var score = sound.Source(audio, "Detuned strings", "Music", sound.Score, 0.67f);
            var navigationSound = sound.Source(audio, "Navigation", "UI", sound.Click, 0.75f, false, false);

            RectTransform canvas = ui.CanvasFor("Main menu UI");
            ui.MenuBackdrop(canvas, art.MenuShade);
            Vector2 panelAnchor = new Vector2(0.062f, 0.5f);
            RectTransform home = PrototypeUI.Region(canvas, "Home", panelAnchor, Vector2.zero, Vector2.zero);
            RectTransform settings = PrototypeUI.Region(canvas, "Settings", panelAnchor, Vector2.zero, Vector2.zero);
            RectTransform credits = PrototypeUI.Region(canvas, "Credits", panelAnchor, Vector2.zero, Vector2.zero);
            Vector2 left = new Vector2(0f, 0.5f);
            ui.MainTitle(home);
            Button newGame = ui.Button(home, "Новая игра", left, new Vector2(0, -22));
            Button showSettings = ui.Button(home, "Настройки", left, new Vector2(0, -82));
            Button showCredits = ui.Button(home, "Авторы", left, new Vector2(0, -142));
            Button quit = ui.Button(home, "Выход", left, new Vector2(0, -202));

            ui.PanelHeading(settings, "Настройки");
            Slider master = ui.Volume(settings, "Общая громкость", 107);
            Slider music = ui.Volume(settings, "Музыка", 35);
            Slider effects = ui.Volume(settings, "Звуки", -37);
            Toggle fullScreen = ui.FullScreen(settings, -115, out Text fullScreenText);
            Button closeSettings = ui.Button(settings, "Назад", left, new Vector2(0, -202));
            ui.Credits(credits);
            Button closeCredits = ui.Button(credits, "Назад", left, new Vector2(0, -83));

            WireVertical(newGame, showSettings, showCredits, quit);
            WireVertical(master, music, effects, fullScreen, closeSettings);
            var transition = ui.Curtain(canvas);
            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            Configure(controller, ("transition", transition), ("introScene", IntroScene),
                ("albumLamp", AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Environment/AfterDinner/AlbumLamp.mat")),
                ("settings", audioSettings), ("navigationSound", navigationSound),
                ("home", home.gameObject), ("settingsPanel", settings.gameObject), ("creditsPanel", credits.gameObject),
                ("firstHomeControl", newGame), ("firstSettingsControl", master), ("firstCreditsControl", closeCredits),
                ("master", master), ("music", music), ("effects", effects), ("fullScreen", fullScreen), ("fullScreenText", fullScreenText));
            var loops = new SerializedObject(controller).FindProperty("backgroundLoops");
            loops.arraySize = 3;
            loops.GetArrayElementAtIndex(0).objectReferenceValue = hum;
            loops.GetArrayElementAtIndex(1).objectReferenceValue = tv;
            loops.GetArrayElementAtIndex(2).objectReferenceValue = score;
            loops.serializedObject.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(newGame.onClick, controller.NewGame);
            UnityEventTools.AddPersistentListener(showSettings.onClick, controller.ShowSettings);
            UnityEventTools.AddPersistentListener(showCredits.onClick, controller.ShowCredits);
            UnityEventTools.AddPersistentListener(quit.onClick, controller.Quit);
            UnityEventTools.AddPersistentListener(closeSettings.onClick, controller.Back);
            UnityEventTools.AddPersistentListener(closeCredits.onClick, controller.Back);
            UnityEventTools.AddPersistentListener(master.onValueChanged, audioSettings.SetMaster);
            UnityEventTools.AddPersistentListener(music.onValueChanged, audioSettings.SetMusic);
            UnityEventTools.AddPersistentListener(effects.onValueChanged, audioSettings.SetEffects);
            UnityEventTools.AddPersistentListener(fullScreen.onValueChanged, controller.FullScreenChanged);
            settings.gameObject.SetActive(false);
            credits.gameObject.SetActive(false);
        }

        private static void BuildPrototypeRoom(PrototypeArt art, ApartmentSet set, PrototypeSound sound, PrototypeUI ui)
        {
            Transform room = Group(null, "Prototype room · blockout");
            Configure(room.gameObject.AddComponent<Environment.ServiceRoomLight>(),
                ("look", ApartmentLookBuilder.Library()),
                ("grille", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Environment/Apartment/Landing grille.png")));
            Box(room, "Concrete slab", 0, -0.16f, 0, 7.3f, 0.32f, 6.7f, art.CorridorPaint);
            Box(room, "Far wall", 0, 1.32f, 3.28f, 7.3f, 2.64f, 0.18f, art.HallPaint);
            Box(room, "Side wall", 3.56f, 1.32f, 0, 0.18f, 2.64f, 6.7f, art.HallPaint);
            Box(room, "Paint line", 0, 0.34f, 3.16f, 7.18f, 0.18f, 0.036f, art.Aluminum);
            Box(room, "Sealed service door", -1.08f, 1.14f, 3.16f, 1.18f, 2.21f, 0.12f, art.Bakelite);
            Box(room, "Door header", -1.08f, 2.31f, 3.09f, 1.38f, 0.13f, 0.16f, art.Aluminum);
            Box(room, "Door handle", -0.68f, 1.05f, 3.06f, 0.21f, 0.048f, 0.112f, art.Aluminum);
            for (int i = 0; i < 3; i++)
            {
                float offset = i * 0.19f;
                Segment(room, "Service pipe", new Vector3(3.41f - offset, 0.28f, 2.86f), new Vector3(3.41f - offset, 2.28f, 2.86f), 0.09f, art.Aluminum);
                Segment(room, "Horizontal service pipe", new Vector3(3.41f - offset, 2.28f - offset, 2.86f),
                    new Vector3(1.05f, 2.28f - offset, 2.86f), 0.09f, art.Aluminum);
            }

            Box(room, "Low crate", 2.57f, 0.29f, 1.81f, 0.82f, 0.58f, 0.71f, art.Wood);
            Box(room, "Instrument case", 2.53f, 0.67f, 1.82f, 0.60f, 0.17f, 0.38f, art.Bakelite);
            for (int i = 0; i < 8; i++)
                Box(room, "Drain grille slat", -2.08f, 0.012f, 0.8f + i * 0.088f, 0.49f, 0.021f, 0.061f, art.Aluminum);
            Box(room, "Floor stain", 0.78f, 0.012f, 0.43f, 1.32f, 0.019f, 0.75f, art.Floor)
                .localRotation = Quaternion.Euler(0, -19f, 0);
            set.Character(room, "Scale reference · hero", Vector3.zero, 126f, art.HeroFabric, false, out _);
            Point(room, "Hard overhead light", new Vector3(0.54f, 2.8f, 0.5f), "#B8D0BA", 4.6f, 7f, true);
            Point(room, "Dusty reflection", new Vector3(-1.6f, 1.4f, 1.8f), "#B68664", 0.90f, 4.4f);
            Point(room, "Low fill", new Vector3(-2.44f, 2.0f, -2.15f), "#81939E", 0.84f, 5.2f);

            var camera = CameraFor("Fixed gameplay camera", new Vector3(-6.5f, 8.6f, -9f), new Vector3(0f, 0.44f, 0f), 45);
            camera.orthographic = true;
            camera.orthographicSize = 4.40f;
            PostProcessing(art.Profile("Test Room Look", 0.10f, 0.23f));
            Transform audio = Group(null, "Room tone");
            AddSettings(audio, sound);
            sound.Source(audio, "Air duct", "Ambience", sound.Hum, 0.35f);

            RectTransform canvas = ui.CanvasFor("Test room UI");
            ui.PrototypeCaption(canvas);
            Button back = ui.Button(canvas, "В меню", new Vector2(0, 0), new Vector2(46, 61), 190);
            var transition = ui.Curtain(canvas);
            var route = canvas.gameObject.AddComponent<PrototypeReturn>();
            Configure(route, ("transition", transition), ("menuScene", MenuScene));
            UnityEventTools.AddPersistentListener(back.onClick, route.ReturnToMenu);

            var playableHero = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayHeroBuilder.PrefabPath);
            if (playableHero != null)
                GameplayHeroBuilder.Install(playableHero, room.gameObject.scene);
        }

        public static Camera CameraFor(string name, Vector3 position, Vector3 target, float fov)
        {
            Transform anchor = Group(null, name, position);
            anchor.rotation = Quaternion.LookRotation(target - position);
            anchor.gameObject.tag = "MainCamera";
            Camera camera = anchor.gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PrototypeArt.Hex("#101310");
            camera.fieldOfView = fov;
            camera.nearClipPlane = 0.035f;
            camera.farClipPlane = 42f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            anchor.gameObject.AddComponent<AudioListener>();
            return camera;
        }

        public static void PostProcessing(VolumeProfile profile)
        {
            var volume = Group(null, "Scene look · URP Volume").gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        public static AudioPreferences AddSettings(Transform parent, PrototypeSound sound)
        {
            var settings = parent.gameObject.AddComponent<AudioPreferences>();
            Configure(settings, ("mixer", sound.Mixer));
            return settings;
        }

        public static void Configure(UnityEngine.Object target, params (string name, object value)[] properties)
        {
            var data = new SerializedObject(target);
            foreach (var (name, value) in properties)
                Write(data.FindProperty(name), value);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Write(SerializedProperty property, object value)
        {
            switch (value)
            {
                case string text: property.stringValue = text; break;
                case float number: property.floatValue = number; break;
                case bool flag: property.boolValue = flag; break;
                case Vector3 vector: property.vector3Value = vector; break;
                case UnityEngine.Object reference: property.objectReferenceValue = reference; break;
                case null: property.objectReferenceValue = null; break;
                default: throw new ArgumentException($"Unsupported value for {property.propertyPath}.");
            }
        }

        private static void WireVertical(params Selectable[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = controls[(i + controls.Length - 1) % controls.Length],
                    selectOnDown = controls[(i + 1) % controls.Length]
                };
            }
        }
    }
}
