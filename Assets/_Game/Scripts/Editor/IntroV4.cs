using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Art;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using static FamilyPortrait.Editor.IntroSequenceBuilder;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4
    {
        internal const double Duration = 80;
        internal const double Photo = 35.65;
        internal const double Pulse = 70.73;
        internal const double Impact = 71.06;

        internal static void Apply()
        {
            Scene opening = EditorSceneManager.OpenScene(IntroScene);
            GameObject[] roots = opening.GetRootGameObjects();
            var director = roots.Select(root => root.GetComponent<PlayableDirector>()).Single(item => item != null);
            var timeline = (TimelineAsset)director.playableAsset;
            if (timeline.fixedDuration <= Duration)
                return;

            var childhood = EditorSceneManager.OpenScene(ArrivalScene, OpenSceneMode.Additive);
            var bedroom = childhood.GetRootGameObjects().Select(root => root.GetComponent<SharedBedroom>()).Single(item => item != null);
            Transform apartment = roots.Single(root => root.name == "Apartment · connected sets").transform;
            var bedroomActor = roots.Single(root => root.name == "Герой · спальня").transform;
            var marks = roots.Single(root => root.name == "Камера · опорные точки").transform;

            IntroV4Cast.Apply(timeline, director, apartment.Find("Family"));
            IntroV4Bedroom.Apply(timeline, director, bedroom);
            var edit = new IntroTimelineAuthoring(timeline, director, true);
            IntroV4Phone.Stage(edit, apartment, bedroomActor);
            StageShots(timeline, director, edit, marks);
            var picture = (IntroPicture)director.GetGenericBinding(timeline.GetOutputTracks().OfType<IntroShotTrack>().Single());
            var matte = (GameObject)new SerializedObject(picture).FindProperty("photoMatte").objectReferenceValue;
            IntroV4Phone.BuildPhotoFrame((RectTransform)matte.transform);
            StagePulse(director, bedroomActor);
            StageArrival(childhood);

            var speechTrack = timeline.GetOutputTracks().OfType<IntroDialogueTrack>().Single();
            var dialogue = (IntroDialogueView)director.GetGenericBinding(speechTrack);
            foreach (var clip in speechTrack.GetClips().ToArray())
                timeline.DeleteClip(clip);
            IntroEdit.Dialogue(edit, dialogue);
            IntroAudioStage.RebuildV4(timeline, new PrototypeSound());

            var apartmentCue = timeline.GetOutputTracks().Single(track => track.name == "Квартира").GetClips().Single();
            apartmentCue.duration = 70.96;
            foreach (var track in timeline.GetOutputTracks())
            foreach (var clip in track.GetClips())
                if (clip.start < Duration && clip.end > Duration)
                    clip.duration = Duration - clip.start;
            timeline.fixedDuration = Duration;
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(timeline);
            if (!EditorSceneManager.SaveScene(opening) || !EditorSceneManager.SaveScene(childhood))
                throw new IOException("Could not save the V4 opening scenes.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.CloseScene(childhood, true);
        }

        private static void StageShots(TimelineAsset timeline, PlayableDirector director, IntroTimelineAuthoring edit, Transform marks)
        {
            var track = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            foreach (var clip in track.GetClips().ToArray())
            {
                var previous = (IntroShotClip)clip.asset;
                director.ClearReferenceValue(previous.start.exposedName);
                director.ClearReferenceValue(previous.end.exposedName);
                timeline.DeleteClip(clip);
            }
            foreach (Transform mark in marks.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(mark.gameObject);

            void Shot(string title, double from, double until, Vector3 position, Vector3 target, float lens,
                Vector3 drift = default, bool photo = false, bool childhood = false, bool gameplay = false,
                Vector3? finalTarget = null)
            {
                var group = Group(marks, title);
                var start = Group(group, "Начало", position);
                var end = Group(group, "Конец", position + drift);
                start.rotation = Quaternion.LookRotation(target - start.position);
                end.rotation = Quaternion.LookRotation((finalTarget ?? target) - end.position);
                var clip = track.CreateClip<IntroShotClip>();
                Place(clip, title, from, until);
                var shot = (IntroShotClip)clip.asset;
                shot.start = edit.Reference(start);
                shot.end = edit.Reference(end);
                shot.lens = lens;
                shot.photo = photo;
                shot.childhood = childhood;
                shot.gameplay = gameplay;
                EditorUtility.SetDirty(shot);
            }

            Shot("I · День рождения", 0, 2.1, new(-2.20f, 1.91f, -1.87f), new(.55f, 1.17f, 1.06f), 49,
                new(.18f, -.02f, .04f));
            Shot("I · Сними наушники", 2.1, 5.15, new(-1.48f, 1.48f, .97f), new(-.31f, 1.19f, 1.76f), 46,
                new(.06f, -.01f, .08f));
            Shot("I · Виктор", 5.15, 8.65, new(2.69f, 1.48f, .05f), new(1.48f, 1.22f, 1.75f), 38,
                new(-.06f, -.03f, .08f));
            Shot("I · Адам", 8.65, 10.25, new(-.92f, 1.32f, 1.13f), new(-.43f, 1.21f, 1.74f), 38);
            Shot("I · Сравнение", 10.25, 13.25, new(-.05f, 1.49f, .52f), new(.56f, 1.19f, 1.78f), 41,
                new(.09f, -.04f, .04f));
            Shot("I · Соня", 13.25, 15, new(1.37f, 1.42f, -.22f), new(2.43f, 1.24f, .64f), 42,
                new(.09f, .01f, .07f));
            Shot("I · Что я сказала", 15, 17.45, new(-.05f, 1.49f, .52f), new(.56f, 1.19f, 1.78f), 41);
            Shot("I · Прогуляемся", 17.45, 20.25, new(1.39f, 1.43f, -.10f), new(2.43f, 1.22f, .64f), 34,
                new(.09f, 0f, .08f));
            Shot("I · Зачем приехала", 20.25, 25, new(-.84f, 1.31f, 1.16f), new(-.43f, 1.22f, 1.75f), 37,
                new(.045f, .01f, .075f));

            Shot("II · Телефон Елены", 25, 27.1, new(.24f, 1.36f, .68f), IntroV4Phone.FamilyPosition + new Vector3(.06f, .09f, 0), 40,
                new(.055f, -.06f, .09f));
            Shot("II · Пора сниматься", 27.1, 30.75, new(-1.94f, 1.78f, -1.08f), new(.47f, 1.25f, 1.82f), 53,
                new(.18f, -.06f, .04f));
            Shot("II · К фотографии", 30.75, 32.65, new(-2.34f, 1.65f, -.86f), new(.24f, 1.52f, 2.35f), 47,
                new(.08f, .03f, .03f));
            Shot("II · Таймер", 32.65, 33.25, new(.44f, 1.36f, .91f), IntroV4Phone.FamilyPosition, 38);
            Vector3 portrait = new(.27f, 2.13f, -1.05f);
            Vector3 family = new(.01f, 1.46f, 2.43f);
            Shot("II · Перед вспышкой", 33.25, Photo, portrait, family, 43);
            Shot("II · На телефоне", Photo, 37.25, portrait, family, 44, photo: true);
            Shot("II · Адам смотрит на экран", 37.25, 38.55, new(-.89f, 1.65f, 1.38f), new(-.29f, 1.66f, 2.40f), 34);
            Shot("II · Уходит", 38.55, 40, new(2.23f, 1.69f, -.92f), new(1.97f, 1.22f, 1.72f), 57,
                new(.34f, .02f, .13f), finalTarget: new(3.43f, 1.35f, 1.04f));

            Shot("III · Коридор", 40, 42.55, new(4.79f, 1.63f, -.57f), new(7.46f, 1.35f, .04f), 61,
                new(1.23f, .02f, .07f));
            Shot("III · Закрывает дверь", 42.55, 45, new(10.43f, 1.61f, 1.46f), new(9.50f, 1.39f, -.26f), 45,
                new(.18f, -.03f, -.03f));
            Shot("III · Пауза у кровати", 45, 48.82, new(9.68f, 1.58f, .36f), new(11.25f, 1.00f, -.81f), 49,
                new(.39f, -.14f, -.03f));
            Shot("III · Сообщение Сони", 48.82, 53.1, new(10.91f, .995f, -.778f), IntroV4Phone.ChatPosition, 40,
                new(.018f, -.025f, .018f));
            Shot("III · Голоса в наушниках", 53.1, 57, new(10.00f, 1.38f, .28f), new(11.25f, 1.05f, -.91f), 42,
                new(.14f, -.04f, .06f));
            Shot("III · Экран меняется", 57, 58.58, new(10.31f, 1.29f, .65f), new(11.45f, 1.22f, 1.64f), 48,
                new(-.10f, .14f, -.39f));
            Shot("III · Голоса остались", 58.58, 61.5, new(9.80f, 1.53f, 1.04f), new(11.23f, 1.17f, -.73f), 43,
                new(.14f, .07f, -.06f));
            Shot("IV · Два ребёнка", 61.5, 62.39, new(9.85f, 1.60f, 1.02f), new(10.20f, 1.93f, 2.218f), 35);
            Shot("IV · Первый стук", 62.39, 65.05, new(9.44f, 1.34f, .98f), new(8.43f, 1.10f, .58f), 43,
                new(-.11f, .02f, .02f));
            Shot("IV · Оставь меня", 65.05, 68.92, new(9.70f, 1.55f, .46f), new(11.19f, 1.41f, -.53f), 41,
                new(.25f, -.04f, -.18f));
            Shot("IV · Ручка дёргается", 68.92, 70.55, new(9.38f, 1.31f, .91f), new(8.43f, 1.09f, .58f), 37,
                new(-.08f, 0, -.02f));
            Shot("IV · Крик", 70.55, 71.30, new(9.91f, 1.68f, 1.08f), new(10.85f, 1.42f, -.38f), 53,
                new(-.045f, .035f, .015f));
            Shot("IV · Зеркало", 71.30, 71.89, new(11.57f, 1.43f, .30f), new(12.81f, 1.56f, .84f), 37,
                childhood: true);
            Shot("IV · Игрушки", 71.89, 72.62, new(9.68f, .96f, .85f), new(10.79f, .52f, 1.25f), 46,
                new(.12f, -.03f, -.02f), childhood: true);
            Shot("IV · За дверью", 72.62, 74.4, new(10.07f, 1.46f, -.11f), new(7.79f, 1.25f, .03f), 50,
                new(-.19f, -.02f, .04f), childhood: true);
            Shot("IV · Подъём к игровой камере", 74.4, Duration, new(9.92f, 1.6f, 1.0f), new(11.24f, 1.39f, -.50f),
                40, childhood: true, gameplay: true);
            EditorUtility.SetDirty(track);
        }

        private static void StagePulse(PlayableDirector director, Transform bedroomActor)
        {
            Transform mouth = bedroomActor.GetComponentsInChildren<Transform>(true).Single(item => item.name == "Mouth Mount");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/VFX/Hero Voice Pulse.prefab");
            var pulse = (GameObject)PrefabUtility.InstantiatePrefab(prefab, director.gameObject.scene);
            var cue = pulse.AddComponent<IntroPulseCue>();
            Configure(pulse.GetComponent<ScreamWavePreview>(), ("reach", 3.08f));
            Configure(cue, ("director", director), ("mouth", mouth), ("aim", new Vector3(8.395f, 1.36f, .19f)),
                ("pulse", pulse.GetComponent<ScreamWavePreview>()), ("startTime", (float)Pulse));
        }

        private static void StageArrival(Scene scene)
        {
            var arrival = scene.GetRootGameObjects().Select(root => root.GetComponent<ChildhoodArrival>()).Single(item => item != null);
            var data = new SerializedObject(arrival);
            var player = (GameObject)data.FindProperty("player").objectReferenceValue;
            foreach (Transform detail in player.GetComponentsInChildren<Transform>(true).Where(item => item.name == "Red wired headphones · worn"))
                detail.gameObject.SetActive(false);
            var controls = (GameObject)data.FindProperty("controls").objectReferenceValue;
            var title = IntroV4Phone.Label(controls.transform, "Chapter title", "CHILDHOOD I", 44,
                new Vector2(0, 195), new Vector2(680, 74), TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2, -2);
            title.gameObject.AddComponent<ChildhoodTitle>();
        }
    }
}
