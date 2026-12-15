using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class RoomCameraFrame : MonoBehaviour
    {
        [SerializeField] private Transform follow;
        [SerializeField] private Vector3 boundsMinimum = new(-8f, 0f, -6f);
        [SerializeField] private Vector3 boundsMaximum = new(8f, 3f, 6f);
        [SerializeField, Range(55f, 65f)] private float pitch = 60f;
        [SerializeField, Min(1f)] private float halfHeight = 3.8f;
        [SerializeField, Min(0f)] private float maximumViewportWidth;
        [SerializeField] private Vector3 focusOffset = new(0f, .62f, .85f);
        [SerializeField] private Vector2 deadZone = new(.42f, .28f);
        [SerializeField, Min(.01f)] private float followTime = .21f;
        [SerializeField, Min(8f)] private float distance = 24f;

        [SerializeField, Min(.01f)] private float roomTransitionTime = .63f;
        [SerializeField, Min(.01f)] private float zoomTransitionTime = .55f;
        [SerializeField, Range(30f, 60f)] private float explorationPitch = 42f;
        [SerializeField, Range(-25f, 0f)] private float explorationYaw = -12f;
        [SerializeField, Range(.55f, .95f)] private float explorationScale = .60f;
        [SerializeField, Range(.02f, .5f)] private float shakeSeconds = .19f;
        [SerializeField, Range(0f, .3f)] private float maxShake = .13f;

        private Camera view;
        private Bounds? fixedRoom;
        private float padding, zoomVelocity, shake, shakeLeft;
        private float destinationZoom;
        private Vector3 destinationPosition, roomVelocity;
        private Vector3 roomPosition;
        private Vector3 projectedRoomCenter;
        private Vector2 projectedRoomExtents;
        private bool trackInRoom, arenaAngle;
        private float? framePitch;
        private Quaternion orientation;
        private Quaternion inverse;
        private Vector2 lower;
        private Vector2 upper;
        private Vector2 center;
        private Vector2 goal;
        private Vector2 velocity;
        private float depth;
        private float fittedAspect;

        private void OnEnable() => Fit();

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
            {
                // A comfort change in the pause menu should take effect even with the simulation frozen.
                if (fixedRoom.HasValue && shakeLeft > 0f)
                    transform.position = roomPosition + ShakeOffset();
                return;
            }

            if (fixedRoom.HasValue)
            {
                if (!Mathf.Approximately(view.aspect, fittedAspect))
                    CalculateRoomTarget();
                bool transitioning = Mathf.Abs(view.orthographicSize - destinationZoom) > .12f;
                roomPosition = Vector3.SmoothDamp(roomPosition, RoomTarget(), ref roomVelocity,
                    trackInRoom && !transitioning ? followTime : roomTransitionTime);
                view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, destinationZoom, ref zoomVelocity, zoomTransitionTime);
                Quaternion rotation = Quaternion.Slerp(transform.rotation, orientation, 1f - Mathf.Exp(-8f * Time.deltaTime));
                transform.SetPositionAndRotation(roomPosition + ShakeOffset(), rotation);
                return;
            }

            if (!Mathf.Approximately(view.aspect, fittedAspect))
            {
                Fit();
                return;
            }

            Vector2 change = TargetInView() - goal;
            goal = Clamp(goal + new Vector2(MoveBeyondDeadZone(change.x, deadZone.x),
                MoveBeyondDeadZone(change.y, deadZone.y)));
            Vector2 next = Vector2.SmoothDamp(center, goal, ref velocity, followTime);
            center = Clamp(next);
            if (next.x != center.x)
                velocity.x = 0f;
            if (next.y != center.y)
                velocity.y = 0f;
            ApplyPose();
        }

        internal bool CombatViewReady => !fixedRoom.HasValue || view == null ||
            (roomPosition - RoomTarget()).sqrMagnitude <= 1.55f * 1.55f &&
            Mathf.Abs(view.orthographicSize - destinationZoom) <= .22f &&
            Quaternion.Angle(transform.rotation, orientation) <= 4f;

        public Bounds EntryBounds => new((boundsMinimum + boundsMaximum) * .5f, boundsMaximum - boundsMinimum);

        public void FrameRoom(Bounds room, float cameraPadding, bool trackPlayer, bool useArenaAngle = false,
            float? pitchOverride = null)
        {
            if (view == null)
                view = GetComponent<Camera>();
            if (!fixedRoom.HasValue)
                roomPosition = transform.position;
            fixedRoom = room;
            padding = cameraPadding;
            trackInRoom = trackPlayer && follow != null;
            arenaAngle = useArenaAngle;
            framePitch = pitchOverride;
            CalculateRoomTarget();
        }

        internal void ContinueFromCinematic(Vector3 position,Quaternion rotation,float halfHeight)
        {
            if(!view || !fixedRoom.HasValue)return;
            // Keep the last film frame as the starting point of the existing
            // room dampers. Procedural room framing still supplies the target.
            roomPosition=position;
            roomVelocity=Vector3.zero;
            zoomVelocity=0f;
            view.orthographicSize=halfHeight;
            transform.SetPositionAndRotation(position,rotation);
        }

        public void Shake(float strength)
        {
            shake = Mathf.Clamp(Mathf.Max(shake, strength), 0f, maxShake);
            shakeLeft = shakeSeconds;
        }

        private Vector3 ShakeOffset()
        {
            if (shakeLeft <= 0f)
                return Vector3.zero;
            shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
            float strength = shake * (shakeLeft / shakeSeconds) * AccessibilitySettings.CameraShake;
            float t = Time.time * 65f;
            return orientation * new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.31f + 1.2f), 0f) * strength;
        }

        private void CalculateRoomTarget()
        {
            bool angledFrame = trackInRoom || arenaAngle;
            float tilt = framePitch ?? (angledFrame ? explorationPitch : pitch);
            orientation = Quaternion.Euler(tilt, angledFrame ? explorationYaw : 0f, 0f);
            inverse = Quaternion.Inverse(orientation);
            fittedAspect = Mathf.Max(.1f, view.aspect);
            Bounds b = fixedRoom.Value;
            Vector3 e = b.extents;
            projectedRoomCenter = inverse * b.center;
            projectedRoomExtents = new Vector2(
                Mathf.Abs((inverse * Vector3.right).x) * e.x + Mathf.Abs((inverse * Vector3.forward).x) * e.z,
                Mathf.Abs((inverse * Vector3.right).y) * e.x + Mathf.Abs((inverse * Vector3.up).y) * e.y +
                Mathf.Abs((inverse * Vector3.forward).y) * e.z);
            float fullRoomZoom = Mathf.Max(projectedRoomExtents.y + padding,
                (projectedRoomExtents.x + padding) / fittedAspect);
            destinationZoom = trackInRoom ? fullRoomZoom * explorationScale : fullRoomZoom;
            destinationPosition = orientation * (projectedRoomCenter - Vector3.forward * distance);
        }

        private Vector3 RoomTarget()
        {
            if (!trackInRoom)
                return destinationPosition;

            var viewport = new Vector2(destinationZoom * fittedAspect, destinationZoom);
            Vector2 travel = Vector2.Max(Vector2.zero, projectedRoomExtents + Vector2.one * padding - viewport);
            Vector3 target = inverse * (follow.position + Vector3.up * .86f);
            Vector3 offset = target - projectedRoomCenter;
            target.x = projectedRoomCenter.x + Mathf.Clamp(offset.x, -travel.x, travel.x);
            target.y = projectedRoomCenter.y + Mathf.Clamp(offset.y, -travel.y, travel.y);
            target.z = projectedRoomCenter.z - distance;
            return orientation * target;
        }

        [ContextMenu("Fit Camera to Room")]
        public void Fit()
        {
            if (view == null)
                view = GetComponent<Camera>();

            if (fixedRoom.HasValue)
            {
                CalculateRoomTarget();
                return;
            }

            // Align to the walls so the room does not leave triangular gaps at the viewport corners.
            orientation = Quaternion.Euler(pitch, 0f, 0f);
            inverse = Quaternion.Inverse(orientation);
            fittedAspect = Mathf.Max(.1f, view.aspect);

            // The south floor edge and the top of the opaque north wall frame the vertical interval.
            Vector3 southFloor = inverse * Vector3.Min(boundsMinimum, boundsMaximum);
            Vector3 northWall = inverse * Vector3.Max(boundsMinimum, boundsMaximum);
            Vector2 available = (Vector2)(northWall - southFloor) * .5f;
            float availableWidth = maximumViewportWidth > 0
                ? Mathf.Min(available.x, maximumViewportWidth * .5f) : available.x;
            view.orthographic = true;
            view.orthographicSize = Mathf.Min(halfHeight, available.y,
                Mathf.Min(availableWidth, halfHeight * (16f / 9f)) / fittedAspect);
            Vector2 viewport = new(view.orthographicSize * fittedAspect, view.orthographicSize);
            lower = (Vector2)southFloor + viewport;
            upper = (Vector2)northWall - viewport;
            depth = (southFloor.z + northWall.z) * .5f - distance;
            goal = center = Clamp(TargetInView());
            velocity = Vector2.zero;
            ApplyPose();
        }

        private Vector2 TargetInView() => inverse *
            ((follow != null ? follow.position : (boundsMinimum + boundsMaximum) * .5f) + focusOffset);

        private Vector2 Clamp(Vector2 point) => new(Mathf.Clamp(point.x, lower.x, upper.x),
            Mathf.Clamp(point.y, lower.y, upper.y));

        private void ApplyPose() => transform.SetPositionAndRotation(
            orientation * new Vector3(center.x, center.y, depth) + ShakeOffset(), orientation);

        private static float MoveBeyondDeadZone(float movement, float radius) =>
            Mathf.Sign(movement) * Mathf.Max(0f, Mathf.Abs(movement) - radius);
    }
}
