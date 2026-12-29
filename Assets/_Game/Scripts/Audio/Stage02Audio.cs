using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.Audio;

namespace FamilyPortrait.Audio
{
    internal enum CuddlesSound
    {
        Windup, StepLeft, StepRight, Grip, GripMiss, Landing, Stomp, OuterStomp, RipLeft, RipRight, Collapse
    }

    /// <summary>Mixer-routed cues and synchronized music beds for the Childhood floors.</summary>
    [DisallowMultipleComponent]
    public sealed class Stage02Audio : MonoBehaviour
    {
        public static Stage02Audio Active { get; private set; }

        [Header("Routing")]
        [SerializeField] private AudioMixerGroup musicOutput;
        [SerializeField] private AudioMixerGroup ambienceOutput;
        [SerializeField] private AudioMixerGroup effectsOutput;
        [SerializeField] private AudioMixerGroup uiOutput;
        [SerializeField] private bool beginOnEnable = true;
        [SerializeField, Range(4, 20)] private int voiceCount = 10;
        [SerializeField, Min(.05f)] private float crossfadeTime = 1.15f;

        [Header("Procedural beds • identical length and tempo")]
        [SerializeField] private AudioClip safeMusic;
        [SerializeField] private AudioClip combatStrings;
        [SerializeField] private AudioClip combatMachinery;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip bossSting, photoRip;
        [SerializeField] private AudioClip bedroomAir;
        [SerializeField, Range(0, 1)] private float musicGain = .31f;
        [SerializeField, Range(0, 1)] private float ambienceGain = .21f;

        [Header("SCHOOL I score • optional scene overrides")]
        [SerializeField] private AudioClip schoolExplorationMusic;
        [SerializeField] private AudioClip schoolCombatMusic;
        [SerializeField] private AudioClip schoolBossMusic;

        [Header("One-shot cues")]
        [SerializeField] private AudioClip[] screams;
        [SerializeField] private AudioClip[] overloadedScreams;
        [SerializeField] private AudioClip screamAttack;
        [SerializeField] private AudioClip screamResonance;
        [SerializeField] private AudioClip overdriveAttack;
        [SerializeField] private AudioClip overdriveResonance;
        [SerializeField] private AudioClip delayTap;
        [SerializeField] private AudioClip chargeAccent;
        [SerializeField] private AudioClip speakerBurst;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip doorOpen;
        [SerializeField] private AudioClip doorClose;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip playerHurt;
        [SerializeField] private AudioClip roomClear;
        [SerializeField] private AudioClip[] enemyTells;
        [SerializeField] private AudioClip[] enemyAttacks;
        [SerializeField] private AudioClip enemyDeath;
        [SerializeField] private AudioClip pickup, coinPickup, healPickup;
        [SerializeField] private AudioClip death;
        [SerializeField] private AudioClip breakable;
        [SerializeField] private AudioClip uiContact;

        private AudioSource bed, strings, machinery, air, boss, ui;
        private AudioSource sting, rip;
        private AudioSource bossInhale;
        private GameObject bossInhaleOwner;
        private float bossInhaleElapsed = -1f;
        private const string BossInhaleResource = "FP_BigMouthSuction";
        private const double JoinScreamGap = .13d;
        private AudioSource throatAttack, throatResonance, throatEcho, throatAccent, throatPressure;
        private AudioClip softPressure, roughPressure;
        private float screamPitch = 1f, targetScreamPitch = 1f;
        private double screamReleasedAt = -1d;
        private AudioChorusFilter throatChorus;
        private AudioLowPassFilter throatLowPass;
        private bool screamPhrase, screamOverloaded;
        private double lastScreamPulse, screamUntil, nextSpeakerCue, nextPedalCue;
        private double nextDoorOpenCue, nextDoorCloseCue;
        private double nextMinorTextureCue, minorTellUntil;
        private AudioClip telephoneLine, cassetteLatch, whiteNoiseBurst, toyChestWindup, toyChestSnap;
        private AudioClip[] cuddlesSounds;
        private const string CuddlesSoundRoot = "CuddlesFoley/";
        private AudioSource[] voices;
        private double[] ends;
        private int lastScream = -1, lastOverloaded = -1, lastStep = -1;
        private bool started, fighting, paused, fadingOut, independentBeds;
        private bool childhoodSecondFloor, schoolFirstFloor, switchingFloorScore;
        private AudioClip warpedLullaby, dungeonNostalgia, coldApartment, secondFloorPressure;
        private AudioClip secondFloorBossMusic;
        private const string SecondFloorScoreRoot = "ChildhoodIIScore/";
        private const string SchoolScoreRoot = "SchoolIScore/";
        private float fightMix, startMix, bossMix, bossIntensity, silenceMix, exitMix = 1f;
        private AudioClip originalBossScore, requestedBossScore;
        private float introDuck;
        private int bossPhase;
        private bool victorySilence, bossIntro;
        private double bossStartAt = -1d;
        private double firstBeat;
        private void Awake()
        {
            FamilyPortrait.UI.PaperSounds.Bind(transform, uiOutput);
            bed = MakeSource("Safe guitar", musicOutput, false);
            strings = MakeSource("Combat strings", musicOutput, false);
            machinery = MakeSource("Combat machinery", musicOutput, false);
            boss = MakeSource("Boss music", musicOutput, false);
            sting = MakeSource("Boss introduction", musicOutput, false);
            sting.clip = bossSting;
            rip = MakeSource("Torn photograph", effectsOutput, false);
            rip.clip = photoRip;
            air = MakeSource("Bedroom air", ambienceOutput, false);
            throatAttack = MakeSource("Adam scream - attack", effectsOutput, true);
            throatResonance = MakeSource("Adam scream - resonance", effectsOutput, true);
            throatResonance.loop = true;
            throatResonance.volume = 0f;
            throatEcho = MakeSource("Adam scream - Delay tap", effectsOutput, true);
            throatAccent = MakeSource("Adam scream - charge accent", effectsOutput, true);
            throatPressure = MakeSource("Adam scream - air pressure", effectsOutput, true);
            softPressure = Resources.Load<AudioClip>("ChildhoodScreamPressure");
            roughPressure = Resources.Load<AudioClip>("ChildhoodScreamPressureRough");
            throatChorus = throatResonance.gameObject.AddComponent<AudioChorusFilter>();
            throatChorus.dryMix = .87f;
            throatChorus.wetMix1 = .23f;
            throatChorus.wetMix2 = .10f;
            throatChorus.wetMix3 = 0f;
            throatChorus.delay = 17f;
            throatChorus.depth = .36f;
            throatChorus.rate = .8f;
            throatChorus.enabled = false;
            throatLowPass = throatResonance.gameObject.AddComponent<AudioLowPassFilter>();
            throatLowPass.cutoffFrequency = 1780f;
            throatLowPass.enabled = false;
            if (uiContact != null)
            {
                ui = MakeSource("Interface", uiOutput, false);
                ui.ignoreListenerPause = true;
            }
            int size = Mathf.Clamp(voiceCount, 4, 20);
            voices = new AudioSource[size];
            ends = new double[size];
            for (int i = 0; i < size; i++)
                voices[i] = MakeSource($"Gameplay SFX {i + 1}", effectsOutput, true);
        }

