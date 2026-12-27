using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class MusicHandoffPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject emitter;
        private AudioClip calm, combat, bossTheme, alternative;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            UnityEngine.Object.Destroy(emitter);
            foreach (var clip in new[] { calm, combat, bossTheme, alternative })
                UnityEngine.Object.Destroy(clip);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator IntroAndBossCrossfadeKeepTheFloorPlayheadAndFadeBeforeSwapping()
        {
            // Use real Unity AudioSources and DSP scheduling with reproducible test recordings.
            calm = TestClip("Calm");
            combat = TestClip("Combat");
            bossTheme = TestClip("Boss");
            alternative = TestClip("Alternate");
            emitter = new GameObject("Music handoff rig");
            emitter.SetActive(false);
            Component audio = emitter.AddComponent(Type.GetType("FamilyPortrait.Audio.Stage02Audio, Assembly-CSharp", true));
            Set(audio, "beginOnEnable", false);
            Set(audio, "safeMusic", calm);
            Set(audio, "combatStrings", combat);
            Set(audio, "bossMusic", bossTheme);
            emitter.SetActive(true);
            Call(audio, "Begin", 0f);
            var bed = Field<AudioSource>(audio, "bed");
            var boss = Field<AudioSource>(audio, "boss");
            yield return WaitFor(() => bed.volume > .24f && bed.timeSamples > 0);
            AudioClip uninterrupted = bed.clip;
            int samplesBefore = bed.timeSamples;

            Call(audio, "SetCombat", true);
            yield return WaitFor(() => Field<float>(audio, "fightMix") > .30f);
            Call(audio, "SetCombat", false);
            yield return WaitFor(() => bed.volume > .23f);
            Assert.That(bed.clip, Is.SameAs(uninterrupted));
            Assert.That(bed.timeSamples, Is.GreaterThan(samplesBefore));

            Call(audio, "SetBossEncounterMix", 1, false, true, false, bossTheme);
            yield return WaitFor(() => Field<float>(audio, "introDuck") > .95f);
            Assert.That(boss.isPlaying, Is.False);
            Assert.That(bed.volume, Is.InRange(.055f, .11f));
            int whileDucked = bed.timeSamples;

            Call(audio, "SetBossEncounterMix", 1, false, false, false, bossTheme);
            yield return WaitFor(() => boss.volume > .22f);
            Assert.That(boss.clip, Is.SameAs(bossTheme));
            Assert.That(bed.timeSamples, Is.GreaterThan(whileDucked));
            double firstStart = Field<double>(audio, "bossStartAt");
            Call(audio, "SetBossEncounterMix", 2, false, false, false, bossTheme);
            yield return null;
            Assert.That(Field<double>(audio, "bossStartAt"), Is.EqualTo(firstStart));

            Call(audio, "SetBossEncounterMix", 1, false, false, false, alternative);
            Assert.That(boss.clip, Is.SameAs(bossTheme), "An encounter change must not cut a live track.");
            yield return null;
            Assert.That(boss.clip, Is.SameAs(bossTheme));
            Assert.That(boss.volume, Is.GreaterThan(0f));
            yield return WaitFor(() => boss.clip == alternative && boss.volume > .20f);
            Assert.That(Field<double>(audio, "bossStartAt"), Is.GreaterThan(firstStart));

            Call(audio, "SetBossEncounterMix", 0, true, false, false, alternative);
            yield return WaitFor(() => boss.volume < .01f && bed.volume < .01f);
            int afterVictory = bed.timeSamples;
            Call(audio, "SetBossEncounterMix", 0, false, false, true, null);
            yield return WaitFor(() => bed.volume > .22f);
            Assert.That(boss.isPlaying, Is.False);
            Assert.That(bed.clip, Is.SameAs(uninterrupted));
            Assert.That(bed.timeSamples, Is.GreaterThan(afterVictory));
        }

        [UnityTest]
        public IEnumerator SecondFloorCrossfadesIndependentLoopsWithoutRestartingThem()
        {
            var secondCalm = Resources.Load<AudioClip>("ChildhoodIIScore/WarpedLullaby");
            var secondCombat = Resources.Load<AudioClip>("ChildhoodIIScore/DungeonNostalgia");
            Assert.That(secondCalm, Is.Not.Null);
            Assert.That(secondCombat, Is.Not.Null);
            Assert.That(secondCalm.length, Is.GreaterThan(35f));
            Assert.That(secondCombat.length, Is.GreaterThan(35f));

            calm = TestClip("First floor calm");
            combat = TestClip("First floor combat");
            emitter = new GameObject("Second floor score rig");
            emitter.SetActive(false);
            Component audio = emitter.AddComponent(Type.GetType("FamilyPortrait.Audio.Stage02Audio, Assembly-CSharp", true));
            Set(audio, "beginOnEnable", false);
            Set(audio, "safeMusic", calm);
            Set(audio, "combatStrings", combat);
            Call(audio, "SetChildhoodSecondFloor", true); // Continue directly into CHILDHOOD II.
            emitter.SetActive(true);
            Call(audio, "Begin", 0f);
            var bed = Field<AudioSource>(audio, "bed");
            var pressure = Field<AudioSource>(audio, "strings");
            yield return WaitFor(() => bed.volume > .14f && bed.timeSamples > 0);
            Assert.That(bed.clip, Is.SameAs(secondCalm));
            Assert.That(pressure.clip, Is.SameAs(secondCombat));
            Assert.That(pressure.volume, Is.Zero.Within(.0001f));
            Assert.That(bed.loop && pressure.loop, Is.True);

            int beforeCombat = bed.timeSamples;
            int pressureBefore = pressure.timeSamples;
            Call(audio, "SetCombat", true);
            yield return WaitFor(() => pressure.volume > .18f && bed.volume < .0001f);
            Assert.That(bed.timeSamples, Is.GreaterThan(beforeCombat), "The calm playhead continues under the fight.");
            Assert.That(pressure.timeSamples, Is.GreaterThan(pressureBefore), "The combat playhead is not restarted.");

            int beforeClear = bed.timeSamples;
            Call(audio, "SetCombat", false);
            yield return WaitFor(() => bed.volume > .18f && pressure.volume < .0001f);
            Assert.That(bed.timeSamples, Is.GreaterThan(beforeClear));
            Assert.That(pressure.clip, Is.SameAs(secondCombat));

            Call(audio, "FadeOut");
            Call(audio, "SetChildhoodSecondFloor", false);
            Assert.That(bed.clip, Is.SameAs(secondCalm), "A playing floor score must not cut when the request arrives.");
            Call(audio, "SetCombat", false);
            yield return WaitFor(() => bed.clip != secondCalm && bed.volume > .14f && bed.timeSamples > 0);

            Call(audio, "SetChildhoodSecondFloor", true);
            yield return WaitFor(() => bed.clip == secondCalm && bed.volume > .14f && bed.timeSamples > 0);
            int resumed = bed.timeSamples;
            Call(audio, "SetChildhoodSecondFloor", true);
            yield return WaitFor(() => bed.timeSamples > resumed);
            Assert.That(bed.clip, Is.SameAs(secondCalm), "Selecting the current floor does not restart its score.");
        }

        [UnityTest]
        public IEnumerator SchoolPlaysOwnThreeTracksAndKeepsAmbienceReady()
        {
            calm = TestClip("Inherited childhood calm");
            combat = TestClip("Inherited childhood pressure");
            bossTheme = TestClip("Inherited childhood boss");
            alternative = TestClip("Test ambience");

            emitter = new GameObject("School score rig");
            emitter.SetActive(false);
            Component audio = emitter.AddComponent(Type.GetType("FamilyPortrait.Audio.Stage02Audio, Assembly-CSharp", true));
            Set(audio, "beginOnEnable", false);
            Set(audio, "safeMusic", calm);
            Set(audio, "combatStrings", combat);
            Set(audio, "bossMusic", bossTheme);
            Set(audio, "bedroomAir", alternative);
            // A missing serialized AudioClip may still be a managed Unity object.
            // Reproduce that detached state instead of testing only a raw C# null.
            var detached = TestClip("Missing serialized school score");
            UnityEngine.Object.DestroyImmediate(detached);
            Assert.That(detached == null, Is.True);
            Assert.That(ReferenceEquals(detached, null), Is.False);
            Set(audio, "schoolExplorationMusic", detached);
            Set(audio, "schoolCombatMusic", detached);
            Set(audio, "schoolBossMusic", detached);
            Call(audio, "SetSchoolFirstFloor", true);
            emitter.SetActive(true);
            Call(audio, "Begin", 0f);

            var air = Field<AudioSource>(audio, "air");
            var boss = Field<AudioSource>(audio, "boss");
            var bed = Field<AudioSource>(audio, "bed");
            var pressure = Field<AudioSource>(audio, "strings");
            var calmTrack = Resources.Load<AudioClip>("SchoolIScore/EmptyClassroom");
            var combatTrack = Resources.Load<AudioClip>("SchoolIScore/BetweenDesks");
            var bossTrack = Resources.Load<AudioClip>("SchoolIScore/LastBell");
            foreach (var clip in new[] { calmTrack, combatTrack, bossTrack })
            {
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.channels, Is.EqualTo(2));
            }
            Assert.That(calmTrack.length, Is.GreaterThan(60f));
            Assert.That(combatTrack.length, Is.GreaterThan(55f));
            Assert.That(bossTrack.length, Is.GreaterThan(40f));
            yield return WaitFor(() => air.volume > .04f && air.isPlaying && bed.timeSamples > 0);
            Assert.That(bed.clip, Is.SameAs(calmTrack));
            Assert.That(pressure.clip, Is.SameAs(combatTrack));
            Assert.That(bed.loop && pressure.loop, Is.True);
            Assert.That(Field<AudioSource>(audio, "machinery").clip, Is.Null);
            Assert.That(air.clip, Is.SameAs(alternative));
            yield return WaitFor(() => bed.volume > .40f);
            Call(audio, "SetCombat", true);
            yield return WaitFor(() => pressure.volume > .42f && bed.volume < .0001f);
            Call(audio, "SetBossEncounterMix", 1, false, false, false, bossTheme);
            yield return WaitFor(() => boss.clip == bossTrack && boss.volume > .40f);
            Assert.That(boss.loop, Is.True);
            Call(audio, "SetCombat", false);
            Call(audio, "SetBossEncounterMix", 0, false, false, true, null);
            yield return WaitFor(() => bed.volume > .18f && !boss.isPlaying);
            Assert.That(bed.clip, Is.SameAs(calmTrack));
            Call(audio, "FadeOut");
            Call(audio, "SetSchoolFirstFloor", false);
            yield return WaitFor(() => bed.clip != calmTrack && bed.volume > .14f);

        }

        [UnityTest]
        public IEnumerator LeavingPausedRunReleasesTheListenerAndFadesTheScore()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var run = UnityEngine.Object.FindFirstObjectByType(Type.GetType(
                "FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true));
            var audio = UnityEngine.Object.FindFirstObjectByType(Type.GetType(
                "FamilyPortrait.Audio.Stage02Audio, Assembly-CSharp", true));
            var bed = Field<AudioSource>(audio, "bed");
            yield return WaitFor(() => bed.volume > .14f);

            Call(run, "SetPaused", true);
            Assert.That(AudioListener.pause, Is.True);
            float before = bed.volume;
            Call(run, "ReturnToMenu");
            Assert.That(AudioListener.pause, Is.False);
            Assert.That(Time.timeScale, Is.Zero, "Unpausing audio must not restart gameplay.");
            yield return WaitFor(() => audio != null && Field<float>(audio, "exitMix") < .65f);
            Assert.That(bed.volume, Is.LessThan(before * .7f));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu");
            Assert.That(AudioListener.pause, Is.False);
        }

        private static AudioClip TestClip(string name) => AudioClip.Create(name, 1440000, 1, 48000, false);

        private static IEnumerator WaitFor(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(done(), Is.True, "Timed out waiting for the Unity score transition.");
        }

        private static T Field<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Members).GetValue(target);
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Members).SetValue(target, value);
        private static void Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
