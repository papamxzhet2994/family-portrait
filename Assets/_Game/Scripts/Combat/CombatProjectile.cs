using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using Unity.Profiling;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed partial class CombatProjectile : MonoBehaviour
    {
        private enum Motion { Flight, Impact, Surge }

        private static readonly ProfilerMarker ContactSample = new("FP.Projectiles.FindContact");
        private static readonly ProfilerMarker MeshSample = new("FP.Projectiles.DrawMesh");

        private const float ImpactTime = .32f;
        private const float SurgeTime = .85f;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly Collider[] overlaps = new Collider[24];
        // A draw fills these lists and immediately uploads them to its own Mesh on the main
        // thread. Holding a separate staging copy for each pooled impulse multiplies allocation
        // without changing what Unity renders. Include the high-contrast hostile brackets.
        internal sealed class DrawingBuffer
        {
            internal readonly List<Vector3> Vertices = new(320);
            internal readonly List<Color> Colors = new(320);
            internal readonly List<Vector4> Refraction = new(320);
            internal readonly List<int> Triangles = new(768);
        }

        private DrawingBuffer drawBuffer;
        private List<Vector3> vertices => drawBuffer.Vertices;
        private List<Color> colors => drawBuffer.Colors;
        private List<Vector4> refraction => drawBuffer.Refraction;
        private List<int> triangles => drawBuffer.Triangles;

        private Mesh mesh;
        private ProjectilePool pool;
        private Light surgeGlow;
        private Vector3 origin, castPosition, forward, curveAxis;
        private float curveLegStart;
        private bool wavering, orbit;
        private const float OrbitRadius = 1.18f, OrbitDuration = 1.15f, OrbitSpeed = 5.3f;
        private float orbitStartAngle;
        private GameObject source;
        private RunDamageOrigin attribution;
        private Motion motion;
        private float power, speed, range, size, impulse, travel, phase, glowPeak;
        private int surfaces, bouncesLeft;
        private bool hostile, overloaded, distorted, subPulse, resonates, speakerBurst, toothProc, hitBody, admitImpactFlash;
        private bool expansionPrimary, expansionExtra, nextExpansionPrimary, nextExpansionExtra;
        internal bool IsExpansionExtra => expansionExtra;
        internal bool BelongsToExpansionExtra(GameObject owner) => expansionExtra && source == owner;

        internal void SetExpansionLaunchMode(bool primary, bool extra)
        {
            nextExpansionPrimary = primary;
            nextExpansionExtra = extra;
        }
        private bool ReducedFlashes => AccessibilitySettings.FlashIntensity < .65f;
        private float drawnFlash, drawnDensity, drawnContrast;
        private AccessibilityColorMode drawnPalette;
        private HostileShot hostileStyle;
        private float arcHeight, shotHeight, muzzleLift;

        public bool IsHostile => hostile;
        internal bool IsHostileFlight => hostile && motion == Motion.Flight;
        public bool BelongsToHostile(GameObject owner) => hostile && source == owner;
        internal bool BelongsToOrbit(GameObject owner) => orbit && source == owner;

        public void Initialize(ProjectilePool ownerPool = null)
        {
            pool = ownerPool;
            drawBuffer = ownerPool != null ? ownerPool.Geometry : new DrawingBuffer();
            mesh = new Mesh { name = "Sound pressure bands" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Launch(Vector3 at, Vector3 direction, GameObject owner, float damage, float velocity,
            float distance, float radius, float knockback, bool enemy, bool overdrive, int mask,
            HostileShot style = HostileShot.Shard, float arc = 0f, int wallBounces = 0, bool distort = false, bool bass = false,
            bool resonance = false, bool speaker = false, bool tooth = false, bool wavering = false)
        {
            ResetDeadPixels();
            expansionPrimary = !enemy && nextExpansionPrimary;
            expansionExtra = !enemy && nextExpansionExtra;
            nextExpansionPrimary = nextExpansionExtra = false;
            forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f || owner == null)
                return;
            source = owner;
            attribution = RunCombatTelemetry.Identify(owner);
            power = damage;
            speed = Mathf.Max(.1f, velocity);
            range = Mathf.Max(.1f, distance);
            distorted = !enemy && distort;
            subPulse = !enemy && bass;
            resonates = !enemy && resonance;
            speakerBurst = !enemy && speaker;
            toothProc = !enemy && tooth;
            size = Mathf.Clamp(radius, .05f, !enemy && (distorted || overdrive || subPulse) ? .62f : .52f);
            impulse = knockback;
            surfaces = mask;
            hostile = enemy;
            bouncesLeft = enemy ? 0 : Mathf.Clamp(wallBounces, 0, 3);
            hostileStyle = style;
            arcHeight = Mathf.Max(0f, arc);
            overloaded = overdrive;
            origin = at;
            // Keep the collision channel near center-mass even when the visible band starts at Adam's mouth.
            float height = !hostile ? .63f : style == HostileShot.Shockwave ? size + .035f : .78f;
            Vector3 body = owner.transform.position + Vector3.up * height;
            // Ally and mirror pulses originate at the secondary emitter, not at Adam.
            // Their first swept step still tests contact in the normal collision channel.
            if (expansionExtra)
                body = new Vector3(at.x, body.y, at.z);
            castPosition = new Vector3(at.x, body.y, at.z);
            shotHeight = body.y;
            muzzleLift = hostile && style != HostileShot.Shockwave ? Mathf.Clamp(at.y - shotHeight, 0f, 1.12f) : 0f;
            travel = phase = 0f;
            this.wavering = !enemy && wavering;
            orbit = false;
            curveAxis = forward;
            curveLegStart = 0f;
            motion = Motion.Flight;
            hitBody = false;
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

        internal void LaunchOrbit(GameObject owner, float damage, int mask, float angle, bool fuzzy)
        {
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = new Vector3(-outward.z, 0f, outward.x);
            var position = owner.transform.position + Vector3.up * .74f + outward * OrbitRadius;
            Launch(position, tangent, owner, damage, 6f, 4f, .22f, .8f, false, false, mask,
                distort: fuzzy, bass: true);
            orbit = motion == Motion.Flight && gameObject.activeSelf;
            orbitStartAngle = angle;
        }

        public void Surge(Vector3 at, Light glow, float peak)
        {
            source = null;
            expansionPrimary = expansionExtra = nextExpansionPrimary = nextExpansionExtra = false;
            ResetDeadPixels();
            attribution = default;
            orbit = false;
            hostile = false;
            distorted = false;
            subPulse = false;
            resonates = false;
            speakerBurst = false;
            toothProc = false;
            overloaded = true;
            motion = Motion.Surge;
            phase = 0f;
            transform.SetPositionAndRotation(at, Quaternion.identity);
            surgeGlow = glow;
            glowPeak = peak;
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
            {
                if (drawnFlash != AccessibilitySettings.FlashIntensity || drawnDensity != CombatVisuals.Density ||
                    drawnContrast != CombatVisuals.Contrast || drawnPalette != AccessibilitySettings.ColorMode)
                    Draw();
                return;
            }
            if (TickDeadPixels())
                return;
            if (IsHostileFlight)
                dt *= pool != null ? pool.ActiveItemHostileClock : 1f;
            phase += dt;
            if (motion != Motion.Flight)
            {
                if (phase >= (motion == Motion.Surge ? SurgeTime : ImpactTime))
                    gameObject.SetActive(false);
                else
                    Draw();
                return;
            }

            if (orbit)
            {
                AdvanceOrbit();
                return;
            }
            float step = Mathf.Min(range - travel, speed * dt);
            if (wavering)
            {
                // Approximate the wave by short swept chords, not by jumping the collider
                // sideways. Bound casts during a hitch and stop this frame on a collision.
                int count = Mathf.Clamp(Mathf.CeilToInt(step / .20f), 1, 8);
                float part = step / count;
                for (int i = 0; i < count; i++)
                {
                    float t = (travel - curveLegStart + part * .5f) * (2f * Mathf.PI / 2.8f);
                    forward = Quaternion.AngleAxis(16f * Mathf.Sin(t), Vector3.up) * curveAxis;
                    transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
                    if (AdvanceFlight(part))
                        break;
                }
            }
            else
                AdvanceFlight(step);
            if (gameObject.activeSelf)
                Draw();
        }

        // Returns true when the current frame should not advance a second flight segment.
        private bool AdvanceFlight(float step)
        {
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
                if (target != null || !TryReflect(normal))
                    Impact(target, normal, radius);
            }
            else if (travel + .0001f >= range)
            {
                gameObject.SetActive(false);
                return true;
            }
            return contact;
        }

        private void AdvanceOrbit()
        {
            if (source == null || !source.activeInHierarchy || phase >= OrbitDuration)
            {
                gameObject.SetActive(false);
                return;
            }
            float angle = orbitStartAngle + phase * OrbitSpeed;
            float radius = OrbitRadius + (distorted ? .12f * Mathf.Sin(phase * 19f) : 0f);
            Vector3 center = source.transform.position + Vector3.up * .63f;
            Vector3 targetPoint = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            Vector3 delta = targetPoint - castPosition;
            float length = delta.magnitude;
            forward = length > .0001f ? delta / length : forward;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var sweepRadius = size * (distorted ? 1f + .18f * Mathf.Sin(phase * 24f) : 1f);
            if (FindContact(castPosition, forward, length, sweepRadius, true, out Health target,
                out float closest, out Vector3 normal))
            {
                castPosition += forward * closest;
                transform.position = castPosition + Vector3.up * .11f;
                Impact(target, normal, sweepRadius);
            }
            else
            {
                castPosition = targetPoint;
                transform.position = castPosition + Vector3.up * .11f;
                travel = Mathf.Min(phase * 3f, range);
            }
            if (gameObject.activeSelf)
                Draw();
        }

        private bool TryReflect(Vector3 normal)
        {
            const float skin = .025f;
            if (bouncesLeft <= 0 || travel + skin >= range || Mathf.Abs(normal.y) > .6f)
                return false;
            Vector3 horizontal = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            if (horizontal.sqrMagnitude < .5f || Vector3.Dot(forward, horizontal) > -.08f)
                return false;

            // Sweep hit position is the sphere center. Move a small distance out of the surface.
            forward = Vector3.Reflect(forward, horizontal).normalized;
            castPosition += horizontal * skin;
            travel += skin;
            curveAxis = forward;
            curveLegStart = travel;
            bouncesLeft--;
            power *= .82f;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            return true;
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
            using var sample = ContactSample.Auto();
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
            admitImpactFlash = pool == null || pool.AdmitImpactFlash();
            hitBody = target != null;
            phase = 0f;
            if (!hitBody)
            {
                Vector3 up = Mathf.Abs(normal.y) > .95f ? Vector3.forward : Vector3.up;
                transform.SetPositionAndRotation(transform.position - normal * (radius * .65f),
                    Quaternion.LookRotation(normal, up));
            }
            if (target == null)
                return;
            PlayerCombat hero = expansionPrimary && source != null ? source.GetComponent<PlayerCombat>() : null;
            if (hero == null && !resonates && !speakerBurst && !toothProc)
            {
                target.ApplyAttributedDamage(power, forward * impulse, source, forward, attribution);
                return;
            }

            Vector3 start = ProjectilePool.ResonancePoint(target);
            float before = target.Current;
            float hitPower = hero != null ? hero.AdjustExpansionHit(target, power, travel) : power;
            bool toothTarget = toothProc && (target.GetComponentInParent<Stage02Enemy>() != null ||
                target.GetComponentInParent<BossEncounter>() != null);
            if (!target.ApplyAttributedDamage(hitPower, forward * impulse, source, forward, attribution))
                return;
            float dealt = before - target.Current;
            if (hero != null && dealt > 0f)
            {
                hero.OnExpansionHit(target, start, dealt);
                if (target.IsDead)
                    hero.OnExpansionDefeat(target);
            }
            if (toothTarget && source != null && source.TryGetComponent<PlayerCombat>(out var player))
                player.TryQueueToothPulse(target, start, hitPower);
            if ((resonates || speakerBurst) && pool != null)
                pool.ResolveScreamImpact(target, start, source, dealt, surfaces, resonates, speakerBurst);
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
            using var sample = MeshSample.Auto();
            drawnFlash = AccessibilitySettings.FlashIntensity;
            drawnDensity = CombatVisuals.Density;
            drawnContrast = CombatVisuals.Contrast;
            drawnPalette = AccessibilitySettings.ColorMode;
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
            else if (subPulse)
            {
                DrawSubPulse();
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

        private void DrawSubPulse()
        {
            float spread = Mathf.Clamp01(travel / 2.4f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.67f, 1f, travel / range));
            float width = size * Mathf.Lerp(.92f, 2.34f, spread);
            float visible = fade * .90f * CombatVisuals.Flash(.56f);
            // A broad, soft double crescent rather than another standard flash.
            Band(width, .43f, .05f, -2.63f, 3.19f, 20,
                new Color(.56f, .65f, .81f, visible), width * .19f);
            if (CombatVisuals.Density > .25f)
                Band(width * .86f, .43f, -.28f, -2.68f, 3.21f, 18,
                    new Color(.43f, .50f, .68f, visible * .62f), width * .13f);
        }

        private void DrawWave()
        {
            float spread = Mathf.Clamp01(travel / 2.8f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, 1f, travel / range));
            float radius = size * Mathf.Lerp(.92f, 2.42f, spread);
            float intensity = fade * CombatVisuals.Flash(.48f);
            float pressure = (overloaded ? .72f : .52f) * (distorted ? 1.19f : 1f) *
                CombatVisuals.Flash(.32f) * CombatVisuals.Density;
            // The broad transparent fold bends the room; thin broken edges define the volume.
            if (pressure > 0f)
                AirFold(radius * 1.29f, .16f, -2.80f, 3.36f, 22, pressure, intensity);
            if (pressure > .22f)
                AirFold(radius * .84f, -.34f, -1.35f, 4.12f, 14, pressure * .57f, intensity * .70f);
            Band(radius * 1.16f, .69f, .18f, -.63f, 2.64f, 15,
                new Color(.90f, .89f, .82f, intensity * .81f), Mathf.Max(.023f, radius * .077f));
            if (CombatVisuals.Density > .25f)
                Band(radius * 1.11f, .69f, .105f, 2.82f, 4.51f, 10,
                    new Color(.28f, .29f, .27f, intensity * .48f), Mathf.Max(.021f, radius * .10f));
            if (!ReducedFlashes && CombatVisuals.Density > .55f)
                Band(radius * .75f, .58f, -.23f, -.65f, 2.58f, 8,
                    new Color(.77f, .77f, .70f, intensity * .38f), Mathf.Max(.018f, radius * .059f));
            if (!overloaded || CombatVisuals.Density <= .2f)
                return;

            Band(radius * 1.16f, .60f, .135f, -.96f, 1.46f, 8,
                new Color(1f, .47f, .14f, .95f * intensity), .074f);
            Band(radius * 1.15f, .56f, -.04f, 1.59f, 4.09f, 8,
                new Color(.93f, .26f, .12f, .85f * intensity), .068f);

            for (int i = 0; i < CombatVisuals.Details(7); i++)
            {
                float angle = i * 2.39996f + phase * .8f;
                float width = radius * (.86f + .15f * Mathf.Sin(i * 12.7f + phase * 7f));
                var point = new Vector3(Mathf.Cos(angle) * width, Mathf.Sin(angle) * width * .67f,
                    -.29f - .12f * (i % 3));
                Shard(point, new Vector3(point.x * .22f, .12f, 1f).normalized, .17f + .067f * (i % 3),
                    .016f, new Color(1f, .63f, .37f, .67f * intensity));
            }
        }

        private void AirFold(float radius, float plane, float opening, float closing,
            int segments, float strength, float opacity)
        {
            int start = vertices.Count;
            float amplitude = distorted ? (ReducedFlashes ? .10f : .19f) : .064f;
            float lens = overloaded && !ReducedFlashes ? -1f : 1f;
            for (int i = 0; i <= segments; i++)
            {
                float along = i / (float)segments;
                float angle = Mathf.Lerp(opening, closing, along);
                float ripple = Mathf.Cos(angle * 5f - phase * 14f) * .68f +
                    Mathf.Sin(angle * 9f + phase * 10f) * .32f;
                float taper = .26f + .74f * Mathf.Sin(Mathf.PI * along);
                float crest = radius * (1f + amplitude * ripple);
                Vector3 radial = new(Mathf.Cos(angle), Mathf.Sin(angle) * .69f, 0f);
                Vector3 bulge = Vector3.forward * (plane + radial.y * radius * .42f + ripple * radius * .12f);
                Vector3 shift = (radial + Vector3.forward * (ripple * .24f)) *
                    (strength * (.58f + .42f * taper));
                for (int j = 0; j < 3; j++)
                {
                    float across = j * .5f;
                    Vector3 p = radial * (crest * (1f - across * .58f)) + bulge +
                        Vector3.back * (radius * (.36f * across - .10f * Mathf.Sin(Mathf.PI * across)));
                    vertices.Add(p);
                    colors.Add(new Color(.72f, .72f, .67f, opacity * taper * .80f));
                    refraction.Add(new Vector4(shift.x, shift.y, shift.z, lens * (1f + across)));
                }
                if (i == 0)
                    continue;
                int next = start + i * 3;
                for (int j = 0; j < 2; j++)
                {
                    int edge = next + j;
                    triangles.Add(edge - 3); triangles.Add(edge); triangles.Add(edge - 2);
                    triangles.Add(edge - 2); triangles.Add(edge); triangles.Add(edge + 1);
                }
            }
        }

        private void DrawImpact()
        {
            if (hostile)
            {
                DrawHostileImpact();
                return;
            }
            float t = phase / ImpactTime;
            float fade = 1f - t;
            float expand = 1f - fade * fade;
            Color color = subPulse ? new(.56f, .65f, .81f) : overloaded ? new(1f, .71f, .42f) : new(.84f, .83f, .77f);
            float radius = size * Mathf.Lerp(.85f, hitBody ? 3.15f : 2.81f, expand);
            float brightness = CombatVisuals.Flash(.33f) * Mathf.Lerp(.42f, 1f, CombatVisuals.Density);
            if (!admitImpactFlash && drawnFlash < .999f)
                brightness *= .46f;
            color.a = .73f * fade * brightness;
            if (CombatVisuals.Density > .2f)
                Band(radius * 1.19f, .82f, .19f, -2.66f, 3.34f, 20, color,
                    radius * .53f, (.7f + radius * .19f) * brightness * CombatVisuals.Density, floor: hitBody);
            Band(radius, .82f, .16f, -2.31f, 3.55f, 19, color, .073f * fade, floor: hitBody);
            color.a *= .56f;
            if (CombatVisuals.Density > .35f)
                Band(radius * .62f, .72f, .18f, -.97f, 4.54f, 14, color, .04f, floor: hitBody);

            if (!overloaded || ReducedFlashes)
                return;
            for (int i = 0; i < CombatVisuals.Details(9); i++)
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
            float intensity = envelope * CombatVisuals.Flash(.34f);
            float radius = Mathf.Lerp(.24f, 2.65f, 1f - (1f - t) * (1f - t));
            if (surgeGlow != null)
                surgeGlow.intensity = glowPeak * CombatVisuals.Flash() * CombatVisuals.Density * envelope * (1f - t);

            Band(radius * 1.07f, 1f, .055f, -3.11f, 3.17f, 30,
                new Color(.71f, .81f, .79f, .86f * intensity), radius * .44f, .94f * intensity * CombatVisuals.Density, floor: true);
            Band(radius, 1f, .060f, -3.0f, 3.14f, 26,
                new Color(1f, .67f, .28f, intensity), .105f * envelope, floor: true);
            if (CombatVisuals.Density > .35f)
                Band(radius * .69f, 1f, .07f + .46f * (1f - t), -2.23f, 3.46f, 18,
                    new Color(.75f, .53f, .35f, .83f * intensity), .075f, floor: true);
            if (CombatVisuals.Density > .65f)
                Band(radius * .43f, 1f, .28f + t * 1.24f, -.46f + t, 3.7f + t, 15,
                    new Color(.91f, .69f, .45f, .71f * intensity), .046f, floor: true);

            for (int i = 0; i < CombatVisuals.Details(12); i++)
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
                float roughness = distorted && motion == Motion.Flight ? (ReducedFlashes ? .12f : .21f) : .075f;
                float crest = radius * (1f + roughness * ripple + (overloaded && (i & 1) == 1 ? .07f : 0f));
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
                float spectral = overloaded && !ReducedFlashes ? -1f : 1f;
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