        private void OnEnable()
        {
            Active = this;
            if (beginOnEnable)
                Begin();
        }

        private void OnDisable()
        {
            if (Active == this)
                Active = null;
            StopBossInhale();
            if (voices == null)
                return;
            foreach (AudioSource source in voices)
                source.Stop();
            bed.Stop();
            strings.Stop();
            machinery.Stop();
            boss.Stop();
            sting.Stop();
            rip.Stop();
            air.Stop();
            CutScream();
            if (ui != null)
                ui.Stop();
            System.Array.Clear(ends, 0, ends.Length);
            started = false;
            switchingFloorScore = false;
            paused = false;
            fighting = false;
            fadingOut = false;
            bossPhase = 0;
            victorySilence = bossIntro = false;
            bossStartAt = -1d;
            requestedBossScore = null;
            fightMix = startMix = bossMix = bossIntensity = silenceMix = introDuck = 0f;
            exitMix = 1f;
            nextSpeakerCue = nextDoorOpenCue = nextDoorCloseCue = 0d;
            nextMinorTextureCue = minorTellUntil = 0d;
        }

        public void Begin(float musicDelay = 0f)
        {
            if (started || !isActiveAndEnabled)
                return;
            started = true;
            firstBeat = AudioSettings.dspTime + Mathf.Max(.12f, musicDelay);
            originalBossScore = PersonalScore.Load(PersonalScore.Boss);
            if (originalBossScore == null)
                originalBossScore = bossMusic;
            requestedBossScore = SelectBossScore(true, null);
            boss.clip = null;
            boss.loop = true;
            boss.volume = 0f;
            ScheduleFloorBeds();
            Schedule(air, bedroomAir, firstBeat);
        }

        /// <summary>Call before Begin on resume, or while the current floor fades out.</summary>
        public void SetChildhoodSecondFloor(bool value)
        {
            if (childhoodSecondFloor == value)
                return;
            childhoodSecondFloor = value;
            if (value && secondFloorBossMusic == null)
            {
                secondFloorBossMusic = Resources.Load<AudioClip>(SecondFloorScoreRoot + "Vengeance");
                if (secondFloorBossMusic == null)
                    Debug.LogWarning("CHILDHOOD II: dedicated boss soundtrack is missing. Check ChildhoodIIScore/Vengeance.", this);
            }
            switchingFloorScore = started;
        }

        /// <summary>Selects SCHOOL I without borrowing either Childhood soundtrack.</summary>
        public void SetSchoolFirstFloor(bool value)
        {
            if (schoolFirstFloor == value)
                return;
            schoolFirstFloor = value;
            if (value) LoadSchoolScore();
            switchingFloorScore = started;
        }

        private void LoadSchoolScore()
        {
            // Serialized Unity objects can be detached ("fake null") in the Editor.
            // Use Unity's equality operator instead of C# null-coalescing assignment.
            if (schoolExplorationMusic == null)
                schoolExplorationMusic = Resources.Load<AudioClip>(SchoolScoreRoot + "EmptyClassroom");
            if (schoolCombatMusic == null)
                schoolCombatMusic = Resources.Load<AudioClip>(SchoolScoreRoot + "BetweenDesks");
            if (schoolBossMusic == null)
                schoolBossMusic = Resources.Load<AudioClip>(SchoolScoreRoot + "LastBell");

            if (schoolExplorationMusic == null || schoolCombatMusic == null || schoolBossMusic == null)
                Debug.LogWarning("SCHOOL I: one or more soundtrack resources are missing. Check SchoolIScore AudioClip imports.", this);
        }

