using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
        // Lens height is expressed at the focus plane, not in orthographic projection units.
        public const float GameplayFieldOfView = 30f;
        private static readonly float LensTangent = Mathf.Tan(GameplayFieldOfView * .5f * Mathf.Deg2Rad);
        public static float DistanceForHalfHeight(float height) => Mathf.Max(.2f, height) / LensTangent;
        public float ViewHalfHeight { get; private set; }
        public float ViewDistance => DistanceForHalfHeight(ViewHalfHeight);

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
        private float? roomGameplayPitch;
        private Quaternion orientation;
        private Quaternion inverse;
        private Vector2 lower;
        private Vector2 upper;
        private Vector2 center;
        private Vector2 goal;
        private Vector2 velocity;
        private float entryHalfHeight;
        private bool keepThreatInFrame;
        private Vector2 threatLow, threatHigh;
        private float threatNearDepth;
        private Volume depthVolume;
        private VolumeProfile depthProfile;
        private DepthOfField depthEffect;
        private UniversalAdditionalCameraData depthCamera;
        private LayerMask previousVolumeMask;
        private const int CameraDepthLayer = 2; // Ignore Raycast; no visible or collidable objects.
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
        private float MovingZoom => Mathf.Min(keepThreatInFrame ? float.PositiveInfinity : widthLimit,
            destinationZoom * (1f + extraZoom));

        private void OnEnable() => Fit();

        private void OnDisable()
        {
            passage?.Finish();
            doorProgress = 1f;
            if (depthVolume) depthVolume.enabled = false;
        }

        private void OnDestroy()
        {
            if (depthCamera) depthCamera.volumeLayerMask = previousVolumeMask;
            if (depthEffect) Destroy(depthEffect);
            if (depthProfile) Destroy(depthProfile);
            if (depthVolume) Destroy(depthVolume.gameObject);
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || Time.deltaTime <= 0f)
            {
                // A comfort change in the pause menu should take effect even with the simulation frozen.
                if (fixedRoom.HasValue)
                    transform.position = roomPosition + ShakeOffset();
                UpdateDepthOfField(0f);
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
            UpdateDepthOfField(Time.deltaTime);
        }

        internal float DoorProgress => doorProgress;

        internal void BeginDoorTravel(Transform outgoing, Vector3 join, Vector3 departure)
        {
            if (!fixedRoom.HasValue || !view || !isActiveAndEnabled) return;
            passage?.Finish();
            throughDoor = outgoing && follow;
            if (throughDoor)
            {
                passage ??= new DoorwayPassage(view, follow);
                passage.Begin(outgoing, join, departure, ViewHalfHeight, ViewDistance);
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
                pivot = BlendDoorPivot(anchor, passage.StartPivot, passage.StartAngle, passage.StartSize,
                    focus, orientation, lens, rotation, zoom, t);
            }
            SetLens(zoom);
            roomPosition = pivot - rotation * Vector3.forward * ViewDistance;
            transform.SetPositionAndRotation(roomPosition + ShakeOffset(), rotation);
            UpdateDepthOfField(dt);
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
            keepThreatInFrame = false;
            combatOffset = Vector2.zero;
            if (!trackInRoom || !Encounter || arenaAngle) return;

            // Use the edges of the active wave, not a changing nearest target.
            // Keep the normal follow composition while the fight fits inside it.
            Vector3 adam = inverse * (follow.position + Vector3.up * .86f);
            Vector2 low = adam, high = adam;
            float nearDepth = adam.z;
            foreach (var enemy in Encounter.CameraSubjects)
            {
                if (!enemy || !enemy.isActiveAndEnabled || enemy.IsDefeated) continue;
                Vector3 point = inverse * (enemy.transform.position + Vector3.up * .86f);
                low = Vector2.Min(low, (Vector2)point);
                high = Vector2.Max(high, (Vector2)point);
                nearDepth = Mathf.Min(nearDepth, point.z);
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
                Vector3 subject = inverse * boss.IntroFrame.center;
                low = Vector2.Min(low, (Vector2)subject);
                high = Vector2.Max(high, (Vector2)subject);
                nearDepth = Mathf.Min(nearDepth, subject.z);
            }
            if (low == high) return;

            // Both the player and major threats need to read in the same shot.
            // Reuse the normal ranged-threat framing for boss telegraphs; no
            // special angle, fixed arena target or full-room lens is required.
            bool preserveThreat = Encounter.HasRangedThreats || activeBoss;
            keepThreatInFrame = preserveThreat;
            threatLow = low;
            threatHigh = high;
            threatNearDepth = nearDepth;
            // Perspective follows at a constant world height. Estimate the
            // nearest subject depth relative to the intended tracking pivot.
            float nearOffset = nearDepth - TrackingDepth(trackingCenter.y);
            float intensity = AccessibilitySettings.EffectsIntensity;
            Vector2 desired = trackingCenter;
            Vector2 margin = new(.85f, 1.05f);
            Vector2 reach = Vector2.Max(high - desired, desired - low) + margin;
            float size = Mathf.Max((reach.x - combatPan) / fittedAspect, reach.y - combatPan) - nearOffset * LensTangent;
            // Leave a little extra air for incoming shots, closing back in after the last kill.
            extraZoom = Mathf.Clamp(size / destinationZoom - 1f, combatExpansion * .22f, combatExpansion) * intensity;
            // Hold the wider shot for the wave instead of pumping the lens
            // every time a melee enemy advances or falls back.
            extraZoom = Mathf.Max(extraZoom, Mathf.Min(previousZoom, combatExpansion * intensity));
            if (preserveThreat)
            {
                // Preserve both ends of a shot even in a long room.
                Vector2 extent = (high - low) * .5f + margin;
                float volley = Mathf.Max(extent.x / fittedAspect, extent.y) - nearOffset * LensTangent;
                extraZoom = Mathf.Max(extraZoom, volley / destinationZoom - 1f);
            }
            // Do not tighten the view around a very large boss just to favor Adam.
            if (activeBoss) extraZoom = Mathf.Max(extraZoom, 1f / .88f - 1f);
            float nearHeight = Mathf.Max(.15f, MovingZoom + nearOffset * LensTangent);
            Vector2 safe = Vector2.Max(Vector2.zero, new Vector2(nearHeight * fittedAspect, nearHeight) - margin);
            Vector2 push = Vector2.Max(Vector2.zero, high - desired - safe)
                - Vector2.Max(Vector2.zero, desired - low - safe);
            combatOffset = preserveThreat ? push :
                Vector2.ClampMagnitude(push, combatPan) * intensity;
        }

        internal bool CombatViewReady => !fixedRoom.HasValue || view == null ||
            doorProgress >= 1f && (focus - RoomTarget()).sqrMagnitude <= 1.55f * 1.55f &&
            Mathf.Abs(ViewHalfHeight - MovingZoom) <= .22f &&
            Quaternion.Angle(transform.rotation, orientation) <= 4f;

        public Bounds EntryBounds => new((boundsMinimum + boundsMaximum) * .5f, boundsMaximum - boundsMinimum);

        // Use this entry point for every ordinary playable room, including boss arenas.
        // FrameRoom's arena angle and pitch override are reserved for introductions/cinematics.
        public void FrameGameplayRoom(Bounds room, float cameraPadding, bool trackPlayer) =>
            ApplyRoomFrame(room, cameraPadding, trackPlayer, false, null, null);

        // Only the approved authored school pilot rooms use the lower perspective.
        // Its camera is still a normal gameplay frame (not a cinematic/intro),
        // so combat widening, door blending and the existing Bokeh gate remain unchanged.
        internal void FrameTemplateGameplayRoom(Bounds room, float cameraPadding, bool trackPlayer, string templateId) =>
            ApplyRoomFrame(room, cameraPadding, trackPlayer, false, null,
                trackPlayer && RoomLightRig.UsesSchoolPilotLook(templateId) ? 52f : (float?)null);

        public void FrameRoom(Bounds room, float cameraPadding, bool trackPlayer, bool useArenaAngle = false,
            float? pitchOverride = null) =>
            ApplyRoomFrame(room, cameraPadding, trackPlayer, useArenaAngle, pitchOverride, null);

        private void ApplyRoomFrame(Bounds room, float cameraPadding, bool trackPlayer, bool useArenaAngle,
            float? pitchOverride, float? gameplayPitch)
        {
            if (view == null)
                view = GetComponent<Camera>();
            if (!fixedRoom.HasValue)
            {
                roomPosition = transform.position;
                focus = roomPosition + transform.forward * ViewDistance;
                lens = Mathf.Max(.2f, ViewHalfHeight);
            }
            extraZoom = 0f;
            keepThreatInFrame = false;
            combatOffset = Vector2.zero;
            fixedRoom = room;
            padding = cameraPadding;
            trackInRoom = trackPlayer && follow != null;
            arenaAngle = useArenaAngle;
            framePitch = pitchOverride;
            roomGameplayPitch = gameplayPitch;
            CalculateRoomTarget();
        }

        internal void ContinueFromCinematic(Vector3 position,Quaternion rotation,float halfHeight)
        {
            if(!view || !fixedRoom.HasValue)return;
            // Keep the last film frame as the starting point of the existing
            // room dampers. Procedural room framing still supplies the target.
            passage?.Finish();
            doorProgress = 1f;
            focus = position + rotation * Vector3.forward * DistanceForHalfHeight(halfHeight);
            lens = halfHeight;
            roomPosition=position;
            roomVelocity=Vector3.zero;
            zoomVelocity=0f;
            SetLens(halfHeight);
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
            float tilt = framePitch ?? (arenaAngle && !trackInRoom ? explorationPitch : roomGameplayPitch ?? pitch);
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
            float flatRoomHeight = Mathf.Max(projectedRoomExtents.y + padding,
                (projectedRoomExtents.x + padding) / fittedAspect);
            float fullRoomZoom = FitPerspectiveBounds(b, inverse, fittedAspect, padding);
            // A tracked shot keeps the existing gameplay scale; full-room and cinematic
            // shots use all eight actual perspective corners rather than a flat rectangle.
            // Move the ordinary tracked shot closer; ranged threats may still widen it.
            destinationZoom = trackInRoom ? flatRoomHeight * explorationScale * .88f : fullRoomZoom;
            widthLimit = trackInRoom ? (e.x + .14f) / fittedAspect : float.PositiveInfinity;
            if (Bedroom)
            {
                destinationZoom = Mathf.Min(fullRoomZoom, Mathf.Max(1.44f, (e.x + .16f) / fittedAspect));
            }
            destinationPosition = b.center;
        }

        private Vector3 RoomTarget()
        {
            if (!trackInRoom && !(Bedroom && follow)) return destinationPosition;

            float zoom = MovingZoom;
            Bounds room = fixedRoom.Value;
            Vector2 desired = trackingCenter + combatOffset;
            // Keep tracking at a constant world height so walking north does
            // not also raise the camera. The south floor edge is nearer than
            // the opaque north wall: a flat viewport
            // clamp overestimates the available width at Adam's feet.
            float tilt = orientation.eulerAngles.x * Mathf.Deg2Rad;
            float vertical = trackInRoom
                ? Mathf.Max(0f, room.extents.z * Mathf.Sin(tilt) + room.extents.y * Mathf.Cos(tilt) - zoom)
                : Mathf.Max(0f, projectedRoomExtents.y - zoom);
            Vector3 target = new(projectedRoomCenter.x,
                projectedRoomCenter.y + Mathf.Clamp(desired.y - projectedRoomCenter.y, -vertical, vertical),
                projectedRoomCenter.z);
            target.z = TrackingDepth(target.y);
            float nearSpan = NearFloorSpan(orientation * target, orientation, zoom, room.min.y, fittedAspect);
            float horizontal = Mathf.Max(0f, room.extents.x + .14f - nearSpan);
            target.x += Mathf.Clamp(desired.x - projectedRoomCenter.x,
                -horizontal - (Bedroom ? .32f : 0f), horizontal);

            // Never crop Adam's head or feet, even at the near corners in a
            // narrow window. Use the actual depth at each subject, not a 2D
            // approximation of the whole room. Main room geometry/collisions
            // and the authored cutouts are untouched.
            if (keepThreatInFrame)
            {
                // The center adjustment changes the depth plane. Refine the
                // projected envelope twice to retain distant ranged enemies.
                for (int i = 0; i < 2; ++i)
                {
                    float nearHeight = Mathf.Max(.15f, zoom + (threatNearDepth - target.z) * LensTangent);
                    Vector2 safe = Vector2.Max(Vector2.zero,
                        new Vector2(nearHeight * fittedAspect - .85f, nearHeight - 1.05f));
                    target.x = ClampBetween(target.x, threatHigh.x - safe.x, threatLow.x + safe.x);
                    target.y = ClampBetween(target.y, threatHigh.y - safe.y, threatLow.y + safe.y);
                    target.z = TrackingDepth(target.y);
                }
            }
            if (follow)
            {
                Vector3 head = inverse * (follow.position + Vector3.up * 1.45f);
                Vector3 feet = inverse * follow.position;
                for (int i = 0; i < 3; ++i)
                {
                    Vector2 headSpan = SafeSpan(zoom, head.z - target.z, fittedAspect, .90f);
                    Vector2 feetSpan = SafeSpan(zoom, feet.z - target.z, fittedAspect, .92f);
                    target.x = ClampBetween(target.x, Mathf.Max(head.x-headSpan.x, feet.x-feetSpan.x),
                        Mathf.Min(head.x+headSpan.x, feet.x+feetSpan.x));
                    target.y = ClampBetween(target.y, Mathf.Max(head.y-headSpan.y, feet.y-feetSpan.y),
                        Mathf.Min(head.y+headSpan.y, feet.y+feetSpan.y));
                    target.z = TrackingDepth(target.y);
                }
            }
            return orientation * target;
        }

        private float TrackingDepth(float projectedY)
        {
            // With yaw zero, camera-right lies on the floor plane. Solve the
            // camera-basis Z that keeps our moving pivot at room center height.
            Vector3 up = orientation * Vector3.up;
            Vector3 forward = orientation * Vector3.forward;
            return (fixedRoom.Value.center.y - up.y * projectedY) / Mathf.Min(-.08f, forward.y);
        }

        private static float ClampBetween(float value, float low, float high) =>
            low <= high ? Mathf.Clamp(value, low, high) : (low + high) * .5f;

        private static Vector2 SafeSpan(float zoom, float depthOffset, float aspect, float inset)
        {
            float height = Mathf.Max(.08f, zoom + depthOffset * LensTangent) * inset;
            return new Vector2(height * aspect, height);
        }

        // Half-width on the actual floor at the bottom of the view. This is
        // where the nearest floor and the foreground wall could otherwise be
        // cut off. The north wall intentionally supplies the distant backdrop.
        private static float NearFloorSpan(Vector3 pivot, Quaternion angle, float zoom, float floorY, float aspect)
        {
            Vector3 forward = angle * Vector3.forward;
            Vector3 up = angle * Vector3.up;
            float cameraY = (pivot - forward * DistanceForHalfHeight(zoom)).y;
            float descent = -forward.y + up.y * LensTangent;
            float eyeDepth = (cameraY - floorY) / Mathf.Max(.08f, descent);
            return Mathf.Max(.08f, eyeDepth) * LensTangent * aspect;
        }

        private static float FitPerspectiveBounds(Bounds room, Quaternion inverse, float aspect, float padding)
        {
            float zoom = .4f;
            Vector3 e = room.extents;
            for (int corner = 0; corner != 8; ++corner)
            {
                Vector3 point = inverse * Vector3.Scale(e, new Vector3(
                    (corner & 1) == 0 ? -1f : 1f,
                    (corner & 2) == 0 ? -1f : 1f,
                    (corner & 4) == 0 ? -1f : 1f));
                float requirement = Mathf.Max(Mathf.Abs(point.y) + padding,
                    (Mathf.Abs(point.x) + padding) / aspect) - point.z * LensTangent;
                zoom = Mathf.Max(zoom, requirement, (.35f - point.z) * LensTangent);
            }
            return zoom;
        }

        // Door travel is a visual pan only. Match the projected doorway
        // position at both ends using its depth as well as the focal scale.
        private static Vector3 BlendDoorPivot(Vector3 anchor, Vector3 start, Quaternion startAngle, float startZoom,
            Vector3 end, Quaternion endAngle, float endZoom, Quaternion angle, float zoom, float t)
        {
            Vector3 a = Quaternion.Inverse(startAngle) * (anchor - start);
            Vector3 b = Quaternion.Inverse(endAngle) * (anchor - end);
            float aSpan = Mathf.Max(.08f, startZoom + a.z * LensTangent);
            float bSpan = Mathf.Max(.08f, endZoom + b.z * LensTangent);
            Vector2 marker = Vector2.Lerp((Vector2)a / aSpan, (Vector2)b / bSpan, t);
            Vector3 relative = Quaternion.Inverse(angle) * (anchor - Vector3.Lerp(start, end, t));
            float span = Mathf.Max(.08f, zoom + relative.z * LensTangent);
            return anchor - angle * new Vector3(marker.x * span, marker.y * span, relative.z);
        }

        private void SetLens(float zoom)
        {
            ViewHalfHeight = Mathf.Max(.2f, zoom);
            if (view.orthographic || !Mathf.Approximately(view.fieldOfView, GameplayFieldOfView))
            {
                view.orthographic = false;
                view.fieldOfView = GameplayFieldOfView;
                view.ResetProjectionMatrix();
            }
            // Keep the inspector's legacy size as a diagnostic only; framing
            // and gameplay read ViewHalfHeight/Distance, never this property.
            view.orthographicSize = ViewHalfHeight;
        }

        // Reproduces the settled gameplay pose in editor art-review captures.
        public void FrameSettledPreview()
        {
            if (!fixedRoom.HasValue) { Fit(); return; }
            UpdateTrackingCenter();
            Vector3 pivot = RoomTarget();
            SetLens(MovingZoom);
            transform.SetPositionAndRotation(pivot - orientation * Vector3.forward * ViewDistance, orientation);
        }

        // Platform-excluded quality levels are not listed at runtime; PC can be index zero.
        private static string[] qualityNames;
        private static bool IsPcQuality()
        {
            string[] names = qualityNames ??= QualitySettings.names;
            int index = QualitySettings.GetQualityLevel();
            return index >= 0 && index < names.Length && names[index] == "PC";
        }

        private void UpdateDepthOfField(float dt)
        {
            // Reserve soft Bokeh for quiet exploration at PC quality. Combat,
            // boss intros, memory exits and doorway pans stay entirely sharp;
            // mobile and reduced-effects accessibility mode skip the pass.
            bool enabled = Application.isPlaying && view && view.isActiveAndEnabled &&
                fixedRoom.HasValue && !arenaAngle && !framePitch.HasValue && doorProgress >= 1f &&
                (!Encounter || Encounter.State != Stage02Room.Progress.Active) &&
                IsPcQuality() && AccessibilitySettings.EffectsIntensity >= .75f;
            if (!enabled)
            {
                if (depthVolume) depthVolume.enabled = false;
                return;
            }
            if (!depthVolume)
            {
                if (!view.TryGetComponent<UniversalAdditionalCameraData>(out depthCamera) ||
                    !depthCamera.renderPostProcessing) return;
                previousVolumeMask = depthCamera.volumeLayerMask;
                depthCamera.volumeLayerMask = previousVolumeMask | (1 << CameraDepthLayer);
                var owner = new GameObject("Quiet exploration focus") { layer = CameraDepthLayer, hideFlags = HideFlags.DontSave };
                owner.transform.SetParent(transform, false);
                depthVolume = owner.AddComponent<Volume>();
                depthVolume.isGlobal = true;
                depthVolume.priority = 12f;
                depthProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                depthProfile.hideFlags = HideFlags.DontSave;
                depthEffect = depthProfile.Add<DepthOfField>(false);
                depthEffect.mode.Override(DepthOfFieldMode.Bokeh);
                depthEffect.aperture.Override(11f);
                depthEffect.focalLength.Override(70f);
                depthEffect.focusDistance.Override(ViewDistance);
                depthVolume.sharedProfile = depthProfile;
            }
            float distance = follow ? Vector3.Dot(follow.position + Vector3.up * .86f - transform.position, transform.forward)
                                    : ViewDistance;
            distance = Mathf.Max(.5f, distance);
            depthEffect.focusDistance.value = depthVolume.enabled
                ? Mathf.Lerp(depthEffect.focusDistance.value, distance, 1f - Mathf.Exp(-8f * dt))
                : distance;
            depthVolume.enabled = true;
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
            entryHalfHeight = Mathf.Max(.2f, Mathf.Min(halfHeight, available.y,
                Mathf.Min(availableWidth, halfHeight * (16f / 9f)) / fittedAspect));
            SetLens(entryHalfHeight);
            float nearSpan = NearFloorSpan(EntryBounds.center, orientation, entryHalfHeight,
                EntryBounds.min.y, fittedAspect);
            Vector2 viewport = new(nearSpan, entryHalfHeight);
            lower = (Vector2)southFloor + viewport;
            upper = Vector2.Max(lower, (Vector2)northWall - viewport);
            goal = center = Clamp(TargetInView());
            velocity = Vector2.zero;
            ApplyPose();
        }

        private Vector2 TargetInView() => inverse *
            ((follow != null ? follow.position : (boundsMinimum + boundsMaximum) * .5f) + focusOffset);

        private Vector2 Clamp(Vector2 point) => new(Mathf.Clamp(point.x, lower.x, upper.x),
            Mathf.Clamp(point.y, lower.y, upper.y));

        private void ApplyPose()
        {
            Vector3 up = orientation * Vector3.up;
            Vector3 forward = orientation * Vector3.forward;
            float pivotDepth = (EntryBounds.center.y - up.y * center.y) / Mathf.Min(-.08f, forward.y);
            transform.SetPositionAndRotation(orientation * new Vector3(center.x, center.y, pivotDepth)
                - forward * ViewDistance + ShakeOffset(), orientation);
        }

        private static float MoveBeyondDeadZone(float movement, float radius) =>
            Mathf.Sign(movement) * Mathf.Max(0f, Mathf.Abs(movement) - radius);
    }
}
