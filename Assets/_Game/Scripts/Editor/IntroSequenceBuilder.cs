using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using FamilyPortrait.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroSequenceBuilder
    {
        internal const string ArrivalScene = Root + "/Scenes/Childhood.unity";
        internal const string LegacyScene = Root + "/Scenes/Development/IntroAnimatic.unity";
        internal const string AssetFolder = Root + "/Cinematics/Intro";
        internal const string TimelinePath = AssetFolder + "/Opening.playable";
        internal static readonly Vector3 BedroomMinimum = new(8.395f, 0, -2.255f);
        internal static readonly Vector3 BedroomMaximum = new(12.865f, 2.815f, 2.255f);
        internal static readonly Vector3 Spawn = new(11.24f, .008f, -.5f);
        internal const float SpawnYaw = -62f;
        internal const double Runtime = 155;

        [MenuItem("Family Portrait/Setup/Install Opening Sequence")]
        private static void InstallFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Install();
        }

        public static void Install()
        {
            Directory.CreateDirectory(AssetFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(LegacyScene));
            AssetDatabase.Refresh();

            var art = new PrototypeArt();
            var sound = new PrototypeSound();
            var ui = new PrototypeUI();
            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath) == null)
            {
                if (!File.Exists(LegacyScene) && !AssetDatabase.CopyAsset(IntroScene, LegacyScene))
                    throw new IOException("Could not archive the original Intro scene.");

                BuildOpening(art, sound, ui);
            }

            if (!File.Exists(ArrivalScene))
                ChildhoodArrivalBuilder.Build(ui);

            EnableFlashesSetting(ui);
            var entries = EditorBuildSettings.globalScenes.Where(item => item.path != ArrivalScene).ToList();
            int intro = entries.FindIndex(item => item.path == IntroScene);
            if (intro < 0)
                throw new InvalidOperationException("Register the main menu and Intro before installing the opening.");
            entries.Insert(intro + 1, new EditorBuildSettingsScene(ArrivalScene, true));
            EditorBuildSettings.globalScenes = entries.ToArray();
            AssetDatabase.SaveAssets();
            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath).fixedDuration >= Runtime - .01)
            {
                IntroApartmentContinuity.Apply();
                IntroDeskShift.Apply();
                IntroV4.Apply();
            }
            IntroV4VoiceTiming.Apply();
        }

        internal static void ApplyMotion()
        {
            Scene scene = EditorSceneManager.OpenScene(IntroScene);
            var roots = scene.GetRootGameObjects();
            var director = roots.Select(root => root.GetComponent<PlayableDirector>()).Single(item => item != null);
            var asset = (TimelineAsset)director.playableAsset;
            if (asset.fixedDuration < Runtime - .01)
                return;
            var apartment = roots.Single(root => root.name == "Apartment · connected sets").transform;
            Transform dining = apartment.Cast<Transform>().Single(item => item.Find("Birthday table") != null);
            Transform cast = apartment.Find("Family");
            Transform door = apartment.GetComponentsInChildren<Transform>(true).SingleOrDefault(item => item.name == "Bedroom door hinge");
            var authoring = new IntroTimelineAuthoring(asset, director, true);
            IntroCast.Stage(authoring, dining, cast);
            if (door != null)
                authoring.DriveChild(door, "Дверь спальни", IntroBlocking.BedroomDoor);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {IntroScene}.");
        }

        private static void BuildOpening(PrototypeArt art, PrototypeSound sound, PrototypeUI ui)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = PrototypeArt.Hex("#8C7970");
            RenderSettings.ambientEquatorColor = PrototypeArt.Hex("#675B51");
            RenderSettings.ambientGroundColor = PrototypeArt.Hex("#524239");
            RenderSettings.reflectionIntensity = .1f;

            var asset = ScriptableObject.CreateInstance<TimelineAsset>();
            asset.durationMode = TimelineAsset.DurationMode.FixedLength;
            asset.fixedDuration = Runtime;
            AssetDatabase.CreateAsset(asset, TimelinePath);
            try
            {
                Populate(asset, art, sound, ui);
                if (!EditorSceneManager.SaveScene(scene, IntroScene))
                    throw new IOException($"Could not save {IntroScene}.");
            }
            catch
            {
                AssetDatabase.DeleteAsset(TimelinePath);
                throw;
            }
        }

        private static void Populate(TimelineAsset asset, PrototypeArt art, PrototypeSound sound, PrototypeUI ui)
        {
            Transform root = Group(null, "Opening · Timeline");
            var director = root.gameObject.AddComponent<PlayableDirector>();
            director.playableAsset = asset;
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.DSPClock;
            director.extrapolationMode = DirectorWrapMode.None;
            var sequence = root.gameObject.AddComponent<IntroSequence>();

            var set = new CinematicApartment(art, new ApartmentSet(art)).Build();
            Transform apartment = Group(null, "Apartment · connected sets");
            foreach (Transform location in new[] { set.Dining, set.Hall, set.Bedroom, set.Cast })
                location.SetParent(apartment, true);

            var look = Group(apartment, "Apartment look").gameObject.AddComponent<Volume>();
            look.isGlobal = true;
            look.sharedProfile = art.Profile("Opening Apartment Look", .17f, .21f);
            var light = Point(set.Dining, "Faces · warm bounce", Vector3.zero, "#FFE5CB", 5.04f, 7f);
            IntroPublicRooms.AimDiningKey(light);
            Point(set.Dining, "Portrait · side bounce", new Vector3(-1.75f, 2.20f, 1.28f), "#C2C9DF", .76f, 4.7f);
            var bedLight = Point(set.Bedroom, "Bedroom · reflected lamp", new Vector3(11.45f, 1.91f, .76f), "#D7A77B", 2.45f, 4.9f);

            RectTransform canvas = ui.CanvasFor("Opening · subtitles and controls");
            GameObject input = GameObject.Find("Input System UI");
            var matte = IntroOverlay.PhotoMatte(canvas);
            var flash = IntroOverlay.Flash(canvas);
            ui.SubtitleBar(canvas, out CanvasGroup subtitles, out Text caption);
            IntroOverlay.HoldHint(canvas, out var hint, out var fill);
            var entry = ui.Curtain(canvas);
            Configure(entry, ("entrySeconds", .38f));

            Transform soundRoot = Group(null, "Opening · separate sound stems");
            AddSettings(soundRoot, sound);
            var speech = sound.Source(soundRoot, "Dialogue · replaceable clips", "Voice", null, .95f, false, false);
            var dialogue = subtitles.gameObject.AddComponent<IntroDialogueView>();
            Configure(dialogue, ("panel", subtitles), ("caption", caption), ("voice", speech));

            Camera camera = CameraFor("Opening camera", new Vector3(-1.16f, 2.40f, 2.04f),
                new Vector3(-1.09f, 2.44f, 3.22f), 33f);
            camera.backgroundColor = PrototypeArt.Hex("#171B19");
            camera.allowHDR = true;
            camera.farClipPlane = 64f;
            var picture = camera.gameObject.AddComponent<IntroPicture>();
            Configure(picture, ("sequence", sequence), ("apartmentLook", look), ("photoMatte", matte),
                ("flash", flash));
            Configure(sequence, ("timeline", director), ("picture", picture), ("destinationPath", ArrivalScene),
                ("cinematicUI", canvas.gameObject), ("cinematicInput", input), ("apartment", apartment.gameObject),
                ("skipHint", hint), ("holdFill", fill));

            var edit = new IntroTimelineAuthoring(asset, director);
            IntroEdit.Cameras(edit, picture);
            IntroEdit.Dialogue(edit, dialogue);
            IntroAudioStage.Build(asset, director, soundRoot, sound);
            IntroCast.Stage(edit, set);
            edit.Show(apartment.gameObject, "Квартира", (0, 140));
            edit.Show(set.DeskComputer.gameObject, "Монитор", (0, 121));
            edit.Show(set.ChildhoodDesk.gameObject, "ЭЛТ на столе", (121, 140));
            edit.Show(set.PosterWall.gameObject, "Плакаты", (0, 126));
            edit.Show(set.ChildhoodWall.gameObject, "Рисунки и обои", (126, 140));
            edit.Show(set.ChildhoodObjects.gameObject, "Детские игрушки", (130, 140));
            edit.DriveChild(set.Door, "Дверь спальни", IntroBlocking.BedroomDoor);
            Vector3 normalHandle = set.DoorHandle.localPosition;
            Vector3 raisedHandle = new(normalHandle.x, 1.54f, normalHandle.z);
            edit.DriveChild(set.DoorHandle, "Высота дверной ручки", (plan, path) =>
                plan.Positions(path, (0, normalHandle), (129.94, normalHandle), (130, raisedHandle), (Runtime, raisedHandle)));
            edit.Drive(light.transform, "Тёплый свет застолья", plan =>
                plan.Float("", typeof(Light), "m_Intensity", (0, 5.04f), (26, 5.04f), (64, 3.57f), (78, 5.04f), (89, 3.36f), (Runtime, 3.36f)));
            edit.Drive(bedLight.transform, "Свет спальни", plan =>
                plan.Float("", typeof(Light), "m_Intensity", (0, 2.45f), (113, 2.45f), (128, 1.72f), (Runtime, .83f)));

            Transform clock = set.Dining.Find("Personal items and birthday preparations/Clock mechanism");
            if (clock != null)
                edit.DriveChild(clock, "Секундная стрелка", (plan, path) =>
                    plan.Float(path, typeof(Transform), "localEulerAnglesRaw.z", (0, 0), (Runtime, -930)));
            EditorUtility.SetDirty(asset);
        }

        private static void EnableFlashesSetting(PrototypeUI ui)
        {
            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var menuController = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            var serialized = new SerializedObject(menuController);
            if (serialized.FindProperty("reducedFlashes").objectReferenceValue != null)
                return;

            var panel = (GameObject)serialized.FindProperty("settingsPanel").objectReferenceValue;
            var fullScreen = (Toggle)serialized.FindProperty("fullScreen").objectReferenceValue;
            var back = panel.GetComponentsInChildren<Button>(true).Single();
            var backPosition = (RectTransform)back.transform;
            float direction = Mathf.Sign(backPosition.anchoredPosition.y - ((RectTransform)fullScreen.transform).anchoredPosition.y);
            float toggleY = ((RectTransform)fullScreen.transform).anchoredPosition.y + direction * 57f;
            backPosition.anchoredPosition = new Vector2(backPosition.anchoredPosition.x, toggleY + direction * 66f);
            var toggle = ui.SettingsToggle((RectTransform)panel.transform, "Ослабить вспышки", toggleY, out Text state);
            Configure(menuController, ("reducedFlashes", toggle), ("reducedFlashesText", state));
            UnityEventTools.AddPersistentListener(toggle.onValueChanged, menuController.ReducedFlashesChanged);
            LinkBelow(fullScreen, toggle);
            LinkBelow(toggle, back);
            EditorSceneManager.SaveScene(menu);
        }

        private static void LinkBelow(Selectable upper, Selectable lower)
        {
            Navigation previous = upper.navigation;
            Navigation next = lower.navigation;
            previous.mode = next.mode = Navigation.Mode.Explicit;
            previous.selectOnDown = lower;
            next.selectOnUp = upper;
            upper.navigation = previous;
            lower.navigation = next;
        }
    }
}