        private void ScheduleFloorBeds()
        {
            if (schoolFirstFloor)
            {
                independentBeds = true;
                Schedule(bed, schoolExplorationMusic, firstBeat);
                Schedule(strings, schoolCombatMusic, firstBeat);
                return;
            }

            if (childhoodSecondFloor)
            {
                warpedLullaby ??= Resources.Load<AudioClip>(SecondFloorScoreRoot + "WarpedLullaby");
                dungeonNostalgia ??= Resources.Load<AudioClip>(SecondFloorScoreRoot + "DungeonNostalgia");
                if (warpedLullaby != null && dungeonNostalgia != null)
                {
                    independentBeds = true;
                    Schedule(bed, warpedLullaby, firstBeat);
                    Schedule(strings, dungeonNostalgia, firstBeat);
                    return;
                }

                // Keep the original synchronized score as a complete fallback, never mix one
                // imported song with one procedural layer.
                coldApartment ??= Resources.Load<AudioClip>(SecondFloorScoreRoot + "ColdApartment");
                secondFloorPressure ??= Resources.Load<AudioClip>(SecondFloorScoreRoot + "Pressure");
                if (coldApartment != null && secondFloorPressure != null)
                {
                    independentBeds = false;
                    Schedule(bed, coldApartment, firstBeat);
                    Schedule(strings, secondFloorPressure, firstBeat);
                    return;
                }
            }

            AudioClip calmMix = PersonalScore.Load(PersonalScore.Calm);
            AudioClip combatMix = PersonalScore.Load(PersonalScore.Combat);
            independentBeds = calmMix != null && combatMix != null;
            Schedule(bed, independentBeds ? calmMix : safeMusic, firstBeat);
            // The two imported mixes may be unrelated in tempo. Keep their playheads
            // running and blend their gains instead of jumping to a hard-coded cue.
            Schedule(strings, independentBeds ? combatMix : combatStrings, firstBeat);
            if (!independentBeds)
                Schedule(machinery, combatMachinery, firstBeat);
        }

        private void SwitchFloorBeds(double now)
        {
            sting.Stop();
            rip.Stop();
            // Stop only after the floor fade has reached silence. Keep the existing
            // ambience moving underneath the change and reuse all music sources.
            foreach (AudioSource source in new[] { bed, strings, machinery, boss })
            {
                source.Stop();
                source.clip = null;
                source.volume = 0f;
            }
            firstBeat = now + .12d;
            bossStartAt = -1d;
            bossPhase = 0;
            victorySilence = bossIntro = false;
            requestedBossScore = SelectBossScore(true, null);
            fightMix = startMix = bossMix = bossIntensity = silenceMix = introDuck = 0f;
            exitMix = 1f;
            fadingOut = switchingFloorScore = false;
            ScheduleFloorBeds();
        }

        public void SetCombat(bool active) => fighting = active;
        public void SetBossMusic(int phase, bool silence, bool intro) =>
            SetBossEncounterMix(phase, silence, intro, true, null);

        internal void SetBossEncounterMix(int phase, bool silence, bool intro, bool original, AudioClip alternate)
        {
            // Room state can change every frame. Leave the currently playing clip
            // untouched until the DSP transport has faded it to zero.
            requestedBossScore = SelectBossScore(original, alternate);
            bossPhase = Mathf.Clamp(phase, 0, 3);
            victorySilence = silence;
            // This mix is refreshed every frame. Start the pickup only on entry.
            if (intro && !bossIntro && started && !silence && !fadingOut && sting.clip)
            {
                sting.volume = StingGain;
                sting.Play();
            }
            bossIntro = intro;
        }

        private AudioClip SelectBossScore(bool original, AudioClip alternate)
        {
            // Floor scores have priority over encounter-specific overrides. SCHOOL I
            // remains independent, and a missing CHILDHOOD II asset falls back to
            // the encounter's existing behavior rather than blocking gameplay.
            if (schoolFirstFloor) return schoolBossMusic;
            if (childhoodSecondFloor && secondFloorBossMusic != null) return secondFloorBossMusic;
            return original ? originalBossScore : alternate;
        }

        private float StingGain => Mathf.Min(1f, 1.65f * musicGain);
        private const float RipGain = .35f;

        internal void PlayPhotoRip()
        {
            if (started && bossIntro && !fadingOut && !victorySilence && rip.clip)
            {
                rip.volume = RipGain;
                rip.Play();
            }
        }

        private AudioSource deepBreath;
        private AudioClip inhaleClip, releaseClip;

