using UnityEngine;
using UnityEngine.Audio;

namespace FamilyPortrait.Audio
{
    /// <summary>Mixer-routed cues and synchronized music beds for the first Childhood slice.</summary>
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

        [Header("Continuous beds • identical length/tempo for music")]
        [SerializeField] private AudioClip safeMusic;
        [SerializeField] private AudioClip combatStrings;
        [SerializeField] private AudioClip combatMachinery;
        [SerializeField] private AudioClip bedroomAir;
        [SerializeField, Range(0, 1)] private float musicGain = .31f;
        [SerializeField, Range(0, 1)] private float ambienceGain = .21f;

        [Header("One-shot cues")]
        [SerializeField] private AudioClip[] screams;
        [SerializeField] private AudioClip[] overloadedScreams;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip doorOpen;
        [SerializeField] private AudioClip doorClose;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip playerHurt;
        [SerializeField] private AudioClip roomClear;
        [SerializeField] private AudioClip[] enemyTells;
        [SerializeField] private AudioClip[] enemyAttacks;
        [SerializeField] private AudioClip enemyDeath;
        [SerializeField] private AudioClip pickup;
        [SerializeField] private AudioClip death;
        [SerializeField] private AudioClip breakable;
        [SerializeField] private AudioClip uiContact;

        private AudioSource bed, strings, machinery, air, ui;
        private AudioSource[] voices;
        private double[] ends;
        private int lastScream = -1, lastOverloaded = -1, lastStep = -1;
        private bool started, fighting, paused, fadingOut, personalScore;
        private float fightMix, startMix, exitMix = 1f;
        private double firstBeat;

        private void Awake()
        {
            bed = MakeSource("Safe guitar", musicOutput, false);
            strings = MakeSource("Combat strings", musicOutput, false);
            machinery = MakeSource("Combat machinery", musicOutput, false);
            air = MakeSource("Bedroom air", ambienceOutput, false);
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
            if (voices == null)
                return;
            foreach (AudioSource source in voices)
                source.Stop();
            bed.Stop();
            strings.Stop();
            machinery.Stop();
            air.Stop();
            if (ui != null)
                ui.Stop();
            System.Array.Clear(ends, 0, ends.Length);
            started = false;
            paused = false;
            fighting = false;
            fadingOut = false;
            fightMix = startMix = 0f;
            exitMix = 1f;
        }

        public void Begin(float musicDelay = 0f)
        {
            if (started || !isActiveAndEnabled)
                return;
            started = true;
            firstBeat = AudioSettings.dspTime + Mathf.Max(.12f, musicDelay);
            AudioClip calmMix = PersonalScore.Load(PersonalScore.Calm);
            AudioClip combatMix = PersonalScore.Load(PersonalScore.Combat);
            personalScore = calmMix != null && combatMix != null;
            Schedule(bed, personalScore ? calmMix : safeMusic, firstBeat);
            Schedule(strings, personalScore ? combatMix : combatStrings, firstBeat);
            Schedule(machinery, personalScore ? null : combatMachinery, firstBeat);
            Schedule(air, bedroomAir, firstBeat);
        }

        public void SetCombat(bool active) => fighting = active;
        public void FadeOut() => fadingOut = true;
        public void PlayUi() => ui?.PlayOneShot(uiContact, .56f);

        public void SetPaused(bool value)
        {
            if (value == paused)
                return;
            paused = value;
            SetSourcePaused(bed, value);
            SetSourcePaused(strings, value);
            SetSourcePaused(machinery, value);
            SetSourcePaused(air, value);
            // Do not resume a stale impact or footstep after a long pause.
            if (value)
                foreach (AudioSource source in voices)
                    source.Stop();
        }

        public void PlayScream(Vector3 position, bool overloaded = false)
        {
            AudioClip cue = overloaded
                ? Pick(overloadedScreams, ref lastOverloaded)
                : Pick(screams, ref lastScream);
            Play(cue, position, overloaded ? .76f : .72f, .955f, 1.045f);
        }

        public void PlayStep(Vector3 position) => Play(Pick(steps, ref lastStep), position, .59f, .96f, 1.05f);
        public void PlayDoor(Vector3 position, bool closed) => Play(closed ? doorClose : doorOpen, position, .72f, .96f, 1.05f);
        public void PlayHit(Vector3 position) => Play(hit, position, .62f, .95f, 1.07f);
        public void PlayHurt(Vector3 position) => Play(playerHurt != null ? playerHurt : hit, position, .83f, .97f, 1.03f);
        public void PlayRoomClear(Vector3 position) => Play(roomClear, position, .69f, 1f, 1f);
        public void PlayEnemyTell(Vector3 position, int enemyKind = 0) => Play(Index(enemyTells, enemyKind), position, .74f, .96f, 1.05f);
        public void PlayEnemyAttack(Vector3 position, int enemyKind = 0) => Play(Index(enemyAttacks, enemyKind), position, .66f, .95f, 1.06f);
        public void PlayEnemyDeath(Vector3 position) => Play(enemyDeath, position, .71f, .88f, 1.11f);
        public void PlayPickup(Vector3 position) => Play(pickup, position, .85f, .99f, 1.01f);
        public void PlayDeath(Vector3 position) => Play(death, position, .82f, .99f, 1.01f);
        public void PlayBreak(Vector3 position) => Play(breakable, position, .63f, .94f, 1.08f);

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
            if (!started || paused || AudioListener.pause || AudioSettings.dspTime < firstBeat)
                return;
            float dt = Time.unscaledDeltaTime;
            if (fadingOut)
                exitMix = Mathf.MoveTowards(exitMix, 0f, 1.45f * dt);
            else
            {
                startMix = Mathf.MoveTowards(startMix, 1f, 1.2f * dt);
                float fade = Mathf.Max(.05f, crossfadeTime) * (fighting ? 1f : 1.45f);
                fightMix = Mathf.MoveTowards(fightMix, fighting ? 1f : 0f, dt / fade);
            }
            float gain = startMix * exitMix * musicGain;
            if (personalScore)
            {
                // These are complete mixes, not stems. Keep their playheads running,
                // but attenuate both in the short overlap to avoid a harmonic clash.
                bed.volume = gain * .83f * (1f - Mathf.SmoothStep(0f, 1f, fightMix / .72f));
                strings.volume = gain * .90f * Mathf.SmoothStep(0f, 1f, (fightMix - .28f) / .72f);
            }
            else
            {
                bed.volume = gain * Mathf.Lerp(.83f, .45f, fightMix);
                strings.volume = gain * .90f * fightMix;
                machinery.volume = gain * .67f * fightMix;
            }
            air.volume = ambienceGain * startMix * exitMix * Mathf.Lerp(1f, .60f, fightMix);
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
