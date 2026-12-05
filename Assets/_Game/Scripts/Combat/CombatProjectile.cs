using System.Collections.Generic;
using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class CombatProjectile : MonoBehaviour
    {
        private enum Motion { Flight, Impact, Surge }

        private const float ImpactTime = .32f;
        private const float SurgeTime = .85f;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly Collider[] overlaps = new Collider[24];
        private readonly List<Vector3> vertices = new List<Vector3>(256);
        private readonly List<Color> colors = new List<Color>(256);
        private readonly List<Vector4> refraction = new List<Vector4>(256);
        private readonly List<int> triangles = new List<int>(768);
        private Mesh mesh;
        private Light surgeGlow;
        private Vector3 origin, castPosition, forward;
        private GameObject source;
        private Motion motion;
        private float power, speed, range, size, impulse, travel, phase, glowPeak;
        private int surfaces;
        private bool hostile, overloaded, hitBody, reducedFlashes;
        private HostileShot hostileStyle;
        private float arcHeight, shotHeight, muzzleLift;

        public bool IsHostile => hostile;
        public bool BelongsToHostile(GameObject owner) => hostile && source == owner;

        public void Initialize()
        {
            mesh = new Mesh { name = "Sound pressure bands" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Launch(Vector3 at, Vector3 direction, GameObject owner, float damage, float velocity,
            float distance, float radius, float knockback, bool enemy, bool overdrive, int mask,
            HostileShot style = HostileShot.Shard, float arc = 0f)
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
            hostileStyle = style;
            arcHeight = Mathf.Max(0f, arc);
            overloaded = overdrive;
            origin = at;
            // Keep the collision channel near center-mass even when the visible band starts at Adam's mouth.
            float height = !hostile ? .63f : style == HostileShot.Shockwave ? size + .035f : .78f;
            Vector3 body = owner.transform.position + Vector3.up * height;
            castPosition = new Vector3(at.x, body.y, at.z);
            shotHeight = body.y;
            muzzleLift = hostile && style != HostileShot.Shockwave ? Mathf.Clamp(at.y - shotHeight, 0f, 1.12f) : 0f;
            travel = phase = 0f;
            motion = Motion.Flight;
            hitBody = false;
            reducedFlashes = AudioPreferences.ReducedFlashes;
            transform.SetPositionAndRotation(hostile ? castPosition : origin, Quaternion.LookRotation(forward, Vector3.up));
            gameObject.SetActive(true);

            // A socket can extend past a thin wall even when the owner's capsule stops at it.
            Vector3 toMuzzle = castPosition - body;
            float muzzleDistance = toMuzzle.magnitude;
            float launchRadius = hostile ? size : size * .55f;
            if (muzzleDistance > .0001f && FindContact(body, toMuzzle / muzzleDistance, muzzleDistance,
                launchRadius, true, out Health target, out float contactDistance, out Vector3 normal))
            {
                Vector3 contact = body + toMuzzle * (contactDistance / muzzleDistance);
                transform.position = hostile ? contact : contact + Vector3.up * (origin.y - body.y);
                Impact(target, normal, launchRadius);
            }
            if (hostile && motion == Motion.Flight)
            {
                castPosition += Vector3.up * muzzleLift;
                transform.position = castPosition;
            }
            if (gameObject.activeSelf)
                Draw();
        }

        public void Surge(Vector3 at, Light glow, float peak)
        {
            source = null;
            hostile = false;
            overloaded = true;
            motion = Motion.Surge;
            phase = 0f;
            reducedFlashes = AudioPreferences.ReducedFlashes;
            transform.SetPositionAndRotation(at, Quaternion.identity);
            surgeGlow = glow;
            glowPeak = peak * (reducedFlashes ? .2f : 1f);
            if (surgeGlow != null)
            {
                surgeGlow.transform.position = at + Vector3.up * 1.12f;
                surgeGlow.intensity = 0f;
                surgeGlow.enabled = true;
            }
            gameObject.SetActive(true);
            Draw();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            phase += dt;
            if (motion != Motion.Flight)
            {
                if (phase >= (motion == Motion.Surge ? SurgeTime : ImpactTime))
                    gameObject.SetActive(false);
                else
                    Draw();
                return;
            }

            float step = Mathf.Min(range - travel, speed * dt);
            float radius = hostile ? size : Mathf.Lerp(size * .55f, size, Mathf.Clamp01(travel / 1.8f));
            Vector3 delta = forward * step;
            if (hostile)
                delta.y = HostileHeight(travel + step) - castPosition.y;
            float distance = delta.magnitude;
            Vector3 direction = distance > .0001f ? delta / distance : forward;
            bool contact = FindContact(castPosition, direction, distance, radius, travel < .0001f,
                out Health target, out float closest, out Vector3 normal);

            travel += step * (distance > .0001f ? closest / distance : 1f);
            castPosition += direction * closest;
            if (hostile)
                transform.position = castPosition;
            else
                transform.position = new Vector3(castPosition.x,
                    Mathf.Lerp(origin.y, castPosition.y + .15f, Mathf.Clamp01(travel / 2.1f)), castPosition.z);
            if (contact)
            {
                Impact(target, normal, radius);
            }
            else if (travel + .0001f >= range)
            {
                gameObject.SetActive(false);
                return;
            }
            if (gameObject.activeSelf)
                Draw();
        }

        private float HostileHeight(float distance)
        {
            float t = Mathf.Clamp01(distance / range);
            if (hostileStyle == HostileShot.Shockwave)
                return shotHeight;
            return shotHeight + muzzleLift * Mathf.Clamp01(1f - distance / 1.18f) + 4f * arcHeight * t * (1f - t);
        }

        private bool FindContact(Vector3 from, Vector3 direction, float distance, float radius, bool inspectOverlap,
            out Health target, out float closest, out Vector3 normal)
        {
            target = null;
            closest = distance;
            normal = -direction;
            bool contact = false;
            if (inspectOverlap)
            {
                int count = Physics.OverlapSphereNonAlloc(from, radius, overlaps, surfaces, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; ++i)
                {
                    if (!Relevant(overlaps[i], out Health found))
                        continue;
                    target = found;
                    closest = 0f;
                    contact = true;
                    if (target == null)
                        return true;
                }
                if (contact)
                    return true;
            }

            int hitCount = Physics.SphereCastNonAlloc(from, radius, direction, hits, distance, surfaces,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < hitCount; ++i)
            {
                float depth = hits[i].distance;
                if (depth > closest || !Relevant(hits[i].collider, out Health found) ||
                    contact && Mathf.Approximately(depth, closest) && target == null)
                    continue;
                closest = depth;
                target = found;
                if (hits[i].normal.sqrMagnitude > .5f)
                    normal = hits[i].normal;
                contact = true;
            }
            return contact;
        }

        private void Impact(Health target, Vector3 normal, float radius)
        {
            motion = Motion.Impact;
            hitBody = target != null;
            phase = 0f;
            if (!hitBody)
            {
                Vector3 up = Mathf.Abs(normal.y) > .95f ? Vector3.forward : Vector3.up;
                transform.SetPositionAndRotation(transform.position - normal * (radius * .65f),
                    Quaternion.LookRotation(normal, up));
            }
            target?.ApplyDamage(power, forward * impulse, source);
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
            refraction.Clear();
            triangles.Clear();
            if (motion == Motion.Surge)
            {
                DrawSurge();
            }
            else if (motion == Motion.Impact)
            {
                DrawImpact();
            }
            else if (hostile)
            {
                DrawHostileShot();
            }
            else
            {
                DrawWave();
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, refraction);
            mesh.SetTriangles(triangles, 0, true);
        }

        private void DrawHostileShot()
        {
            switch (hostileStyle)
            {
                case HostileShot.Spit:
                    Shard(Vector3.forward * size, Vector3.forward, size * 2f, size,
                        new Color(.86f, .34f, .18f, .95f));
                    Shard(Vector3.up * .05f + Vector3.forward * size, Vector3.forward, size * 1.6f,
                        size * .52f, new Color(1f, .78f, .44f, .95f));
                    return;
                case HostileShot.Laughter:
                    Band(size * 1.15f, .88f, .02f, .18f, 3.02f, 10,
                        new Color(.92f, .43f, .73f, .94f), size * .43f);
                    Shard(Vector3.forward * size, Vector3.forward, size * 2.1f, size,
                        new Color(.71f, .33f, .64f, .94f));
                    return;
                case HostileShot.Shockwave:
                    Band(size * 1.45f, 1f, -size * .72f, .19f, 6.09f, 14,
                        new Color(1f, .64f, .24f, .97f), size * .72f, floor: true);
                    Shard(Vector3.forward * size, Vector3.forward, size * 2.1f, size,
                        new Color(1f, .81f, .40f, .95f));
                    return;
            }

            const float length = .64f;
            Shard(new Vector3(0f, .026f, .24f), Vector3.forward, length, size * .91f,
                new Color(.26f, .66f, .48f, .93f));
            Shard(new Vector3(0f, .065f, .22f), Vector3.forward, .41f, size * .34f,
                new Color(.74f, .94f, .63f, .91f));

            for (int wing = -1; wing <= 1; wing += 2)
            {
                var direction = new Vector3(wing * .56f, .07f, .83f);
                var tip = new Vector3(wing * .095f, .04f, .057f);
                Shard(tip, direction, .36f, size * .21f, new Color(.36f, .76f, .54f, .85f));
                Shard(tip - Vector3.forward * .29f, direction, .23f, size * .11f,
                    new Color(.44f, .75f, .62f, .65f));
            }
        }

        private void DrawWave()
        {
            float spread = Mathf.Clamp01(travel / 2.8f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, 1f, travel / range));
            float radius = size * Mathf.Lerp(.92f, 2.42f, spread);
            float intensity = fade * (reducedFlashes ? .58f : 1f);
            float pressure = (overloaded ? .72f : .52f) * (reducedFlashes ? .4f : 1f);
            Band(radius * 1.28f, .75f, .17f, -2.83f, 3.28f, 24,
                new Color(.64f, .77f, .76f, .92f * intensity), radius * .65f, pressure);
            Band(radius * .92f, .75f, -.30f, -1.32f, 4.48f, 15,
                new Color(.53f, .61f, .60f, .53f * intensity), radius * .51f, pressure * .62f);

            Band(radius, .72f, .11f, -2.52f, 3.05f, 20, new Color(.86f, .91f, .83f, .88f * fade));
            Band(radius * .76f, .72f, -.27f, -.95f, 3.96f, 14,
                new Color(.60f, .75f, .73f, .59f * fade));
            Band(radius * .55f, .61f, -.57f, -3.58f, 1.86f, 12,
                new Color(.55f, .64f, .62f, .36f * fade), .036f);
            if (!overloaded)
                return;

            Band(radius * 1.16f, .60f, .135f, -.96f, 1.46f, 8,
                new Color(1f, .47f, .14f, .95f * intensity), .074f);
            Band(radius * 1.15f, .56f, -.04f, 1.59f, 4.09f, 8,
                new Color(.93f, .26f, .12f, .85f * intensity), .068f);

            for (int i = 0; i < 7; i++)
            {
                float angle = i * 2.39996f + phase * .8f;
                float width = radius * (.86f + .15f * Mathf.Sin(i * 12.7f + phase * 7f));
                var point = new Vector3(Mathf.Cos(angle) * width, Mathf.Sin(angle) * width * .67f,
                    -.29f - .12f * (i % 3));
                Shard(point, new Vector3(point.x * .22f, .12f, 1f).normalized, .17f + .067f * (i % 3),
                    .016f, new Color(1f, .63f, .37f, .67f * intensity));
            }
        }

        private void DrawImpact()
        {
            float t = phase / ImpactTime;
            float fade = 1f - t;
            float expand = 1f - fade * fade;
            Color color = hostile ? hostileStyle switch
            {
                HostileShot.Spit => new(.95f, .45f, .20f),
                HostileShot.Laughter => new(.90f, .46f, .76f),
                HostileShot.Shockwave => new(1f, .70f, .27f),
                _ => new(.43f, .84f, .62f)
            } : overloaded ? new(1f, .71f, .42f) : new(.81f, .92f, .86f);
            float radius = size * Mathf.Lerp(.85f, hitBody ? 3.15f : 2.81f, expand);
            float brightness = reducedFlashes ? .55f : 1f;
            color.a = .73f * fade * brightness;
            if (!hostile)
            {
                Band(radius * 1.19f, .82f, .19f, -2.66f, 3.34f, 20, color,
                    radius * .53f, (.7f + radius * .19f) * brightness, floor: hitBody);
            }
            Band(radius, .82f, .16f, -2.31f, 3.55f, 19, color, .073f * fade, floor: hitBody);
            color.a *= .56f;
            Band(radius * .62f, .72f, .18f, -.97f, 4.54f, 14, color, .04f, floor: hitBody);

            int splinters = hostile ? 6 : 12;
            for (int i = 0; i < splinters; i++)
            {
                float angle = i * 2.39996f + .20f;
                float reach = .65f + .16f * (i % 4);
                Vector3 dir = hitBody
                    ? new Vector3(Mathf.Cos(angle), .42f + .18f * (i % 3), Mathf.Sin(angle))
                    : new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), .31f + .18f * (i % 3));
                Vector3 point = Vector3.forward * .20f + dir * (radius * reach);
                point += Vector3.up * (hitBody ? -.32f * t * t : -.17f * t * t);
                color.a = fade * brightness * (.47f + .12f * (i % 3));
                Shard(point, dir.normalized, size * fade * (.41f + .23f * (i % 3)), .024f * fade, color);
            }
        }

        private void DrawSurge()
        {
            float t = phase / SurgeTime;
            float envelope = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 12f)) * (1f - t);
            float intensity = envelope * (reducedFlashes ? .55f : 1f);
            float radius = Mathf.Lerp(.24f, 2.65f, 1f - (1f - t) * (1f - t));
            if (surgeGlow != null)
                surgeGlow.intensity = glowPeak * envelope * (1f - t);

            Band(radius * 1.07f, 1f, .055f, -3.11f, 3.17f, 30,
                new Color(.71f, .81f, .79f, .86f * intensity), radius * .44f, .94f * intensity, floor: true);
            Band(radius, 1f, .060f, -3.0f, 3.14f, 26,
                new Color(1f, .67f, .28f, intensity), .105f * envelope, floor: true);
            Band(radius * .69f, 1f, .07f + .46f * (1f - t), -2.23f, 3.46f, 18,
                new Color(.75f, .53f, .35f, .83f * intensity), .075f, floor: true);
            Band(radius * .43f, 1f, .28f + t * 1.24f, -.46f + t, 3.7f + t, 15,
                new Color(.91f, .69f, .45f, .71f * intensity), .046f, floor: true);

            for (int i = 0; i < 12; i++)
            {
                float angle = i * 2.39996f;
                float distance = radius * (.46f + .16f * (i % 4));
                var dir = new Vector3(Mathf.Cos(angle), .62f + .2f * (i % 3), Mathf.Sin(angle));
                var tip = new Vector3(dir.x * distance, .11f + Mathf.Sin(t * Mathf.PI) * dir.y, dir.z * distance);
                Shard(tip, dir.normalized, (.22f + .11f * (i % 3)) * (1f - t), .024f,
                    new Color(.98f, .53f, .23f, intensity));
            }
        }

        private void Shard(Vector3 tip, Vector3 direction, float length, float width, Color ink)
        {
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized * width;
            Vector3 tail = tip - direction * length;
            Vector3 shoulder = Vector3.Lerp(tail, tip, .62f);
            int i = vertices.Count;
            vertices.Add(tip);
            vertices.Add(shoulder - side);
            vertices.Add(tail);
            vertices.Add(shoulder + side);
            colors.Add(ink); colors.Add(ink);
            colors.Add(new Color(ink.r, ink.g, ink.b, 0f));
            colors.Add(ink);
            refraction.Add(Vector4.zero);
            refraction.Add(Vector4.zero);
            refraction.Add(Vector4.zero);
            refraction.Add(Vector4.zero);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        private void Band(float radius, float squash, float plane, float opening, float closing,
            int segments, Color ink, float width = .056f, float pressure = 0f, bool floor = false)
        {
            int start = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = Mathf.Lerp(opening, closing, t);
                float ripple = Mathf.Cos(angle * (hostile ? 3f : 7f) - phase * 25f);
                float crest = radius * (1f + .075f * ripple + (overloaded && (i & 1) == 1 ? .07f : 0f));
                float taper = .29f + .71f * Mathf.Sin(Mathf.PI * t);
                float thickness = width * taper;
                float cx = Mathf.Cos(angle), cy = Mathf.Sin(angle);
                float z = floor ? plane : plane + ripple * .05f + cy * crest * .24f;
                var radial = floor ? new Vector3(cx, 0f, cy) : new Vector3(cx, cy * squash, 0f);
                var lift = (floor ? Vector3.up : Vector3.forward) * z;
                vertices.Add(radial * crest + lift);
                vertices.Add(radial * Mathf.Max(.008f, crest - thickness) + lift);
                colors.Add(new Color(ink.r, ink.g, ink.b, ink.a * taper));
                colors.Add(new Color(ink.r, ink.g, ink.b, (pressure > 0f ? 1f : .15f) * ink.a * taper));
                float spectral = overloaded && !reducedFlashes ? -1f : 1f;
                Vector3 push = radial * pressure * (.8f + ripple * .2f);
                refraction.Add(pressure > 0f ? new Vector4(push.x, push.y, push.z, spectral) : Vector4.zero);
                refraction.Add(pressure > 0f ? new Vector4(push.x, push.y, push.z, spectral * 2f) : Vector4.zero);
                if (i == 0)
                    continue;
                int next = start + 2 * i;
                triangles.Add(next - 2); triangles.Add(next); triangles.Add(next - 1);
                triangles.Add(next - 1); triangles.Add(next); triangles.Add(next + 1);
            }
        }

        private void OnDisable()
        {
            if (surgeGlow != null)
                surgeGlow.enabled = false;
            surgeGlow = null;
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