        internal void PlayDeepBreath(Vector3 position, bool inhale, float charge, float duration)
        {
            if (!CanPlayScream)
                return;
            if (deepBreath == null)
            {
                deepBreath = MakeSource("Adam · Deep breath", effectsOutput, true);
                inhaleClip = Resources.Load<AudioClip>("FP_DeepBreathInhale");
                releaseClip = Resources.Load<AudioClip>("FP_DeepBreathRelease");
            }
            deepBreath.Stop();
            deepBreath.transform.position = position;
            deepBreath.clip = inhale ? inhaleClip : releaseClip;
            deepBreath.volume = inhale ? .38f : Mathf.Lerp(.43f, .82f, charge);
            deepBreath.pitch = inhale ? Mathf.Clamp(.95f / duration, .78f, 1.38f) : Mathf.Lerp(1.31f, .97f, charge);
            if (deepBreath.clip != null)
                deepBreath.Play();
        }

        internal void StopDeepBreath()
        {
            if (deepBreath != null)
                deepBreath.Stop();
        }

        internal void CutPausedCues()
        {
            StopDeepBreath();
            StopBossInhale();
            CutScream();
            foreach (AudioSource source in voices)
                source.Stop();
        }

        internal AudioMixerGroup TransitionMusicOutput => musicOutput;

        internal void StopForFloorTransition()
        {
            // Called behind the black curtain, before the independent VideoPlayer theme starts.
            // Stop scheduled sources too; a source with isPlaying == false can still be queued.
            started = false;
            StopBossInhale();
            foreach (var source in GetComponentsInChildren<AudioSource>(true))
            {
                source.Stop();
                source.volume = 0f;
            }
        }

        public void FadeOut()
        {
            fadingOut = true;
            StopBossInhale();
            EndScream();
        }
        public void PlayUi() => ui?.PlayOneShot(uiContact, .56f);

        public void SetPaused(bool value)
        {
            if (value == paused)
                return;
            paused = value;
            SetSourcePaused(bed, value);
            SetSourcePaused(strings, value);
            SetSourcePaused(machinery, value);
            SetSourcePaused(boss, value);
            SetSourcePaused(sting, value);
            SetSourcePaused(rip, value);
            SetSourcePaused(air, value);
            // Do not resume a stale impact or footstep after a long pause.
            if (value)
                CutPausedCues();
        }

        public void PlayScream(Vector3 position, bool overloaded, float pulseInterval) =>
            PlayItemScream(position, overloaded, pulseInterval, false, false, false);

        internal void PlayItemScream(Vector3 position, bool overloaded, float pulseInterval,
            bool chorus, bool distorted, bool charged, bool octave = false)
        {
            if (!CanPlayScream)
                return;

            if (charged)
                PlayVoiceAccent(throatAccent, chargeAccent, position, .52f);

            AudioClip attack = overloaded ? overdriveAttack : screamAttack;
            AudioClip sustain = overloaded ? overdriveResonance : screamResonance;
            if (attack == null || sustain == null)
            {
                // Older prefabs can still play their existing cues.
                AudioClip cue = overloaded
                    ? Pick(overloadedScreams, ref lastOverloaded)
                    : Pick(screams, ref lastScream);
                Play(cue, position, overloaded ? .76f : .72f, .955f, 1.045f);
                return;
            }

            double now = AudioSettings.dspTime;
            bool stitch = !screamPhrase && screamReleasedAt >= 0d &&
                now - screamReleasedAt <= JoinScreamGap && throatResonance.isPlaying;
            bool opener = !stitch && (!screamPhrase || now >= screamUntil || !throatResonance.isPlaying);
            if (opener)
            {
                screamPitch = Random.Range(.985f, 1.015f);
                float pitch = PhrasePitch(distorted, octave);
                throatAttack.transform.position = position;
                throatAttack.clip = attack;
                throatAttack.pitch = pitch;
                throatAttack.volume = overloaded ? .61f : .58f;
                throatAttack.Play();

                throatResonance.Stop();
                throatResonance.transform.position = position;
                throatResonance.clip = sustain;
                throatResonance.pitch = pitch;
                throatResonance.volume = 0f;
                throatResonance.Play();
            }
            // Mode changes during a phrase bend the existing sound, never insert a second vowel.
            targetScreamPitch = PhrasePitch(distorted, octave) *
                (overloaded && throatResonance.clip != overdriveResonance ? .94f : 1f);
            PlayPressure(position, overloaded || distorted || charged, opener);

            throatChorus.enabled = chorus;
            throatLowPass.cutoffFrequency = distorted ? 1780f : 2390f;
            throatLowPass.enabled = distorted || octave;
            screamPhrase = true;
            screamReleasedAt = -1d;
            screamOverloaded = overloaded;
            throatAttack.transform.position = position;
            throatResonance.transform.position = position;
            lastScreamPulse = now;
            // Keep the resonant bed through the actual rate of fire, with a
            // watchdog if attacks stop for reasons other than input release.
            screamUntil = now + Mathf.Clamp(pulseInterval * 1.45f, .26f, 3f);
        }

        private float PhrasePitch(bool distorted, bool octave) =>
            screamPitch * (distorted ? .87f : octave ? .94f : 1f);

        private void PlayPressure(Vector3 position, bool rough, bool opener)
        {
            AudioClip clip = rough ? roughPressure : softPressure;
            if (clip == null)
                return;
            throatPressure.transform.position = position;
            throatPressure.pitch = Random.Range(.96f, 1.04f);
            throatPressure.PlayOneShot(clip, opener ? .44f : rough ? .50f : .47f);
        }

