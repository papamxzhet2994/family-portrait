using FamilyPortrait.Childhood;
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

        [SerializeField, Range(.3f, .8f)] private float doorSlideSeconds = .54f;
        [SerializeField, Min(.01f)] private float zoomTransitionTime = .55f;
        [SerializeField, Range(30f, 60f)] private float explorationPitch = 42f;
        [SerializeField, Range(-25f, 0f)] private float explorationYaw = -12f;
        [SerializeField, Range(.55f, .95f)] private float explorationScale = .60f;
        [SerializeField, Range(.02f, .5f)] private float shakeSeconds = .19f;
        [SerializeField, Range(0f, .3f)] private float maxShake = .13f;

        [SerializeField, Range(0f, .35f)] private float combatExpansion = .22f;
        [SerializeField, Range(0f, 2f)] private float combatPan = 1.15f;

        internal bool Bedroom { private get; set; }
        private float widthLimit = float.PositiveInfinity;
        internal Stage02Room Encounter { private get; set; }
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

        // Keep the new room's tracking independent of the pan, so a moving Adam
        // is already being followed when the doorway blend reaches its last frame.
        private Vector3 focus;
        private Vector2 trackingCenter;
        private bool resetTracking;
        private DoorwayPassage passage;
        private bool throughDoor;
        private float lens, doorProgress = 1f;

        private Vector3 kick, kickVelocity;
        private Vector2 combatOffset;
        private float extraZoom;
        private float MovingZoom => Mathf.Min(widthLimit,
            destinationZoom * (1f + extraZoom));

        private void OnEnable() => Fit();

        private void OnDisable()
        {
            passage?.Finish();
            doorProgress = 1f;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || Time.deltaTime <= 0f)
            {
                // A comfort change in the pause menu should take effect even with the simulation frozen.
                if (fixedRoom.HasValue)
                    transform.position = roomPosition + ShakeOffset();
                return;
            }

            if (fixedRoom.HasValue)
            {
                if (!Mathf.Approximately(view.aspect, fittedAspect))
                    CalculateRoomTarget();
                UpdateRoomView();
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

        internal float DoorProgress => doorProgress;

        internal void BeginDoorTravel(Transform outgoing, Vector3 join, Vector3 departure,
            RoomOpening exitOpening, RoomOpening entryOpening)
        {
            if (!fixedRoom.HasValue || !view || !isActiveAndEnabled) return;
            passage?.Finish();
            throughDoor = outgoing && follow;
            if (throughDoor)
            {
                passage ??= new DoorwayPassage(view, follow);
                passage.Begin(outgoing, join, departure, distance, exitOpening, entryOpening);
                roomPosition += join;
                transform.position += join;
            }
            doorProgress = 0f;
            roomVelocity = kick = kickVelocity = Vector3.zero;
            zoomVelocity = shakeLeft = shake = 0f;
        }

        private void UpdateRoomView()
        {
            // A room may take a long frame to instantiate. Don't spend the entire
            // transition on that frame, or skip through it when returning from pause.
            float dt = Mathf.Min(Time.deltaTime, .05f);
            UpdateTrackingCenter();
            FrameEncounter();
            Vector3 target = RoomTarget();
            float size = MovingZoom;
            if (doorProgress == 0f)
            {
                focus = target;
                lens = size;
            }
            float settle = trackInRoom || Bedroom ? followTime : zoomTransitionTime * .56f;
            focus = Vector3.SmoothDamp(focus, target, ref roomVelocity, settle, Mathf.Infinity, dt);
            lens = Mathf.SmoothDamp(lens, size, ref zoomVelocity, zoomTransitionTime * .72f, Mathf.Infinity, dt);
            bool arriving = doorProgress < 1f;
            doorProgress = Mathf.Min(1f, doorProgress + dt / doorSlideSeconds);

            Quaternion rotation = Quaternion.Slerp(transform.rotation, orientation, 1f - Mathf.Exp(-10f * dt));
            float zoom = lens;
            Vector3 pivot = focus;
            if (arriving && throughDoor)
            {
                float t = Mathf.SmoothStep(0f, 1f, doorProgress);
                passage.Sample(doorProgress);
                rotation = Quaternion.Slerp(passage.StartAngle, orientation, t);
                // Keep the doorway moving evenly across the screen when the
                // bedroom and the destination have very different framing.
                zoom = passage.StartSize * Mathf.Pow(lens / passage.StartSize, t);
                Vector3 anchor = passage.CrossingPoint;
                pivot = anchor + zoom * Vector3.Lerp((passage.StartPivot - anchor) / passage.StartSize,
                    (focus - anchor) / lens, t);
            }
            view.orthographicSize = zoom;
            roomPosition = pivot - rotation * Vector3.forward * distance;
            transform.SetPositionAndRotation(roomPosition + ShakeOffset(), rotation);
        }

        private void UpdateTrackingCenter()
        {
            if (!follow || !(trackInRoom || Bedroom)) return;
            Vector2 subject = inverse * (follow.position + Vector3.up * .86f);
            if (resetTracking)
            {
                trackingCenter = subject;
                resetTracking = false;
            }
            // A reversal must cross the inner frame before it can pull the
            // camera back. Use projected units so both axes feel consistent.
            Vector2 delta = subject - trackingCenter;
            trackingCenter += new Vector2(MoveBeyondDeadZone(delta.x, deadZone.x),
                MoveBeyondDeadZone(delta.y, deadZone.y));
        }

        private void FrameEncounter()
        {
            float previousZoom = extraZoom;
            extraZoom = 0f;
            combatOffset = Vector2.zero;
            if (!trackInRoom || !Encounter || arenaAngle) return;

            // Use the edges of the active wave, not a changing nearest target.
            // Keep the normal follow composition while the fight fits inside it.
            Vector2 adam = inverse * (follow.position + Vector3.up * .86f);
            Vector2 low = adam, high = adam;
            foreach (var enemy in Encounter.CameraSubjects)
            {
                if (!enemy || !enemy.isActiveAndEnabled || enemy.IsDefeated) continue;
                Vector2 point = inverse * (enemy.transform.position + Vector3.up * .86f);
                low = Vector2.Min(low, point);
                high = Vector2.Max(high, point);
            }
            // A boss is an encounter subject, not a reason to change the lens
            // orientation or detach the camera from Adam. Use the existing
            // moving body focus; never include dead/reward-only arenas.
            var boss = Encounter.Boss;
            bool activeBoss = Encounter.State == Stage02Room.Progress.Active &&
                boss && boss.isActiveAndEnabled && !boss.IntroActive && !boss.Cleared &&
                boss.Health != null && !boss.Health.IsDead;
            if (activeBoss)
            {
                Vector2 subject = inverse * boss.IntroFrame.center;
                low = Vector2.Min(low, subject);
                high = Vector2.Max(high, subject);
            }
            if (low == high) return;

            // Both the player and major threats need to read in the same shot.
            // Reuse the normal ranged-threat framing for boss telegraphs; no
            // special angle, fixed arena target or full-room lens is required.
            bool preserveThreat = Encounter.HasRangedThreats || activeBoss;
            float intensity = AccessibilitySettings.EffectsIntensity;
            Vector2 desired = trackingCenter;
            Vector2 margin = new(.85f, 1.05f);
            Vector2 reach = Vector2.Max(high - desired, desired - low) + margin;
            float size = Mathf.Max((reach.x - combatPan) / fittedAspect, reach.y - combatPan);
            // Leave a little extra air for incoming shots, closing back in after the last kill.
            extraZoom = Mathf.Clamp(size / destinationZoom - 1f, combatExpansion * .22f, combatExpansion) * intensity;
            // Hold the wider shot for the wave instead of pumping the lens
            // every time a melee enemy advances or falls back.
            extraZoom = Mathf.Max(extraZoom, Mathf.Min(previousZoom, combatExpansion * intensity));
            if (preserveThreat)
            {
                // Preserve both ends of a shot even in a long room.
                Vector2 extent = (high - low) * .5f + margin;
                float volley = Mathf.Max(extent.x / fittedAspect, extent.y);
                extraZoom = Mathf.Max(extraZoom, volley / destinationZoom - 1f);
            }
            Vector2 safe = new Vector2(MovingZoom * fittedAspect, MovingZoom) - margin;
            Vector2 push = Vector2.Max(Vector2.zero, high - desired - safe)
                - Vector2.Max(Vector2.zero, desired - low - safe);
            combatOffset = preserveThreat ? push :
                Vector2.ClampMagnitude(push, combatPan) * intensity;
        }

        internal bool CombatViewReady => !fixedRoom.HasValue || view == null ||
            doorProgress >= 1f && (focus - RoomTarget()).sqrMagnitude <= 1.55f * 1.55f &&
            Mathf.Abs(view.orthographicSize - MovingZoom) <= .22f &&
            Quaternion.Angle(transform.rotation, orientation) <= 4f;

        public Bounds EntryBounds => new((boundsMinimum + boundsMaximum) * .5f, boundsMaximum - boundsMinimum);

        // Use this entry point for every ordinary playable room, including boss arenas.
        // FrameRoom's arena angle and pitch override are reserved for introductions/cinematics.
        public void FrameGameplayRoom(Bounds room, float cameraPadding, bool trackPlayer) =>
            FrameRoom(room, cameraPadding, trackPlayer);

        public void FrameRoom(Bounds room, float cameraPadding, bool trackPlayer, bool useArenaAngle = false,
            float? pitchOverride = null)
        {
            if (view == null)
                view = GetComponent<Camera>();
            if (!fixedRoom.HasValue)
            {
                roomPosition = transform.position;
                focus = roomPosition + transform.forward * distance;
                lens = view.orthographicSize;
            }
            extraZoom = 0f;
            combatOffset = Vector2.zero;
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
            passage?.Finish();
            doorProgress = 1f;
            focus = position + rotation * Vector3.forward * distance;
            lens = halfHeight;
            roomPosition=position;
            roomVelocity=Vector3.zero;
            zoomVelocity=0f;
            view.orthographicSize=halfHeight;
            transform.SetPositionAndRotation(position,rotation);
        }

        public void Shake(float strength)
        {
            shake = Mathf.Clamp(Mathf.Max(shake * shakeLeft / shakeSeconds, strength), 0f, maxShake);
            shakeLeft = shakeSeconds;
        }

        internal void Kick(Vector3 direction, float strength)
        {
            // An impulse is a change of velocity, never an instantaneous camera cut.
            kickVelocity = Vector3.ClampMagnitude(kickVelocity + direction.normalized * strength,
                maxShake * 32f);
        }

        private Vector3 ShakeOffset()
        {
            float dt = Time.timeScale > 0f ? Mathf.Min(Time.deltaTime, .05f) : 0f;
            // Exact critically damped spring, including at a low or varying frame rate.
            const float rate = 16f;
            float decay = Mathf.Exp(-rate * dt);
            Vector3 spring = kickVelocity + rate * kick;
            kick = (kick + spring * dt) * decay;
            kickVelocity = (kickVelocity - rate * dt * spring) * decay;
            Vector3 offset = kick;
            if (shakeLeft > 0f)
            {
                shakeLeft = Mathf.Max(0f, shakeLeft - dt);
                float t = (shakeSeconds - shakeLeft) * 48f;
                float strength = shake * (shakeLeft / shakeSeconds);
                offset += orientation * new Vector3(Mathf.Sin(t), .7f * Mathf.Sin(t * 1.31f + 1.2f), 0f) * strength;
            }
            return Vector3.ClampMagnitude(offset, maxShake) * (.42f * AccessibilitySettings.CameraShake);
        }

        private void CalculateRoomTarget()
        {
            float tilt = framePitch ?? (trackInRoom || Bedroom ? 48f : arenaAngle ? explorationPitch : pitch);
            orientation = Quaternion.Euler(tilt, arenaAngle && !trackInRoom ? explorationYaw : 0f, 0f);
            inverse = Quaternion.Inverse(orientation);
            resetTracking = true;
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
            widthLimit = trackInRoom ? (e.x + .14f) / fittedAspect : float.PositiveInfinity;
            if (Bedroom)
            {
                destinationZoom = Mathf.Min(fullRoomZoom, Mathf.Max(1.44f, (e.x + .16f) / fittedAspect));
            }
            destinationPosition = b.center;
        }

        private Vector3 RoomTarget()
        {
            if (!trackInRoom)
            {
                if (Bedroom && follow)
                {
                    Vector2 local = trackingCenter - (Vector2)projectedRoomCenter;
                    float vertical = Mathf.Max(0f, projectedRoomExtents.y - MovingZoom);
                    float horizontal = Mathf.Max(0f, projectedRoomExtents.x - MovingZoom * fittedAspect);
                    return destinationPosition + orientation * new Vector3(
                        Mathf.Clamp(local.x, -horizontal - .32f, horizontal),
                        Mathf.Clamp(local.y, -vertical, vertical), 0f);
                }
                return destinationPosition;
            }

            var viewport = new Vector2(MovingZoom * fittedAspect, MovingZoom);
            // The level view faces the north wall squarely. The south edge is
            // open to the lens, so its projected limit is the floor, not the roof.
            Bounds room = fixedRoom.Value;
            float floor = room.extents.z * Mathf.Sin(orientation.eulerAngles.x * Mathf.Deg2Rad);
            float sill = room.center.y * Mathf.Cos(orientation.eulerAngles.x * Mathf.Deg2Rad);
            Vector2 travel = Vector2.Max(Vector2.zero,
                new Vector2(room.extents.x + .14f, floor + sill) - viewport);
            Vector3 target = trackingCenter + combatOffset;
            Vector3 offset = target - projectedRoomCenter;
            target.x = projectedRoomCenter.x + Mathf.Clamp(offset.x, -travel.x, travel.x);
            target.y = projectedRoomCenter.y + Mathf.Clamp(offset.y, -travel.y, travel.y);
            target.z = projectedRoomCenter.z;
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
