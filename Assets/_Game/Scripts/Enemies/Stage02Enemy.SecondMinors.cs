using System;
using System.Collections.Generic;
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
        private float cordBoostUntil, cordCueUntil, secondMinorStep;
        private EnemyVariantCue cordCue;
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

            internal ToyPart(Transform node, ToyJoint joint, int side, int phase)
            {
                Node = node; Joint = joint; Side = side; Phase = phase;
                Local = node.localPosition; Scale = node.localScale; Rest = node.localRotation;
                var mesh = node.GetComponent<MeshFilter>();
                bool authoredHinge = joint is ToyJoint.Leg or ToyJoint.Lid or ToyJoint.Spring or ToyJoint.Jaw or ToyJoint.Cord;
                Pivot = !authoredHinge && mesh != null && mesh.sharedMesh != null
                    ? mesh.sharedMesh.bounds.center : Vector3.zero;
            }

            internal void Pose(Vector3 shift, Vector3 angles, Vector3 stretch)
            {
                Quaternion turn = Rest * Quaternion.Euler(angles);
                Vector3 size = Vector3.Scale(Scale, stretch);
                Node.localRotation = turn;
                Node.localScale = size;
                // Keep the mesh center planted even if the importer baked its object pivot.
                Node.localPosition = Local + shift + Rest * Vector3.Scale(Scale, Pivot) - turn * Vector3.Scale(size, Pivot);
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
                        found.Add(new ToyPart(node, joint, side, phase));
                toyParts = found.ToArray();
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

        private void PoseSecondMinor(float dt, float speed)
        {
            if (cordCue != null)
            {
                if (cordCueUntil > Time.time && !IsDefeated)
                    cordCue.Circle(transform.position, .33f, new Color(.69f,.84f,.57f,.55f),
                        1f - (cordCueUntil - Time.time) / .30f, false, true);
                else cordCue.Hide();
            }
            if (toyModel == null) return;
            secondMinorStep = Mathf.Repeat(secondMinorStep + dt * Mathf.Min(12f, speed * 7f), 12f * Mathf.PI);
            float tell = CurrentState == State.Telegraph ? Mathf.Clamp01(stateAge / warningTime) : 0f;
            float attack = CurrentState == State.Attack ? Mathf.Clamp01(stateAge / profile.attack) : 0f;
            float recoil = CurrentState == State.Hurt ? Mathf.Exp(-stateAge * 14f) : 0f;
            float fall = CurrentState == State.Death ? Mathf.SmoothStep(0f, 1f, stateAge / DeathTime) : 0f;
            float gait = Mathf.Clamp01(speed * .72f);
            float kick = CurrentState == State.Attack ? 1f - attack : 0f;
            if (continuousCombat && CurrentState == State.Attack)
            {
                // Reach full extension during the first part of the movement, then settle.
                kick = Mathf.SmoothStep(0f, 1f, attack / .23f) *
                       Mathf.SmoothStep(1f, 0f, (attack - .23f) / .77f);
            }
            float breath = (Mathf.Sin(stateAge * 4f + spawnOffset * 7f) * .007f + .007f) * (1f - gait);
            toyModel.localPosition = Vector3.right * seamScrapVisualCenter +
                Vector3.up * (breath + Mathf.Abs(Mathf.Sin(secondMinorStep)) * .036f * gait);
            float roll = archetype is Archetype.TinSkate or Archetype.Viewfinder ? 18f : 56f;
            toyModel.localRotation = Quaternion.Euler(-tell * 5f + recoil * 12f, 0f,
                Mathf.Sin(secondMinorStep) * 2.6f * gait + fall * roll * orbitDirection);
            toyModel.localScale = Vector3.Scale(toyScale, new Vector3(1f + .12f * tell - .12f * fall,
                1f - .17f * tell - .44f * fall, 1f + .07f * tell - .13f * fall));

            if (viewfinderOptics != null)
            {
                float focus = continuousCombat && CurrentState == State.Recovery
                    ? .42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(stateAge / .29f)) : tell;
                if (viewfinderFocus >= 0)
                    viewfinderOptics.SetBlendShapeWeight(viewfinderFocus, Mathf.SmoothStep(0f, 100f, focus));
                if (viewfinderRecoil >= 0)
                    viewfinderOptics.SetBlendShapeWeight(viewfinderRecoil, Mathf.Clamp01(kick + recoil * .32f) * 100f);
            }

            foreach (var half in seamMorphs)
                half.Pose(secondMinorStep, gait * (1f - fall),
                    tell * .8f + (continuousCombat ? kick * .55f : 0f) + recoil * .54f + fall);

            foreach (var part in toyParts)
            {
                if (part.Node == null) continue;
                float step = Mathf.Sin(secondMinorStep + part.Side * 1.65f + part.Phase * 2.1f);
                Vector3 shift = Vector3.zero, euler = Vector3.zero, stretch = Vector3.one;
                switch (part.Joint)
                {
                    case ToyJoint.Leg:
                        shift.y = Mathf.Max(0f, step) * .061f * gait;
                        euler.x = step * 23f * gait - tell * 12f + kick * 12f;
                        euler.z = part.Side * (fall * 31f - tell * 9f);
                        break;
                    case ToyJoint.Lid: euler.x = -tell * 24f - kick * 51f + fall * 21f; break;
                    case ToyJoint.Spring:
                        stretch.y = 1f - .16f * tell + .26f * kick - .26f * fall;
                        break;
                    case ToyJoint.Head:
                        shift.y = -.07f * tell + .13f * kick - .13f * fall;
                        euler.z = step * 7f * gait + recoil * 18f + fall * 31f;
                        break;
                    case ToyJoint.Eye:
                        shift.z = .033f * tell - .027f * kick;
                        shift.y = .029f * tell;
                        euler.z = recoil * 12f + fall * 28f;
                        break;
                    case ToyJoint.Wheel:
                        // The imported left axle points out of the opposite side.
                        float axleDirection = part.Node.name == "WheelRearL" ? -1f : 1f;
                        euler.x = axleDirection * (secondMinorStep * Mathf.Rad2Deg + tell * tell * 21f + fall * 74f);
                        break;
                    case ToyJoint.Lens:
                        shift.z = .04f * tell - .11f * kick;
                        euler.z = tell * 24f + recoil * 12f + fall * 33f;
                        break;
                    case ToyJoint.Lever: euler.x = tell * 37f - kick * 28f + fall * 44f; break;
                    case ToyJoint.LeftSeam:
                    case ToyJoint.RightSeam:
                        int side = part.Joint == ToyJoint.LeftSeam ? -1 : 1;
                        shift.x = side * (tell * .012f + fall * .155f);
                        euler.z = side * (-step * 5f * gait - fall * 28f);
                        break;
                    case ToyJoint.Cord:
                    case ToyJoint.Ring:
                        euler.x = tell * 29f - kick * 41f + step * 12f * gait;
                        shift.z = -tell * .09f + kick * .07f;
                        break;
                    case ToyJoint.Jaw: euler.x = tell * 19f + kick * 30f; break;
                }
                part.Pose(shift, euler, stretch);
            }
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
            pullTarget.cordCueUntil = Time.time + .30f;
            pullTarget.cordCue ??= pullTarget.VariantMark("Pull-string ally response");
        }
    }
}
