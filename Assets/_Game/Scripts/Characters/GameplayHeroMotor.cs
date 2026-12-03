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
        private InputAction move;
        private InputAction sprint;
        private InputAction voice;
        private Vector3 velocity;
        private Vector3 spawn;
        private Quaternion spawnFacing;
        private float fallSpeed;
        private float stepPhase;
        private float gait;
        private bool alternateStep;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            move = moveBinding.action.Clone();
            sprint = sprintBinding.action.Clone();
            voice = voiceBinding.action.Clone();
            spawn = transform.position;
            spawnFacing = transform.rotation;
        }

        private void OnEnable()
        {
            move.Enable();
            sprint.Enable();
            voice.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            sprint.Disable();
            voice.Disable();
            velocity = Vector3.zero;
            fallSpeed = 0f;
            stepPhase = 0f;
            gait = 0f;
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

            Vector2 input = hero.CanMove ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            Vector3 right = view != null ? Vector3.ProjectOnPlane(view.right, Vector3.up).normalized : Vector3.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3 direction = right * input.x + forward * input.y;
            float targetSpeed = sprint.IsPressed() ? runSpeed : walkSpeed;
            velocity = Vector3.MoveTowards(velocity, direction * targetSpeed, acceleration * delta);
            if (direction.sqrMagnitude > 0.015f)
            {
                Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * delta);
            }

            fallSpeed = controller.isGrounded ? -1.5f : Mathf.Max(-18f, fallSpeed - 23f * delta);
            Vector3 before = transform.position;
            CollisionFlags contacts = controller.Move((velocity + Vector3.up * fallSpeed) * delta);
            float travel = Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
            float groundSpeed = travel / delta;
            float targetGait = groundSpeed < walkSpeed
                ? 0.5f * groundSpeed / walkSpeed
                : 0.5f + 0.5f * Mathf.InverseLerp(walkSpeed, runSpeed, groundSpeed);

            gait = Mathf.MoveTowards(gait, targetGait, 6f * delta);
            hero.SetGait(gait);
            UpdateFootsteps(travel, groundSpeed, (contacts & CollisionFlags.Below) != 0);

            if (allowVoice && voice.WasPressedThisFrame())
                hero.PlayScream();

            if (transform.position.y < spawn.y - 2f)
                ResetPosition();
        }

        private void UpdateFootsteps(float distance, float speed, bool grounded)
        {
            if (!grounded || speed < 0.15f)
            {
                stepPhase = 0.22f;
                return;
            }

            float stride = Mathf.Lerp(0.61f, 0.93f, Mathf.InverseLerp(walkSpeed, runSpeed, speed));
            stepPhase += distance / stride;
            if (stepPhase < 1f)
                return;

            stepPhase %= 1f;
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
