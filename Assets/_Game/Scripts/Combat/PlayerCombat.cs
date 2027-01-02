using System;
using System.Collections.Generic;
using FamilyPortrait.Characters;
using FamilyPortrait.Childhood;
using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Combat
{
    [DefaultExecutionOrder(-35)]
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(GameplayHeroMotor))]
    public sealed partial class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerStats stats;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private ProjectilePool projectilePool;
        [SerializeField] private LayerMask blockingMask = ~0;
        [SerializeField] private bool allowControl = true;
        [SerializeField] private HeroRig hero;

        private Health health;
        private GameplayHeroMotor motor;
        private readonly RunItemLoadout loadout = new();
        private AdamRunMutationLook mutationLook;
        private StatModifiers temporary;
        private float exchangeHealthSpent;
        private const float EchoDelay = .21f;
        private const int EchoQueueLimit = 6;
        private readonly Queue<EchoSnapshot> pendingEchoes = new(EchoQueueLimit);
        private struct EchoSnapshot
        {
            public float At, Offset, BassDamage;
            public Vector3 Direction;
            public PlayerStatValues Values;
            public int Bounces;
            public uint FuzzSeed;
            public bool Overloaded, RearVoice, Charged, Wavering;
            public PedalSignal Signal, Bass;
        }
        private const float ToothDelay = .15f;
        private int toothHits;
        private float toothAt = -1f, toothDamage;
        private Health toothTarget;
        private Vector3 toothPoint;
        private const float ChargeSeconds = 1.15f;
        private const float SilenceSeconds = 1.10f;
        private float chargeTime, silenceTime;
        private Vector3 aim, stickAim;
        private InputDevice lastAimPad;
        private PadAimMode lastAimMode;
        private bool hasAim, hadStickDirection, shotPending, waitingForFireRelease;
        // Keep short taps near the end of the longer stock interval.
        private const float AttackBuffer = .17f;
        private float bufferedUntil = -1f;
        private float canFireAt, releaseAt, aimPoseUntil;
        private const float RepositionDistance = 1.25f, VolleyGap = .90f;
        private Vector3 volleyOrigin;
        private float volleyUntil;
        private int shotsFromOrigin;
        private int toggleInputContext;
        private bool attackToggleOn, lastAttackMode, waitingForToggleRelease;

        private bool ScreamInputHeld => AccessibilitySettings.ToggleAttack
            ? attackToggleOn && toggleInputContext == GameControls.InputContextRevision
            : !waitingForFireRelease && GameControls.AttackHeld;

        private bool insomniaFireRate;

        internal void SetFloorCombatModifiers(bool insomnia, int pressure, bool unwantedAttention)
        {
            insomniaFireRate = insomnia;
            if (Health == null)
                return;
            Health.EncounterClockMultiplier = (1f + (insomnia ? .14f : 0f) + .035f * Mathf.Clamp(pressure, 0, 2)) *
                (challenge?.EnemyTempoMultiplier ?? 1f);
            Health.UnwantedAttention = unwantedAttention;
        }

        private ItemRewardCatalog buildCatalog;
        internal void SetBuildRecipe(ItemRewardCatalog catalog)
        {
            buildCatalog = catalog;
            loadout.Configure(catalog);
            projectilePool?.PrepareBuildCapacity(catalog != null);
        }
        internal bool HasBuildTrait(BuildAttackTrait trait) => buildCatalog != null && loadout.HasTrait(buildCatalog, trait);
        internal bool BuildRecipeEnabled => buildCatalog != null;
        public Health Health => health != null ? health : GetComponent<Health>();
        public PlayerStatValues Stats
        {
            get
            {
                var basis = ChallengeBase();
                // The verified chance is specifically the Inner Demons primary-kill proc.
                basis.EffectChance = loadout.Has("inner_demons") ? .40f : 0f;
                var value = loadout.Resolve(basis,
                    temporary, ItemContext);
                if ((TacticalBalance || loadout.HasStockVoice) && ContinuingVolley)
                {
                    float fade = Mathf.InverseLerp(2, 6, shotsFromOrigin);
                    float penalty = TacticalBalance ? loadout.TacticalVolleyPenalty : 1f;
                    value.Damage *= 1f - (TacticalBalance ? .35f : .5f) * fade * penalty;
                    value.Range *= 1f - (TacticalBalance ? .35f : .5f) * fade * penalty;
                    value.Radius *= 1f - .25f * fade * penalty;
                }
                value = ApplyActiveItemModifiers(value);
                value = ApplyExpansionShotStats(value);
                if (insomniaFireRate)
                    value = new StatModifiers { FireRateRatio = .10f }.Apply(value);
                value.MaxHealth = ChallengeMaximum(value.MaxHealth);
                if (exchangeHealthSpent > 0f)
                    value.MaxHealth = Mathf.Max(1f, value.MaxHealth - exchangeHealthSpent);
                return value;
            }
        }

        internal bool CanExchangeHealth => CanControl && Health.Max >= 2f && Health.Current < Health.Max - 1f;

        internal bool TryExchangeHealth()
        {
            if (!CanExchangeHealth)
                return false;
            exchangeHealthSpent += 1f;
            Health.SetMaximum(Stats.MaxHealth);
            Health.Heal(3f);
            return true;
        }
        internal PlayerStatValues HudBase => ChallengeBase();
        internal PedalBoard Board => loadout.Board;
        internal int InventoryRevision => loadout.Revision;
        public bool Overloaded => loadout.Has(RunItemLoadout.Microphone);
        public bool Silenced => loadout.Has(RunItemLoadout.Silenced);
        public bool SisterGiftSpent => loadout.GiftSpent;
        public bool OwnsItem(string id) => loadout.Has(id);
        public bool HasOverdrive => loadout.Has(RunItemLoadout.Overdrive);
        public float OverdriveCharge => Mathf.Clamp01(chargeTime / ChargeSeconds);
        public bool LastShotCharged { get; private set; }
        internal bool LastShotAfterSilence { get; private set; }
        internal bool HasUnsentMessage => loadout.Has(RunItemLoadout.UnsentMessage);
        internal float UnsentCharge => Mathf.Clamp01(silenceTime / SilenceSeconds);
        internal bool HasLowHealthBoost => loadout.Has(RunItemLoadout.NotGoodEnough) &&
            health != null && health.Current > 0f && health.Current <= health.Max / 3f;
        internal bool RoomAmplifierOn { get; set; }
        internal int WallBounceBudget => loadout.WallBounces + (RoomAmplifierOn ? 1 : 0);
        public Vector3 LastShotOrigin { get; private set; }
        internal Vector3 LastPrimaryHearingDirection { get; private set; }
        public bool CanControl => allowControl && Health != null && !Health.IsDead;
        internal bool IsScreamHeld => CanControl && !ScreamDisabled && ScreamInputHeld;
        internal bool IsAutoAttackArmed => AccessibilitySettings.ToggleAttack && IsScreamHeld;
        public bool IsAimingWeapon => CanControl && !ScreamDisabled &&
            (shotPending || ScreamInputHeld || Time.time < aimPoseUntil);
        public string DebugText
        {
            get
            {
                PlayerStatValues value = Stats;
                return $"Скорость {value.MoveSpeed:0.##} м/с  ·  Урон {value.Damage:0.##}  ·  Темп {value.FireRate:0.##}/с\n" +
                    $"{value.Impulses} имп.  ·  {value.ProjectileSpeed:0.##} м/с  ·  Дальность {value.Range:0.##} м  ·  Радиус {value.Radius:0.##} м\n" +
                    $"Разброс ±{value.Spread:0.#}°  ·  Отброс {value.Knockback:0.##}  ·  Защита {value.Invulnerability:0.##} с" +
                    (RoomAmplifierOn ? $"\nКассетник включён · отражений: {WallBounceBudget}" : string.Empty) +
                    (HasLowHealthBoost ? "\nНедостаточно хорош: бонус активен" : string.Empty);
            }
        }
        public event Action<bool> Fired;
        internal event Action<Vector3> Echoed;

        private void Awake()
        {
            health = GetComponent<Health>();
            motor = GetComponent<GameplayHeroMotor>();
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);

            PlayerStatValues initial = Stats;
            health.Configure(initial.MaxHealth, initial.Invulnerability);
        }

        private void OnEnable()
        {
            health.Hit += React;
            health.Died += Die;
            health.LethalReserve = UseLethalReserve;
            health.IncomingScale = ScaleIncomingHit;
            health.AbsorbHit = TryAbsorbActiveItemHit;
            health.SavedFromDeath += RefreshAfterSave;
        }

        private void OnDisable()
        {
            health.Hit -= React;
            health.Died -= Die;
            health.SavedFromDeath -= RefreshAfterSave;
            health.LethalReserve = null;
            health.IncomingScale = null;
            health.AbsorbHit = null;
            ResetActiveItemEffects();
            ClearExpansionRoomEffects();
            CancelPendingShot();
        }

        public void SetControlEnabled(bool value)
        {
            allowControl = value;
            waitingForFireRelease = value && GameControls.AttackHeld;
            if (!value)
                CancelPendingShot();
            else
                ResetAttackToggle();
        }

        internal void CancelPendingShot()
        {
            shotsFromOrigin = 0;
            ResetAttackToggle();
            CancelScreamWindup();
            pendingEchoes.Clear();
            ResetToothPulse();
        }

        private void ResetToothPulse()
        {
            toothHits = 0;
            toothAt = -1f;
            toothTarget = null;
        }

        private void CancelScreamWindup()
        {
            CancelBreath();
            shotPending = false;
            aimPoseUntil = 0f;
            bufferedUntil = -1f;
            chargeTime = 0f;
        }

        private void ResetAttackToggle()
        {
            attackToggleOn = false;
            lastAttackMode = AccessibilitySettings.ToggleAttack;
            toggleInputContext = GameControls.InputContextRevision;
            waitingForToggleRelease = GameControls.AttackButtonHeld || GameControls.AttackButtonPressed;
        }

        private bool ReadAttackToggle()
        {
            int context = GameControls.InputContextRevision;
            if (context != toggleInputContext)
            {
                toggleInputContext = context;
                if (attackToggleOn)
                    CancelScreamWindup();
                attackToggleOn = false;
                // A fresh attack edge on the newly selected device still counts.
                waitingForToggleRelease = GameControls.AttackButtonHeld && !GameControls.AttackButtonPressed;
            }
            if (waitingForToggleRelease)
            {
                waitingForToggleRelease = GameControls.AttackButtonHeld;
                return false;
            }
            if (!GameControls.AttackButtonPressed)
                return false;

            attackToggleOn = !attackToggleOn;
            if (!attackToggleOn && !HasDeepBreath)
                CancelScreamWindup();
            return attackToggleOn;
        }

        public void ConfigureStage(ProjectilePool pool, Camera view)
        {
            projectilePool = pool;
            projectilePool?.PrepareBuildCapacity(BuildRecipeEnabled);
            aimCamera = view;
        }

        // Original input only: echoes, companions and item emissions must not be copied.
        internal uint PrimaryShotSerial { get; private set; }
        internal Vector3 LastPrimaryHeading { get; private set; }

        public bool TryGetAim(out Vector3 direction)
        {
            bool locked = BreathActive || (shotPending && HasDeepBreath);
            direction = locked ? breathHeading : aim;
            return (locked || hasAim) && CanControl;
        }

        // Permanent for the current run. The same pickup cannot stack with itself.
        public bool EquipBrokenMicrophone() => EquipItem(RunItemLoadout.Microphone);
        public bool EquipSilenced() => EquipItem(RunItemLoadout.Silenced);

        public bool EquipItem(string id)
        {
            if (Health == null || Health.IsDead || !loadout.TryEquip(id))
                return false;
            ApplyAcquiredPassive(id);
            return true;
        }

        private void ApplyAcquiredPassive(string id)
        {
            if (id == RunItemLoadout.DeepBreath)
                CancelPendingShot();
            Health.SetMaximum(Stats.MaxHealth);
            if (id == RunItemLoadout.LastCookie)
                Health.Heal(TacticalBalance ? 1f : 2f);
            if (id == RunItemLoadout.HappyBirthday && birthday == 0)
                Health.Heal(1f);
            RefreshRunLook();
        }

        private float ScaleIncomingHit(DamageHit _) => loadout.Has(RunItemLoadout.MothersSweater) ? .78f : 1f;

        private float UseLethalReserve() => loadout.TrySpendGift() ? (TacticalBalance ? 1.5f : 2f) : 0f;

        private void RefreshAfterSave(Health _) => RefreshRunLook();

        internal string[] VisibleRunMutations() => mutationLook?.VisibleItems(this) ?? Array.Empty<string>();

        private void RefreshRunLook()
        {
            if (mutationLook == null)
                mutationLook = new AdamRunMutationLook(GetComponentInChildren<AdamMutationMounts>(true));
#if UNITY_EDITOR
            mutationLook.Refresh(this, editorMutationIds);
#else
            mutationLook.Refresh(this);
#endif
        }

        public void SetTemporaryModifiers(StatModifiers value)
        {
            temporary = value;
            Health.SetMaximum(Stats.MaxHealth);
        }

        private void Update()
        {
            if (!CanControl || Time.deltaTime <= 0f)
                return;

            if (shotsFromOrigin > 0 && !ContinuingVolley)
                shotsFromOrigin = 0;
            TickActiveItemEffects();
            TickWhiteNoise(Time.deltaTime);
            TickTinnitus(Time.deltaTime);
            TickExpansionHits(Time.deltaTime);
            TickExpansionShots(Time.deltaTime);
            TickExpansionDemons(Time.deltaTime);
            bool toggle = AccessibilitySettings.ToggleAttack;
            if (toggle != lastAttackMode)
            {
                ResetAttackToggle();
                CancelScreamWindup();
                waitingForFireRelease = GameControls.AttackHeld;
            }
            if (ScreamDisabled)
            {
                ResetAttackToggle();
                CancelBreath();
                UpdateAim();
                return;
            }
            bool pressed = toggle ? ReadAttackToggle() : GameControls.AttackPressed;
            UpdateAim();
            if (projectilePool == null)
                projectilePool = UnityEngine.Object.FindFirstObjectByType<ProjectilePool>();
            if (!toggle && waitingForFireRelease)
            {
                waitingForFireRelease = GameControls.AttackHeld;
                return;
            }
            bool held = ScreamInputHeld;
            if (HasDeepBreath)
            {
                UpdateBreath(pressed, held);
                return;
            }
            chargeTime = HasOverdrive && held
                ? Mathf.Min(ChargeSeconds, chargeTime + Time.deltaTime) : 0f;
            if (pressed)
                bufferedUntil = Time.time + AttackBuffer;
            if (HasUnsentMessage && !held && !shotPending && Time.time > bufferedUntil)
                silenceTime = Mathf.Min(SilenceSeconds, silenceTime + Time.deltaTime);
            if (projectilePool == null || shotPending || !held && Time.time > bufferedUntil)
                return;

            float interval = 1f / Stats.FireRate;
            float turn = hasAim ? Vector3.Angle(transform.forward, aim) : 0f;
            float breath = Mathf.Lerp(.048f, .13f, Mathf.InverseLerp(30f, 150f, turn));
            breath = Mathf.Min(breath, interval * .5f);
            if (Time.time + breath < canFireAt)
                return;

            releaseAt = Mathf.Max(canFireAt, Time.time + breath);
            shotPending = true;
            bufferedUntil = -1f;
            hero?.BeginImpulse(releaseAt - Time.time);
        }

        // Only released primaries count. Neither input edges nor turning in place
        // restart the volley, and the next release is never delayed by it.
        private bool ContinuingVolley => shotsFromOrigin > 0 && Time.time < volleyUntil &&
            Vector3.ProjectOnPlane(transform.position - volleyOrigin, Vector3.up).sqrMagnitude <
            RepositionDistance * RepositionDistance;

        private void LateUpdate()
        {
            if (ScreamDisabled)
                return;
            if (Time.deltaTime > 0f)
                TickBreath();
            ReleaseToothPulse();
            while (pendingEchoes.Count > 0 && Time.time >= pendingEchoes.Peek().At && Time.deltaTime > 0f)
            {
                var echo = pendingEchoes.Dequeue();
                if (CanControl && projectilePool != null)
                {
                    Vector3 echoOrigin = MouthOrigin();
                    SpawnAttack(echoOrigin, echo.Direction, echo.Offset, echo.Values, echo.Overloaded,
                        echo.Bounces, echo.RearVoice, echo.Signal, echo.FuzzSeed, echo.Wavering, true, echo.Charged);
                    if (echo.Signal.Has(Pedal.Octaver))
                        SpawnSubPulse(echoOrigin, echo.Direction, echo.Values, echo.BassDamage, echo.Bass, true);
                    Echoed?.Invoke(echoOrigin);
                }
            }

            if (Time.deltaTime <= 0f || !shotPending || Time.time < releaseAt)
                return;
            shotPending = false;
            if (!CanControl || projectilePool == null || (!HasDeepBreath && AccessibilitySettings.ToggleAttack && !ScreamInputHeld))
            {
                CancelBreath();
                return;
            }
            aimPoseUntil = Time.time + .12f;

            Vector3 direct = HasDeepBreath ? breathHeading : hasAim ? aim : transform.forward;
            Vector3 origin = MouthOrigin();
            LastShotOrigin = origin;
            LastPrimaryHeading = direct;
            PrimaryShotSerial = unchecked(PrimaryShotSerial + 1u);

            PlayerStatValues values = Stats;
            if (TacticalBalance || loadout.HasStockVoice)
            {
                if (!ContinuingVolley)
                {
                    volleyOrigin = transform.position;
                    shotsFromOrigin = 0;
                }
                shotsFromOrigin = Mathf.Min(6, shotsFromOrigin + 1);
                volleyUntil = Time.time + VolleyGap;
            }
            var noiseValues = values;
            canFireAt = Time.time + 1f / values.FireRate;
            float offset = values.Impulses == 1 ? UnityEngine.Random.Range(-values.Spread, values.Spread) : 0f;
            int bounces = WallBounceBudget;
            float primaryDamage = values.Damage;
            if (loadout.Fans)
                values.Damage *= HasDeepBreath ? (BuildRecipeEnabled ? .78f : .84f) : (BuildRecipeEnabled ? .43f : .50f);
            bool rearVoice = loadout.RearVoice;
            LastShotCharged = HasOverdrive && (HasDeepBreath ? BreathCharge >= 1f : chargeTime >= ChargeSeconds && IsScreamHeld);
            if (LastShotCharged)
            {
                chargeTime = 0f;
                values.Damage *= BuildRecipeEnabled ? 1.35f : 1.55f;
                primaryDamage *= BuildRecipeEnabled ? 1.35f : 1.55f;
                values.Radius *= 1.28f;
                values.Knockback *= 1.22f;
            }
            LastShotAfterSilence = HasUnsentMessage && silenceTime >= SilenceSeconds;
            silenceTime = 0f;
            if (LastShotAfterSilence)
            {
                values.Damage *= BuildRecipeEnabled ? 1.35f : 1.55f;
                primaryDamage *= BuildRecipeEnabled ? 1.35f : 1.55f;
                values.Radius *= 1.12f;
            }
            TakeStoredScream(ref values, ref primaryDamage);
            bool vivid = MegaphoneBoostActive || Overloaded || LastShotCharged || LastShotAfterSilence || LastShotStoredScream >= .2f;
            uint fuzzSeed = loadout.Has(RunItemLoadout.Fuzz) ? (uint)UnityEngine.Random.Range(1, int.MaxValue) : 0u;
            PedalSignal signal = Board.Main;
            bool wavering = loadout.Has(RunItemLoadout.UnstableFrequency);
            if (HasDeepBreath)
                ReleaseBreath(origin, direct, ref values, ref primaryDamage);
            else
                SpawnAttack(origin, direct, offset, values, vivid, bounces, rearVoice, signal, fuzzSeed, wavering,
                    false, LastShotCharged);
            FireExpansionExtras(origin, direct, values);
            if (loadout.Has(RunItemLoadout.Octaver))
                SpawnSubPulse(origin, direct, values, primaryDamage, Board.Bass, false);

            // Snapshot every legal primary at the time of its release. Fast builds can
            // queue overlapping echoes without overwriting an earlier shot or creating a loop.
            if (loadout.Echo && pendingEchoes.Count < (BuildRecipeEnabled ? EchoQueueLimit : 1))
            {
                var echo = new EchoSnapshot
                {
                    At = Time.time + EchoDelay, Direction = direct, Offset = offset, Signal = Board.Echo,
                    Bass = Board.Bass, FuzzSeed = fuzzSeed, Wavering = wavering, RearVoice = rearVoice,
                    Values = values
                };
                echo.Bounces = (RoomAmplifierOn ? 1 : 0) + (echo.Signal.Has(Pedal.Feedback) ? 2 : 0);
                echo.Charged = LastShotCharged && echo.Signal.Has(Pedal.Overdrive);
                echo.Overloaded = vivid && (!LastShotCharged || echo.Charged);
                if (loadout.Fans && !echo.Signal.Has(Pedal.Chorus))
                {
                    echo.Values.Impulses = Mathf.Max(1, values.Impulses - 2);
                    echo.Values.Damage = primaryDamage;
                }
                float recordedDamage = primaryDamage;
                if (LastShotCharged && !echo.Charged)
                {
                    echo.Values.Damage /= BuildRecipeEnabled ? 1.35f : 1.55f;
                    recordedDamage /= BuildRecipeEnabled ? 1.35f : 1.55f;
                    echo.Values.Radius /= 1.28f;
                    echo.Values.Knockback /= 1.22f;
                }
                float echoPower = BuildRecipeEnabled ? .36f : .48f;
                echo.BassDamage = recordedDamage * echoPower;
                echo.Values.Damage *= echoPower;
                echo.Values.Knockback *= .50f;
                echo.Values.Radius *= .86f;
                pendingEchoes.Enqueue(echo);
            }

            ReleaseWhiteNoise(direct, noiseValues);
            LastPrimaryHearingDirection = direct;
            Fired?.Invoke(Overloaded || MegaphoneBoostActive);
        }

        internal void TryQueueToothPulse(Health target, Vector3 hitPoint, float damage)
        {
            if (!roomFight || !CanControl || target == null || target.IsDead || !(damage > 0f))
                return;
            if (++toothHits < 3 || toothAt >= 0f)
                return;
            toothHits = 0;
            toothTarget = target;
            toothPoint = hitPoint;
            toothDamage = damage * .40f;
            toothAt = Time.time + ToothDelay;
        }

        private void ReleaseToothPulse()
        {
            if (toothAt < 0f || Time.time < toothAt || Time.deltaTime <= 0f)
                return;
            var target = toothTarget;
            toothTarget = null;
            toothAt = -1f;
            if (!CanControl || projectilePool == null)
                return;

            Vector3 at = MouthOrigin();
            Vector3 point = target != null && !target.IsDead && target.gameObject.activeInHierarchy
                ? target.transform.position : toothPoint;
            Vector3 direction = Vector3.ProjectOnPlane(point - at, Vector3.up);
            if (direction.sqrMagnitude < .01f)
                return;
            direction.Normalize();
            PlayerStatValues values = Stats;
            values.Damage = toothDamage;
            values.Radius *= .70f;
            values.Knockback *= .42f;
            values.ProjectileSpeed *= 1.12f;
            // Directly rent one normal pressure pulse: no attack event, extra procs or voice retrigger.
            projectilePool.SpawnPlayer(at + direction * .045f, direction, gameObject, values, false,
                blockingMask, distorted: true);
        }

        private void SpawnSubPulse(Vector3 origin, Vector3 direct, PlayerStatValues values,
            float mainDamage, PedalSignal input, bool echo)
        {
            // One low voice at the octave tap, regardless of fan size. Only a downstream
            // delay can record it. Neither the low band nor the recording emits children.
            values.Damage = mainDamage * (BuildRecipeEnabled ? .30f : .38f);
            values.ProjectileSpeed *= .68f;
            values.Range *= .62f;
            values.Radius *= input.Has(Pedal.Chorus) ? 1.64f : 1.32f;
            values.Knockback *= 1.55f;
            projectilePool.SpawnPedalVoice(origin + direct * .045f, direct, gameObject, values, false,
                blockingMask, new PedalVoice(input, echo, false, 0), input.Has(Pedal.Feedback) ? 1 : 0,
                bass: true, resonance: input.Has(Pedal.Resonance));
        }

        private Vector3 MouthOrigin() => hero != null && hero.TryGetSocket(HeroSocket.Mouth, out var mouth)
            ? mouth.position : transform.position + Vector3.up * 1.43f;

        private void SpawnAttack(Vector3 origin, Vector3 direction, float singleOffset, PlayerStatValues values,
            bool overloaded, int bounces, bool rearVoice, PedalSignal signal, uint fuzzSeed, bool wavering,
            bool echo, bool charged)
        {
            SpawnBurst(origin, direction, singleOffset, values, overloaded, bounces, signal, fuzzSeed, wavering,
                echo, charged, false);
            if (!rearVoice) return;
            values.Damage *= BuildRecipeEnabled ? .55f : .70f;
            values.Knockback *= .58f;
            values.Radius *= .86f;
            SpawnBurst(origin, -direction, -singleOffset, values, overloaded, bounces, signal,
                fuzzSeed == 0u ? 0u : fuzzSeed ^ 0x9E3779B9u, wavering, echo, charged, true);
        }

        private void SpawnBurst(Vector3 origin, Vector3 direction, float singleOffset, PlayerStatValues values,
            bool overloaded, int bounces, PedalSignal signal, uint fuzzSeed, bool wavering,
            bool echo, bool charged, bool rear)
        {
            for (int i = 0; i < values.Impulses; i++)
            {
                float offset = values.Impulses > 1
                    ? Mathf.Lerp(-values.Spread, values.Spread, i / (float)(values.Impulses - 1))
                    : singleOffset;
                var wave = values;
                if (fuzzSeed != 0u && signal.Has(Pedal.Fuzz))
                {
                    uint sample = FuzzSample(fuzzSeed, signal.SharedDetune ? 0 : i);
                    offset += Mathf.Lerp(-4f, 4f, (sample & 0xFFFFu) / 65535f) * signal.Detune;
                    wave.Radius *= Mathf.Lerp(.84f, 1.28f, (sample >> 16) / 65535f);
                }
                int side = System.Math.Sign(i - values.Impulses / 2);
                bool lead = !rear && side == 0;
                bool primary = lead && !echo;
                if (side != 0 && signal.Has(Pedal.Chorus))
                    wave.ProjectileSpeed *= .93f;
                Vector3 shot = Quaternion.AngleAxis(offset, Vector3.up) * direction;
                projectilePool.SpawnPedalVoice(origin + direction * .045f, shot, gameObject, wave, overloaded,
                    blockingMask, new PedalVoice(signal, echo, charged, side), bounces,
                    primary: primary, resonance: lead && signal.Has(Pedal.Resonance),
                    speaker: primary && loadout.Has(RunItemLoadout.BrokenSpeaker),
                    tooth: primary && loadout.Has(RunItemLoadout.LooseTooth), wavering: wavering);
            }
        }

        private static uint FuzzSample(uint seed, int index)
        {
            // Derive two bounded samples without advancing the global RNG again per wave.
            // Delay reuses the same seed and preserves the shape of the attack it repeats.
            unchecked
            {
                uint sample = seed + ((uint)index + 1u) * 0x9E3779B9u;
                sample = (sample ^ (sample >> 16)) * 0x7FEB352Du;
                sample = (sample ^ (sample >> 15)) * 0x846CA68Bu;
                return sample ^ (sample >> 16);
            }
        }

        private void UpdateAim()
        {
            hasAim = false;
            if (aimCamera == null)
                aimCamera = Camera.main;
            if (aimCamera == null)
                return;

            if (GameControls.UsingGamepad)
            {
                Gamepad pad = GameControls.Pad;
                PadAimMode mode = GameControls.AimMode;
                if (lastAimPad != pad || lastAimMode != mode)
                {
                    stickAim = Vector3.zero;
                    hadStickDirection = false;
                    lastAimPad = pad;
                    lastAimMode = mode;
                }
                Vector3 right = Vector3.ProjectOnPlane(aimCamera.transform.right, Vector3.up).normalized;
                Vector3 forward = Vector3.Cross(right, Vector3.up);
                Vector2 stick = GameControls.AimVector;
                bool directAim = stick.sqrMagnitude > .0001f;
                if (directAim)
                {
                    Vector3 target = (right * stick.x + forward * stick.y).normalized;
                    // First aim from neutral snaps; sensitivity sets the turn rate during a continuous sweep.
                    float turnRate = 1440f * GameControls.AimSensitivity;
                    stickAim = mode != PadAimMode.Analog ||
                        !hadStickDirection || stickAim.sqrMagnitude < .5f ? target :
                        Vector3.RotateTowards(stickAim, target, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
                }
                hadStickDirection = directAim;
                aim = stickAim.sqrMagnitude > .5f ? stickAim : transform.forward;
                if (stickAim.sqrMagnitude <= .5f && mode != PadAimMode.Analog)
                {
                    Vector2 facing = GameControls.SnapCardinal(new Vector2(
                        Vector3.Dot(aim, right), Vector3.Dot(aim, forward)), Vector2.zero);
                    aim = right * facing.x + forward * facing.y;
                }
                hasAim = directAim || (AccessibilitySettings.ToggleAttack ? ScreamInputHeld : GameControls.AttackHeld) ||
                    (mode != PadAimMode.Analog && (shotPending || Time.time <= bufferedUntil));
                return;
            }

            hadStickDirection = false;
            var mouse = Mouse.current;
            if (mouse == null)
                return;
            Vector2 pointer = mouse.position.ReadValue();
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * .32f);
            Ray ray = aimCamera.ScreenPointToRay(pointer);
            if (!plane.Raycast(ray, out float distance))
                return;
            Vector3 projected = ray.GetPoint(distance) - transform.position;
            projected.y = 0f;
            if (projected.sqrMagnitude < .04f)
                return;
            aim = projected.normalized;
            hasAim = true;
        }

        private void React(DamageHit hit)
        {
            StoreScream(hit);
            OnExpansionHeroHit(hit);
            motor.AddKnockback(hit.Knockback);
            if (!health.IsDead && hero != null)
            {
                Vector3 incoming = hit.IncomingDirection;
                if (incoming.sqrMagnitude < .0001f && hit.Source != null)
                    incoming = transform.position - hit.Source.transform.position;
                hero.ReactToHit(incoming);
            }
        }

        private void Die(Health _)
        {
            ResetActiveItemEffects();
            ClearExpansionRoomEffects();
            SetControlEnabled(false);
            hero?.PlayDeath();
        }
    }
}