        private bool CanPlayScream => started && !paused && !fadingOut && !AudioListener.pause;

        internal void PlayScreamEcho(Vector3 position)
        {
            if (CanPlayScream)
                PlayVoiceAccent(throatEcho, delayTap, position, .47f);
        }

        // Use the existing short effect accents. Do not interrupt a voice or a hostile tell,
        // and avoid a stack of contact sounds when a fan reflects in the same frame.
        internal void PedalContact(Vector3 position, bool resonance)
        {
            double now = AudioSettings.dspTime;
            if (!CanPlayScream || now < nextPedalCue || now < minorTellUntil)
                return;
            AudioClip cue = resonance ? (chargeAccent ?? hit) : (delayTap ?? hit);
            if (PlayAccent(cue, position, resonance ? .38f : .32f, .97f, 1.03f))
                nextPedalCue = now + .12d;
        }

        private static void PlayVoiceAccent(AudioSource source, AudioClip clip, Vector3 position, float gain)
        {
            if (clip == null)
                return;
            source.Stop();
            source.clip = clip;
            source.transform.position = position;
            source.volume = gain;
            source.Play();
        }

        public void EndScream()
        {
            if (!screamPhrase)
                return;
            screamPhrase = false;
            screamReleasedAt = AudioSettings.dspTime;
        }

        public void CutScream()
        {
            EndScream();
            screamReleasedAt = -1d;
            if (throatPressure != null)
                throatPressure.Stop();
            if (throatAttack != null)
                throatAttack.Stop();
            if (throatEcho != null)
                throatEcho.Stop();
            if (throatAccent != null)
                throatAccent.Stop();
            if (throatResonance != null)
            {
                throatResonance.Stop();
                throatResonance.volume = 0f;
            }
        }

        private void UpdateScream(float dt)
        {
            if (throatResonance == null || !throatResonance.isPlaying)
                return;

            double now = AudioSettings.dspTime;
            if (now >= screamUntil)
                EndScream();
            throatResonance.pitch = Mathf.MoveTowards(throatResonance.pitch, targetScreamPitch, 1.3f * dt);
            float pressure = Mathf.Clamp01(1f - (float)(now - lastScreamPulse) / .12f);
            float target = screamPhrase ? (screamOverloaded ? .47f : .35f) + .095f * pressure : 0f;
            float speed = target > throatResonance.volume ? 4.4f : 2.85f;
            throatResonance.volume = Mathf.MoveTowards(throatResonance.volume, target, dt * speed);
            if (!screamPhrase && throatResonance.volume <= 0f && now - screamReleasedAt > JoinScreamGap)
                throatResonance.Stop();
        }

        public void PlayStep(Vector3 position) => PlayAccent(Pick(steps, ref lastStep), position, .59f, .96f, 1.05f);
        public void PlayDoor(Vector3 position, bool closed) => Play(closed ? doorClose : doorOpen, position, .72f, .96f, 1.05f);
        internal bool PlayRoomHinge(Vector3 position, bool closed)
        {
            // A room can move several leaves together. Keep one cue per direction
            // rather than adding the same transient at every doorway.
            double now = AudioSettings.dspTime;
            if (now < (closed ? nextDoorCloseCue : nextDoorOpenCue) ||
                !PlayAccent(closed ? doorClose : doorOpen, position, .71f, .96f, 1.04f))
                return false;
            if (closed) nextDoorCloseCue = now + .13d;
            else nextDoorOpenCue = now + .13d;
            return true;
        }
        internal void PlayWardrobeLatch(Vector3 position) => Play(doorOpen, position, .45f, 1.06f, 1.12f);
        public void PlayHit(Vector3 position) => PlayImpactCue(hit, position, .62f);
        internal void PlayImpactCue(AudioClip clip, Vector3 position, float gain) =>
            PlayAccent(clip, position, gain, .95f, 1.07f);
        public void PlayHurt(Vector3 position) => Play(playerHurt != null ? playerHurt : hit, position, .83f, .97f, 1.03f);
        public void PlayRoomClear(Vector3 position) => Play(roomClear, position, .69f, 1f, 1f);
        public void PlayEnemyTell(Vector3 position, int enemyKind = 0) => Play(Index(enemyTells, enemyKind), position, .74f, .96f, 1.05f);
        public void PlayEnemyAttack(Vector3 position, int enemyKind = 0) => Play(Index(enemyAttacks, enemyKind), position, .66f, .95f, 1.06f);
        public void PlayEnemyDeath(Vector3 position) => Play(enemyDeath, position, .71f, .88f, 1.11f);
        // Preload only upon entering the bear encounter; no generic enemy squeak or toy box click.
        internal void PrepareCuddlesSounds()
        {
            if (cuddlesSounds != null) return;
            var ids = (CuddlesSound[])System.Enum.GetValues(typeof(CuddlesSound));
            cuddlesSounds = new AudioClip[ids.Length];
            foreach (var id in ids)
                cuddlesSounds[(int)id] = Resources.Load<AudioClip>(CuddlesSoundRoot + id);
        }

