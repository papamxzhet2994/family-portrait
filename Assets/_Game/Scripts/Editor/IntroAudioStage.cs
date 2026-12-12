using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    internal static class IntroAudioStage
    {
        private const string Root = InitialPrototypeBuilder.Root + "/Audio/Intro";

        public static void Build(TimelineAsset timeline, PlayableDirector director, Transform parent, PrototypeSound sound)
        {
            GroupTrack tracks = timeline.CreateTrack<GroupTrack>(null, "Звук квартиры");
            AudioTrack atmosphere = Bind("Пространство", "Ambience");
            AudioTrack television = Bind("Телевизоры", "Ambience");
            AudioTrack roomVoices = Bind("Разговоры за столом", "Voice");
            AudioTrack familyFoley = Bind("Посуда, стулья и дыхание", "SFX");
            AudioTrack hallFoley = Bind("Коридор и дверь", "SFX");
            AudioTrack music = Bind("Радио и наушники", "Music");
            AudioTrack pressure = Bind("Гул", "Music");

            Add(atmosphere, Clip("Apartment electrical room tone"), "Трубы и холодильник", 0);
            Add(atmosphere, Clip("Room seams and CRT shift"), "Комната меняет размер", 110);
            Add(atmosphere, sound.Hum, "Электрика детской", 144, .37f, duration: 11,
                easeIn: 4, easeOut: .4, loop: true);

            Add(television, sound.Tv, "Телевизор из гостиной", 4.65, .49f, duration: 18.4,
                easeIn: 2, easeOut: 5.2, loop: true);
            Add(television, sound.Tv, "Телевизор в детской", 145.7, .14f, duration: 9.3,
                easeIn: 3.2, easeOut: .5, loop: true);

            Add(roomVoices, Clip("Table talk beyond the lines"), "Гости перебивают друг друга", 0, .87f);
            Add(roomVoices, sound.Murmurs, "Из-за стены коридора", 89, .14f, duration: 16,
                easeIn: 1, easeOut: 5, loop: true);

            Add(familyFoley, Clip("Clock ceramics and fabric"), "Часы, стаканы и ткань", 0, .85f);
            Add(familyFoley, Clip("Shutter and capacitor"), "Три снимка", 78, .87f);
            Add(hallFoley, Clip("Held breath and lost words"), "Дыхание героя", 45, .8f);
            Add(hallFoley, Clip("Corridor footsteps and headphone cable"), "Шаги, защёлка, провод", 89, .84f);
            Add(hallFoley, sound.Hinge, "Сухая петля двери", 102.1, .32f);
            Add(hallFoley, Clip("Door knocks and childhood room tone"), "Стук со стороны коридора", 139, .83f);

            Add(music, Clip("Distant radio tune"), "Радио в гостиной", 0, .65f);
            Add(music, Clip("Headphones - four passes of the same memory"), "Четыре повтора мотива", 107, .89f);
            Add(pressure, Clip("Pressure behind the table"), "Гул за столом", 26, .64f);

            AudioTrack Bind(string name, string outputGroup)
            {
                var track = timeline.CreateTrack<AudioTrack>(tracks, name);
                AudioSource source = sound.Source(parent, name, outputGroup, null, 1, false, false);
                director.SetGenericBinding(track, source);
                return track;
            }
        }

        public static AudioClip Voice(string id)
        {
            var restaged = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/VoiceRestage/{id}.wav");
            if (restaged != null)
                return restaged;
            if (id == "room.echo_stop")
                id = "photo.stop";
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/VoiceDialogue/{id}.wav") ??
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/VoiceV4/{id}.wav");
        }

        internal static void RebuildV4(TimelineAsset timeline, PrototypeSound sound)
        {
            var tracks = timeline.GetOutputTracks().OfType<AudioTrack>().ToDictionary(track => track.name);
            foreach (var track in tracks.Values)
            foreach (var previous in track.GetClips().ToArray())
                timeline.DeleteClip(previous);

            var atmosphere = tracks["Пространство"];
            var television = tracks["Телевизоры"];
            var echoes = tracks["Разговоры за столом"];
            var foley = tracks["Посуда, стулья и дыхание"];
            var roomFoley = tracks["Коридор и дверь"];
            var music = tracks["Радио и наушники"];

            Add(atmosphere, Clip("Apartment electrical room tone"), "Старая квартира", 0, .62f, duration: 54.4, easeOut: 2);
            Add(atmosphere, Clip("Room seams and CRT shift"), "Помехи в спальне", 54.4, .55f,
                duration: 16.65, easeIn: 1.3, easeOut: .4, clipIn: 6);
            Add(television, sound.Tv, "Телевизор из гостиной", 0, .37f, duration: 26.1, easeOut: 3.2, loop: true);
            Add(echoes, Voice("room.child"), "Отголосок после наушников", 59.18, .38f, easeIn: .12, easeOut: .20);
            Add(foley, Clip("Clock ceramics and fabric"), "Посуда и часы", 0, .67f, duration: 24.7, easeOut: 1.4);
            Add(foley, sound.Scrape, "Стулья", 30.12, .53f, duration: .75);
            Add(foley, Clip("Shutter and capacitor"), "Вспышка телефона", IntroV4.Photo - .04, .68f, duration: .66, clipIn: .96);

            Add(roomFoley, Clip("Corridor footsteps and headphone cable"), "Шаги к спальне", 38.52, .78f,
                duration: 4.65, clipIn: .21);
            Add(roomFoley, sound.Hinge, "Дверь закрылась", 43.3, .46f, duration: .7);
            Add(roomFoley, Clip("Phone vibration"), "Вибрация телефона", 48.82, .81f);
            Add(roomFoley, Clip("Bedroom knock"), "Первый стук", 62.40, .53f);
            Add(roomFoley, Clip("Bedroom knock"), "Стук повторяется", 64.70, .62f);
            Add(roomFoley, Clip("Bedroom knock"), "Сильный стук", 68.92, .91f);
            Add(roomFoley, Clip("Bedroom knock"), "Последний удар", 69.36, .86f);
            Add(roomFoley, Clip("Mirror crack and door impact"), "Зеркало и дверь", IntroV4.Impact, .47f);

            Add(music, Clip("Distant radio tune"), "Радио в гостиной", 0, .35f, duration: 37.25, easeOut: 3);
            Add(music, Clip("Headphones - four passes of the same memory"), "Музыка Адама", 47.15, .78f,
                duration: 11.38, easeIn: .3, easeOut: .9);
        }

        private static AudioClip Clip(string name)
        {
            string path = $"{Root}/{name}.wav";
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path)
                ?? throw new System.InvalidOperationException($"Missing intro audio asset: {path}");
        }

        private static void Add(AudioTrack track, AudioClip source, string title, double start,
            float volume = 1, double? duration = null, double easeIn = 0, double easeOut = 0, bool loop = false,
            double clipIn = 0)
        {
            TimelineClip clip = track.CreateClip(source);
            clip.displayName = title;
            clip.start = start;
            clip.clipIn = clipIn;
            if (duration.HasValue)
                clip.duration = duration.Value;
            clip.easeInDuration = easeIn;
            clip.easeOutDuration = easeOut;

            var asset = (AudioPlayableAsset)clip.asset;
            asset.loop = loop;
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("m_ClipProperties.volume").floatValue = volume;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
