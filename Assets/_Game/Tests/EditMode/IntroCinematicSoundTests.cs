using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

namespace FamilyPortrait.Tests
{
    public sealed class IntroCinematicSoundTests
    {
        private const string Root = "Assets/_Game/";
        private const string Foley = "Синематик · ";

        [Test]
        public void VoicedIntroUsesItsOwnFoleyAndKeepsTheOriginalMusicSources()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(Root + "Cinematics/Intro/Opening.playable");
            Assert.That(timeline, Is.Not.Null);
            var tracks = timeline.GetOutputTracks().OfType<AudioTrack>().ToDictionary(track => track.name);
            var sound = tracks["Коридор и дверь"].GetClips().OrderBy(clip => clip.start).ToArray();
            Assert.That(sound.Any(clip => clip.displayName == "Шаги к спальне"), Is.False);
            var steps = sound.Where(clip => clip.displayName.StartsWith(Foley + "Wood heel", StringComparison.Ordinal)
                                          && clip.start < 57.5).ToArray();
            Assert.That(steps.Length, Is.InRange(12, 30));
            for (int i = 0; i < steps.Length; i++)
            {
                Assert.That(steps[i].start, Is.InRange(50.2, 56.3));
                if (i > 0) Assert.That(steps[i].start, Is.GreaterThanOrEqualTo(steps[i - 1].end - .002));
            }
            Assert.That(sound.Single(clip => clip.displayName == Foley + "Dry latch and close").start + .32,
                Is.EqualTo(57.96).Within(.002));
            Assert.That(sound.Single(clip => clip.displayName == Foley + "Mattress and fabric").start + .24,
                Is.EqualTo(61.92).Within(.002));
            Assert.That(tracks["Часы · коридорный отзвук"].GetClips().Single().start, Is.Zero);

            var music = tracks["Радио и наушники"].GetClips().OrderBy(clip => clip.start).ToArray();
            Assert.That(music.Length, Is.EqualTo(2));
            Assert.That(Path(music[0]), Is.EqualTo(Root + "Audio/Intro/Distant radio tune.wav"));
            Assert.That(Path(music[1]), Is.EqualTo(Root + "Audio/Intro/Headphones - four passes of the same memory.wav"));
            Assert.That(music[0].end, Is.LessThanOrEqualTo(32.801));
            Assert.That(music[1].start, Is.EqualTo(63.43).Within(.002));
            Assert.That(music[1].end, Is.LessThan(71.3));
            Assert.That(music.All(clip => clip.easeOutDuration > .2), Is.True);

            var authored = tracks.Values.SelectMany(track => track.GetClips()).Where(clip =>
                clip.displayName.StartsWith(Foley, StringComparison.Ordinal)).ToArray();
            Assert.That(authored.Length, Is.GreaterThan(25));
            foreach (var clip in authored)
            {
                Assert.That(Path(clip), Does.StartWith(Root + "Audio/Intro/Cinematic Foley/"));
                var media = ((AudioPlayableAsset)clip.asset).clip;
                Assert.That(media, Is.Not.Null, clip.displayName);
                Assert.That(media.channels, Is.EqualTo(2), clip.displayName);
                Assert.That(clip.clipIn + clip.duration, Is.LessThanOrEqualTo(media.length + .001f), clip.displayName);
            }

            static string Path(TimelineClip clip) => AssetDatabase.GetAssetPath(((AudioPlayableAsset)clip.asset).clip);
        }
    }
}
