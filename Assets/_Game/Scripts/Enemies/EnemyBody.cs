using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed class EnemyBody
    {
        private static readonly float[] Turns = { 34f, 64f, 94f, 125f };
        private readonly CharacterController controller;
        private readonly LayerMask mask;
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly Transform root;
        private Collider playerCollider;
        private Transform player;
        private Vector3 push, lastFloorPosition;
        private float floorY;
        private float side = 1f, gravity, stuckTime, escapeTime;
        private bool ignoresPlayer;

        internal EnemyBody(CharacterController controller, LayerMask mask)
        {
            this.controller = controller;
            this.mask = mask;
            root = controller.transform;
        }

        internal void Track(Transform target)
        {
            player = target;
            // Each encounter is on one horizontal plane. Record the final placement
            // after wave relocation, not the prefab origin seen in Awake.
            floorY = target.position.y;
            lastFloorPosition = root.position;
            if (lastFloorPosition.y < floorY - .06f || lastFloorPosition.y > floorY + .25f)
                lastFloorPosition.y = floorY;
            playerCollider = target.GetComponent<Collider>();
        }

        private const float FallTolerance = .22f;
        internal bool BelowFloor => root.position.y < floorY - FallTolerance;

        internal bool RecoverBelowFloor()
        {
            Vector3 position = root.position;
            float elevation = position.y - floorY;
            if (elevation >= -FallTolerance)
            {
                if (controller.isGrounded && elevation >= -.06f && elevation <= .25f)
                    lastFloorPosition = position;
                return false;
            }

            SetPlayerPassThrough(false);
            controller.enabled = false;
            root.position = lastFloorPosition;
            controller.enabled = true;
            gravity = stuckTime = escapeTime = 0f;
            push = Vector3.zero;
            return true;
        }

        internal Vector3 Steer(Vector3 direction)
        {
            float probe = Mathf.Max(.72f, controller.radius + .46f);
            float radius = Mathf.Max(.12f, controller.radius * .79f);
            if (escapeTime <= 0f && Clearance(root.position, direction, probe, radius, true) >= probe)
                return direction;
            foreach (float rotation in Turns)
            {
                Vector3 first = Quaternion.AngleAxis(rotation * side, Vector3.up) * direction;
                if (Clearance(root.position, first, probe, radius, true) >= probe)
                    return first;
                Vector3 second = Quaternion.AngleAxis(-rotation * side, Vector3.up) * direction;
                if (Clearance(root.position, second, probe, radius, true) < probe)
                    continue;
                side *= -1f;
                return second;
            }
            return Vector3.zero;
        }

        internal bool Sight(Vector3 origin, Vector3 direction, float distance) =>
            Clearance(origin, direction, distance, .11f, false) >= distance;

        internal bool HasStepClearance(Vector3 direction)
        {
            float distance = controller.radius + .21f;
            return Clearance(root.position, direction, distance, controller.radius * .77f, true) >= distance;
        }

        internal bool HasGround(Vector3 position)
        {
            Vector3 from = position + Vector3.up * .19f;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, .43f, mask, QueryTriggerInteraction.Ignore);
            return Nearest(count, .43f, false) < .43f;
        }

        internal float Clearance(Vector3 origin, Vector3 direction, float maximum, float radius, bool allies = false)
        {
            if (maximum <= 0f || direction.sqrMagnitude < .01f)
                return 0f;
            Vector3 source = origin + Vector3.up * Mathf.Max(.25f, controller.height * .58f);
            int count = Physics.SphereCastNonAlloc(source, radius, direction, hits, maximum, mask,
                QueryTriggerInteraction.Ignore);
            return Nearest(count, maximum, allies);
        }

        internal float DashClearance(Vector3 direction, float maximum)
        {
            if (maximum <= 0f)
                return 0f;
            float radius = Mathf.Max(.12f, controller.radius - controller.skinWidth);
            Vector3 center = root.TransformPoint(controller.center);
            Vector3 axis = Vector3.up * Mathf.Max(0f, controller.height * .5f - controller.radius);
            int count = Physics.CapsuleCastNonAlloc(center - axis, center + axis, radius, direction, hits,
                maximum, mask, QueryTriggerInteraction.Ignore);
            float clear = Nearest(count, maximum, true);
            return clear < maximum ? Mathf.Max(0f, clear - .09f) : maximum;
        }

        private float Nearest(int count, float maximum, bool allies)
        {
            float clear = maximum;
            for (int i = 0; i < count; ++i)
            {
                Collider hit = hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(root) || player != null && hit.transform.IsChildOf(player))
                    continue;
                if (!allies && hit.GetComponentInParent<Stage02Enemy>() != null)
                    continue;
                clear = Mathf.Min(clear, hits[i].distance);
            }
            return clear;
        }

        internal bool FindFlyCrossing(Vector3 direction, float length, float lift)
        {
            Vector3 from = root.position;
            Vector3 raised = from + Vector3.up * lift;
            float radius = Mathf.Max(.12f, controller.radius - controller.skinWidth);
            Vector3 center = root.TransformPoint(controller.center);
            Vector3 axis = Vector3.up * Mathf.Max(0f, controller.height * .5f - controller.radius);
            int count = Physics.CapsuleCastNonAlloc(center - axis, center + axis, radius,
                Vector3.up, hits, lift, mask, QueryTriggerInteraction.Ignore);
            if (Nearest(count, lift, true) < lift - .025f ||
                Clearance(raised, direction, length, radius, true) < length - .025f)
                return false;
            Vector3 landing = from + direction * length;
            // Do not fly over room borders or land inside the far end of a long prop.
            if (!HasGround(landing))
                return false;
            center += direction * length + Vector3.up * .12f;
            return !Physics.CheckCapsule(center - axis, center + axis, radius, mask, QueryTriggerInteraction.Ignore);
        }

        internal void MoveFly(Vector3 delta, float desiredY, float dt)
        {
            float lift = desiredY - root.position.y;
            if (lift > .001f)
                controller.Move(Vector3.up * lift);
            controller.Move(delta + push * dt);
            if (lift < -.001f)
                controller.Move(Vector3.up * lift);
            gravity = 0f;
            push = Vector3.MoveTowards(push, Vector3.zero, 18f * dt);
        }

        internal void Shove(Vector3 force, float limit)
        {
            push = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(force, Vector3.up), limit);
        }

        internal bool Move(Vector3 velocity, float dt)
        {
            gravity = controller.isGrounded ? -1.7f : Mathf.Max(-13f, gravity - 25f * dt);
            Vector3 before = root.position;
            CollisionFlags flags = controller.Move((velocity + push + Vector3.up * gravity) * dt);
            push = Vector3.MoveTowards(push, Vector3.zero, 18f * dt);
            escapeTime = Mathf.Max(0f, escapeTime - dt);
            Vector3 displacement = Vector3.ProjectOnPlane(root.position - before, Vector3.up);
            stuckTime = velocity.sqrMagnitude > .08f &&
                Vector3.Dot(displacement, velocity.normalized) < velocity.magnitude * dt * .19f
                ? stuckTime + dt : Mathf.Max(0f, stuckTime - 2f * dt);
            if (stuckTime > .24f)
            {
                escapeTime = .42f;
                stuckTime = 0f;
                side *= -1f;
            }
            return (flags & CollisionFlags.Sides) != 0;
        }

        internal void SetPlayerPassThrough(bool enabled)
        {
            if (playerCollider == null || enabled == ignoresPlayer)
                return;
            if (enabled && Physics.GetIgnoreCollision(controller, playerCollider))
                return;
            if (controller.enabled && controller.gameObject.activeInHierarchy && playerCollider.gameObject.activeInHierarchy)
                Physics.IgnoreCollision(controller, playerCollider, enabled);
            ignoresPlayer = enabled;
        }

        internal float Radius => controller.radius * Mathf.Max(Mathf.Abs(root.lossyScale.x), Mathf.Abs(root.lossyScale.z));
        internal Vector3 Center => root.TransformPoint(controller.center);
        internal Vector3 DeathFloor => new(root.position.x, floorY, root.position.z);

        internal void Disable()
        {
            SetPlayerPassThrough(false);
            controller.enabled = false;
        }
    }
}