        internal void PlayCuddlesCue(CuddlesSound cue, Vector3 position)
        {
            if (!started || paused || fadingOut || AudioListener.pause) return;
            PrepareCuddlesSounds();
            AudioClip clip = cuddlesSounds[(int)cue];
            if (!clip) return;
            float gain = cue switch
            {
                CuddlesSound.Windup => .50f,
                CuddlesSound.StepLeft or CuddlesSound.StepRight => .49f,
                CuddlesSound.GripMiss => .48f,
                CuddlesSound.Grip => .76f,
                CuddlesSound.Landing => .84f,
                CuddlesSound.Stomp => .77f,
                CuddlesSound.OuterStomp => .83f,
                CuddlesSound.RipLeft or CuddlesSound.RipRight => .70f,
                _ => .78f
            };
            if (cue is CuddlesSound.StepLeft or CuddlesSound.StepRight)
                PlayAccent(clip,position,gain,.96f,1.04f);
            else
                Play(clip,position,gain,.98f,1.02f);
        }

        public void PlayEnemyCue(AudioClip clip, Vector3 position, float gain, float minPitch = .96f, float maxPitch = 1.05f) =>
            Play(clip, position, gain, minPitch, maxPitch);
        // A dedicated, interruptible spatial effect; the long inhale must never occupy
        // a pooled hit/footstep voice or continue after the encounter is cancelled.
        internal void UpdateBossInhale(GameObject owner, Vector3 position, float elapsed, float duration)
        {
            if (!started || paused || fadingOut || AudioListener.pause || owner == null ||
                !owner.activeInHierarchy || duration <= 0f || elapsed < 0f || elapsed >= duration)
            {
                StopBossInhale(owner);
                return;
            }
            if (bossInhale == null)
            {
                AudioClip clip = Resources.Load<AudioClip>(BossInhaleResource);
                if (clip == null)
                    return;
                bossInhale = MakeSource("Big Mouth suction", effectsOutput, true);
                bossInhale.clip = clip;
                bossInhale.loop = false;
            }
            AudioClip texture = bossInhale.clip;
            float ratio = texture.length / duration;
            float targetTime = Mathf.Clamp(elapsed * ratio, 0f, texture.length - 1f / texture.frequency);
            bool restart = bossInhaleOwner != owner || bossInhaleElapsed > elapsed + .025f || !bossInhale.isPlaying;
            float step = elapsed - bossInhaleElapsed;
            float scale = !restart && Time.unscaledDeltaTime > .0001f && step > 0f
                ? step / Time.unscaledDeltaTime : Time.timeScale;
            bossInhale.pitch = Mathf.Clamp(ratio * scale, .20f, 2f);
            bossInhale.transform.position = position;
            bossInhale.volume = .72f;
            // Avoid restarting the last sample if a frame ends after the audio tail.
            if (restart && targetTime < texture.length - .025f)
            {
                bossInhale.Stop();
                bossInhale.timeSamples = Mathf.Clamp(Mathf.RoundToInt(targetTime * texture.frequency), 0, texture.samples - 1);
                bossInhale.Play();
            }
            else if (!restart && Mathf.Abs(bossInhale.time - targetTime) > .14f)
            {
                // Slow-motion effects and dropped frames follow the boss clock rather than
                // drifting; against typical frame cadence the texture plays continuously.
                bossInhale.timeSamples = Mathf.Clamp(Mathf.RoundToInt(targetTime * texture.frequency), 0, texture.samples - 1);
            }
            bossInhaleOwner = owner;
            bossInhaleElapsed = elapsed;
        }

        internal void StopBossInhale(GameObject owner = null)
        {
            if (owner != null && bossInhaleOwner != owner)
                return;
            bossInhaleOwner = null;
            bossInhaleElapsed = -1f;
            if (bossInhale == null)
                return;
            bossInhale.Stop();
            bossInhale.volume = 0f;
        }

        internal void PlayMinorAttackTell(AudioClip clip, Vector3 position)
        {
            if (!started || paused || fadingOut || AudioListener.pause || clip == null)
                return;
            // Do not queue or thin out a committed attack warning. Low-priority
            // scuttles and rustle use spare channels and yield during its onset.
            Play(clip, position, .79f, 1f, 1f);
            minorTellUntil = AudioSettings.dspTime + Mathf.Min(.24f, clip.length);
        }

        internal bool PlayMinorTexture(AudioClip clip, Vector3 position, float gain, bool spawn = false)
        {
            double now = AudioSettings.dspTime;
            if (now < nextMinorTextureCue || now < minorTellUntil ||
                !PlayAccent(clip, position, gain, .94f, 1.07f))
                return false;
            nextMinorTextureCue = now + (spawn ? .095d : .14d);
            return true;
        }

