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

        internal BoxCollider Leaf => leaf;

        private readonly Collider[] sweep = new Collider[16];
        private float angle;
        private Quaternion closedRotation = Quaternion.identity;
        private bool pairedSideConfigured;

        // A generated connection is viewed from two rooms facing opposite ways.
        // Turn the opposite room's moving assembly, not its frame, so the hinge
        // belongs to the same physical jamb and swings towards the same room.
        // No negative scales or collider size changes are needed.
        internal void ConfigurePairedSide(bool reverse)
        {
            if (pairedSideConfigured || !leaf)
                return;
            pairedSideConfigured = true;
            if (!reverse)
                return;
            closedRotation = Quaternion.Euler(0f, 180f, 0f);
            leaf.transform.localPosition = closedRotation * leaf.transform.localPosition;
            hasSwingSpace = false;
            SetPose(angle);
        }

        // A previously visited room may still be opening its counterpart. Start
        // the joined shot at the departing angle, but never override a route or
        // combat lock; the destination still owns its state.
        internal void MatchOpenPose(RoomDoor departing)
        {
            if (departing == null || !departing.Passable || EffectiveState != DoorState.Open)
                return;
            SetPose(Mathf.Clamp01(departing.angle / departing.swingAngle) * swingAngle);
        }

        private Quaternion RotationAt(float value) =>
            closedRotation * Quaternion.Euler(0f, value, 0f);
        private bool accessLocked;
        private bool pendingStageCue;
        private CharacterController protectedActor;
        private Bounds swingSpace;
        private bool hasSwingSpace, yielding;
        private const float GuardPadding = .12f;

        internal void ProtectActor(CharacterController actor) => protectedActor = actor;

        // Work in the hinge parent's space so rotated and non-uniformly scaled
        // procedural rooms use the actual door geometry, not an assumed width.
        private Bounds SwingSpace()
        {
            if (hasSwingSpace)
                return swingSpace;
            Transform hinge = leaf.transform;
            Vector3 scale = hinge.localScale;
            Vector3 half = leaf.size * .5f;
            int samples = Mathf.Max(1, Mathf.CeilToInt(swingAngle / 8f));
            var bounds = new Bounds(hinge.localPosition, Vector3.zero);
            for (int i = 0; i <= samples; i++)
            {
                var swing = RotationAt(swingAngle * i / samples);
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 p = leaf.center + new Vector3((corner & 1) == 0 ? -half.x : half.x,
                        (corner & 2) == 0 ? -half.y : half.y, (corner & 4) == 0 ? -half.z : half.z);
                    bounds.Encapsulate(hinge.localPosition + swing * Vector3.Scale(p, scale));
                }
            }
            bounds.Expand(GuardPadding * 2f);
            swingSpace = bounds;
            hasSwingSpace = true;
            return swingSpace;
        }

        internal bool ClearsArrival(Vector3 worldPosition)
        {
            if (!protectedActor || !leaf)
                return true;
            Vector3 scale = protectedActor.transform.lossyScale;
            float radius = protectedActor.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            radius += protectedActor.skinWidth;
            float height = Mathf.Max(radius, protectedActor.height * .5f * Mathf.Abs(scale.y));
            Vector3 center = worldPosition + protectedActor.transform.TransformVector(protectedActor.center);
            return !WithinSwing(center, new Vector3(radius, height, radius));
        }

        private bool ActorInSweep()
        {
            if (!protectedActor || !protectedActor.enabled || !protectedActor.gameObject.activeInHierarchy)
                return false;
            Bounds body = protectedActor.bounds;
            return WithinSwing(body.center, body.extents + Vector3.one * protectedActor.skinWidth);
        }

        private bool WithinSwing(Vector3 center, Vector3 extents)
        {
            Transform parent = leaf.transform.parent;
            Vector3 localCenter = parent.InverseTransformPoint(center);
            Vector3 x = parent.InverseTransformVector(Vector3.right * extents.x);
            Vector3 y = parent.InverseTransformVector(Vector3.up * extents.y);
            Vector3 z = parent.InverseTransformVector(Vector3.forward * extents.z);
            Vector3 half = new(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return SwingSpace().Intersects(new Bounds(localCenter, half * 2f));
        }

        private void RestoreLeafCollider()
        {
            if (!yielding)
                return;
            yielding = false;
            leaf.enabled = true;
        }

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

        private void OnDisable()
        {
            pendingStageCue = false;
            RestoreLeafCollider();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            bool closing = EffectiveState != DoorState.Open;
            bool occupied = (closing || yielding) && ActorInSweep();
            if (!occupied)
                RestoreLeafCollider();
            if (occupied && closing && (angle > 0f || OverlapsPlayer(angle)))
            {
                // A reversed step or knockback can enter after a closure started.
                // Make the leaf non-solid while it yields, never the room walls.
                if (angle < swingAngle - .05f || OverlapsPlayer(angle))
                {
                    yielding = true;
                    leaf.enabled = false;
                    SetPose(Mathf.MoveTowards(angle, swingAngle, degreesPerSecond * dt));
                }
                return;
            }

            float target = closing ? 0f : swingAngle;
            if (angle == target)
            {
                pendingStageCue = false;
                return;
            }

            // Combat locks close after the player is already clear of the doorway.
            float speed = EffectiveState == DoorState.Blocked ? degreesPerSecond * 3.5f : degreesPerSecond;
            float next = Mathf.MoveTowards(angle, target, speed * dt);
            int steps = Mathf.CeilToInt(Mathf.Abs(next - angle) / 5f);
            for (int step = steps; step > 0; step--)
            {
                float test = Mathf.Lerp(angle, next, 1f / step);
                if (!yielding && OverlapsPlayer(test))
                    return;
                SetPose(test);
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
            Quaternion orientation = hinge.parent.rotation * RotationAt(testAngle);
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
            leaf.transform.localRotation = RotationAt(angle);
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
