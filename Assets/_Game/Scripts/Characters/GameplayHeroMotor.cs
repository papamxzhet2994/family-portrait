using System;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Characters
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class GameplayHeroMotor : MonoBehaviour
    {
        [SerializeField] private HeroRig hero;
        [SerializeField] private Transform view;
        [SerializeField] private InputActionReference moveBinding;
        [SerializeField] private InputActionReference sprintBinding;
        [SerializeField] private InputActionReference voiceBinding;
        [SerializeField] private AudioSource footsteps;
        [SerializeField] private bool allowVoice = true;
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.25f;
        [SerializeField, Min(0.1f)] private float runSpeed = 2.60f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(1f)] private float turnSpeed = 1060f;

        private CharacterController controller;
        private PlayerCombat combat;
        private Vector3 knockback;

        public event Action Stepped;
        public void AddKnockback(Vector3 impulse) => knockback = Vector3.ProjectOnPlane(impulse, Vector3.up);
        private InputAction move;
        private InputAction sprint;
        private InputAction voice;
        private Vector3 velocity;
        private Vector3 spawn;
        private Quaternion spawnFacing;
        private float fallSpeed;
        private float stepPhase;
        private float gait;
        private float playbackRate = 1f;
        private bool alternateStep;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            combat = GetComponent<PlayerCombat>();
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            move = moveBinding != null && moveBinding.action != null
                ? moveBinding.action.Clone() : new InputAction("Move", InputActionType.Value);
            if (move.bindings.Count == 0)
                move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            sprint = sprintBinding != null && sprintBinding.action != null ? sprintBinding.action.Clone() : null;
            voice = voiceBinding != null && voiceBinding.action != null ? voiceBinding.action.Clone() : null;
            spawn = transform.position;
            spawnFacing = transform.rotation;
        }

        private void OnEnable()
        {
            move.Enable();
            sprint?.Enable();
            voice?.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            sprint?.Disable();
            voice?.Disable();
            knockback = Vector3.zero;
            velocity = Vector3.zero;
            fallSpeed = 0f;
            stepPhase = 0f;
            gait = 0f;
            playbackRate = 1f;
            if (hero != null)
                hero.SetGait(0f);
        }

        private void OnDestroy()
        {
            move?.Dispose();
            sprint?.Dispose();
            voice?.Dispose();
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;

            bool control = combat != null ? combat.CanControl : hero != null && hero.CanMove;
            Vector2 input = control ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            Vector3 right = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized : Vector3.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3 direction = right * input.x + forward * input.y;
            float maximumSpeed = combat != null ? combat.Stats.MoveSpeed : runSpeed;
            float targetSpeed = combat != null ? maximumSpeed : (sprint?.IsPressed() == true ? runSpeed : walkSpeed);
            float response = combat != null ? Mathf.Max(acceleration, 32f) : acceleration;
            velocity = control ? Vector3.MoveTowards(velocity, direction * targetSpeed, response * delta) : Vector3.zero;
            Vector3 facingDirection = direction;
            if (combat != null && combat.TryGetAim(out var aim))
                facingDirection = aim;
            if (control && facingDirection.sqrMagnitude > 0.015f)
            {
                Quaternion facing = Quaternion.LookRotation(facingDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * delta);
            }

            fallSpeed = controller.isGrounded ? -1.5f : Mathf.Max(-18f, fallSpeed - 23f * delta);
            Vector3 before = transform.position;
            CollisionFlags contacts = controller.Move((velocity + knockback + Vector3.up * fallSpeed) * delta);
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * delta);
            float travel = Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
            float groundSpeed = travel / delta;
            float targetGait = !control ? 0f : groundSpeed < walkSpeed
                ? 0.5f * groundSpeed / walkSpeed
                : 0.5f + 0.5f * Mathf.InverseLerp(walkSpeed, maximumSpeed, groundSpeed);

            gait = Mathf.MoveTowards(gait, targetGait, 6f * delta);
            if (combat != null)
            {
                float authoredSpeed = gait > .5f
                    ? Mathf.Lerp(walkSpeed, runSpeed, (gait - .5f) * 2f)
                    : walkSpeed;
                float tempo = groundSpeed < walkSpeed || !control
                    ? 1f : Mathf.Clamp(groundSpeed / authoredSpeed, .75f, 2f);
                playbackRate = Mathf.MoveTowards(playbackRate, tempo, 5f * delta);
            }
            hero?.SetGait(gait, playbackRate);
            if (control)
                UpdateFootsteps(travel, groundSpeed, (contacts & CollisionFlags.Below) != 0, maximumSpeed);

            if (combat == null && allowVoice && voice?.WasPressedThisFrame() == true)
                hero?.PlayScream();

            if (transform.position.y < spawn.y - 2f)
                ResetPosition();
        }

        private void UpdateFootsteps(float distance, float speed, bool grounded, float maximumSpeed)
        {
            if (!grounded || speed < 0.15f)
            {
                stepPhase = 0.22f;
                return;
            }

            float stride = Mathf.Lerp(0.61f, 0.93f, Mathf.InverseLerp(walkSpeed, maximumSpeed, speed));
            stepPhase += distance / stride;
            if (stepPhase < 1f)
                return;

            stepPhase %= 1f;
            if (Stepped != null)
            {
                Stepped.Invoke();
                return;
            }
            if (footsteps == null || footsteps.clip == null)
                return;
            footsteps.pitch = alternateStep ? 0.97f : 1.04f;
            alternateStep = !alternateStep;
            footsteps.PlayOneShot(footsteps.clip);
        }

        private void ResetPosition()
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawn, spawnFacing);
            controller.enabled = true;
            velocity = Vector3.zero;
            fallSpeed = 0f;
        }

        private void OnValidate()
        {
            runSpeed = Mathf.Max(walkSpeed + 0.01f, runSpeed);
        }
    }
}
