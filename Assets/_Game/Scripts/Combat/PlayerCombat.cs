using System;
using FamilyPortrait.Characters;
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
        [SerializeField] private InputActionReference fireBinding;
        [SerializeField] private LayerMask blockingMask = ~0;
        [SerializeField] private bool allowControl = true;
        [SerializeField] private HeroRig hero;

        private Health health;
        private GameplayHeroMotor motor;
        private InputAction fire;
        private readonly RunItemLoadout loadout = new();
        private AdamRunMutationLook mutationLook;
        private StatModifiers temporary;
        private float exchangeHealthSpent;
        private const float EchoDelay = .21f;
        private float echoAt = -1f, echoOffset;
        private Vector3 echoDirection;
        private const float ToothChance = .33f, ToothDelay = .15f;
        private float toothAt = -1f, toothDamage;
        private Health toothTarget;
        private Vector3 toothPoint;
        private PlayerStatValues echoValues;
        private int echoBounces;
        private uint echoFuzzSeed;
        private const float ChargeSeconds = 1.15f, SilenceSeconds = 1.8f;
        private float chargeTime, silenceTime;
        private bool echoOverloaded, echoRearVoice, echoDistorted, echoWavering;
        private Vector3 aim, stickAim;
        private Vector2 lastPointer;
        private bool hasAim, useStick, shotPending, waitingForFireRelease;
        private float bufferedUntil = -1f;
        private float canFireAt, releaseAt, aimPoseUntil;

        private bool insomniaFireRate;

        internal void SetFloorCombatModifiers(bool insomnia, int pressure, bool unwantedAttention)
        {
            insomniaFireRate = insomnia;
            if (Health == null)
                return;
            Health.EncounterClockMultiplier = 1f + (insomnia ? .14f : 0f) + .035f * Mathf.Clamp(pressure, 0, 2);
            Health.UnwantedAttention = unwantedAttention;
        }

        public Health Health => health != null ? health : GetComponent<Health>();
        public PlayerStatValues Stats
        {
            get
            {
                var value = loadout.Resolve(stats != null ? stats.Values : PlayerStatValues.Defaults,
                    temporary, ItemContext);
                value = ApplyActiveItemModifiers(value);
                if (insomniaFireRate)
                    value = new StatModifiers { FireRateRatio = .10f }.Apply(value);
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
        public bool CanControl => allowControl && Health != null && !Health.IsDead;
        internal bool IsScreamHeld => CanControl && !waitingForFireRelease && fire?.IsPressed() == true;
        public bool IsAimingWeapon => CanControl &&
            (shotPending || !waitingForFireRelease && fire?.IsPressed() == true || Time.time < aimPoseUntil);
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
            if (fireBinding != null && fireBinding.action != null)
                fire = fireBinding.action.Clone();
            else
            {
                fire = new InputAction("Scream Impulse", InputActionType.Button);
                fire.AddBinding("<Mouse>/leftButton");
                fire.AddBinding("<Gamepad>/rightTrigger");
            }
        }

        private void OnEnable()
        {
            fire.Enable();
            health.Hit += React;
            health.Died += Die;
            health.LethalReserve = UseLethalReserve;
            health.IncomingScale = ScaleIncomingHit;
            health.AbsorbHit = TryAbsorbActiveItemHit;
            health.SavedFromDeath += RefreshAfterSave;
        }

        private void OnDisable()
        {
            fire.Disable();
            health.Hit -= React;
            health.Died -= Die;
            health.SavedFromDeath -= RefreshAfterSave;
            health.LethalReserve = null;
            health.IncomingScale = null;
            health.AbsorbHit = null;
            ResetActiveItemEffects();
            CancelPendingShot();
        }

        private void OnDestroy() => fire?.Dispose();

        public void SetControlEnabled(bool value)
        {
            allowControl = value;
            waitingForFireRelease = value && fire?.IsPressed() == true;
            if (!value)
                CancelPendingShot();
        }

        internal void CancelPendingShot()
        {
            shotPending = false;
            aimPoseUntil = 0f;
            bufferedUntil = -1f;
            echoAt = -1f;
            toothAt = -1f;
            toothTarget = null;
            chargeTime = 0f;
        }

        public void ConfigureStage(ProjectilePool pool, Camera view)
        {
            projectilePool = pool;
            aimCamera = view;
        }

        public bool TryGetAim(out Vector3 direction)
        {
            direction = aim;
            return hasAim && CanControl;
        }

        // Permanent for the current run. The same pickup cannot stack with itself.
        public bool EquipBrokenMicrophone() => EquipItem(RunItemLoadout.Microphone);
        public bool EquipSilenced() => EquipItem(RunItemLoadout.Silenced);

        public bool EquipItem(string id)
        {
            if (Health == null || Health.IsDead || !loadout.TryEquip(id))
                return false;
            Health.SetMaximum(Stats.MaxHealth);
            if (id == RunItemLoadout.LastCookie)
                Health.Heal(2f);
            if (id == RunItemLoadout.HappyBirthday && birthday == 0)
                Health.Heal(1f);
            RefreshRunLook();
            return true;
        }

        private float ScaleIncomingHit(DamageHit _) => loadout.Has(RunItemLoadout.MothersSweater) ? .78f : 1f;

        private float UseLethalReserve() => loadout.TrySpendGift() ? 2f : 0f;

        private void RefreshAfterSave(Health _) => RefreshRunLook();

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

            TickActiveItemEffects();
            TickWhiteNoise(Time.deltaTime);
            TickTinnitus(Time.deltaTime);
            UpdateAim();
            if (projectilePool == null)
                projectilePool = UnityEngine.Object.FindFirstObjectByType<ProjectilePool>();
            bool held = fire.IsPressed();
            if (waitingForFireRelease)
            {
                waitingForFireRelease = held;
                return;
            }
            chargeTime = HasOverdrive && held
                ? Mathf.Min(ChargeSeconds, chargeTime + Time.deltaTime) : 0f;
            if (fire.WasPressedThisFrame())
                bufferedUntil = Time.time + .12f;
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
            hero?.PlayImpulse();
        }

        private void LateUpdate()
        {
            ReleaseToothPulse();
            if (echoAt >= 0f && Time.time >= echoAt && Time.deltaTime > 0f)
            {
                echoAt = -1f;
                if (CanControl && projectilePool != null)
                {
                    Vector3 echoOrigin = MouthOrigin();
                    SpawnAttack(echoOrigin, echoDirection, echoOffset, echoValues, echoOverloaded,
                        echoBounces, echoRearVoice, echoDistorted, echoFuzzSeed, echoWavering);
                    Echoed?.Invoke(echoOrigin);
                }
            }

            if (Time.deltaTime <= 0f || !shotPending || Time.time < releaseAt)
                return;
            shotPending = false;
            if (!CanControl || projectilePool == null)
                return;
            aimPoseUntil = Time.time + .12f;

            Vector3 direct = hasAim ? aim : transform.forward;
            Vector3 origin = MouthOrigin();
            LastShotOrigin = origin;

            PlayerStatValues values = Stats;
            var noiseValues = values;
            canFireAt = Time.time + 1f / values.FireRate;
            float offset = values.Impulses == 1 ? UnityEngine.Random.Range(-values.Spread, values.Spread) : 0f;
            int bounces = WallBounceBudget;
            float primaryDamage = values.Damage;
            if (loadout.Fans)
                values.Damage *= .50f;
            bool rearVoice = loadout.RearVoice;
            LastShotCharged = HasOverdrive && chargeTime >= ChargeSeconds && IsScreamHeld;
            if (LastShotCharged)
            {
                chargeTime = 0f;
                values.Damage *= 1.55f;
                primaryDamage *= 1.55f;
                values.Radius *= 1.28f;
                values.Knockback *= 1.22f;
            }
            LastShotAfterSilence = HasUnsentMessage && silenceTime >= SilenceSeconds;
            silenceTime = 0f;
            if (LastShotAfterSilence)
            {
                values.Damage *= 1.55f;
                primaryDamage *= 1.55f;
                values.Radius *= 1.12f;
            }
            TakeStoredScream(ref values, ref primaryDamage);
            bool vivid = MegaphoneBoostActive || Overloaded || LastShotCharged || LastShotAfterSilence || LastShotStoredScream >= .2f;
            uint fuzzSeed = loadout.Has(RunItemLoadout.Fuzz) ? (uint)UnityEngine.Random.Range(1, int.MaxValue) : 0u;
            bool distorted = loadout.Has(RunItemLoadout.Distortion) || fuzzSeed != 0u;
            bool wavering = loadout.Has(RunItemLoadout.UnstableFrequency);
            SpawnAttack(origin, direct, offset, values, vivid, bounces, rearVoice, distorted, fuzzSeed, wavering,
                loadout.Has(RunItemLoadout.Resonance), loadout.Has(RunItemLoadout.BrokenSpeaker),
                loadout.Has(RunItemLoadout.LooseTooth));
            if (loadout.Has(RunItemLoadout.Octaver))
                SpawnSubPulse(origin, direct, values, primaryDamage);

            // One bounded echo. It uses the original attack snapshot and never queues another attack.
            if (loadout.Echo && echoAt < 0f)
            {
                echoAt = Time.time + EchoDelay;
                echoDirection = direct;
                echoOffset = offset;
                echoBounces = bounces;
                echoFuzzSeed = fuzzSeed;
                echoWavering = wavering;
                echoOverloaded = vivid;
                echoRearVoice = rearVoice;
                echoDistorted = distorted;
                echoValues = values;
                echoValues.Damage *= .48f;
                echoValues.Knockback *= .50f;
                echoValues.Radius *= .86f;
            }

            ReleaseWhiteNoise(direct, noiseValues);
            Fired?.Invoke(Overloaded || MegaphoneBoostActive);
        }

        internal void TryQueueToothPulse(Health target, Vector3 hitPoint, float damage)
        {
            if (!CanControl || toothAt >= 0f || !(damage > 0f) || UnityEngine.Random.value >= ToothChance)
                return;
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

        private void SpawnSubPulse(Vector3 origin, Vector3 direct, PlayerStatValues values, float mainDamage)
        {
            // A single close-range bass band per primary attack. Extra emitters,
            // delayed copies and reflected waves cannot trigger another sub pulse.
            values.Damage = mainDamage * .38f;
            values.ProjectileSpeed *= .68f;
            values.Range *= .62f;
            values.Radius *= 1.32f;
            values.Knockback *= 1.55f;
            projectilePool.SpawnPlayer(origin + direct * .045f, direct, gameObject, values, false,
                blockingMask, subPulse: true);
        }

        private Vector3 MouthOrigin() => hero != null && hero.TryGetSocket(HeroSocket.Mouth, out var mouth)
            ? mouth.position : transform.position + Vector3.up * 1.43f;

        private void SpawnAttack(Vector3 origin, Vector3 direction, float singleOffset, PlayerStatValues values,
            bool overloaded, int bounces, bool rearVoice, bool distorted, uint fuzzSeed, bool wavering,
            bool resonance = false, bool speaker = false, bool tooth = false)
        {
            SpawnBurst(origin, direction, singleOffset, values, overloaded, bounces, distorted, fuzzSeed, wavering, resonance, speaker, tooth);
            if (!rearVoice)
                return;
            values.Damage *= .70f;
            values.Knockback *= .58f;
            values.Radius *= .86f;
            SpawnBurst(origin, -direction, -singleOffset, values, overloaded, bounces, distorted,
                fuzzSeed == 0u ? 0u : fuzzSeed ^ 0x9E3779B9u, wavering);
        }

        private void SpawnBurst(Vector3 origin, Vector3 direction, float singleOffset, PlayerStatValues values,
            bool overloaded, int bounces, bool distorted, uint fuzzSeed, bool wavering,
            bool resonance = false, bool speaker = false, bool tooth = false)
        {
            for (int i = 0; i < values.Impulses; i++)
            {
                float offset = values.Impulses > 1
                    ? Mathf.Lerp(-values.Spread, values.Spread, i / (float)(values.Impulses - 1))
                    : singleOffset;
                var wave = values;
                if (fuzzSeed != 0u)
                {
                    uint sample = FuzzSample(fuzzSeed, i);
                    offset += Mathf.Lerp(-4f, 4f, (sample & 0xFFFFu) / 65535f);
                    wave.Radius *= Mathf.Lerp(.84f, 1.28f, (sample >> 16) / 65535f);
                }
                bool lead = i == values.Impulses / 2;
                projectilePool.SpawnPlayer(origin + direction * .045f,
                    Quaternion.AngleAxis(offset, Vector3.up) * direction, gameObject, wave, overloaded, blockingMask,
                    bounces, distorted, resonates: resonance && lead, speaker: speaker && lead, tooth: tooth && lead,
                    wavering: wavering);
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

            Mouse mouse = Mouse.current;
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : lastPointer;
            Gamepad pad = fire.activeControl?.device as Gamepad ?? Gamepad.current;
            Vector2 stick = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
            if (pad == null || mouse != null &&
                ((pointer - lastPointer).sqrMagnitude >= 1f || mouse.leftButton.wasPressedThisFrame))
                useStick = false;
            else if (stick.sqrMagnitude > .095f || fire.activeControl?.device is Gamepad)
                useStick = true;
            lastPointer = pointer;

            if (useStick)
            {
                if (stick.sqrMagnitude > .095f)
                {
                    Vector3 right = Vector3.ProjectOnPlane(aimCamera.transform.right, Vector3.up).normalized;
                    stickAim = (right * stick.x + Vector3.Cross(right, Vector3.up) * stick.y).normalized;
                }
                aim = stickAim;
                hasAim = aim.sqrMagnitude > .5f;
                return;
            }

            if (mouse == null)
                return;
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
            motor.AddKnockback(hit.Knockback);
            if (!health.IsDead)
                hero?.PlayHurt();
        }

        private void Die(Health _)
        {
            ResetActiveItemEffects();
            SetControlEnabled(false);
            hero?.PlayDeath();
        }
    }
}
