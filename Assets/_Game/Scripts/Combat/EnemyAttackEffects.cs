using FamilyPortrait.ThirdParty.Lightning;
using Unity.Profiling;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Combat
{
    internal enum EnemyAttackFx
    {
        WhisperRush, WatcherShot, ToyLanding, CrawlerClaw, MockeryVolley, TantrumRush, TantrumFrenzy,
        BossShout, BossSpit, BossBite, BossLaugh, BossSlam, BossPhase, ResonanceLink, SpeakerBurst,
        CuddlesHug, CuddlesLanding, CuddlesStomp, CuddlesOuterStomp, SignalStatic, SignalBroadcast, SignalCable, SignalSwitch,
        IIPuppetCut, IIHollowPulse, IITwinStriker, IITwinReceiver, IIGrudgeWake, IIReflectionBreak, IIDollSpring, IIDollMark,
        IIButtonBite, IIJackLanding, IITinSkateWake, IIViewfinderSnap, IISeamTear, IICordSnap, IICordSignal, IICordResponse
    }

    // Sample wrist and cable sockets after the actors have settled their poses in LateUpdate.
    [DefaultExecutionOrder(90), RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed partial class EnemyAttackEffects : MonoBehaviour
    {
        private struct Burst
        {
            public GameObject Owner;
            public EnemyAttackFx Kind;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Size, Span, Age, Duration, Variation;
            public bool FlashAdmitted;
            public LightningStrike Bolt;
            public Transform Socket;
        }

        private static readonly Color Soot = new(.25f, .12f, .08f);
        private static readonly Color Ash = new(.73f, .52f, .34f);
        private static readonly Color Ivory = new(1f, .83f, .58f);
        private static readonly Color Copper = new(.94f, .48f, .20f);
        private static readonly Color Ceramic = new(.82f, .69f, .53f);
        private static readonly Color Rose = new(.96f, .32f, .38f);
        private static readonly Color BloodOrange = new(.92f, .27f, .13f);
        private static readonly Color Violet = new(.78f, .42f, .86f);
        private static readonly Color Plum = new(.40f, .17f, .36f);
        private static readonly Color Jade = new(.50f, .90f, .73f);
        private static readonly Vector3 ArchUp = new(0f, .82f, -.57f);
        private static readonly Vector3 ArchNormal = Vector3.Cross(Vector3.right, ArchUp);
        private static readonly ProfilerMarker MeshSample = new("FP.Combat.EnemyEffectsMesh");
        private readonly Burst[] bursts = new Burst[24];
        private AttackEffectMesh inkMesh;
        private CombatMeshPack meshPack;
        private int cursor, serial;
        private float nextFlash, drawnFlash, drawnDensity;
        private bool occupied;

        private void OnEnable()
        {
            if (inkMesh != null) return;
            // Script reload retains the filter and child renderers, but discards the
            // managed drawing buffers along with the active burst array.
            const string meshName = "Pooled enemy attack effects";
            var previous = GetComponent<MeshFilter>().sharedMesh;
            inkMesh = new AttackEffectMesh(this, meshName, 18432,
                reuse: previous && previous.name == meshName ? previous : null);
            meshPack = new CombatMeshPack(transform, bursts.Length);
        }

        internal void Play(EnemyAttackFx kind, GameObject owner, Vector3 position, Vector3 forward, float size) =>
            Enqueue(kind, owner, position, forward, size, 0f);

        internal void PlayFirstFloorAccent(EnemyAttackFx kind, GameObject owner, Vector3 position,
            Vector3 forward, float size, float path)
        {
            Enqueue(kind, owner, position, forward, size, Mathf.Clamp(path, -.50f, 1.45f));
        }

        internal void PlayCuddlesContact(GameObject owner,Vector3 position,Vector3 forward,float size,bool cloth)
            => Enqueue(EnemyAttackFx.CuddlesHug,owner,position,forward,size,cloth ? 2f : 1f);

        internal void PlaySignalCable(GameObject owner, Vector3 position, Vector3 direction, float length, bool echo)
            => Enqueue(EnemyAttackFx.SignalCable, owner, position, direction, length, echo ? 1f : 0f);

        internal void PlayChildhoodII(EnemyAttackFx kind, GameObject owner, Vector3 position, Vector3 forward,
            float size, float span, Transform socket = null)
        {
            if (kind < EnemyAttackFx.IIPuppetCut || kind > EnemyAttackFx.IICordResponse)
                return;
            Enqueue(kind, owner, position, forward, Mathf.Clamp(size, .12f, 1.1f), Mathf.Clamp(span, 0f, 4.7f),socket);
        }

        private void Enqueue(EnemyAttackFx kind, GameObject owner, Vector3 position, Vector3 forward, float size, float span,
            Transform socket = null)
        {
            Vector3 direction = kind == EnemyAttackFx.ResonanceLink ? forward :
                Vector3.ProjectOnPlane(forward, Vector3.up);
            if (direction.sqrMagnitude < .0001f)
                direction = Vector3.forward;

            int slot = cursor;
            for (int i = 0; i < bursts.Length; i++)
            {
                int candidate = (cursor + i) % bursts.Length;
                if (bursts[candidate].Duration <= 0f)
                {
                    slot = candidate;
                    break;
                }
            }

            bursts[slot] = new Burst
            {
                Owner = owner,
                Socket = socket,
                Kind = kind,
                Position = position,
                Rotation = Quaternion.LookRotation(direction),
                Size = Mathf.Max(.12f, size),
                Span = span,
                Duration = kind switch
                {
                    EnemyAttackFx.BossSlam or EnemyAttackFx.CuddlesStomp or EnemyAttackFx.CuddlesOuterStomp => .94f,
                    EnemyAttackFx.CuddlesLanding or EnemyAttackFx.ToyLanding => .86f,
                    EnemyAttackFx.CuddlesHug when span == 1f => .38f,
                    EnemyAttackFx.CuddlesHug when span == 2f => .58f,
                    EnemyAttackFx.SignalStatic or EnemyAttackFx.SignalSwitch or EnemyAttackFx.BossPhase => .81f,
                    EnemyAttackFx.SignalCable => .57f,
                    EnemyAttackFx.TantrumFrenzy => .72f,
                    EnemyAttackFx.ResonanceLink => .21f,
                    EnemyAttackFx.SpeakerBurst => .25f,
                    EnemyAttackFx.IIPuppetCut or EnemyAttackFx.IITwinStriker => .36f,
                    EnemyAttackFx.IIHollowPulse or EnemyAttackFx.IITwinReceiver => .43f,
                    EnemyAttackFx.IIReflectionBreak => .53f,
                    EnemyAttackFx.IIGrudgeWake or EnemyAttackFx.IIDollSpring => .67f,
                    EnemyAttackFx.IIDollMark => .42f,
                    EnemyAttackFx.IIButtonBite or EnemyAttackFx.IIViewfinderSnap => .30f,
                    EnemyAttackFx.IITinSkateWake or EnemyAttackFx.IICordSnap => .36f,
                    EnemyAttackFx.IISeamTear or EnemyAttackFx.IICordSignal or EnemyAttackFx.IICordResponse => .40f,
                    EnemyAttackFx.IIJackLanding => .62f,
                    _ => .49f
                },
                Variation = (++serial % 47) * .513f,
                FlashAdmitted = !(kind == EnemyAttackFx.CuddlesHug && span > 0f) &&
                    kind < EnemyAttackFx.IIPuppetCut && CombatVisuals.TryFlash(Time.time, ref nextFlash)
            };
            if (kind == EnemyAttackFx.SignalCable && owner && owner.TryGetComponent<Enemies.NoSignalBoss>(out var tv))
                bursts[slot].Socket = tv.CablePlug;
            if (kind == EnemyAttackFx.SignalCable && AccessibilitySettings.FlashIntensity > 0f)
            {
                var generator = new LightningGenerator(23, 3.8f, .22f, 1, serial);
                bursts[slot].Bolt = generator.Generate(Vector3.zero, Vector3.forward);
            }
            occupied = true;
            cursor = (slot + 1) % bursts.Length;
        }

        internal void Clear(GameObject owner = null)
        {
            ClearHollowDistortion(owner);
            occupied = false;
            for (int i = 0; i < bursts.Length; i++)
            {
                if (owner == null || bursts[i].Owner == owner)
                {
                    bursts[i] = default;
                    meshPack?.Hide(i);
                }
                occupied |= bursts[i].Duration > 0f;
            }
            inkMesh?.Hide();
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;
            if (!occupied || delta <= 0f && drawnFlash == AccessibilitySettings.FlashIntensity && drawnDensity == CombatVisuals.Density)
                return;
            using var sample = MeshSample.Auto();
            drawnFlash = AccessibilitySettings.FlashIntensity;
            drawnDensity = CombatVisuals.Density;

            Matrix4x4 worldToMesh = transform.worldToLocalMatrix;
            inkMesh.Begin();
            occupied = false;
            for (int i = 0; i < bursts.Length; i++)
            {
                ref Burst burst = ref bursts[i];
                if (burst.Duration <= 0f)
                    continue;
                float clock = delta;
                if ((burst.Kind is EnemyAttackFx.CuddlesHug or EnemyAttackFx.CuddlesLanding or
                    EnemyAttackFx.CuddlesStomp or EnemyAttackFx.CuddlesOuterStomp) &&
                    burst.Owner && burst.Owner.TryGetComponent<Enemies.MrCuddlesBoss>(out var bear))
                    clock *= bear.EffectClockScale;
                burst.Age += clock;
                if (burst.Age >= burst.Duration)
                {
                    burst = default;
                    meshPack?.Hide(i);
                    continue;
                }

                occupied = true;
                Matrix4x4 frame = worldToMesh * Matrix4x4.TRS(burst.Position, burst.Rotation, Vector3.one);
                Render(frame, burst, i);
            }
            inkMesh.Upload();
        }

        private void Render(Matrix4x4 frame, in Burst burst, int index)
        {
            float t = burst.Age / burst.Duration;
            if (burst.Kind >= EnemyAttackFx.IIPuppetCut)
            {
                meshPack?.Hide(index); // A pool slot can previously have held an imported mesh.
                RenderChildhoodII(frame, burst, t);
                return;
            }
            bool reduced = AccessibilitySettings.FlashIntensity < .65f || CombatVisuals.Density < .54f;
            bool playerEffect = burst.Kind is EnemyAttackFx.ResonanceLink or EnemyAttackFx.SpeakerBurst;
            float alpha = (playerEffect ? 1f - t : 1f - Mathf.SmoothStep(0f, 1f, (t - .12f) / .86f)) *
                CombatVisuals.Flash(.35f) * Mathf.Lerp(.25f, 1f, CombatVisuals.Density);
            if (!burst.FlashAdmitted && AccessibilitySettings.FlashIntensity < .999f)
                alpha *= .55f;
            float size = burst.Size;
            float variation = burst.Variation;
            if (burst.Kind is EnemyAttackFx.BossSlam or EnemyAttackFx.ToyLanding or EnemyAttackFx.TantrumFrenzy
                or EnemyAttackFx.CuddlesLanding or EnemyAttackFx.CuddlesStomp)
            {
                meshPack?.Hide(index);
                bool plush = burst.Kind is EnemyAttackFx.CuddlesLanding or EnemyAttackFx.CuddlesStomp;
                // Reuse the grounded Big Mouth impact renderer; the bear breaks loose cotton
                // instead of the large geometric pieces used by the earlier pass.
                ImpactCrown(frame,t,size,alpha,variation,reduced,burst.FlashAdmitted || drawnFlash >= .999f,plush);
                if (plush)
                    RenderCuddlesFabricImpact(frame,t,size,variation,burst.Kind == EnemyAttackFx.CuddlesLanding);
                if (burst.Kind == EnemyAttackFx.ToyLanding && CombatVisuals.Density > .03f)
                    PorcelainScatter(frame,t,size,alpha,variation,reduced);
                return;
            }
            if (burst.Kind == EnemyAttackFx.SignalCable)
            {
                meshPack?.Hide(index);
                CableCrown(frame, t, size, alpha, variation, reduced, burst.Span > 0f);
                if (burst.Socket && t<.32f && CombatVisuals.Density>.001f)
                {
                    Vector3 pin = burst.Socket.TransformPoint(new Vector3(.10f,-.27f,0f));
                    Vector3 from = Quaternion.Inverse(burst.Rotation)*(pin-burst.Position);
                    Vector3 to = CableSpine(Mathf.Min(1,1.08f/size),size,t,variation,reduced);
                    var coil = inkMesh.Solids(frame,alpha);
                    for (int j=0;j<=12;j++)
                    {
                        float u=j/12f;
                        Vector3 bend = new Vector3(.14f*Mathf.Sin(7.7f*j+t*13f),.25f+.11f*Mathf.Cos(j*2.7f),0);
                        var p=Vector3.Lerp(from,to,u)+bend*Mathf.Sin(Mathf.PI*u);
                        coil.Ring(p,to-from,.038f*(1-t/.32f),j%3==0 ? CrtBlue : CrtWhite,j==0,j==12);
                    }
                }
                if (burst.Bolt != null && !reduced && CombatVisuals.Density > .5f && burst.FlashAdmitted)
                    DrawImportedBolt(frame, burst.Bolt, t, size, alpha, variation);
                return;
            }
            if (burst.Kind is >= EnemyAttackFx.CuddlesHug and <= EnemyAttackFx.SignalSwitch)
            {
                meshPack?.Hide(index);
                RenderFamilyBoss(frame,burst,t,alpha);
                return;
            }
            if (burst.Span != 0f && burst.Kind is (EnemyAttackFx.WhisperRush or EnemyAttackFx.CrawlerClaw or
                EnemyAttackFx.TantrumRush or EnemyAttackFx.WatcherShot or EnemyAttackFx.MockeryVolley))
            {
                meshPack?.Hide(index);
                if (CombatVisuals.Density <= .03f)
                    return;
                bool shot = burst.Kind is EnemyAttackFx.WatcherShot or EnemyAttackFx.MockeryVolley;
                Color ink = burst.Kind switch
                {
                    EnemyAttackFx.WatcherShot => Jade,
                    EnemyAttackFx.MockeryVolley => Violet,
                    EnemyAttackFx.TantrumRush => BloodOrange,
                    EnemyAttackFx.CrawlerClaw => Copper,
                    _ => Ivory
                };
                float fade = alpha * (reduced ? .64f : 1f);
                if (burst.Span < 0f)
                    FloorImpact(frame, t, size, fade, variation, Ash, ink, reduced ? 3 : 7, reduced);
                else if (shot)
                {
                    Pressure(frame, burst.Kind, t, size, fade, variation, reduced);
                    Muzzle(frame, t, size * .72f, fade * .67f, variation, ink, Soot, reduced ? 1 : 2);
                }
                else
                {
                    // Stop the moving edge where the controller actually stopped, including blocked lunges.
                    float travel = burst.Owner ? Vector3.Dot(burst.Owner.transform.position - burst.Position,
                        burst.Rotation * Vector3.forward) : 0f;
                    MovingStrike(frame, burst.Kind, Mathf.Clamp(travel, 0f, burst.Span), t, size, fade, ink, reduced);
                }
                return;
            }
            bool usesImportedMesh = CombatVisuals.Density >= .42f && meshPack != null && meshPack.Render(index, burst.Kind, burst.Position,
                burst.Rotation, size, t, alpha, variation, reduced);
            if (!usesImportedMesh)
                meshPack?.Hide(index);
            bool sculpted = DrawAttackSilhouette(frame, burst.Kind, t, size, alpha, variation, reduced);
            if (CombatVisuals.Density > .2f)
                PackLayer(frame, burst.Kind, t, size, alpha * (sculpted ? .27f : usesImportedMesh ? .43f : 1f),
                variation, reduced);
            if (!usesImportedMesh && !sculpted && CombatVisuals.Density > .4f)
                RenderVolume(frame, burst.Kind, t, size, alpha, variation, reduced);
            if (sculpted)
                alpha *= .38f; // The old brush marks are texture, not the attack silhouette.
            switch (burst.Kind)
            {
                case EnemyAttackFx.SpeakerBurst:
                    SpeakerRing(frame, t, size, alpha, variation);
                    break;
                case EnemyAttackFx.ResonanceLink:
                    ResonanceTrace(frame, t, size, alpha);
                    break;
                case EnemyAttackFx.BossPhase:
                    FloorImpact(frame, t, size, alpha, variation, Ash, BloodOrange, 14, reduced);
                    break;
                case EnemyAttackFx.WatcherShot:
                    Muzzle(frame, t, size, alpha, variation, Jade, new Color(.26f, .55f, .50f), 1);
                    break;
                case EnemyAttackFx.MockeryVolley:
                    Muzzle(frame, t, size, alpha, variation, Violet, Plum, 2);
                    break;
                case EnemyAttackFx.BossLaugh:
                    Muzzle(frame, t, size, alpha, variation, Rose, Plum, 3);
                    break;
                case EnemyAttackFx.BossSpit:
                    Muzzle(frame, t, size, alpha, variation, Copper, BloodOrange, 0);
                    break;
                case EnemyAttackFx.BossShout:
                    Muzzle(frame, t, size, alpha, variation, Ivory, BloodOrange, 2);
                    break;
                case EnemyAttackFx.BossBite:
                    Bite(frame, t, size, alpha);
                    break;
                case EnemyAttackFx.CrawlerClaw:
                    Swipe(frame, t, size, alpha, Copper, 3);
                    break;
                case EnemyAttackFx.TantrumRush:
                    Swipe(frame, t, size, alpha, BloodOrange, 2);
                    break;
                default:
                    Swipe(frame, t, size, alpha, Ivory, 1);
                    break;
            }
        }

        private void DrawImportedBolt(Matrix4x4 frame, LightningStrike bolt, float t, float length,
            float fade, float seed)
        {
            float strength = fade * (1f - Mathf.SmoothStep(0f, 1f, t / .62f));
            if (strength < .018f)
                return;
            foreach (LightningBranch branch in bolt.Branches)
            {
                if (branch.Depth == 0 || branch.Points.Count < 2)
                    continue; // One trunk. Only the imported fork topology is layered onto it.
                Vector3 anchor = branch.Points[0];
                float width = (.091f - .057f * t) * branch.Width;
                Vector3 a = ForkPoint(anchor, anchor, length, t, seed);
                for (int i = 1; i < branch.Points.Count; i++)
                {
                    Vector3 b = ForkPoint(branch.Points[i], anchor, length, t, seed);
                    var fork = inkMesh.Solids(frame,strength);
                    fork.Ring(a,b-a,width*.54f,CrtWhite,true,false);
                    fork.Ring(b,b-a,width*.31f,CrtBlue,false,true);
                    a = b;
                }
            }
        }

        private static Vector3 ForkPoint(Vector3 point, Vector3 anchor, float length, float t, float seed)
        {
            float u = Mathf.Clamp01(point.z);
            Vector3 spine = CableSpine(u, length, t, seed, false);
            float cross = Mathf.Clamp((point.x - anchor.x) * 1.78f, -.21f, .21f);
            float lift = Mathf.Clamp((point.y - anchor.y) * 1.64f, -.20f, .38f);
            float y = Mathf.Max(.02f, spine.y + lift);
            return new Vector3(Mathf.Clamp(spine.x + cross, -.47f, .47f), y, spine.z);
        }

        private void PackLayer(Matrix4x4 frame, EnemyAttackFx kind, float t, float size, float fade,
            float seed, bool reduced)
        {
            switch (kind)
            {
                case EnemyAttackFx.ResonanceLink:
                case EnemyAttackFx.SpeakerBurst:
                    return; // These are player item effects, not hostile attacks.
                case EnemyAttackFx.CuddlesOuterStomp:
                {
                    int count = reduced ? 5 : 10;
                    float radius = size * Mathf.Lerp(.78f, .98f, t);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 ray = Ray(seed + i * (2f * Mathf.PI / count));
                        Vector3 across = Vector3.Cross(Vector3.up, ray);
                        Stamp(frame, ray * radius + Vector3.up * (.09f + .27f * Mathf.Sin(Mathf.PI * t)),
                            across * .28f, ArchUp * .34f, Ink(Ceramic, .78f * fade), Brush.PackSpark);
                    }
                    return;
                }
                case EnemyAttackFx.WhisperRush:
                case EnemyAttackFx.CrawlerClaw:
                case EnemyAttackFx.TantrumRush:
                case EnemyAttackFx.BossBite:
                case EnemyAttackFx.CuddlesHug:
                {
                    Color edge = kind is EnemyAttackFx.BossBite or EnemyAttackFx.TantrumRush ? Copper : Ceramic;
                    Stamp(frame, new Vector3(0f, .05f, size * (.30f + .46f * t)),
                        Vector3.right * (size * (.48f + .25f * t)), Vector3.forward * (size * .65f),
                        Ink(edge, .68f * fade), Brush.PackSlash);
                    break;
                }
                case EnemyAttackFx.ToyLanding:
                case EnemyAttackFx.TantrumFrenzy:
                case EnemyAttackFx.BossSlam:
                case EnemyAttackFx.BossPhase:
                case EnemyAttackFx.CuddlesLanding:
                case EnemyAttackFx.CuddlesStomp:
                case EnemyAttackFx.SignalStatic:
                case EnemyAttackFx.SignalSwitch:
                {
                    bool electrical = kind is EnemyAttackFx.SignalStatic or EnemyAttackFx.SignalSwitch;
                    Color smoke = electrical ? new Color(.26f, .63f, .58f) : Ash;
                    Color spark = electrical ? Jade : Ivory;
                    int count = reduced ? 3 : 6;
                    float travel = Mathf.Lerp(.22f, .92f, t) * size;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 ray = Ray(seed + i * (2f * Mathf.PI / count));
                        Vector3 across = Vector3.Cross(Vector3.up, ray);
                        float spread = Mathf.Lerp(.26f, .59f, t) * size;
                        Stamp(frame, ray * (travel * .7f) + Vector3.up * (.06f + .20f * t),
                            across * spread, ArchUp * spread, Ink(smoke, .38f * fade), Brush.PackSmoke);
                        Stamp(frame, ray * travel + Vector3.up * (.11f + Mathf.Sin(t * Mathf.PI) * .40f),
                            across * (spread * .47f), ArchUp * (spread * .76f), Ink(spark, .85f * fade), Brush.PackSpark);
                    }
                    break;
                }
                default:
                {
                    Color light = kind is EnemyAttackFx.SignalBroadcast or EnemyAttackFx.WatcherShot ? Jade :
                        kind is EnemyAttackFx.MockeryVolley or EnemyAttackFx.BossLaugh ? Violet : Copper;
                    float reach = size * Mathf.Lerp(.50f, 1.08f, t);
                    Stamp(frame, Vector3.forward * (size * (.23f + .33f * t)),
                        Vector3.right * reach, ArchUp * (reach * .72f), Ink(light, .84f * fade), Brush.PackSpark);
                    break;
                }
            }
        }

        private void SpeakerRing(Matrix4x4 frame, float t, float radius, float alpha, float variation)
        {
            frame *= Matrix4x4.Translate(Vector3.down * .53f);
            float reach = radius * Mathf.Lerp(.28f, 1f, 1f - (1f - t) * (1f - t));
            ScuffedRing(frame, reach, .085f * (1f - t), variation, Ink(new Color(.53f, .73f, .69f), .69f * alpha));
            ScuffedRing(frame, reach * .79f, .046f, variation + 1.4f, Ink(Ash, .43f * alpha));
        }

        private void ResonanceTrace(Matrix4x4 frame, float t, float length, float alpha)
        {
            // A short amber vibration line, not a lingering lightning projectile.
            Color shade = Ink(Soot, .62f * alpha);
            Color mark = Ink(new Color(.96f, .77f, .39f), .83f * alpha);
            Vector3 previous = frame.MultiplyPoint3x4(Vector3.zero);
            for (int i = 1; i <= 8; i++)
            {
                float u = i / 8f;
                float side = Mathf.Sin(u * Mathf.PI * 4f) * .09f * (1f - t);
                Vector3 end = frame.MultiplyPoint3x4(new Vector3(side, 0f, length * u));
                inkMesh.Line(previous, end, .105f, shade, Brush.Ink);
                inkMesh.Line(previous, end, .038f, mark);
                previous = end;
            }
        }

        private void FloorImpact(Matrix4x4 frame, float t, float size, float fade, float seed, Color chips,
            Color edge, int count, bool reduced)
        {
            float spread = 1f - (1f - t) * (1f - t);
            float radius = size * Mathf.Lerp(.56f, 1.53f, spread);
            ScuffedRing(frame, radius, (.14f - .09f * t) * size, seed, Ink(Ash, .61f * fade));
            ScuffedRing(frame, radius * .75f, .062f * size, seed + 1.6f, Ink(edge, .77f * fade));

            // These fixed marks dissolve beneath the loose debris.
            for (int i = 0; i < 7; i++)
            {
                Vector3 ray = Ray(i * .898f + seed);
                Vector3 side = Vector3.Cross(Vector3.up, ray);
                Vector3 start = ray * (size * .14f);
                Vector3 elbow = ray * (size * .41f) + side * (.10f * size * ((i & 1) == 0 ? 1f : -1f));
                Vector3 end = ray * (size * (.66f + .10f * (i % 3)));
                Ribbon(frame, start, elbow, .065f * size, .049f * size, Ink(Soot, .8f * fade),
                    Ink(edge, .50f * fade), Vector3.up);
                Ribbon(frame, elbow, end, .057f * size, .025f * size, Ink(Soot, .8f * fade),
                    Ink(edge, .20f * fade), Vector3.up);
            }

            int scraps = reduced ? Mathf.Max(5, count / 2) : count;
            for (int i = 0; i < scraps; i++)
            {
                Vector3 ray = Ray(i * 2.39996f + seed);
                Vector3 side = Vector3.Cross(Vector3.up, ray);
                float lift = 4f * t * (1f - t) * size * (.19f + .10f * (i % 5));
                Vector3 point = ray * (radius * (.55f + .15f * (i % 4))) + Vector3.up * lift;
                float width = size * (.034f + .014f * (i % 4));
                Vector3 tilt = Vector3.Lerp(ray, Vector3.up, .24f + .34f * Mathf.Sin(i * 1.77f + t * 9f));
                Chip(frame, point, side * width, tilt * (width * 2.15f), Ink(chips, .92f * fade),
                    Ink(edge, .64f * fade));
                if (i % 2 == 0)
                {
                    float puff = size * (.25f + .23f * t);
                    Stamp(frame, point * .83f + Vector3.up * .05f, side * puff,
                        (Vector3.up * .8f - ray * .25f) * puff, Ink(Ash, .36f * fade), Brush.Dust);
                }
            }
        }

        private void ScuffedRing(Matrix4x4 frame, float radius, float width, float seed, Color color)
        {
            for (int i = 0; i < 16; i++)
            {
                float angle = seed + i * (Mathf.PI / 8f);
                Vector3 a = Ray(angle) * radius * (1f + .08f * Mathf.Sin(i * 2.45f + seed));
                Vector3 b = Ray(angle + .30f) * radius * (1f + .07f * Mathf.Cos(i * 1.8f - seed));
                Ribbon(frame, a, b, width, width * .61f, color, Ink(color, color.a * .34f), Vector3.up);
            }
        }

        private void Muzzle(Matrix4x4 frame, float t, float size, float fade, float seed, Color edge,
            Color body, int arches)
        {
            float expansion = 1f - (1f - t) * (1f - t);
            float distance = size * Mathf.Lerp(.08f, .73f, expansion);
            float radius = size * Mathf.Lerp(.35f, 1.02f, expansion);
            Vector3 center = Vector3.forward * distance;
            Stamp(frame, center, Vector3.right * radius, ArchUp * (radius * .65f),
                Ink(body, .48f * fade), Brush.Dust);
            for (int i = 0; i < arches; i++)
            {
                float prominence = 1f - i * .19f;
                Vector3 offset = center + Vector3.forward * (size * .19f * i);
                FrontArc(frame, offset, radius * prominence, .70f, -.70f + seed * .23f + i * 1.6f,
                    4.7f, size * (.12f - i * .023f), Ink(edge, .81f * fade * prominence));
            }
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 2.39996f + seed;
                Vector3 ray = new(Mathf.Cos(angle), .72f * Mathf.Sin(angle), .61f + .16f * (i % 3));
                Vector3 point = ray * (distance + radius * (.61f + .15f * (i % 3)));
                Ribbon(frame, point - ray * (size * (.21f + .13f * t)), point,
                    .016f * size, .069f * size, Ink(body, .06f * fade), Ink(edge, .92f * fade), ArchNormal);
            }
        }

        private void Swipe(Matrix4x4 frame, float t, float size, float fade, Color color, int cuts)
        {
            float reach = size * Mathf.Lerp(.43f, 1.16f, t);
            float turn = Mathf.Lerp(-.14f, .32f, t);
            for (int i = 0; i < cuts; i++)
            {
                float x = size * (i - (cuts - 1f) * .5f) * .42f;
                Vector3 center = new(x, .054f * i, -reach * .32f);
                Vector3 point = center + new Vector3(.35f + .12f * i, .16f + .06f * i, .89f) * reach;
                Vector3 elbow = Vector3.Lerp(center, point, .69f) + Vector3.left * (reach * (.49f + turn));
                Color rim = Ink(color, .88f * fade);
                Ribbon(frame, center, elbow, .01f, size * .185f, Ink(Soot, .06f * fade), rim, Vector3.up);
                Ribbon(frame, elbow, point, size * .185f, .015f, rim, Ink(color, .38f * fade), Vector3.up);
            }
        }

        private void Bite(Matrix4x4 frame, float t, float size, float fade)
        {
            float snap = Mathf.Sin(t * Mathf.PI) * .31f;
            Vector3 center = Vector3.forward * (size * (.19f + .44f * t));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 offset = center + Vector3.up * (side * size * (.26f - snap));
                float start = side < 0 ? .08f : Mathf.PI + .08f;
                FrontArc(frame, offset, size * (1.03f + .15f * t), .47f, start, 2.97f,
                    size * .16f, Ink(BloodOrange, .67f * fade));
                FrontArc(frame, offset + Vector3.forward * .075f, size * 1.02f, .43f, start, 2.97f,
                    size * .078f, Ink(Ivory, .96f * fade));
            }
            for (int i = -3; i <= 3; i++)
            {
                Vector3 chip = center + new Vector3(i * .22f, .22f * Mathf.Sin(i * 2.11f), .46f) * (size * t);
                Chip(frame, chip, Vector3.right * (.038f * size), Vector3.up * (.097f * size),
                    Ink(Ceramic, .94f * fade), Ink(BloodOrange, .77f * fade));
            }
        }

        private void FrontArc(Matrix4x4 frame, Vector3 center, float radius, float squash, float start,
            float sweep, float width, Color color)
        {
            const int segments = 13;
            for (int i = 0; i < segments; i++)
            {
                float a = start + sweep * i / segments;
                float b = start + sweep * (i + .94f) / segments;
                Vector3 from = center + radius * (Vector3.right * Mathf.Cos(a) + ArchUp * (Mathf.Sin(a) * squash));
                Vector3 to = center + radius * (Vector3.right * Mathf.Cos(b) + ArchUp * (Mathf.Sin(b) * squash));
                Ribbon(frame, from, to, width, width * .83f, color, Ink(color, color.a * .72f), ArchNormal);
            }
        }

        private void Ribbon(Matrix4x4 frame, Vector3 start, Vector3 end, float first, float last,
            Color near, Color far, Vector3 normal, Brush brush = Brush.Ink) =>
            inkMesh.Ribbon(frame.MultiplyPoint3x4(start), frame.MultiplyPoint3x4(end), first, last,
                near, far, frame.MultiplyVector(normal), brush);

        private void Stamp(Matrix4x4 frame, Vector3 at, Vector3 across, Vector3 lift, Color ink, Brush brush) =>
            inkMesh.Stamp(frame.MultiplyPoint3x4(at), frame.MultiplyVector(across), frame.MultiplyVector(lift), ink, brush);

        private void Chip(Matrix4x4 frame, Vector3 at, Vector3 across, Vector3 lift, Color light, Color dark)
        {
            Vector3 tip = frame.MultiplyPoint3x4(at + lift);
            Vector3 left = frame.MultiplyPoint3x4(at - across);
            Vector3 right = frame.MultiplyPoint3x4(at + across);
            Vector3 heel = frame.MultiplyPoint3x4(at - lift * .62f + Vector3.forward * .015f);
            inkMesh.Triangle(left, right, tip, dark, light);
            inkMesh.Triangle(right, left, heel, light, dark);
        }

        private static Vector3 Ray(float angle) => new(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        private void OnDestroy() => inkMesh?.Release();
    }
}
