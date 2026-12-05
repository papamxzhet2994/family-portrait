using System;
using FamilyPortrait.Characters;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Combat
{
    [DefaultExecutionOrder(-35)]
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(GameplayHeroMotor))]
    public sealed class PlayerCombat : MonoBehaviour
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
        private StatModifiers permanent, temporary;
        private Vector3 aim, stickAim;
        private Vector2 lastPointer;
        private bool hasAim, useStick, shotPending, waitingForFireRelease;
        private float bufferedUntil = -1f;
        private float canFireAt, releaseAt, aimPoseUntil;

        public Health Health => health != null ? health : GetComponent<Health>();
        public PlayerStatValues Stats => temporary.Apply(permanent.Apply(stats != null ? stats.Values : PlayerStatValues.Defaults));
        public bool Overloaded { get; private set; }
        public bool Silenced { get; private set; }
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
                    $"Разброс ±{value.Spread:0.#}°  ·  Отброс {value.Knockback:0.##}  ·  Защита {value.Invulnerability:0.##} с";
            }
        }
        public event Action<bool> Fired;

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
        }

        private void OnDisable()
        {
            fire.Disable();
            health.Hit -= React;
            health.Died -= Die;
            shotPending = false;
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
        public bool EquipBrokenMicrophone()
        {
            if (Overloaded || Health.IsDead)
                return false;

            permanent.DamageRatio += .2f;
            permanent.RadiusRatio += .19f;
            Overloaded = true;
            return true;
        }

        public bool EquipSilenced()
        {
            if (Silenced || Health.IsDead)
                return false;
            permanent.DamageRatio += .3f;
            Silenced = true;
            return true;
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

            UpdateAim();
            if (projectilePool == null)
                projectilePool = UnityEngine.Object.FindFirstObjectByType<ProjectilePool>();
            bool held = fire.IsPressed();
            if (waitingForFireRelease)
            {
                waitingForFireRelease = held;
                return;
            }
            if (fire.WasPressedThisFrame())
                bufferedUntil = Time.time + .12f;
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
            if (!shotPending || Time.time < releaseAt)
                return;
            shotPending = false;
            if (!CanControl || projectilePool == null)
                return;
            aimPoseUntil = Time.time + .12f;

            Vector3 direct = hasAim ? aim : transform.forward;
            Vector3 origin = transform.position + Vector3.up * 1.43f;
            if (hero != null && hero.TryGetSocket(HeroSocket.Mouth, out var mouth))
                origin = mouth.position;
            LastShotOrigin = origin;

            PlayerStatValues values = Stats;
            canFireAt = Time.time + 1f / values.FireRate;
            for (int i = 0; i < values.Impulses; i++)
            {
                float offset = values.Impulses > 1
                    ? Mathf.Lerp(-values.Spread, values.Spread, i / (float)(values.Impulses - 1))
                    : UnityEngine.Random.Range(-values.Spread, values.Spread);
                projectilePool.SpawnPlayer(origin + direct * .045f,
                    Quaternion.AngleAxis(offset, Vector3.up) * direct, gameObject, values, Overloaded, blockingMask);
            }

            Fired?.Invoke(Overloaded);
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
            motor.AddKnockback(hit.Knockback);
            if (!health.IsDead)
                hero?.PlayHurt();
        }

        private void Die(Health _)
        {
            SetControlEnabled(false);
            hero?.PlayDeath();
        }
    }
}
