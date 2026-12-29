using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private const string SecondMinorRoot = "ChildhoodIIMinors/";
        internal bool IsSecondFloorMinor => archetype is >= Archetype.ButtonEye and <= Archetype.SeamScrap;
        internal bool LeavesSplitChildren => archetype is Archetype.Splitter or Archetype.SeamDoll;
        private Stage02Enemy pullTarget;
        private bool pullSupportCast;
        private float cordBoostUntil, secondMinorStep;
        private bool secondMinorContactFx;
        private Vector3 secondMinorWakeOrigin;
        private float toyStride, toyAttention, toyIdleClock;
        private float jackCoilLength = .52f;
        private ToyPart[] toyParts;
        private Transform toyModel;
        private Vector3 toyScale;
        private SeamMorph[] seamMorphs = Array.Empty<SeamMorph>();
        private float seamScrapVisualCenter;
        private SkinnedMeshRenderer viewfinderOptics;
        private int viewfinderFocus = -1, viewfinderRecoil = -1;

        private readonly struct SeamMorph
        {
            private readonly SkinnedMeshRenderer renderer;
            private readonly int step, curl;
            private readonly bool left;

            internal SeamMorph(SkinnedMeshRenderer renderer)
            {
                this.renderer = renderer;
                left = renderer.name == "BodyLeft";
                step = Find(renderer.sharedMesh, "Step");
                curl = Find(renderer.sharedMesh, "Curl");
                var bounds = renderer.localBounds;
                bounds.Expand(.18f);
                renderer.localBounds = bounds;
            }

            internal static int Find(Mesh mesh, string channel)
            {
                if (mesh == null) return -1;
                for (int i = 0; i < mesh.blendShapeCount; ++i)
                {
                    string name = mesh.GetBlendShapeName(i);
                    if (name == channel || name.EndsWith("." + channel, StringComparison.Ordinal)) return i;
                }
                return -1;
            }

            internal void Pose(float phase, float gait, float fold)
            {
                if (renderer == null || !renderer.gameObject.activeSelf) return;
                float swing = Mathf.Max(0f, Mathf.Sin(phase + (left ? 0f : Mathf.PI)));
                if (step >= 0) renderer.SetBlendShapeWeight(step, Mathf.Clamp01(swing * gait) * 100f);
                if (curl >= 0) renderer.SetBlendShapeWeight(curl, Mathf.Clamp01(fold) * 100f);
            }
        }


        private enum ToyJoint { Leg, Lid, Spring, Head, Eye, Wheel, Lens, Lever, LeftSeam, RightSeam, Cord, Ring, Jaw }

        private readonly struct ToyPart
        {
            internal readonly Transform Node;
            internal readonly ToyJoint Joint;
            internal readonly Vector3 Local, Scale, Pivot;
            internal readonly Quaternion Rest;
            internal readonly int Side, Phase;
            private readonly Quaternion modelAxes, restInModel;
            private readonly Matrix4x4 modelToParent;
            private readonly Vector3 axial;
            internal readonly float AxleSign;

            internal ToyPart(Transform node, ToyJoint joint, int side, int phase, Transform model)
            {
                Node = node; Joint = joint; Side = side; Phase = phase;
                Local = node.localPosition; Scale = node.localScale; Rest = node.localRotation;
                // FBX nodes can carry their own axis conversion. Author swings in the model's
                // frame, but preserve local X on the three measured Tin Skate axles.
                modelAxes = Quaternion.Inverse(node.parent.rotation) * model.rotation;
                restInModel = Quaternion.Inverse(modelAxes) * Rest;
                modelToParent = node.parent.worldToLocalMatrix * model.localToWorldMatrix;
                var up = node.InverseTransformDirection(model.up);
                float x = Mathf.Abs(up.x), y = Mathf.Abs(up.y), z = Mathf.Abs(up.z);
                axial = x > y && x > z ? Vector3.right : y > z ? Vector3.up : Vector3.forward;
                AxleSign = node.name == "WheelRearL" ? -1f : 1f;
                var mesh = node.GetComponent<MeshFilter>();
                bool authoredHinge = joint is ToyJoint.Leg or ToyJoint.Lid or ToyJoint.Spring or ToyJoint.Jaw or ToyJoint.Cord or ToyJoint.Head or ToyJoint.Wheel;
                Pivot = !authoredHinge && mesh != null && mesh.sharedMesh != null
                    ? mesh.sharedMesh.bounds.center : Vector3.zero;
            }

            internal void Pose(Vector3 shift, Vector3 angles, Vector3 stretch)
            {
                Quaternion turn = Joint == ToyJoint.Wheel
                    ? Rest * Quaternion.AngleAxis(angles.x, Vector3.right)
                    : modelAxes * Quaternion.Euler(angles) * restInModel;
                Vector3 size = Joint == ToyJoint.Spring
                    ? Vector3.Scale(Scale, Vector3.one + axial * (stretch.y - 1f))
                    : Vector3.Scale(Scale, stretch);
                Node.localRotation = turn;
                Node.localScale = size;
                // Keep the mesh center planted even if the importer baked its object pivot.
                Node.localPosition = Local + modelToParent.MultiplyVector(shift) + Rest * Vector3.Scale(Scale, Pivot) - turn * Vector3.Scale(size, Pivot);
            }
        }

        private static Profile SecondMinorProfile(Archetype kind) => kind switch
        {
            Archetype.ButtonEye => new(4.2f, 2.48f, 1.43f, .49f, 4.1f, .24f, .49f, 1.35f, .50f, 1.7f, .87f, .69f),
            Archetype.JackSpring => new(6.7f, 1.36f, 3.04f, .70f, 5.4f, .44f, .69f, 1.9f, .65f, 2.5f, 1.03f, .95f),
            Archetype.TinSkate => new(6.4f, 1.83f, 3.55f, .57f, 6.9f, .35f, .78f, 2.15f, .56f, 2.3f, 1.09f, .84f),
            Archetype.Viewfinder => new(6.8f, 1.49f, 6.55f, .65f, 0f, .24f, .62f, 1.25f, .15f, 2.8f, 1.09f, 1.18f, 6.3f),
            Archetype.SeamDoll => new(6.1f, 1.66f, 1.46f, .48f, 3.3f, .27f, .58f, 1.35f, .50f, 2.1f, .94f, .70f),
            Archetype.PullCord => new(5.5f, 1.79f, 3.9f, .64f, 3.5f, .27f, .72f, 1.38f, .48f, 2.5f, .97f, 1.24f),
            _ => new(1.7f, 1.74f, 1.08f, .47f, 2.9f, .21f, .48f, .84f, .38f, .99f, .72f, .68f)
        };

        private Color SecondMinorInk => archetype switch
        {
            Archetype.ButtonEye => new(.90f,.77f,.39f),
            Archetype.JackSpring => new(.86f,.55f,.81f),
            Archetype.TinSkate => new(.99f,.59f,.34f),
            Archetype.Viewfinder => new(.68f,.86f,1f),
            Archetype.SeamDoll or Archetype.SeamScrap => new(.83f,.66f,.49f),
            _ => new(.69f,.84f,.57f)
        };

        private float SecondMinorPace => cordBoostUntil > 0f && CurrentState == State.Chase &&
            cordBoostUntil > Time.time ? 1.12f : 1f;

        private void InitializeSecondMinorArt()
        {
            string modelId = archetype == Archetype.SeamScrap ? nameof(Archetype.SeamDoll) : archetype.ToString();
            var model = Resources.Load<GameObject>(SecondMinorRoot + "Art/" + modelId);
            if (model != null && visual != null)
            {
                toyModel = Instantiate(model, visual).transform;
                toyModel.name = modelId + " • model";
                toyModel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (archetype == Archetype.SeamScrap) toyModel.localScale *= .61f;
                toyScale = toyModel.localScale;
                Transform[] nodes = toyModel.GetComponentsInChildren<Transform>(true);
                var linked = new HashSet<Transform>();
                void Link(string driver, params string[] pieces)
                {
                    Transform parent = Array.Find(nodes, node => node.name == driver);
                    if (parent == null) return;
                    foreach (var node in nodes)
                    {
                        if (node == parent || node.IsChildOf(parent)) continue;
                        foreach (string part in pieces)
                        {
                            if (!node.name.StartsWith(part, StringComparison.Ordinal)) continue;
                            node.SetParent(parent, true);
                            linked.Add(node);
                            break;
                        }
                    }
                }
                if (archetype is Archetype.JackSpring or Archetype.SeamDoll or Archetype.SeamScrap)
                    Link("Head", "CapProng", "DarkEye", "Grin", "UnevenDollSmile", "LooseYarn", "Button", "Jester", "BraidTail");
                if (archetype == Archetype.ButtonEye)
                {
                    Link("Eye", "EyeSocket", "EyeThread");
                }
                else if (archetype == Archetype.JackSpring)
                    Link("BrokenLid", "LidBentMetal", "RippedLidCord", "LidLining");
                else if (archetype == Archetype.Viewfinder)
                    Link("Lens", "LensGlass", "LensRecoilCollar");
                else if (archetype == Archetype.PullCord)
                {
                    Link("Jaw", "JawRim");
                    Link("Cord", "PullRing");
                    Link("Eye", "EyeGlass");
                    Link("EyeSmaller", "EyeSmallerGlass");
                }
                var found = new List<ToyPart>();
                foreach (var node in nodes)
                    if (node != toyModel && !linked.Contains(node) &&
                        TryToyJoint(node.name, out var joint, out int side, out int phase))
                        found.Add(new ToyPart(node, joint, side, phase, toyModel));
                toyParts = found.ToArray();
                if (archetype == Archetype.JackSpring)
                {
                    Transform coil = Array.Find(nodes, n => n.name == "Spring");
                    Transform head = Array.Find(nodes, n => n.name == "Head");
                    if (coil != null && head != null)
                        jackCoilLength = Mathf.Max(.02f, toyModel.InverseTransformPoint(head.position).y -
                            toyModel.InverseTransformPoint(coil.position).y);
                }
                if (archetype == Archetype.Viewfinder)
                {
                    viewfinderOptics = toyModel.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if (viewfinderOptics != null)
                    {
                        viewfinderFocus = SeamMorph.Find(viewfinderOptics.sharedMesh, "Focus");
                        viewfinderRecoil = SeamMorph.Find(viewfinderOptics.sharedMesh, "Recoil");
                        var bounds = viewfinderOptics.localBounds;
                        bounds.Expand(.12f);
                        viewfinderOptics.localBounds = bounds;
                    }
                }
                if (archetype is Archetype.SeamDoll or Archetype.SeamScrap)
                {
                    var halves = toyModel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    seamMorphs = Array.ConvertAll(halves, part => new SeamMorph(part));
                }
            }

            AudioClip Cue(string eventId) => Resources.Load<AudioClip>(SecondMinorRoot + "Foley/" + modelId + "-" + eventId);
            sound.spawn = Cue("spawn");
            sound.tell = Cue("tell");
            sound.strike = Cue("attack");
            sound.hurt = Cue("hurt");
            sound.death = Cue("death");
            // Prefer a separately rendered movement clip; do not loop an attack when absent.
            sound.movement = Cue("move");
        }

        internal void DistinguishSeamScrap(int slot)
        {
            if (archetype != Archetype.SeamScrap || toyModel == null) return;
            bool left = (slot & 1) == 0;
            // Cut the shared authored rag into complementary silhouettes rather than
            // duplicating the intact parent. Keep the common hitbox small and unchanged.
            foreach (var node in toyModel.GetComponentsInChildren<Transform>(true))
            {
                string name = node.name;
                if (name.StartsWith("Thread", StringComparison.Ordinal) ||
                    left && (name == "ApronRight" || name.StartsWith("BodyRight", StringComparison.Ordinal) || name == "Arm1" || name == "Leg1" ||
                        name.StartsWith("ShoulderPatch", StringComparison.Ordinal) || name.StartsWith("PatchThread", StringComparison.Ordinal)) ||
                    !left && (name == "ApronLeft" || name.StartsWith("BodyLeft", StringComparison.Ordinal) || name == "Arm-1" || name == "Leg-1" ||
                        name.StartsWith("LooseHemThread", StringComparison.Ordinal)))
                    node.gameObject.SetActive(false);
            }
            seamScrapVisualCenter = (left ? .085f : -.085f) * toyScale.x;
            secondMinorStep = left ? .52f : 2.71f;
        }

        private static bool TryToyJoint(string raw, out ToyJoint joint, out int side, out int phase)
        {
            string n = raw.ToLowerInvariant();
            side = n.Contains("right") || n.StartsWith("legr") || n is "arm1" or "leg1" ? -1 : 1;
            phase = n.Length > 0 && char.IsDigit(n[n.Length - 1]) ? n[n.Length - 1] - '0' : 0;
            if (n.StartsWith("leg") || n.StartsWith("arm")) joint = ToyJoint.Leg;
            else if (n.StartsWith("brokenlid")) joint = ToyJoint.Lid;
            else if (n.StartsWith("spring")) joint = ToyJoint.Spring;
            else if (n.StartsWith("head")) joint = ToyJoint.Head;
            else if (n.StartsWith("eye") || n.StartsWith("pupil")) joint = ToyJoint.Eye;
            else if (n.StartsWith("wheel")) joint = ToyJoint.Wheel;
            else if (n.StartsWith("lens")) joint = ToyJoint.Lens;
            else if (n.StartsWith("slidelever") || n.StartsWith("shutter")) joint = ToyJoint.Lever;
            else if (n.StartsWith("bodyleft") || n.StartsWith("halfleft")) joint = ToyJoint.LeftSeam;
            else if (n.StartsWith("bodyright") || n.StartsWith("halfright")) joint = ToyJoint.RightSeam;
            else if (n.StartsWith("cord")) joint = ToyJoint.Cord;
            else if (n.StartsWith("pullring")) joint = ToyJoint.Ring;
            else if (n.StartsWith("jaw")) joint = ToyJoint.Jaw;
            else { joint = default; return false; }
            return true;
        }

        private static float ToyEase(float begin, float end, float at)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(begin, end, at));

        private void PoseSecondMinor(float dt, float speed)
        {
            // The common rupture owns the lethal hit. Never pose a fallen/doubled-over toy first.
            if (toyModel == null || IsDefeated || CurrentState == State.Death) return;

            bool attacking = CurrentState == State.Attack, recovering = CurrentState == State.Recovery;
            bool walking = CurrentState is State.Chase or State.Reposition;
            float age = Mathf.Max(0f, stateAge);
            float attack = attacking ? Mathf.Clamp01(age / Mathf.Max(.001f, profile.attack)) : 0f;
            float hit = CurrentState == State.Hurt ? Mathf.Exp(-age * 20f) : 0f;
            float pace = archetype switch
            {
                Archetype.ButtonEye => 11.6f, Archetype.TinSkate => 9.9f, // ~10 cm wheel radius
                Archetype.JackSpring => 6.1f, Archetype.Viewfinder => 5.7f,
                Archetype.SeamScrap => 10.4f, Archetype.PullCord => 5.5f, _ => 6.6f
            };
            // Phase follows covered distance, not time spent pushing against furniture.
            secondMinorStep = Mathf.Repeat(secondMinorStep + Mathf.Max(0f, dt) * speed * pace, 2f * Mathf.PI);
            toyIdleClock = Mathf.Repeat(toyIdleClock + Mathf.Max(0f, dt) * 2.45f, 2f * Mathf.PI);
            float gaitTarget = walking || recovering || archetype == Archetype.TinSkate
                ? Mathf.Clamp01(speed / Mathf.Max(.1f, profile.move)) : 0f;
            toyStride = Mathf.Lerp(toyStride, gaitTarget, 1f - Mathf.Exp(-16f * dt));
            float step = Mathf.Sin(secondMinorStep);
            float idle = Mathf.Sin(toyIdleClock + spawnOffset * 5.3f);

            // Room attacks often skip Telegraph. Show a modest preparatory posture as a toy
            // gets ready in reach, without predicting a hit or delaying the actual simulation.
            float attention = 0f;
            if (CurrentState == State.Telegraph)
                attention = ToyEase(0f, 1f, age / Mathf.Max(.001f, warningTime));
            else if (continuousCombat && walking && EntryAttackReady && player != null)
            {
                float distance = Flatten(player.position - transform.position).magnitude;
                attention = .78f * (1f - ToyEase(profile.reach * .94f, profile.reach + .38f, distance)) *
                    (1f - ToyEase(.015f, .29f, attackDelay));
            }
            toyAttention = Mathf.Lerp(toyAttention, attention, 1f - Mathf.Exp(-(attacking ? 30f : 17f) * dt));
            float load = toyAttention;
            float drive = attacking ? ToyEase(0f, .34f, attack) * (1f - ToyEase(.56f, 1f, attack)) : 0f;
            float settle = recovering ? (1f - ToyEase(0f, .16f, age)) : 0f;
            float snap = attacking ? 1f - ToyEase(0f, .73f, attack) : 0f;
            float ring = recovering ? Mathf.Sin(age * 36f) * Mathf.Exp(-age * 18f) : 0f;
            float air = attacking ? Mathf.Sin(Mathf.PI * attack) : 0f;
            float landing = attacking ? ToyEase(.73f, 1f, attack) : settle;
            float weight = toyStride;
            float heft = step * weight;
            float scuff = Mathf.Max(0f, step) * weight;
            float coil = 0f, draw = 0f;
            Vector3 offset = new(seamScrapVisualCenter, 0f, 0f), tilt = Vector3.zero, shape = Vector3.one;

            switch (archetype)
            {
                case Archetype.ButtonEye:
                    // Low, wide tripod scuttle; its glass eye stays forward as feet take turns.
                    offset.x += .014f * heft;
                    tilt = new(-5f * load + 6f * drive, 2.8f * heft, 2.1f * heft);
                    break;
                case Archetype.JackSpring:
                    // The BASE is rigid and the jump is already driven by MoveFly. The coil
                    // compresses in the box, stretches in air, then rings on the *landing*.
                    coil = -.33f * load + .24f * air - .25f * landing + .15f * ring + .036f * heft;
                    tilt = new(-4.2f * load + 6f * air, 0f, 2.3f * heft);
                    break;
                case Archetype.TinSkate:
                    // The missing wheel makes the nose tick once per rotation; the shell never bounces like a foot.
                    tilt = new(-4.5f * load + 6.2f * drive, 0f, -2.0f * weight + 1.4f * heft);
                    break;
                case Archetype.Viewfinder:
                    // An uneven tripod steps from side to side and the glass snaps backwards on the shot frame.
                    offset.y += .011f * Mathf.Abs(heft);
                    offset.z -= .041f * snap;
                    tilt = new(-6.5f * snap + 2.4f * load, 2.4f * heft, 4.1f * heft);
                    if (viewfinderOptics != null)
                    {
                        // The housing takes the impulse on release. The lens travels to its
                        // physical stop over the following frames, then springs back past rest.
                        float glass = attacking ? ToyEase(0f, .16f, attack) * (1f - ToyEase(.24f, .78f, attack)) : 0f;
                        float focus = recovering ? .38f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .26f)) :
                            attacking ? 0f : load;
                        if (viewfinderFocus >= 0)
                            viewfinderOptics.SetBlendShapeWeight(viewfinderFocus, focus * 100f);
                        if (viewfinderRecoil >= 0)
                            viewfinderOptics.SetBlendShapeWeight(viewfinderRecoil, Mathf.Clamp01(glass + .23f * hit) * 100f);
                    }
                    break;
                case Archetype.SeamDoll:
                    // One heavy stuffed half catches the other; do not pull the seam apart on a live doll.
                    offset.x += .027f * heft;
                    offset.y += .016f * scuff;
                    tilt = new(-6f * load + 9f * drive, -4f * heft, 5.2f * heft);
                    shape.y -= .044f * load;
                    break;
                case Archetype.SeamScrap:
                    // Each survivor hitches on its outer side, not a scaled-down two-foot walk.
                    float handed = seamScrapVisualCenter < 0f ? -1f : 1f;
                    float hop = Mathf.Max(0f, handed * step) * weight;
                    offset.x += handed * .015f * hop;
                    offset.y += .033f * hop;
                    tilt = new(-5f * load + 7f * drive, handed * 3f * hop, handed * (6f * hop - 4f * load));
                    break;
                case Archetype.PullCord:
                    // The bell drags on its stumps. Wind the ring out, then let it snap/slacken,
                    // including the stationary support cast which does not move towards Adam.
                    draw = .84f * load + (attacking ? .29f * Mathf.Sin(attack * Mathf.PI * 3f) *
                        Mathf.Exp(-attack * 3f) - .38f * snap : 0f);
                    tilt = new(-4f * load + 4f * snap, -3f * heft, 5.5f * heft);
                    break;
            }
            tilt.x -= hit * 7f;
            toyModel.localPosition = offset;
            toyModel.localRotation = Quaternion.Euler(tilt);
            toyModel.localScale = Vector3.Scale(toyScale, shape);

            bool cloth = archetype is Archetype.SeamDoll or Archetype.SeamScrap;
            if (cloth)
            {
                foreach (var half in seamMorphs)
                    half.Pose(secondMinorStep, weight, .72f * load + .63f * drive + .4f * hit);
            }
            foreach (var part in toyParts)
            {
                if (part.Node == null) continue;
                Vector3 shift = Vector3.zero, angles = Vector3.zero, stretch = Vector3.one;
                switch (part.Joint)
                {
                    case ToyJoint.Leg:
                        // Front and rear on one side share a stance with the opposite middle leg.
                        float sign = part.Side * ((part.Phase & 1) == 0 ? 1f : -1f);
                        float cycle = sign * step;
                        shift.y = Mathf.Max(0f, cycle) * .043f * weight;
                        angles.y = part.Side * sign * Mathf.Cos(secondMinorStep) * 16f * weight;
                        angles.z = part.Side * (Mathf.Max(0f, cycle) * 6f * weight - 6f * load + 6f * drive);
                        break;
                    case ToyJoint.Lid:
                        angles.x = -12f * load - 33f * air + 14f * landing - 9f * ring;
                        break;
                    case ToyJoint.Spring: stretch.y += coil; break;
                    case ToyJoint.Head:
                        shift.y = coil * jackCoilLength;
                        angles = new(8f * load - 7f * air + 6f * ring, idle * 3f, 5f * heft + hit * 9f);
                        break;
                    case ToyJoint.Eye:
                        angles.y = (1f - load) * (3.4f * idle + 2.5f * heft);
                        angles.x = -4f * load + hit * 8f;
                        break;
                    case ToyJoint.Wheel:
                        angles.x = part.AxleSign * secondMinorStep * Mathf.Rad2Deg;
                        break;
                    case ToyJoint.Lens: shift.z = .034f * load - .058f * snap; break;
                    case ToyJoint.Lever: angles.x = load * 31f - snap * 27f; break;
                    case ToyJoint.LeftSeam:
                    case ToyJoint.RightSeam:
                        // The cut halves only meet at the parent's centre. Keep their intact seam
                        // closed: use paired authored deformations rather than rotating rigid halves apart.
                        continue;
                    case ToyJoint.Cord:
                    case ToyJoint.Ring:
                        angles = new(8f * heft - 14f * draw, -19f * draw, 17f * draw + 3f * idle);
                        break;
                    case ToyJoint.Jaw: angles.x = -7f * load + 18f * snap + 3f * scuff; break;
                }
                part.Pose(shift, angles, stretch);
            }
        }

        // A single visible strike at the same moment as the swept melee test;
        // the skate instead sheds enamel and grit only along actual travelled path.
        private void DrawSecondMinorContact(Vector3 start)
        {
            if (projectiles?.Effects == null) return;
            if (archetype == Archetype.TinSkate)
            {
                Vector3 travelled = Flatten(transform.position-secondMinorWakeOrigin);
                float length = travelled.magnitude;
                if (length < .25f && timeLeft > 0f) return;
                if (length > .035f)
                    projectiles.Effects.PlayChildhoodII(EnemyAttackFx.IITinSkateWake,gameObject,
                        secondMinorWakeOrigin+Vector3.up*.035f,travelled,profile.impactRadius,length);
                secondMinorWakeOrigin=transform.position;
                return;
            }
            if (secondMinorContactFx || archetype == Archetype.JackSpring || archetype == Archetype.Viewfinder)
                return;
            secondMinorContactFx=true;
            var kind = archetype switch
            {
                Archetype.ButtonEye => EnemyAttackFx.IIButtonBite,
                Archetype.SeamDoll or Archetype.SeamScrap => EnemyAttackFx.IISeamTear,
                _ => EnemyAttackFx.IICordSnap
            };
            float span=body.Clearance(start,lockedAim,profile.impactRadius,.12f);
            if (span > .08f)
                projectiles.Effects.PlayChildhoodII(kind,gameObject,
                    transform.position+Vector3.up*.22f,lockedAim,profile.impactRadius,span);
        }

        private Stage02Enemy FindPullSignalTarget()
        {
            if (crowdPeers == null) return null;
            Stage02Enemy best = null;
            float nearest = 3.1f * 3.1f;
            foreach (var other in crowdPeers)
            {
                if (other == null || other == this || !other.activated || !other.isActiveAndEnabled ||
                    other.IsDefeated || !other.IsSecondFloorMinor || other.archetype == Archetype.PullCord ||
                    other.CombatBackline || other.CurrentState != State.Chase || other.cordBoostUntil > Time.time)
                    continue;
                Vector3 gap = Flatten(other.transform.position - transform.position);
                float sq = gap.sqrMagnitude;
                if (sq < .01f || sq > nearest || !body.Sight(transform.position, gap.normalized, Mathf.Sqrt(sq)))
                    continue;
                best = other; nearest = sq;
            }
            return best;
        }

        private void ReleasePullSignal()
        {
            if (pullTarget == null || !pullTarget.activated || !pullTarget.isActiveAndEnabled ||
                pullTarget.IsDefeated || pullTarget.CurrentState != State.Chase || !HostileActionsReady)
                return;
            Vector3 gap = Flatten(pullTarget.transform.position - transform.position);
            if (gap.sqrMagnitude > 3.1f * 3.1f || !body.Sight(transform.position, gap.normalized, gap.magnitude))
                return;
            pullTarget.cordBoostUntil = Time.time + .94f;
            projectiles?.Effects?.PlayChildhoodII(EnemyAttackFx.IICordSignal,gameObject,
                transform.position + Vector3.up*.34f,gap,.40f,gap.magnitude);
            projectiles?.Effects?.PlayChildhoodII(EnemyAttackFx.IICordResponse,pullTarget.gameObject,
                pullTarget.transform.position + Vector3.up*.27f,gap,.34f,0f);
        }
    }
}