        public void PlayPickup(Vector3 position) => Play(pickup, position, .85f, .99f, 1.01f);
        internal void PlayCoin(Vector3 position) => Play(coinPickup ?? pickup, position, .67f, .96f, 1.04f);
        internal void PlayHeal(Vector3 position) => PlayAccent(healPickup ?? pickup, position, .65f, .97f, 1.04f);
        public void PlayDeath(Vector3 position) => Play(death, position, .82f, .99f, 1.01f);
        public void PlayBreak(Vector3 position) => PlayAccent(breakable, position, .63f, .94f, 1.08f);
        internal void PlayRecordedBreak(AudioClip clip, Vector3 position) =>
            PlayAccent(clip, position, .78f, 1f, 1f);
        // Recorded coin landing, at its actual contact rather than Adam's feet.
        // Fixed per-piece pitch avoids advancing the run's random stream.
        internal bool PlayPiggyBankCoin(Vector3 position, int piece) =>
            PlayAccent(coinPickup, position, .40f, 1f + .026f * (piece % 3 - 1), 1f + .026f * (piece % 3 - 1));
        internal void PlaySpeakerBurst(Vector3 position)
        {
            double now = AudioSettings.dspTime;
            if (!CanPlayScream || now < nextSpeakerCue)
                return;
            nextSpeakerCue = now + .16d;
            Play(speakerBurst, position, .54f, .97f, 1.035f);
        }

        internal void PlayTelephone(Vector3 position)
        {
            if (telephoneLine == null)
                telephoneLine = Resources.Load<AudioClip>(ChildhoodTelephone.AudioResource);
            Play(telephoneLine, position, .72f, 1f, 1f);
        }

        internal void PlayCassetteLatch(Vector3 position)
        {
            if (cassetteLatch == null)
                cassetteLatch = Resources.Load<AudioClip>("ChildhoodCassetteLatch");
            Play(cassetteLatch, position, .52f, 1f, 1f);
        }

        internal void PlayWhiteNoiseBurst(Vector3 position, float volume = .45f)
        {
            if (whiteNoiseBurst == null)
                whiteNoiseBurst = Resources.Load<AudioClip>("ChildhoodWhiteNoiseBurst");
            Play(whiteNoiseBurst, position, volume, .98f, 1.02f);
        }

        internal void PlayToyChestCue(Vector3 position, bool snap)
        {
            if (snap && toyChestSnap == null)
                toyChestSnap = Resources.Load<AudioClip>("ToyChestSnap");
            if (!snap && toyChestWindup == null)
                toyChestWindup = Resources.Load<AudioClip>("ToyChestWindup");
            Play(snap ? toyChestSnap : toyChestWindup, position, snap ? .62f : .52f, 1f, 1f);
        }

        internal void PlayPropCue(AudioClip clip, Vector3 position) => Play(clip, position, .52f, 1f, 1f);

        private AudioSource MakeSource(string label, AudioMixerGroup output, bool spatial)
        {
            var owner = new GameObject(label);
            owner.transform.SetParent(transform, false);
            AudioSource source = owner.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = output;
            source.playOnAwake = false;
            source.spatialBlend = spatial ? .65f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 32f;
            source.spread = spatial ? 13f : 0f;
            return source;
        }

        private static void Schedule(AudioSource source, AudioClip clip, double firstBeat)
        {
            if (clip == null)
                return;
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.PlayScheduled(firstBeat);
        }

        private static void SetSourcePaused(AudioSource source, bool value)
        {
            if (value)
                source.Pause();
            else
                source.UnPause();
        }

        private void Update()
        {
            // Defensive cleanup for an owner unloaded outside its normal cancellation route.
            if (bossInhale != null && bossInhale.isPlaying &&
                (bossInhaleOwner == null || !bossInhaleOwner.activeInHierarchy))
                StopBossInhale();
            if (!started || paused || AudioListener.pause)
                return;
            float dt = Time.unscaledDeltaTime;
            UpdateScream(dt);
            double now = AudioSettings.dspTime;
            if (now < firstBeat)
                return;
            if (switchingFloorScore)
            {
                startMix = Mathf.MoveTowards(startMix, 0f, dt / .34f);
                if (startMix <= 0f || exitMix <= 0f)
                {
                    SwitchFloorBeds(now);
                    return;
                }
            }
            bool dedicatedTheme = bossPhase > 0 && requestedBossScore != null;
            if (fadingOut)
            {
                exitMix = Mathf.MoveTowards(exitMix, 0f, 1.65f * dt);
                sting.volume = StingGain * exitMix;
                rip.volume = RipGain * exitMix;
            }
            else
            {
                bool wantsBoss = dedicatedTheme && !bossIntro && !victorySilence;
                if (wantsBoss && bossStartAt < 0d)
                {
                    bossStartAt = now + .10d;
                    Schedule(boss, requestedBossScore, bossStartAt);
                }

                bool handingOff = wantsBoss && boss.clip == requestedBossScore;
                // AudioSettings.dspTime is frozen by AudioListener.pause. The gameplay clock
                // is not used to decide when the scheduled recording becomes audible.
                bool audible = handingOff && bossStartAt >= 0d && now >= bossStartAt;
                bossMix = Mathf.MoveTowards(bossMix, audible ? 1f : 0f, dt / (audible ? .70f : .65f));
                if (!handingOff && bossMix <= 0f && bossStartAt >= 0d)
                {
                    boss.Stop();
                    bossStartAt = -1d;
                }
                bool prepareBoss = bossIntro || (handingOff && bossStartAt >= 0d && now < bossStartAt);
                introDuck = Mathf.MoveTowards(introDuck, prepareBoss ? 1f : 0f, dt / (prepareBoss ? .38f : .50f));
                bossIntensity = Mathf.MoveTowards(bossIntensity, Mathf.Max(0, bossPhase - 1), dt * 1.65f);
                silenceMix = Mathf.MoveTowards(silenceMix, victorySilence ? 1f : 0f,
                    dt * (victorySilence ? 3f : 1.1f));
                if (!switchingFloorScore)
                    startMix = Mathf.MoveTowards(startMix, 1f, 1.2f * dt);

                bool combatRequested = !bossIntro && !victorySilence && !dedicatedTheme && (fighting || bossPhase > 0);
                float fade = independentBeds ? (combatRequested ? .62f : .91f) :
                    Mathf.Max(.05f, crossfadeTime) * (combatRequested ? 1f : 1.45f);
                fightMix = Mathf.MoveTowards(fightMix, combatRequested ? 1f : 0f, dt / fade);
            }

            // Complementary envelopes for tracks with no shared beat grid. Neither
            // exploration nor combat beds are stopped or reset at any door.
            // The quieter school recordings need more gain than the Childhood score.
            // Keep the existing music mixer, room crossfades and player volume controls.
            float floorMusicGain = schoolFirstFloor ? Mathf.Min(.80f, musicGain * 1.7f) : musicGain;
            float gain = startMix * exitMix * floorMusicGain * (1f - silenceMix);
            float bossEnvelope = Mathf.SmoothStep(0f, 1f, bossMix);
            boss.volume = gain * bossEnvelope * (.90f + .05f * bossIntensity);
            gain *= (1f - bossEnvelope) * Mathf.Lerp(1f, .32f, introDuck);
            if (independentBeds)
            {
                if (!dedicatedTheme)
                    gain *= 1f + .045f * bossIntensity;
                var mix = ScoreCrossfade(fightMix);
                bed.volume = gain * .83f * mix.x;
                strings.volume = gain * .90f * mix.y;
            }
            else
            {
                bed.volume = gain * Mathf.Lerp(.83f, .45f, fightMix);
                strings.volume = gain * .90f * fightMix;
                machinery.volume = gain * (.67f + .07f * bossIntensity) * fightMix;
            }
            air.volume = ambienceGain * startMix * exitMix *
                Mathf.Lerp(1f, .60f, Mathf.Max(fightMix, bossMix)) * Mathf.Lerp(1f, .32f, silenceMix);
        }

