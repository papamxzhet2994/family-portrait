using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    public enum DoorState { Closed, Open, Blocked }

    [DisallowMultipleComponent]
    public sealed class RoomDoor : MonoBehaviour
    {
        [SerializeField] private BoxCollider leaf;
        [SerializeField] private GameObject lockIndicator;
        [SerializeField] private DoorState state;
        [SerializeField, Range(90f, 115f)] private float swingAngle = 102f;
        [SerializeField, Min(1f)] private float degreesPerSecond = 170f;
        [SerializeField] private AudioSource hingeSound;

        private readonly Collider[] sweep = new Collider[16];
        private float angle;
        private bool accessLocked;
        private bool pendingStageCue;

        public DoorState State => state;
        private DoorState EffectiveState => accessLocked ? DoorState.Blocked : state;
        internal bool AccessLocked => accessLocked;
        internal bool Passable => EffectiveState == DoorState.Open && angle >= 82f;

        internal void SetAccessLocked(bool locked)
        {
            accessLocked = locked;
            if (locked)
                pendingStageCue = false;
            UpdateLock();
        }

        private void Awake() => SetPose(EffectiveState == DoorState.Open ? swingAngle : 0f);

        public void SetState(DoorState next) => SetState(next, true);

        public void SetState(DoorState next, bool playHingeSound)
        {
            if (next == state)
                return;

            pendingStageCue = false;
            if (!accessLocked && playHingeSound && hingeSound != null && (state == DoorState.Open || next == DoorState.Open))
                hingeSound.Play();

            state = next;
            UpdateLock();
        }

        internal void SetStateWithRoomCue(DoorState next)
        {
            if (state == next)
                return;
            SetState(next, Stage02Audio.Active == null);
            pendingStageCue = !accessLocked && isActiveAndEnabled && Stage02Audio.Active != null;
        }

        private void OnDisable() => pendingStageCue = false;

        private void Update()
        {
            float target = EffectiveState == DoorState.Open ? swingAngle : 0f;
            if (angle == target)
            {
                if (Time.deltaTime > 0f)
                    pendingStageCue = false;
                return;
            }

            // Combat locks close after the player is already clear of the doorway.
            float speed = EffectiveState == DoorState.Blocked ? degreesPerSecond * 3.5f : degreesPerSecond;
            float next = Mathf.MoveTowards(angle, target, speed * Time.deltaTime);
            int steps = Mathf.CeilToInt(Mathf.Abs(next - angle) / 5f);
            for (int step = steps; step > 0; step--)
            {
                float test = Mathf.Lerp(angle, next, 1f / step);
                if (OverlapsPlayer(test))
                    return;
                SetPose(test);
                bool closing = EffectiveState != DoorState.Open;
                // The opening clip starts with the latch release; the closing clip
                // starts with contact, so wait until the moving leaf reaches its frame.
                if (pendingStageCue && (!closing || Mathf.Approximately(angle, target)))
                {
                    pendingStageCue = false;
                    Stage02Audio.Active?.PlayRoomHinge(transform.position, closing);
                }
            }
        }

        private bool OverlapsPlayer(float testAngle)
        {
            Transform hinge = leaf.transform;
            Quaternion orientation = hinge.parent.rotation * Quaternion.Euler(0f, testAngle, 0f);
            Vector3 center = hinge.position + orientation * Vector3.Scale(leaf.center, hinge.lossyScale);
            Vector3 extents = Vector3.Scale(leaf.size, hinge.lossyScale) * .5f;
            int count = Physics.OverlapBoxNonAlloc(center, extents, sweep, orientation, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (sweep[i] is CharacterController)
                    return true;
            return false;
        }

        private void SetPose(float value)
        {
            angle = value;
            leaf.transform.localRotation = Quaternion.Euler(0, angle, 0);
            UpdateLock();
        }

        private void UpdateLock()
        {
            bool show = EffectiveState == DoorState.Blocked && angle <= 0.1f;
            if (lockIndicator.activeSelf != show)
                lockIndicator.SetActive(show);
        }
    }
}
