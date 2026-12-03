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
        [SerializeField, Range(.02f, .5f)] private float shakeSeconds = .19f;
        [SerializeField, Range(0f, .3f)] private float maxShake = .13f;

        private Camera view;
        private Bounds? fixedRoom;
        private float padding, zoomVelocity, shake, shakeLeft;
        private float destinationZoom;
        private Vector3 destinationPosition, roomVelocity;
        private Vector3 roomPosition;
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
            if (fixedRoom.HasValue)
            {
                if (!Mathf.Approximately(view.aspect, fittedAspect))
                    CalculateRoomTarget();
                roomPosition = Vector3.SmoothDamp(roomPosition, destinationPosition, ref roomVelocity, roomTransitionTime);
                view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, destinationZoom, ref zoomVelocity, zoomTransitionTime);
                transform.SetPositionAndRotation(roomPosition + ShakeOffset(), orientation);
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

        public Bounds EntryBounds => new((boundsMinimum + boundsMaximum) * .5f, boundsMaximum - boundsMinimum);

        public void FrameRoom(Bounds room, float cameraPadding)
        {
            if (view == null)
                view = GetComponent<Camera>();
            if (!fixedRoom.HasValue)
                roomPosition = transform.position;
            fixedRoom = room;
            padding = cameraPadding;
            CalculateRoomTarget();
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
            float strength = shake * (shakeLeft / shakeSeconds);
            float t = Time.time * 65f;
            return orientation * new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.31f + 1.2f), 0f) * strength;
        }

        private void CalculateRoomTarget()
        {
            orientation = Quaternion.Euler(pitch, 0f, 0f);
            var viewSpace = Quaternion.Inverse(orientation);
            fittedAspect = Mathf.Max(.1f, view.aspect);
            Bounds b = fixedRoom.Value;
            Vector3 p = viewSpace * b.center;
            Vector3 e = b.extents;
            float y = Mathf.Abs((viewSpace * Vector3.up).y) * e.y + Mathf.Abs((viewSpace * Vector3.forward).y) * e.z;
            destinationZoom = Mathf.Max(y + padding, (e.x + padding) / fittedAspect);
            destinationPosition = orientation * new Vector3(p.x, p.y, p.z - distance);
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