        internal static Vector2 ScoreCrossfade(float blend)
        {
            // Hard endpoints keep a muted source silent even with floating-point error.
            float angle = Mathf.Clamp01(blend) * (Mathf.PI * .5f);
            return new Vector2(blend >= 1f ? 0f : Mathf.Cos(angle),
                blend <= 0f ? 0f : Mathf.Sin(angle));
        }

        internal bool TryPlayItemAccent(AudioClip clip, Vector3 position, float gain) =>
            PlayAccent(clip, position, gain, 1f, 1f);

        private bool PlayAccent(AudioClip clip, Vector3 position, float gain, float minPitch, float maxPitch)
        {
            if (!started || paused || fadingOut || AudioListener.pause || clip == null || voices == null)
                return false;

            // Feedback must land on the action, not trail it in a queue. When several pulses,
            // companions and breakables land together, discard excess accents rather than
            // interrupt an existing one-shot or crowd out the next hostile tell.
            uint busy = 0u;
            for (int i = 0; i < voices.Length; i++)
                if (voices[i].isPlaying)
                    busy |= 1u << i;
            int first = FreeAccentVoice(voices.Length, busy);
            if (first < 0)
                return false;

            AudioSource source = voices[first];
            source.transform.position = position;
            source.pitch = minPitch == maxPitch ? minPitch : Random.Range(minPitch, maxPitch);
            source.clip = clip;
            source.volume = gain;
            ends[first] = AudioSettings.dspTime + clip.length / source.pitch;
            source.Play();
            return true;
        }

        internal static int FreeAccentVoice(int voiceCount, uint busy)
        {
            int first = -1, available = 0;
            for (int i = 0; i < voiceCount; i++)
            {
                if ((busy & (1u << i)) != 0u)
                    continue;
                if (first < 0)
                    first = i;
                if (++available == 3)
                    return first; // Two channels remain free after the accent.
            }
            return -1;
        }

        private void Play(AudioClip clip, Vector3 position, float gain, float minPitch, float maxPitch)
        {
            if (!started || paused || fadingOut || clip == null)
                return;
            int index = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].isPlaying)
                {
                    index = i;
                    break;
                }
                if (ends[i] < ends[index])
                    index = i;
            }
            AudioSource source = voices[index];
            source.Stop();
            source.transform.position = position;
            source.pitch = Random.Range(minPitch, maxPitch);
            source.clip = clip;
            source.volume = gain;
            ends[index] = AudioSettings.dspTime + clip.length / source.pitch;
            source.Play();
        }

        private static AudioClip Pick(AudioClip[] variants, ref int last)
        {
            if (variants == null || variants.Length == 0)
                return null;
            int next = Random.Range(0, variants.Length);
            if (variants.Length > 1 && next == last)
                next = (next + Random.Range(1, variants.Length)) % variants.Length;
            last = next;
            return variants[next];
        }

        private static AudioClip Index(AudioClip[] variants, int index) =>
            variants != null && index >= 0 && index < variants.Length ? variants[index] : null;
    }
}
