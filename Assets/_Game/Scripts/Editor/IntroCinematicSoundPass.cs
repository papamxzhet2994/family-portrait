using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    /// <summary>Source-only authoring; writes editable AudioTracks into the existing Opening timeline.</summary>
    internal static class IntroCinematicSoundPass
    {
        private const string AssetRoot = "Assets/_Game/Audio/Intro/Cinematic Foley/";
        private const string ClockTrack = "Часы · коридорный отзвук";
        private const string OwnedSource = "Cinematic Clock Perspective";
        private const double BedroomLatch = 57.96;
        private const double BedContact = 61.92;
        private const double Headphones = 63.43;
        private const double HallStepLength = .43; // IntroWalk.StepLength: same body trajectory and footfall grid.

        internal static void Apply(TimelineAsset timeline, PlayableDirector director)
        {
            if (timeline == null || director == null || director.playableAsset != timeline ||
                Math.Abs(timeline.fixedDuration - IntroV4VoiceTiming.Duration) > .001)
                throw new InvalidOperationException("The cinematic sound pass requires the voiced Opening timeline.");

            var tracks = timeline.GetOutputTracks().OfType<AudioTrack>().ToDictionary(track => track.name, StringComparer.Ordinal);
            var rhythm = tracks["Посуда, стулья и дыхание"];
            var hall = tracks["Коридор и дверь"];
            var ambience = tracks["Пространство"];
            var tv = tracks["Телевизоры"].GetClips().Single();
            var echo = tracks["Разговоры за столом"].GetClips().Single();
            var music = tracks["Радио и наушники"];
            var radio = Cue(music, "Радио в гостиной");
            var guitar = Cue(music, "Музыка Адама");
            var roomPath = timeline.GetOutputTracks().Single(track => track.name == "От стола через порог");
            var hallWindow = timeline.GetOutputTracks().Single(track => track.name == "Идёт").GetClips().Single();

            // Collect all source clips and computed shoe contacts before deleting any authored content.
            var clips = new[]
            {
                "Cup on saucer", "Cutlery ceased", "Dining sleeve", "Dinner chair", "Held breath",
                "Mattress and fabric", "Headphones grip", "Dry latch and close", "Table clock",
                "Dining behind the wall", "Closed bedroom air", "Wood heel 1", "Wood heel 2", "Wood heel 3", "Wood heel 4"
            }.ToDictionary(name => name, Load, StringComparer.Ordinal);
            Heel[] heels = HallContacts(roomPath, hallWindow).OrderBy(contact => contact.Time).ToArray();
            if (heels.Length < 12)
                throw new InvalidOperationException("The voiced hall route has too few foot contacts.");

            Remove(rhythm, clip => clip.displayName != "Вспышка телефона");
            Remove(hall, clip => clip.displayName is "Шаги к спальне" or "Дверь закрылась" ||
                clip.displayName.StartsWith("Синематик · ", StringComparison.Ordinal));
            Remove(ambience, clip => clip.displayName != "Старая квартира");
            var apartment = Cue(ambience, "Старая квартира");
            apartment.duration = hallWindow.start + .38;
            apartment.easeOutDuration = 1.37;
            Volume(apartment, .47f);

            Add(ambience, "Dining behind the wall", hallWindow.start - .05, .75f);
            Add(ambience, "Closed bedroom air", BedroomLatch - .06, .73f);
            tv.easeOutDuration = 3.8;
            Volume(tv, .23f);
            Volume(echo, .29f);

            AudioTrack clock;
            if (!tracks.TryGetValue(ClockTrack, out clock))
            {
                var oldSource = (AudioSource)director.GetGenericBinding(ambience);
                var child = new GameObject(OwnedSource);
                child.transform.SetParent(oldSource.transform.parent, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f; // Perspective and damped reflections are part of the mastered stereo file.
                source.outputAudioMixerGroup = oldSource.outputAudioMixerGroup;
                clock = timeline.CreateTrack<AudioTrack>(ambience.parent as GroupTrack, ClockTrack);
                director.SetGenericBinding(clock, source);
            }
            Remove(clock, _ => true);
            Add(clock, "Table clock", 0, .66f, easeOut: 2.2);

            Add(rhythm, "Cup on saucer", 1.60, .74f);
            Add(rhythm, "Dining sleeve", 7.98, .51f);
            Add(rhythm, "Cutlery ceased", 19.19, .66f);
            Add(rhythm, "Dining sleeve", 29.81, .48f);
            Add(rhythm, "Dinner chair", 39.96, .91f);
            Add(rhythm, "Dinner chair", 43.30, .51f);
            Add(rhythm, "Held breath", 47.40, .79f);
            Add(rhythm, "Dining sleeve", 49.97, .82f);
            Add(rhythm, "Held breath", 77.04, .62f);
            Add(rhythm, "Held breath", 87.86, .62f, duration: 1.22, easeOut: .13);

            for (int i = 0; i < heels.Length; i++)
            {
                Heel heel = heels[i];
                string file = "Wood heel " + (heel.Left ? (i % 4 < 2 ? 1 : 3) : (i % 4 < 2 ? 2 : 4));
                double next = i + 1 < heels.Length ? heels[i + 1].Time : hallWindow.end + .14;
                double length = Math.Min(clips[file].length, next - heel.Time - .002);
                if (length > .045)
                    Add(hall, file, heel.Time - .005, (heel.Stop ? .54f : .70f) + .038f * (i % 4), duration: length,
                        easeOut: Math.Min(.036, length * .35));
            }
            // These fixed V4 handling cues follow the deliberately separate bedroom pose beats.
            Add(hall, "Dry latch and close", BedroomLatch - .32, .91f);
            Add(hall, "Wood heel 2", 59.59, .48f);
            Add(hall, "Wood heel 3", 60.60, .49f);
            Add(hall, "Mattress and fabric", BedContact - .24, .81f);
            Add(hall, "Headphones grip", Headphones - .22, .82f);

            // The guitar's first recorded motif is 7.75 s; let it finish before the first full exchange of echoes.
            // Neither track is rendered over, time-stretched, replaced or moved to an unrelated scene.
            radio.duration = Math.Min(radio.duration, 32.8 - radio.start);
            radio.easeOutDuration = 2.6;
            Volume(radio, .29f);
            guitar.start = Headphones;
            guitar.duration = 7.75;
            guitar.easeOutDuration = .91;
            Volume(guitar, .74f);
            foreach (AudioTrack track in new[] { rhythm, hall, ambience, clock, music, tracks["Телевизоры"], tracks["Разговоры за столом"] })
                EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(timeline);
            Debug.Log($"FP_INTRO_FOLEY wrote {heels.Length} hall contacts and the voiced cut mix.");

            void Remove(AudioTrack track, Func<TimelineClip, bool> predicate)
            {
                foreach (TimelineClip clip in track.GetClips().Where(predicate).ToArray())
                    timeline.DeleteClip(clip);
            }

            void Add(AudioTrack track, string file, double start, float level, double? duration = null, double easeOut = 0)
            {
                AudioClip source = clips[file];
                TimelineClip clip = track.CreateClip(source);
                clip.displayName = "Синематик · " + file;
                clip.start = start;
                clip.duration = duration ?? source.length;
                clip.easeOutDuration = easeOut;
                Volume(clip, level);
            }
        }

        private readonly struct Heel
        {
            public readonly double Time;
            public readonly bool Left;
            public readonly bool Stop;
            public Heel(double time, bool left, bool stop) => (Time, Left, Stop) = (time, left, stop);
        }

        private static IEnumerable<Heel> HallContacts(TrackAsset track, TimelineClip window)
        {
            var motion = (AnimationPlayableAsset)track.GetClips().Single().asset;
            AnimationClip clip = motion.clip;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            AnimationCurve Coordinate(string suffix) => AnimationUtility.GetEditorCurve(clip,
                bindings.Single(binding => binding.path == "Motion" && binding.propertyName == "m_LocalPosition." + suffix));
            var x = Coordinate("x");
            var z = Coordinate("z");
            Vector2 Point(double time) => new(x.Evaluate((float)time), z.Evaluate((float)time));
            double time = window.start;
            Vector2 previous = Point(time);
            var positions = new List<(double time, double distance)> { (time, 0) };
            const double dt = 1d / 120d;
            double distance = 0;
            while (time < window.end)
            {
                time = Math.Min(window.end, time + dt);
                Vector2 next = Point(time);
                distance += Vector2.Distance(previous, next);
                positions.Add((time, distance));
                previous = next;
            }

            // Match IntroWalk.Plan. Find the keyed landing on the final retimed path, not at a fixed interval.
            double ContactAt(double goal)
            {
                for (int i = 1; i < positions.Count; i++)
                {
                    if (positions[i].distance < goal) continue;
                    var a = positions[i - 1];
                    var b = positions[i];
                    double fraction = (goal - a.distance) / Math.Max(b.distance - a.distance, .000001d);
                    return a.time + (b.time - a.time) * fraction;
                }
                return window.end;
            }

            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                double final = distance - (left ? 0 : .18);
                double first = HallStepLength * (left ? .72 : 1.62);
                for (double at = first; at < final - .40; at += HallStepLength * 2)
                    yield return new Heel(ContactAt(at), left, false);
                // The last planted foot has reached the stop before the hallway props deactivate.
                yield return new Heel(Math.Min(window.end - .025, ContactAt(final)), left, true);
            }
        }

        private static TimelineClip Cue(AudioTrack track, string name) =>
            track.GetClips().Single(clip => clip.displayName == name);

        private static AudioClip Load(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(AssetRoot + name + ".wav") ??
                throw new InvalidOperationException($"Missing cinematic Foley: {name}.");

        private static void Volume(TimelineClip clip, float gain)
        {
            var data = new SerializedObject(clip.asset);
            data.FindProperty("m_ClipProperties.volume").floatValue = gain;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(clip.asset);
        }
    }
}
