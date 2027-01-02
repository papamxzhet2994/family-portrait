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
            internal readonly List<int> Triangles = new(1200);
            internal readonly AttackSolids Solids;
            internal DrawingBuffer() => Solids = new AttackSolids(Vertices,Colors,Refraction,Triangles);
        }

        private DrawingBuffer drawBuffer;
        private List<Vector3> vertices => drawBuffer.Vertices;
        private List<Color> colors => drawBuffer.Colors;
        private List<Vector4> refraction => drawBuffer.Refraction;
        private List<int> triangles => drawBuffer.Triangles;

        private Mesh mesh;
        private MeshRenderer meshView;
        private ProjectilePool pool;
        private Light surgeGlow;
        private Vector3 origin, castPosition, forward, curveAxis;
        private float curveLegStart, flightAge;
        private float WaveAge => motion == Motion.Impact ? flightAge + phase : phase;
        private bool wavering, orbit;
        private const float OrbitRadius = 1.18f, OrbitDuration = 1.15f, OrbitSpeed = 5.3f;
        private float orbitStartAngle;
        private GameObject source;
        private RunDamageOrigin attribution;
        private Motion motion;
        private float power, speed, range, size, impulse, travel, phase, glowPeak;
        private int surfaces, bouncesLeft;
        private bool hostile, overloaded, distorted, subPulse, resonates, speakerBurst, toothProc, hitBody, admitImpactFlash;
        private bool secondaryEmitter, balancedBodyContact, defeatAccent;
        private bool expansionPrimary, expansionExtra, nextExpansionPrimary, nextExpansionExtra;
        private PedalVoice voice, nextVoice;
        private Health clippedEnemy;
        private bool reflected, spentClip;
        private readonly Health[] pierced = new Health[2];
        private int pierceCount;
        private bool buildPierce;

        internal void SetPedalVoice(PedalVoice value) => nextVoice = value;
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
        private bool schoolPilotShot;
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
            meshView = GetComponent<MeshRenderer>();
        }

        public void Launch(Vector3 at, Vector3 direction, GameObject owner, float damage, float velocity,
            float distance, float radius, float knockback, bool enemy, bool overdrive, int mask,
            HostileShot style = HostileShot.Shard, float arc = 0f, int wallBounces = 0, bool distort = false, bool bass = false,
            bool resonance = false, bool speaker = false, bool tooth = false, bool wavering = false)
        {
            ResetDeadPixels();
            voice = enemy ? default : nextVoice;
            nextVoice = default;
            clippedEnemy = null;
            pierced[0] = pierced[1] = null;
            pierceCount = 0;
            buildPierce = false;
            reflected = spentClip = false;
            expansionPrimary = !enemy && nextExpansionPrimary;
            buildPierce = expansionPrimary && owner != null && owner.TryGetComponent<PlayerCombat>(out var buildHero) &&
                buildHero.HasBuildTrait(BuildAttackTrait.Pierce);
            expansionExtra = !enemy && nextExpansionExtra;
            nextExpansionPrimary = nextExpansionExtra = false;
            forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f || owner == null)
                return;
            source = owner;
            attribution = RunCombatTelemetry.Identify(owner);
            secondaryEmitter = !enemy && owner.TryGetComponent<RunDamageOwner>(out _);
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
            // Resolve once per launch, including when a pooled slot changes rooms or sides.
            schoolPilotShot = enemy && owner.GetComponentInParent<Stage02Room>() is { UsesSchoolPilotLook: true };
            SetRibbonMaterial();
            bouncesLeft = enemy ? 0 : Mathf.Clamp(wallBounces, 0, 3);
            hostileStyle = style;
            BindMouthProjectile();
            BindFamilyShot();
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
            hitBody = balancedBodyContact = defeatAccent = false;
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
                if (motion == Motion.Flight && spentClip)
                    castPosition = contact;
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
            voice = nextVoice = default;
            clippedEnemy = null;
            pierced[0] = pierced[1] = null;
            pierceCount = 0;
            buildPierce = false;
            reflected = spentClip = false;
            expansionPrimary = expansionExtra = nextExpansionPrimary = nextExpansionExtra = false;
            ResetDeadPixels();
            attribution = default;
            orbit = false;
            hostile = false;
            familyShot = FamilyShot.None;
            ResetMouthProjectile();
            SetRibbonMaterial();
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

        private void SetRibbonMaterial()
        {
            if (pool != null && meshView != null)
                meshView.sharedMaterial = pool.RibbonFor(hostile);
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
            if (wavering || voice.Side != 0 && voice.Signal.Has(Pedal.Chorus) || voice.Signal.Has(Pedal.Fuzz))
            {
                // Approximate the wave by short swept chords, not by jumping the collider
                // sideways. Bound casts during a hitch and stop this frame on a collision.
                int count = Mathf.Clamp(Mathf.CeilToInt(step / .20f), 1, 8);
                float part = step / count;
                for (int i = 0; i < count; i++)
                {
                    float t = (travel - curveLegStart + part * .5f) * (2f * Mathf.PI / 2.8f);
                    float bend = wavering ? 16f * Mathf.Sin(t) : 0f;
                    if (voice.Signal.Has(Pedal.Chorus))
                        bend += voice.Side * 8f * Mathf.Cos(t * .6f);
                    if (voice.Signal.Has(Pedal.Fuzz))
                        bend += 5.5f * voice.Signal.Detune * Mathf.Sin(3.1f * t);
                    forward = Quaternion.AngleAxis(bend, Vector3.up) * curveAxis;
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
                // Only the first surface of the central wave branches. Feedback still reflects it.
                if (target == null && expansionPrimary && wavering && curveLegStart == 0f && travel > 0f)
                    SplitAlongSurface(normal, radius);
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

        private void SplitAlongSurface(Vector3 normal, float radius)
        {
            if (pool == null || source == null || Mathf.Abs(normal.y) > .6f)
                return;
            Vector3 tangent = Vector3.Cross(Vector3.up, normal).normalized;
            var fragment = new PlayerStatValues
            {
                Damage = power * .45f, Range = 2.8f, Radius = radius * .75f,
                ProjectileSpeed = speed, Knockback = impulse * .35f
            };
            // Start at the swept sphere's center, on the incident side of the obstacle.
            pool.SpawnExpansionPulse(castPosition, tangent, source, fragment, surfaces);
            pool.SpawnExpansionPulse(castPosition, -tangent, source, fragment, surfaces);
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
            reflected = true;
            if (voice.Signal.Has(Pedal.Feedback))
                Audio.Stage02Audio.Active?.PedalContact(castPosition, false);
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
            flightAge = phase;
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
            balancedBodyContact = !hostile && target.TryGetComponent<Stage02Enemy>(out var struckEnemy) &&
                struckEnemy.UsesFirstFloorBalance;
            PlayerCombat hero = expansionPrimary && source != null ? source.GetComponent<PlayerCombat>() : null;
            if (hero == null && !resonates && !speakerBurst && !toothProc)
            {
                bool hit = target.ApplyAttributedDamage(power, forward * impulse, source, forward, attribution);
                MarkDefeatAccent(target, hit);
                return;
            }

            Vector3 start = ProjectilePool.ResonancePoint(target);
            float before = target.Current;
            float hitPower = hero != null ? hero.AdjustExpansionHit(target, power, travel) : power;
            bool toothTarget = toothProc && (target.GetComponentInParent<Stage02Enemy>() != null ||
                target.GetComponentInParent<BossEncounter>() != null);
            if (!target.ApplyAttributedDamage(hitPower, forward * impulse, source, forward, attribution))
                return;
            MarkDefeatAccent(target, true);
            float dealt = before - target.Current;
            if (hero != null && dealt > 0f)
            {
                hero.OnExpansionHit(target, start, dealt, travel);
                if (target.IsDead)
                    hero.OnExpansionDefeat(target);
            }
            if (toothTarget && source != null && source.TryGetComponent<PlayerCombat>(out var player))
                player.TryQueueToothPulse(target, start, dealt);
            if ((resonates || speakerBurst) && pool != null)
            {
                bool cascade = hero != null && target.IsDead && hero.HasBuildTrait(BuildAttackTrait.Cascade);
                pool.ResolveScreamImpact(target, start, source, cascade ? Mathf.Max(dealt, hitPower * .85f) : dealt,
                    surfaces, resonates, speakerBurst, reflected && voice.Signal.BankLink, cascade);
            }
            // A piercing primary can hit at most three distinct enemies, never cover or a boss twice.
            if (buildPierce && dealt > 0f && pierceCount < pierced.Length && target.TryGetComponent<Stage02Enemy>(out _) &&
                travel + .1f < range && gameObject.activeSelf)
            {
                pierced[pierceCount++] = target;
                ContinueClippedWave(target, .78f);
                return;
            }
            if (hero != null && dealt > 0f && voice.Signal.Has(Pedal.Distortion) && !spentClip &&
                (target.IsDead || voice.StrongClip) && target.TryGetComponent<Stage02Enemy>(out _) &&
                travel + .1f < range && gameObject.activeSelf)
                ContinueClippedWave(target);
        }

        // A clipped primary may continue through just one enemy. Keep the same swept
        // collision position and remaining range, so it cannot jump over a nearby wall.
        private void ContinueClippedWave(Health target, float retention = .60f)
        {
            clippedEnemy = target;
            spentClip = true;
            power *= retention;
            phase = flightAge;
            motion = Motion.Flight;
            hitBody = balancedBodyContact = defeatAccent = false;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private void MarkDefeatAccent(Health target, bool hit)
        {
            // Damage and all item procs still run exactly once. Only the shot that
            // actually defeated a first-floor actor can replace the normal impact.
            defeatAccent = balancedBodyContact && hit && target.IsDead &&
                (pool == null || pool.AdmitDefeatAccent());
        }

        private bool Relevant(Collider collider, out Health target)
        {
            target = null;
            if (collider == null || source != null && collider.transform.IsChildOf(source.transform))
                return false;

            target = collider.GetComponentInParent<Health>();
            if (target != null)
                return target != clippedEnemy && target != pierced[0] && target != pierced[1] && !target.IsDead && (target.GetComponent<PlayerCombat>() != null) == hostile;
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
            if (familyShot != FamilyShot.None && deadPixelsUntil <= 0f)
            {
                DrawFamilyShot();
            }
            else if (motion == Motion.Surge)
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
            else if (subPulse || secondaryEmitter || expansionExtra)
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

        private float FriendlyDetail => CombatVisuals.Density * (pool != null ? pool.FriendlyVisualDetail : 1f);

        private void DrawSubPulse()
        {
            float spread = Mathf.Clamp01(travel / 2.4f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1f, travel / range));
            float width = Mathf.Min(.95f, size * Mathf.Lerp(.98f, 1.94f, spread));
            float detail = FriendlyDetail;
            float visible = fade * Mathf.Lerp(.47f, .71f, detail) * CombatVisuals.Flash(.64f);
            // Satellites, split waves and bass never carry a full-screen refracting fold.
            // Two opposing cuts identify split waves; a single crescent is the bass voice.
            Color pigment = secondaryEmitter ? new Color(.68f, .71f, .81f, visible) :
                expansionExtra ? new Color(.71f, .63f, .84f, visible) : new Color(.53f, .71f, .80f, visible);
            Band(width, .51f, .06f, .24f, expansionExtra ? 2.10f : 2.86f, 12,
                CombatVisuals.Safe(pigment), Mathf.Max(.025f, width * .092f));
            if (expansionExtra || detail > .55f)
                Band(width * .86f, .47f, -.16f, 3.58f, 5.41f, 8,
                    CombatVisuals.Safe(new Color(pigment.r, pigment.g, pigment.b, visible * .51f)),
                    Mathf.Max(.018f, width * .065f));
        }

        private float WaveRadius => Mathf.Min(.98f, size * Mathf.Lerp(.63f, 1.86f,
            Mathf.SmoothStep(0f, 1f, travel / 1.94f)));

        private void DrawWave()
        {
            float detail = FriendlyDetail;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, 1f, travel / range));
            float alpha = fade * CombatVisuals.Flash(.58f) * Mathf.Lerp(.64f, 1f, detail);
            float radius = WaveRadius;
            float open = Mathf.Clamp01(travel / .91f);
            float curl = Mathf.Sin(phase * 16f);
            float depth = radius * Mathf.Lerp(.43f, 1.12f + .12f * curl, open);
            Color lip = CombatVisuals.Safe(overloaded ? new Color(1f, .67f, .32f) : new Color(.97f, .93f, .81f));
            Color haze = CombatVisuals.Safe(overloaded ? new Color(.81f, .38f, .16f) : new Color(.44f, .67f, .72f));

            // A compressed pocket of air, then two torn fronts at different depths.
            // Keep the rear edge close to the mouth until the pulse clears the face.
            if (detail > .32f)
            {
                float pressure = (overloaded ? .43f : .32f) * CombatVisuals.Flash(.35f) * detail;
                AirFold(radius, depth * .21f, -.62f, 3.75f, 15, pressure, alpha * .69f);
            }
            if (detail > .55f)
            {
                float trail = depth * (.92f + curl * .12f);
                WaveCrest(radius * .77f, depth * .62f, -trail, .38f, 3.36f, 10, haze, lip, alpha * .62f);
                if (!ReducedFlashes)
                {
                    int count = overloaded ? 4 : 3;
                    for (int i = 0; i < count; ++i)
                    {
                        float angle = .18f + i * 2.4f + phase * .94f;
                        Vector3 ray = new(Mathf.Cos(angle), .74f * Mathf.Sin(angle), 0f);
                        Vector3 rim = ray * (radius * (.81f + .08f * (i % 3)));
                        DrawBreathTrace(rim, depth * (.81f + .21f * (i % 3)), lip, alpha);
                    }
                }
            }

            float split = .19f * curl;
            WaveCrest(radius * .89f, depth * .75f, -.09f * depth, 3.24f + split, 6.08f,
                detail > .55f ? 10 : 6, haze, lip, alpha * .63f);
            WaveCrest(radius, depth, .13f * depth, -.46f + split, 3.26f + split,
                detail > .55f ? 18 : 10, haze, lip, alpha);
        }

        // A fading filament peels off the rim and curls back into the wake.
        private void DrawBreathTrace(Vector3 rim, float length, Color tint, float opacity)
        {
            for (int i = 0; i <= 4; i++)
            {
                float t = i * .25f;
                float arch = 4f * t * (1f - t);
                Vector3 p = rim * (1f + .17f * arch - .41f * t * t) - Vector3.forward * (length * t);
                Vector3 side = rim * (.046f * arch);
                int n = vertices.Count;
                CrestPoint(p - side, tint, .66f * opacity * arch, t, .45f);
                CrestPoint(p + side, tint, 0f, t, .61f);
                if (i == 0)
                    continue;
                triangles.Add(n - 2); triangles.Add(n); triangles.Add(n - 1);
                triangles.Add(n - 1); triangles.Add(n); triangles.Add(n + 1);
            }
        }

        // Curved profile in the direction of travel. The wide translucent shoulder
        // and narrow lit ridge both have depth even when viewed exactly side-on.
        private void WaveCrest(float radius, float depth, float offset, float start, float end, int steps,
            Color haze, Color lip, float opacity)
        {
            float roughness = distorted && !ReducedFlashes ? .16f : .053f;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float angle = Mathf.Lerp(start, end, u);
                float ripple = Mathf.Sin(5f * angle - WaveAge * 14f) + .47f * Mathf.Cos(9f * angle + WaveAge * 11f);
                float swell = Mathf.Sin(u * Mathf.PI);
                float gain = opacity * swell * (.88f + .08f * ripple);
                Vector3 ray = new(Mathf.Cos(angle), Mathf.Sin(angle) * .75f, 0f);
                Vector3 radial = ray * (radius * (1f + roughness * ripple));
                Vector3 center = Vector3.forward * (offset + depth * (.052f * ripple + .10f * ray.y + .60f * swell - .43f));
                Vector3 axis = Vector3.forward * depth;

                int index = vertices.Count;
                CrestPoint(center + radial * .19f + axis * .48f, haze, 0f, u, 0f);
                CrestPoint(center + radial * .79f + axis * .18f, haze, .21f * gain, u, .31f);
                CrestPoint(center + radial * .91f + axis * .07f, lip, gain, u, .45f);
                CrestPoint(center + radial, haze, .37f * gain, u, .54f);
                CrestPoint(center + radial * (1.04f - .15f * swell) - axis * (.32f + .42f * swell + .17f * ripple), haze, 0f, u, 1f);
                if (i == 0)
                    continue;
                for (int j = index; j < index + 4; j++)
                {
                    triangles.Add(j - 5); triangles.Add(j); triangles.Add(j - 4);
                    triangles.Add(j - 4); triangles.Add(j); triangles.Add(j + 1);
                }
            }
        }

        private void CrestPoint(Vector3 point, Color tint, float alpha, float along, float across)
        {
            vertices.Add(point);
            tint.a = alpha;
            colors.Add(tint);
            // A non-refracting crest carries surface coordinates and its own
            // simulation clock, so the grain also freezes while the game is paused.
            refraction.Add(new Vector4(along, across, WaveAge, .25f));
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
            float t = Mathf.Clamp01(phase / ImpactTime);
            float fade = (1f - t) * (1f - t);
            float expand = 1f - fade;
            bool quiet = subPulse || secondaryEmitter || expansionExtra;
            Color color = quiet ? new(.56f, .69f, .83f) : overloaded ? new(.98f, .72f, .49f) : new(.88f, .86f, .77f);
            float radius = Mathf.Min(hitBody ? .80f : .96f, size * Mathf.Lerp(.52f, hitBody ? 1.59f : 1.87f, expand));
            float detail = FriendlyDetail;
            if (balancedBodyContact)
                radius = Mathf.Min(.54f, radius * .87f);
            float brightness = CombatVisuals.Flash(.46f) * Mathf.Lerp(.53f, 1f, detail);
            if (!admitImpactFlash && drawnFlash < .999f)
                brightness *= .46f;
            color.a = (quiet ? .50f : .86f) * fade * brightness;
            color = CombatVisuals.Safe(color);
            if (defeatAccent)
            {
                DrawDefeatAccent(t, quiet, detail);
                return;
            }
            // Release the compressed front along the wall normal. On a body
            // the front splits instead, keeping the center of the target clear.
            if (!quiet && detail > .38f)
            {
                // Carry the incoming width into contact. Thinning the rim before
                // spreading it avoids a one-frame collapse to the launch radius.
                float kick = 1f - (1f - expand) * (1f - expand);
                float settle = Mathf.SmoothStep(0f, 1f, phase / .13f);
                float incoming = WaveRadius;
                float rim = Mathf.Lerp(incoming, Mathf.Max(radius, incoming * (hitBody ? .85f : 1.13f)), settle);
                float depth = rim * Mathf.Lerp(.84f, hitBody ? .32f : .52f, kick) * (1f - t);
                float offset = hitBody ? .06f + kick * .26f : .06f + .28f * expand;
                Color mist = CombatVisuals.Safe(overloaded ? new Color(.86f, .43f, .21f) : new Color(.51f, .69f, .72f));
                float split = kick * (hitBody ? .93f : .53f);
                // The smaller trailing front catches up during the first 90 ms.
                // Keep its travel direction even when a wall rotates the impact.
                if (phase < .09f && detail > .55f && travel > .12f)
                {
                    float close = Mathf.SmoothStep(0f, 1f, phase / .09f);
                    int start = vertices.Count;
                    float trail = incoming * Mathf.Clamp01(travel / .91f) * (1f - close);
                    WaveCrest(incoming * .77f, trail * .62f, -trail, .38f, 3.36f, 10,
                        mist, color, color.a * .60f * (1f - close));
                    if (!hitBody)
                    {
                        Quaternion relative = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(forward);
                        for (int i = start; i < vertices.Count; ++i)
                            vertices[i] = relative * vertices[i];
                    }
                }
                WaveCrest(rim, depth, offset, -.46f + split, 3.26f - split, 16, mist, color, color.a);
                WaveCrest(rim * .89f, depth * .75f, offset * .57f, 3.24f + split, 6.08f - split, 10,
                    mist, color, color.a * .72f);
            }
            else
            {
                // Body contacts kick forward and split like a torn waveform. A wall hit
                // stays parallel to that surface instead of putting a bright disc over a foe.
                Band(radius, hitBody ? .68f : .88f, hitBody ? .21f + .27f * expand : .06f,
                    hitBody ? .14f : -.20f, hitBody ? 2.96f : 2.84f, 12, color, .061f * fade);
                color.a *= .70f;
                if (!quiet && detail > (balancedBodyContact ? .55f : .24f))
                    Band(radius * .83f, .64f, hitBody ? .10f : .067f, 3.32f, 5.21f, 8, color, .049f * fade);
            }

            if (quiet || detail <= .43f || ReducedFlashes)
                return;
            int fragments = balancedBodyContact ? 2 : overloaded ? 5 : 3;
            for (int i = 0; i < fragments; i++)
            {
                float angle = .41f + i * 1.31f;
                Vector3 dir = new(Mathf.Cos(angle), Mathf.Sin(angle) * .78f, hitBody ? .67f : .22f);
                Vector3 point = Vector3.forward * (hitBody ? .16f : .07f) + dir * (radius * (.65f + .16f * (i % 3)));
                point.y -= .10f * t * t;
                color.a = fade * brightness * (.47f + .09f * (i % 3));
                Shard(point, dir.normalized, size * fade * (.31f + .19f * (i % 3)), .019f * fade, color);
            }
        }

        private void DrawDefeatAccent(float t, bool quiet, float detail)
        {
            // Broken chalk strokes, not an expanding danger ring. Kept in the friendly
            // render queue, without refraction, a light source, or additional particles.
            float snap = Mathf.Clamp01(t * 5f);
            float fade = (1f - t) * (1f - t);
            float alpha = (quiet ? .33f : .62f) * fade * CombatVisuals.Flash(.52f) *
                Mathf.Lerp(.68f, 1f, detail);
            if (!admitImpactFlash && drawnFlash < .999f)
                alpha *= .66f;
            Color ink = CombatVisuals.Safe(new Color(.79f, .84f, .80f, alpha));
            float width = .032f * (1f - .55f * t);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 dir = new Vector3(i * .83f, -.13f, .54f).normalized;
                Shard(new Vector3(0f, .01f, .12f) + dir * Mathf.Lerp(.18f, .39f, snap),
                    dir, Mathf.Lerp(.23f, .11f, t), width, ink);
            }
            if (!quiet && detail > .70f && drawnDensity > .50f && !ReducedFlashes)
                Shard(new Vector3(.045f, .03f, Mathf.Lerp(.25f, .52f, snap)), Vector3.forward,
                    .14f * (1f - t), width * .59f, ink);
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
            ResetMouthProjectile();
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
