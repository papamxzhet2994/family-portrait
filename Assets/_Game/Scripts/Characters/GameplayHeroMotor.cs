using System;
using FamilyPortrait.Combat;
using FamilyPortrait.Controls;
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
        [SerializeField, Min(0.1f)] private float runClipSpeed = 3.60f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(1f)] private float turnSpeed = 1060f;
        [SerializeField, Min(1f)] private float travelTurnSpeed = 540f;

        private const float CombatRunCycle = .7166667f;
        private const float CombatRunRateLimit = 1.22f;

        private CharacterController controller;
        private PlayerCombat combat;
        private Vector3 knockback;
        internal const float BossPullSpeedLimit = 1.20f;
        private Vector3 bossPull;
        private int bossPullFrame = -2;

        // A bounded continuous force, independent of hit knockback and locomotion.
        // Consume once in the normal controller move, regardless of component Update order.
        internal void SetBossPull(Vector3 speed)
        {
            bossPull = Vector3.ProjectOnPlane(speed, Vector3.up);
            bossPullFrame = Time.frameCount;
        }

        private void ClearBossPull()
        {
            bossPull = Vector3.zero;
            bossPullFrame = -2;
        }

        internal float CombatAcceleration => acceleration;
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
        private float gaitVelocity;
        private float playbackRate = 1f;
        private bool alternateStep;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            combat = GetComponent<PlayerCombat>();
            if (hero == null)
                hero = GetComponentInChildren<HeroRig>(true);
            if (combat != null)
                hero?.EnableGameplayPresentation();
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
            if (combat == null) move.Enable();
            sprint?.Enable();
            voice?.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            sprint?.Disable();
            voice?.Disable();
            knockback = Vector3.zero;
            ClearBossPull();
            velocity = Vector3.zero;
            fallSpeed = 0f;
            stepPhase = 0f;
            gait = gaitVelocity = 0f;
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
            Vector2 input = control ? (combat != null ? GameControls.MoveVector :
                Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f)) : Vector2.zero;
            Vector3 right = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized : Vector3.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3 direction = right * input.x + forward * input.y;
            float maximumSpeed = combat != null ? combat.Stats.MoveSpeed : runSpeed;
            float targetSpeed = combat != null ? maximumSpeed : (sprint?.IsPressed() == true ? runSpeed : walkSpeed);
            velocity = control ? Vector3.MoveTowards(velocity, direction * targetSpeed, acceleration * delta) : Vector3.zero;
            Vector3 facingDirection = combat != null ? velocity : direction;
            bool aimingWeapon = combat != null && combat.IsAimingWeapon;
            if (combat != null && (aimingWeapon || direction.sqrMagnitude < .015f) && combat.TryGetAim(out var aim))
                facingDirection = aim;
            if (control && facingDirection.sqrMagnitude > 0.015f)
            {
                Quaternion facing = Quaternion.LookRotation(facingDirection, Vector3.up);
                float rate = combat != null && !aimingWeapon ? travelTurnSpeed : turnSpeed;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, rate * delta);
            }

            fallSpeed = controller.isGrounded ? -1.5f : Mathf.Max(-18f, fallSpeed - 23f * delta);
            Vector3 before = transform.position;
            Vector3 pull = control && Time.frameCount - bossPullFrame <= 1
                ? Vector3.ClampMagnitude(bossPull, maximumSpeed * BossPullSpeedLimit) : Vector3.zero;
            if (!control || Time.frameCount - bossPullFrame > 1)
                ClearBossPull();
            CollisionFlags contacts = controller.Move((velocity + knockback + pull + Vector3.up * fallSpeed) * delta);
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * delta);
            Vector3 planarTravel = Vector3.ProjectOnPlane(transform.position - before, Vector3.up);
            float travel = planarTravel.magnitude;
            if (combat != null)
            {
                // Skids and impulses are not footsteps. Also stop stepping at walls
                // instead of cycling the walk based on requested movement.
                float intendedTravel = velocity.magnitude * delta;
                travel = intendedTravel > .0001f
                    ? Mathf.Clamp(Vector3.Dot(planarTravel, velocity.normalized), 0f, intendedTravel)
                    : 0f;
            }
            float groundSpeed = travel / delta;
            float targetGait = !control ? 0f : groundSpeed < walkSpeed
                ? 0.5f * groundSpeed / walkSpeed
                : 0.5f + 0.5f * Mathf.InverseLerp(walkSpeed, maximumSpeed, groundSpeed);

            gait = combat != null
                ? Mathf.SmoothDamp(gait, targetGait, ref gaitVelocity, targetGait > gait ? .082f : .07f,
                    Mathf.Infinity, delta)
                : Mathf.MoveTowards(gait, targetGait, 6f * delta);
            float authoredSpeed = gait > .5f
                ? Mathf.Lerp(walkSpeed, runClipSpeed, (gait - .5f) * 2f)
                : walkSpeed;
            float tempo = groundSpeed < walkSpeed || !control
                ? 1f : Mathf.Clamp(groundSpeed / authoredSpeed, .68f, CombatRunRateLimit);
            playbackRate = Mathf.MoveTowards(playbackRate, tempo, 5f * delta);
            hero?.SetGait(gait, playbackRate);
            if (combat != null)
                hero?.SetTravel(planarTravel.normalized * travel, gait);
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

            if (combat != null && hero != null && hero.TryGetStepPhase(out float phase))
            {
                // Both Adam cycles land at 0 and 0.5. Follow the actual blend,
                // including acceleration and playback speed changes.
                bool landed = phase < stepPhase && stepPhase - phase > .5f;
                stepPhase = phase;
                if (!landed)
                    return;
            }
            else
            {
                float runningStride = Mathf.Max(.61f, runClipSpeed * CombatRunCycle * .5f);
                float stride = Mathf.Lerp(.61f, runningStride, Mathf.InverseLerp(walkSpeed, maximumSpeed, speed));
                stepPhase += distance / stride;
                if (stepPhase < 1f)
                    return;
                stepPhase %= 1f;
            }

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

        internal void CrossDoorway(Vector3 position, Vector3 inward)
        {
            // Carry only the stride into the new room. A sideways push, fall or
            // knockback must never send Adam through the other side of a door.
            float stride = Mathf.Max(0f, Vector3.Dot(velocity, inward));
            float phase = stepPhase;
            PlaceInRoom(position, Quaternion.LookRotation(inward));
            velocity = inward * stride;
            if (stride > 0f) stepPhase = phase;
        }

        internal void PlaceInRoom(Vector3 position, Quaternion facing)
        {
            combat?.CancelPendingShot();
            controller.enabled = false;
            transform.SetPositionAndRotation(position, facing);
            controller.enabled = true;
            velocity = knockback = Vector3.zero;
            ClearBossPull();
            fallSpeed = stepPhase = 0f;
        }

        private void ResetPosition()
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawn, spawnFacing);
            controller.enabled = true;
            velocity = Vector3.zero;
            ClearBossPull();
            fallSpeed = 0f;
        }

        private void OnValidate()
        {
            runSpeed = Mathf.Max(walkSpeed + 0.01f, runSpeed);
        }
    }
}
