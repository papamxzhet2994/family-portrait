using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroEdit
    {
        private const string BedroomVoice = "VI · По ту сторону двери";
        private const string BedroomRise = "VI · Подъём к игровой камере";
        private static readonly Vector3 VoiceStart = new(9.78f, 1.53f, 1.06f);
        private static readonly Vector3 VoiceDrift = new(.14f, .07f, -.06f);
        private static readonly Vector3 BedroomSubject = new(11.24f, 1.39f, -.50f);

        public static void Cameras(IntroTimelineAuthoring edit, IntroPicture picture)
        {
            edit.Section("I–VI · Монтаж");
            var track = edit.Track<IntroShotTrack>("Камера", picture);
            Transform marks = Group(null, "Камера · опорные точки");

            void Shot(string title, double from, double until, Vector3 position, Vector3 target, float lens,
                Vector3 drift = default, bool photo = false, bool childhood = false, bool gameplay = false)
            {
                var group = Group(marks, title);
                var start = Group(group, "Начало", position);
                var end = Group(group, "Конец", position + drift);
                start.rotation = Quaternion.LookRotation(target - start.position);
                end.rotation = Quaternion.LookRotation(target - end.position);
                var clip = track.CreateClip<IntroShotClip>();
                Place(clip, title, from, until);
                var shot = (IntroShotClip)clip.asset;
                shot.start = edit.Reference(start);
                shot.end = edit.Reference(end);
                shot.lens = lens;
                shot.photo = photo;
                shot.childhood = childhood;
                shot.gameplay = gameplay;
            }

            Shot("I · Часы", 0, 5, new(-1.16f, 2.40f, 2.04f), new(-1.09f, 2.44f, 3.22f), 33, new(.08f, .01f, .09f));
            Shot("I · Семейные рамки и телевизор", 5, 11, new(1.48f, 1.65f, .86f), new(1.32f, 1.72f, 3.14f), 56, new(.25f, -.02f, .03f));
            Shot("I · Свечи", 11, 18, new(1.8f, 1.49f, -.69f), new(.68f, 1.17f, .67f), 39, new(-.14f, -.05f, .16f));
            Shot("I · Герой за столом", 18, 26, new(-1.49f, 1.50f, .92f), new(-.40f, 1.19f, 1.76f), 43, new(.09f, -.03f, .10f));
            Shot("II · Первый вопрос", 26, 36, new(-2.20f, 1.91f, -1.87f), new(.55f, 1.17f, 1.06f), 49, new(.18f, -.02f, .04f));
            Shot("II · Отец", 36, 45, new(2.69f, 1.48f, .05f), new(1.48f, 1.22f, 1.75f), 38, new(-.06f, -.03f, .08f));
            Shot("II · Руки и провод", 45, 55, new(-1.16f, 1.17f, 1.19f), new(-.36f, .96f, 1.51f), 35, new(.12f, .02f, .08f));
            Shot("II · Лицо героя", 55, 64, new(-.82f, 1.28f, 1.21f), new(-.43f, 1.24f, 1.71f), 34, new(.05f, -.01f, .08f));
            Shot("III · Собираются для фотографии", 64, 71, new(-2.58f, 1.60f, -.99f), new(.35f, 1.35f, 1.87f), 51);
            Shot("III · Просьба матери", 71, 76.8, new(-1.76f, 1.57f, .28f), new(-.49f, 1.44f, 2.34f), 47);

            Vector3 portrait = new(.45f, 1.77f, -1.08f);
            Vector3 family = new(.45f, 1.43f, 2.44f);
            Shot("III · Перед затвором", 76.8, 79, portrait, family, 51);
            Shot("III · Первый отпечаток", 79, 80.4, portrait, family, 44, photo: true);
            Shot("III · Пауза", 80.4, 82.5, portrait, family, 51);
            Shot("III · Второй отпечаток", 82.5, 84.1, portrait, family, 44, photo: true);
            Shot("III · Не двигаются", 84.1, 86.5, portrait, family, 51);
            Shot("III · Третий отпечаток", 86.5, 87.6, portrait, family, 44, photo: true);
            Shot("III · Без голоса", 87.6, 89, new(-.70f, 1.62f, 1.67f), new(-.30f, 1.57f, 2.39f), 35);

            Shot("IV · Выход из гостиной", 89, 92.4, new(2.19f, 1.69f, -1.17f), new(3.35f, 1.30f, .90f), 60, new(.25f, 0, .10f));
            Shot("IV · Коридор", 92.4, 97, new(4.79f, 1.63f, -.57f), new(7.46f, 1.35f, .04f), 61, new(1.17f, .02f, .07f));
            Shot("IV · Порог", 97, 101, new(9.86f, 1.59f, 1.45f), new(8.35f, 1.31f, -.10f), 56, new(.24f, 0, -.10f));
            Shot("IV · Дверь и наушники", 101, 108, new(10.43f, 1.61f, 1.46f), new(9.54f, 1.46f, -.69f), 43, new(.18f, -.03f, -.03f));
            Shot("IV · Пауза у кровати", 108, 113, new(9.46f, 1.51f, .18f), new(11.45f, .99f, -1.20f), 54, new(.15f, -.03f, .02f));
            Shot("V · Монитор", 113, 121, new(10.31f, 1.29f, .65f), new(11.48f, 1.21f, 1.71f), 43, new(.12f, .01f, .11f));
            Shot("V · Экран и рисунки", 121, 126, new(10.25f, 1.48f, .23f), new(11.30f, 1.33f, 1.62f), 55, new(-.14f, .04f, .03f));
            Shot("V · Не те обои", 126, 130, new(9.90f, 1.55f, .98f), new(10.47f, 1.91f, 2.24f), 46, new(.16f, -.03f, .04f));
            Shot("V · Игрушка у кровати", 130, 133.5, new(11.29f, .57f, .03f), new(10.38f, .23f, -.92f), 37, new(-.09f, -.01f, .05f));
            Shot("V · Ручка поднялась", 133.5, 140, new(9.44f, 1.36f, 1.07f), new(8.43f, 1.53f, .61f), 42, new(-.16f, .08f, .02f));

            Shot(BedroomVoice, 140, 147, VoiceStart, BedroomSubject, 40, VoiceDrift, childhood: true);
            Shot(BedroomRise, 147, 155, VoiceStart + VoiceDrift, BedroomSubject,
                40, new(.68f, 5.3f, -4.7f), childhood: true, gameplay: true);
        }

        public static void ReframeBedroomEnding(PlayableDirector director, IntroShotTrack track)
        {
            foreach (var clip in track.GetClips())
            {
                if (clip.displayName != BedroomVoice && clip.displayName != BedroomRise)
                    continue;

                var shot = (IntroShotClip)clip.asset;
                bool rise = clip.displayName == BedroomRise;
                Vector3 start = rise ? VoiceStart + VoiceDrift : VoiceStart;
                Vector3 end = rise ? start + new Vector3(.68f, 5.3f, -4.7f) : VoiceStart + VoiceDrift;
                Aim(shot.start.Resolve(director), start);
                Aim(shot.end.Resolve(director), end);
            }

            static void Aim(Transform anchor, Vector3 position) =>
                anchor.SetPositionAndRotation(position, Quaternion.LookRotation(BedroomSubject - position));
        }

        public static void Dialogue(IntroTimelineAuthoring edit, IntroDialogueView view)
        {
            edit.Section("Речь и субтитры");
            var track = edit.Track<IntroDialogueTrack>("Русские реплики", view);
            foreach (DialogueCue cue in LoadDialogue())
            {
                var clip = track.CreateClip<IntroDialogueClip>();
                Place(clip, cue.id + " · " + cue.speaker, cue.from, cue.from + cue.duration);
                var line = (IntroDialogueClip)clip.asset;
                BindVoice(line, cue);
            }
        }

        internal static DialogueCue[] LoadDialogue()
        {
            const string path = IntroSequenceBuilder.AssetFolder + "/Dialogue.ru-RU.json";
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (source == null)
                throw new System.InvalidOperationException($"Missing intro dialogue: {path}");
            return JsonUtility.FromJson<DialogueSheet>(source.text).lines;
        }

        internal static void BindVoice(IntroDialogueClip line, DialogueCue cue)
        {
            line.id = cue.id;
            line.speaker = cue.speaker;
            line.russian = cue.words;
            line.voice = IntroAudioStage.Voice(cue.id) ??
                throw new System.InvalidOperationException($"Missing V4 narration: {cue.id}");
            line.voiceGain = cue.gain;
            line.lowPassHz = cue.lowPassHz;
        }

        [System.Serializable]
        private sealed class DialogueSheet
        {
            public DialogueCue[] lines = System.Array.Empty<DialogueCue>();
        }

        [System.Serializable]
        internal sealed class DialogueCue
        {
            public double from = 0;
            public double duration = 0;
            public string id = "";
            public string speaker = "";
            public string words = "";
            public float gain = 1f;
            public float lowPassHz;
        }
    }
}
