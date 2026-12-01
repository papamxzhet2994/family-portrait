using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroStage
    {
        public static void Build(PrototypeArt art, ApartmentSet set, PrototypeSound sound, PrototypeUI ui)
        {
            Transform dining = set.FurnishedDiningRoom();
            Light tableLight = dining.Find("Birthday table/Old table lamp/Lamp key").GetComponent<Light>();
            set.Hall();
            set.Bedroom(out Transform door, out Transform reflectionHead);
            set.ImpossiblePassage();

            Transform cast = Group(null, "Cast · stand-ins");
            var seated = set.Character(cast, "Hero · seated", new Vector3(-0.43f, 0, 1.79f), -9f, art.HeroFabric, true, out Transform seatedHead);
            seatedHead.localRotation = Quaternion.Euler(12, -9, 0);
            var mother = set.Character(cast, "Mother", new Vector3(0.55f, 0, 1.79f), -4f, art.Burgundy, true, out Transform motherHead);
            mother.localScale = new Vector3(1.05f, 1.08f, 1f);
            motherHead.localRotation = Quaternion.Euler(0, 23, 5);
            var father = set.Character(cast, "Father", new Vector3(1.54f, 0, 1.79f), 5f, art.Olive, true, out Transform fatherHead);
            father.localScale = new Vector3(1.19f, 1.16f, 1.05f);
            fatherHead.localRotation = Quaternion.Euler(15, -12, -3);
            var relative = set.Character(cast, "Relative", new Vector3(2.40f, 0, 0.62f), 90f, art.Charcoal, true, out _);
            relative.localScale = new Vector3(1.10f, 1.05f, 1f);
            var hero = set.Character(cast, "Hero · walking", new Vector3(-0.48f, 0, 2.21f), -90f, art.HeroFabric, false, out Transform heroHead);
            heroHead.localRotation = Quaternion.Euler(4, 0, 0);
            hero.gameObject.SetActive(false);

            Transform audio = Group(null, "Sound · stems");
            AddSettings(audio, sound);
            sound.Source(audio, "Wall and refrigerator hum", "Ambience", sound.Hum, 0.65f);
            sound.Source(audio, "CRT static", "Ambience", sound.Tv, 0.18f);
            var murmurs = sound.Source(audio, "Family room tone", "Voice", sound.Murmurs, 0.35f);
            var filter = murmurs.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 1500f;
            var score = sound.Source(audio, "Pressure · detuned strings", "Music", sound.Score, 0.23f);
            var foley = sound.Source(audio, "Cinematic foley", "SFX", null, 0.90f, false, false);
            var lineSlot = sound.Source(audio, "Voice slot · Mother at door", "Voice", null, 1f, false, false);

            Vector3 firstPosition = new Vector3(0.08f, 1.54f, -2.25f);
            Vector3 firstTarget = new Vector3(0.60f, 1.26f, 1.44f);
            Camera camera = CameraFor("Animated shot camera", firstPosition, firstTarget, 49f);
            PostProcessing(art.Profile("Intro Look", 0.22f, 0.31f));

            RectTransform canvas = ui.CanvasFor("Cinematic UI");
            ui.SubtitleBar(canvas, out CanvasGroup subtitles, out Text subtitleLabel);
            Button skip = ui.Button(canvas, "Пропустить · Esc", Vector2.one, new Vector2(-40, -41), 250);
            var transition = ui.Curtain(canvas);
            var director = Group(null, "Intro director").gameObject.AddComponent<IntroDirector>();
            Configure(director, ("transition", transition), ("destinationScene", PrototypeScene), ("shotCamera", camera),
                ("actor", hero), ("leftLeg", hero.Find("Left leg pivot")), ("rightLeg", hero.Find("Right leg pivot")),
                ("seatedActor", seated.gameObject), ("reflectionHead", reflectionHead), ("doorPivot", door), ("tableLight", tableLight),
                ("murmurs", murmurs), ("murmurFilter", filter), ("score", score), ("foley", foley), ("footstep", sound.Footstep),
                ("doorSound", sound.Hinge), ("doorVoice", lineSlot), ("subtitleBox", subtitles), ("subtitleLabel", subtitleLabel));
            UnityEventTools.AddPersistentListener(skip.onClick, director.Skip);

            Transform marks = Group(null, "Blocking · editable camera and actor marks");
            var data = new SerializedObject(director);
            SerializedProperty shots = data.FindProperty("shots");
            shots.arraySize = 6;
            SetShot(shots, marks, 0, "Birthday dinner", 10f, 49f, firstPosition, firstTarget,
                new Vector3(0.18f, 1.40f, -1.78f), new Vector3(0.65f, 1.18f, 1.47f), 0.12f);
            SetShot(shots, marks, 1, "Pressure", 12f, 43f,
                new Vector3(-1.85f, 1.42f, 0.46f), new Vector3(-0.38f, 1.26f, 1.77f),
                new Vector3(-1.29f, 1.30f, 0.91f), new Vector3(-0.42f, 1.24f, 1.79f), 1f);
            SetShot(shots, marks, 2, "Leaving the table", 7f, 51f,
                new Vector3(-0.84f, 1.74f, -0.75f), new Vector3(0.65f, 1.49f, 2.04f),
                new Vector3(0.40f, 1.67f, -0.38f), new Vector3(2.57f, 1.48f, 1.78f), 0.54f,
                new Vector3(-0.48f, 0, 2.21f), new Vector3(3.83f, 0, 0.45f), -90f, -113f, true, arrival: sound.Scrape);
            SetShot(shots, marks, 3, "Down the hall", 6f, 56f,
                new Vector3(4.80f, 1.57f, -0.58f), new Vector3(7.10f, 1.34f, 0.02f),
                new Vector3(6.14f, 1.70f, -0.50f), new Vector3(9.70f, 1.40f, 0.1f), 0.38f,
                new Vector3(5.32f, 0, 0.08f), new Vector3(9.91f, 0, 0.06f), -90f, -90f, true);
            SetShot(shots, marks, 4, "Reflection", 13f, 43f,
                new Vector3(9.17f, 1.63f, 0.35f), new Vector3(10.21f, 1.58f, 2.49f),
                new Vector3(9.40f, 1.61f, 0.74f), new Vector3(10.21f, 1.63f, 2.48f), 0.73f,
                new Vector3(10.15f, 0, 1.54f), new Vector3(10.17f, 0, 1.61f), 178f, 185f, reflection: 1f);
            SetShot(shots, marks, 5, "Door and impossible corridor", 12f, 51f,
                new Vector3(10.12f, 1.59f, -0.42f), new Vector3(13.92f, 1.49f, 0.06f),
                new Vector3(12.58f, 1.64f, -0.06f), new Vector3(22.00f, 1.55f, 0.03f), 0.84f,
                new Vector3(10.95f, 0, 1.19f), new Vector3(12.65f, 0, 0.56f), -126f, -90f, true, door: 1f);

            (float start, float end, string text)[] lines =
            {
                (2f, 5.2f, "Родственница: Ты опять похудел?"),
                (6.2f, 9.5f, "Родственница: А с учёбой как?"),
                (10.4f, 13.7f, "Мать: Нормально у него с учёбой."),
                (14.3f, 17.9f, "Родственница: А девушка у тебя есть?"),
                (18.2f, 20.7f, "Мать: Он ещё решает, чего хочет."),
                (21.1f, 24.7f, "Мать: Давайте все сюда. Фотографируемся."),
                (44f, 47.8f, "Мать: Мы тебя ждём. Приведи себя в порядок.")
            };
            SerializedProperty linesProperty = data.FindProperty("subtitles");
            linesProperty.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                SerializedProperty line = linesProperty.GetArrayElementAtIndex(i);
                Write(line.FindPropertyRelative("from"), lines[i].start);
                Write(line.FindPropertyRelative("until"), lines[i].end);
                Write(line.FindPropertyRelative("text"), lines[i].text);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetShot(SerializedProperty shots, Transform parent, int index, string title, float seconds, float fov,
            Vector3 cameraFrom, Vector3 targetFrom, Vector3 cameraTo, Vector3 targetTo, float pressure,
            Vector3? actorFrom = null, Vector3? actorTo = null, float facingFrom = 0f, float facingTo = 0f,
            bool walking = false, float reflection = 0f, float door = 0f, AudioClip arrival = null)
        {
            Transform marks = Group(parent, title);
            Transform start = Group(marks, "Camera start", cameraFrom);
            Transform end = Group(marks, "Camera end", cameraTo);
            start.rotation = Quaternion.LookRotation(targetFrom - cameraFrom);
            end.rotation = Quaternion.LookRotation(targetTo - cameraTo);

            Transform actorStart = null;
            Transform actorEnd = null;
            if (actorFrom.HasValue && actorTo.HasValue)
            {
                actorStart = Group(marks, "Actor start", actorFrom.Value);
                actorEnd = Group(marks, "Actor end", actorTo.Value);
                actorStart.rotation = Quaternion.Euler(0, facingFrom, 0);
                actorEnd.rotation = Quaternion.Euler(0, facingTo, 0);
            }

            SerializedProperty shot = shots.GetArrayElementAtIndex(index);
            var fields = new (string, object)[]
            {
                ("name", title), ("duration", seconds), ("cameraFrom", start), ("cameraTo", end), ("fieldOfView", fov),
                ("actorFrom", actorStart), ("actorTo", actorEnd), ("walking", walking), ("pressure", pressure),
                ("reflectionError", reflection), ("doorOpening", door), ("arrivalSound", arrival)
            };
            foreach (var (name, value) in fields)
                Write(shot.FindPropertyRelative(name), value);
        }
    }
}
