using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class CombatProjectile : MonoBehaviour
    {
        private const float ImpactTime = .12f;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly Collider[] overlaps = new Collider[24];
        private readonly List<Vector3> vertices = new List<Vector3>(196);
        private readonly List<Color> colors = new List<Color>(196);
        private readonly List<int> triangles = new List<int>(576);
        private Mesh mesh;
        private Vector3 origin, castPosition, forward;
        private GameObject source;
        private float power, speed, range, size, impulse, travel, phase, impactAge;
        private int surfaces;
        private bool hostile, overloaded, impacting;

        public void Initialize()
        {
            mesh = new Mesh { name = "Sound pressure bands" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Launch(Vector3 at, Vector3 direction, GameObject owner, float damage, float velocity,
            float distance, float radius, float knockback, bool enemy, bool overdrive, int mask)
        {
            forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f || owner == null)
                return;
            source = owner;
            power = damage;
            speed = Mathf.Max(.1f, velocity);
            range = Mathf.Max(.1f, distance);
            size = Mathf.Clamp(radius, .05f, .52f);
            impulse = knockback;
            surfaces = mask;
            hostile = enemy;
            overloaded = overdrive;
            origin = at;
            // Keep the collision channel near center-mass even when the visible band starts at Adam's mouth.
            castPosition = new Vector3(at.x, owner.transform.position.y + (hostile ? .78f : .63f), at.z);
            travel = phase = impactAge = 0f;
            impacting = false;
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(forward, Vector3.up));
            gameObject.SetActive(true);
            Draw();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            if (impacting)
            {
                impactAge += dt;
                if (impactAge >= ImpactTime)
                    gameObject.SetActive(false);
                else
                    Draw();
                return;
            }

            float step = Mathf.Min(range - travel, speed * dt);
            float radius = Mathf.Lerp(size * .55f, size, Mathf.Clamp01(travel / 1.8f));
            Health target = null;
            bool contact = false;
            float closest = step;
            if (travel < .0001f)
            {
                int count = Physics.OverlapSphereNonAlloc(castPosition, radius, overlaps, surfaces,
                    QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; ++i)
                {
                    if (!Relevant(overlaps[i], out var found))
                        continue;
                    target = found;
                    closest = 0f;
                    contact = true;
                    if (target == null) // A wall shared with a hurtbox still wins.
                        break;
                }
            }

            if (!contact)
            {
                int count = Physics.SphereCastNonAlloc(castPosition, radius, forward, hits, step, surfaces,
                    QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; ++i)
                {
                    if (hits[i].distance > closest || !Relevant(hits[i].collider, out var found))
                        continue;
                    closest = hits[i].distance;
                    target = found;
                    contact = true;
                }
            }

            travel += closest;
            phase += dt;
            castPosition += forward * closest;
            Vector3 visible = origin + forward * travel;
            visible.y = Mathf.Lerp(origin.y, castPosition.y + .15f, Mathf.Clamp01(travel / 2.1f));
            transform.position = visible;
            if (contact)
            {
                target?.ApplyDamage(power, forward * impulse, source);
                impacting = true;
                impactAge = 0f;
            }
            else if (travel + .0001f >= range)
            {
                gameObject.SetActive(false);
                return;
            }
            Draw();
        }

        private bool Relevant(Collider collider, out Health target)
        {
            target = null;
            if (collider == null || source != null && collider.transform.IsChildOf(source.transform))
                return false;

            target = collider.GetComponentInParent<Health>();
            if (target != null)
                return !target.IsDead && (target.GetComponent<PlayerCombat>() != null) == hostile;
            return !collider.isTrigger;
        }

        private void Draw()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            float t = Mathf.Clamp01(travel / 3.6f);
            float decay = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.75f, 1f, travel / range));
            float flash = impacting ? 1f - impactAge / ImpactTime : 1f;
            if (hostile)
            {
                // Dark amber spindle and a tapering wake, not Adam's pale circular sheets.
                Band(size * .93f * flash, .98f, -.072f, -1.02f, 4.12f, 10,
                    new Color(.83f, .37f, .18f, .88f * flash));
                Band(size * .52f * flash, .77f, -.24f, -.68f, 3.79f, 9,
                    new Color(.66f, .15f, .10f, .65f * flash));
            }
            else
            {
                float radius = size * Mathf.Lerp(1.12f, 2.15f, t);
                float alpha = decay * flash;
                Band(radius, .66f, .045f, -2.37f, 2.86f, 20, new Color(.82f, .86f, .76f, .79f * alpha));
                Band(radius * .78f, .72f, -.25f, -.91f, 3.97f, 14,
                    new Color(.61f, .70f, .66f, .57f * alpha));
                Band(radius * .58f, .58f, -.45f, -3.58f, 1.86f, 12,
                    new Color(.66f, .71f, .65f, .29f * alpha));
                if (overloaded)
                {
                    Band(radius * 1.09f, .55f, .075f, -.89f, 1.33f, 8,
                        new Color(1f, .71f, .40f, .87f * alpha));
                    Band(radius * 1.02f, .62f, -.035f, 1.65f, 3.95f, 8,
                        new Color(.84f, .48f, .28f, .74f * alpha));
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, true);
        }

        private void Band(float radius, float squash, float plane, float opening, float closing,
            int segments, Color ink)
        {
            int start = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = Mathf.Lerp(opening, closing, t);
                float ripple = Mathf.Cos(angle * (hostile ? 3f : 7f) - phase * 25f);
                float crest = radius * (1f + .075f * ripple + (overloaded && (i & 1) == 1 ? .07f : 0f));
                float taper = .29f + .71f * Mathf.Sin(Mathf.PI * t);
                float thickness = (hostile ? .042f : .056f) * taper;
                float cx = Mathf.Cos(angle), cy = Mathf.Sin(angle);
                float z = plane + ripple * .05f + cy * crest * .28f;
                vertices.Add(new Vector3(crest * cx, crest * cy * squash, z));
                vertices.Add(new Vector3((crest - thickness) * cx, (crest - thickness) * cy * squash, z -.029f));
                colors.Add(new Color(ink.r, ink.g, ink.b, ink.a * taper));
                colors.Add(new Color(ink.r, ink.g, ink.b, .15f * ink.a * taper));
                if (i == 0)
                    continue;
                int next = start + 2 * i;
                triangles.Add(next - 2); triangles.Add(next); triangles.Add(next - 1);
                triangles.Add(next - 1); triangles.Add(next); triangles.Add(next + 1);
            }
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
