using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        [SerializeField] private Mesh strikeMesh;
        [SerializeField] private Material strikeMaterial;
        private Mesh dutyCompass;
        private bool SolidStrikes => strikeMesh && strikeMaterial && (!roomRoleEnabled || archetype is Archetype.Whisper or Archetype.Watcher);
        private StrikeView strike;
        private Vector3 releasePoint;
        private float releaseAge;
        private float followThrough = 1f;
        private Transform jaw, leftFist, rightFist;
        private Transform strikeAnchor, secondAnchor;

        // Bind only the visual assets on the live school instance, after Awake has
        // configured the original rig and profile. Dormant waves use the same path.
        internal void UseSchoolAttackArt()
        {
            strikeMesh = Resources.Load<Mesh>($"ChildhoodStrikes/{archetype}");
            strikeMaterial = Resources.Load<Material>("ChildhoodStrikes/Surface");
            if (!SolidStrikes) return;
            if (archetype == Archetype.Whisper)
            {
                var rulers = Resources.Load<Mesh>("SchoolI/Enemies/DutyRulers");
                var compass = Resources.Load<Mesh>("SchoolI/Enemies/DutyCompass");
                if (rulers && compass)
                {
                    strikeMesh = rulers;
                    dutyCompass = compass;
                }
            }
            BindStrikeJoints();
            BindVariantMesh();
            shotMesh = archetype switch
            {
                Archetype.Mockery => Resources.Load<Mesh>("SchoolI/Enemies/SchoolSmile"),
                Archetype.Watcher => Resources.Load<Mesh>("SchoolI/Enemies/SchoolEye"),
                Archetype.Spitter => Resources.Load<Mesh>("ChildhoodStrikes/Spittle"),
                _ => shotMesh
            };
            if (shotMesh) shotMaterial = strikeMaterial;
        }

        private void BindStrikeJoints()
        {
            if (!strikeMesh || !visual || archetype is not (Archetype.Tantrum or Archetype.Whisper or
                Archetype.Fly or Archetype.Mite or Archetype.Splitter or Archetype.SplitterWhelp)) return;
            foreach (Transform joint in visual.GetComponentsInChildren<Transform>(true))
            {
                if (archetype == Archetype.Whisper && joint.name == "Head") jaw = joint;
                if (archetype == Archetype.Fly && joint.name == "Head") strikeAnchor = joint;
                if (joint.name is "JawL" or "BudL") strikeAnchor = joint;
                if (joint.name is "JawR" or "BudR") secondAnchor = joint;
                if (joint.name == "FistL") leftFist = joint;
                if (joint.name == "FistR") rightFist = joint;
            }
        }

        private float AttackPhase => Mathf.Clamp01(stateAge / Mathf.Max(.01f, stateAge + timeLeft));

        // A capsule can stop a lunge on its very first frame. Carry only the
        // visible swing into recovery, never a second collision or hit.
        private float EndOfSwingPhase => SolidStrikes && CurrentState == State.Attack &&
            !Ranged && !MinorShot && !MinorLeap && archetype != Archetype.Toy ? AttackPhase : 1f;

        private bool landedStrike, releasedShot;
        private Mesh variantMesh;

        private void ReleaseShot(Vector3 origin)
        {
            releasePoint = origin;
            releaseAge = stateAge;
            releasedShot = true;
        }

        private void LandStrike()
        {
            landedStrike = true;
            releasePoint = transform.position;
        }

        private void DrawPhysicalStrike()
        {
            Mesh mesh = strikeMesh;
            Vector3 point = transform.position;
            float radius = profile.impactRadius;
            Color tint = IsMinorEnemy ? MinorInk : windupTint;
            float t;
            if (CurrentState == State.Death && variant == EnemyVariant.Unstable)
            {
                // Swell the fragments on the body before the damaging rupture.
                t = Mathf.Clamp01((stateAge - CorpseWarning) / CorpseBurstLength);
                radius = CorpseRange;
                if (!deathBurstSpent)
                {
                    point.y += .18f;
                    radius *= Mathf.SmoothStep(0f, .86f, stateAge / CorpseWarning);
                }
                else
                    point.y += .18f * (1f - Mathf.SmoothStep(0f, 1f, t/.19f));
                tint = AmberInk;
                mesh = variantMesh;
            }
            else if (CurrentState == State.Death && SelfDetonated)
            {
                t = stateAge / .50f;
                radius = PopperRadius;
            }
            else if (CurrentState == State.Frenzy)
            {
                t = stateAge / .94f;
                point.y += .81f;
                radius = .75f;
            }
            else if (CurrentState == State.Recovery && landedStrike)
            {
                t = archetype == Archetype.Toy ? stateAge / .48f : .286f + .714f * stateAge / .31f;
                point = releasePoint;
            }
            else if (CurrentState == State.Attack && archetype is Archetype.Watcher or Archetype.Mockery or Archetype.Spitter)
            {
                t = (stateAge - releaseAge) / .24f;
                point = releasePoint;
                radius = archetype == Archetype.Spitter ? .30f : .43f;
                if (!releasedShot) t = 1f;
            }
            else if ((CurrentState == State.Attack && archetype is not (Archetype.Toy or Archetype.Popper)) ||
                     (CurrentState == State.Recovery && followThrough < 1f))
            {
                t = CurrentState == State.Attack ? AttackPhase :
                    followThrough + stateAge / Mathf.Min(.34f, profile.attack);
                // BeginAttack increments once, before the first frame of the swing.
                // Keep the same tool for the follow-through after an early collision.
                if (dutyCompass && (attackCount & 1) == 0) mesh = dutyCompass;
                if (archetype == Archetype.Tick)
                {
                    // Barbs extend during descent, then stay planted when the body recovers.
                    if (t < .56f) { strike?.Hide(); return; }
                    radius *= Mathf.SmoothStep(0f, 1f, (t-.56f)/.22f);
                    t = (t-.56f)*.65f;
                }
                else point.y += archetype switch
                {
                    Archetype.Whisper => .81f,
                    Archetype.Tantrum => .58f,
                    Archetype.Fly => .68f,
                    Archetype.Splitter => .32f,
                    _ => .17f
                };
            }
            else
            {
                strike?.Hide();
                return;
            }

            if (t >= 1f || !mesh) { strike?.Hide(); return; }
            float extend = Mathf.SmoothStep(.32f, 1f, t / .22f);
            if (IsMinorEnemy && !IsSecondFloorMinor && CurrentState != State.Death)
            {
                // Grow out of the skin. A spit is already in flight on the first frame.
                extend = archetype == Archetype.Spitter ? 1f : Mathf.SmoothStep(0f, 1f, t / .30f);
            }
            if (CurrentState == State.Death && variant == EnemyVariant.Unstable)
                extend = Mathf.SmoothStep(.86f, 1f, t / .12f);
            if (archetype == Archetype.Tick && CurrentState == State.Attack) extend = 1f;
            radius *= extend * Mathf.SmoothStep(0f, 1f, (1f-t) / .27f);
            strike ??= new StrikeView(transform, strikeMaterial);
            if (jaw && CurrentState != State.Death)
                point = jaw.position - Vector3.up * .055f;
            // Follow the skin vertically and across the lane, but keep the authored
            // forward reach and committed aim even while the head pitches down.
            if (strikeAnchor && IsMinorEnemy && CurrentState != State.Death)
            {
                var socket = secondAnchor ? (strikeAnchor.position + secondAnchor.position)*.5f : strikeAnchor.position;
                point += Vector3.ProjectOnPlane(socket - point, lockedAim);
                if (archetype == Archetype.Splitter && secondAnchor)
                    strike.PinBuds(strikeAnchor.position, secondAnchor.position, lockedAim, profile.impactRadius);
            }
            if (leftFist && rightFist && CurrentState != State.Death)
                strike.PinFists(leftFist.position, rightFist.position);
            strike.Draw(mesh, point, lockedAim, radius, tint, t);
        }

        // Reused for every swing or spill. The gameplay clock drives all joint motion.
        private sealed class StrikeView
        {
            private static readonly int BudOffset = Shader.PropertyToID("_BudOffset");
            private static readonly int LeftHand = Shader.PropertyToID("_LeftHand");
            private static readonly int RightHand = Shader.PropertyToID("_RightHand");
            private static readonly int Flight = Shader.PropertyToID("_Flight");
            private static readonly int Danger = Shader.PropertyToID("_Danger");
            private static readonly int Glint = Shader.PropertyToID("_Glint");
            private readonly MeshFilter filter;
            private readonly MeshRenderer surface;
            private readonly MaterialPropertyBlock pose = new();

            internal StrikeView(Transform owner, Material material)
            {
                var socket = new GameObject("Physical strike", typeof(MeshFilter), typeof(MeshRenderer));
                socket.transform.SetParent(owner, false);
                filter = socket.GetComponent<MeshFilter>();
                surface = socket.GetComponent<MeshRenderer>();
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.receiveShadows = false;
                surface.sharedMaterial = material;
            }

            internal void PinBuds(Vector3 first, Vector3 second, Vector3 aim, float radius)
            {
                // Both roots share a midpoint. Express the half-span in units of
                // the full contact radius, so each fang shrinks back inside its head.
                Vector3 side = Vector3.Cross(Vector3.up, aim);
                Vector3 half = (second - first) * (.5f / radius);
                float x = Vector3.Dot(side, half);
                pose.SetVector(BudOffset, new Vector4(x, half.y, Vector3.Dot(aim, half), 1f));
            }

            internal void PinFists(Vector3 a, Vector3 b)
            {
                pose.SetVector(LeftHand, new Vector4(a.x, a.y, a.z, 1));
                pose.SetVector(RightHand, new Vector4(b.x, b.y, b.z, 1));
            }

            internal void Draw(Mesh mesh, Vector3 at, Vector3 aim, float size, Color tint, float clock)
            {
                if (filter.sharedMesh != mesh)
                {
                    filter.sharedMesh = mesh;
                    surface.localBounds = new Bounds(Vector3.zero, Vector3.one * 4f);
                }
                Quaternion facing = aim.sqrMagnitude > .0001f ? Quaternion.LookRotation(aim) : Quaternion.identity;
                surface.transform.SetPositionAndRotation(at, facing);
                surface.transform.localScale = Vector3.one * Mathf.Max(.001f, size);
                Color light = CombatVisuals.Hazard(tint);
                light.a = CombatVisuals.DangerEdge;
                pose.SetVector(Glint, light);
                light.a = CombatVisuals.PaletteActive ? 1f : 0f;
                pose.SetVector(Danger, light);
                pose.SetVector(Flight, new Vector4(clock, -1, CombatVisuals.Flash(.35f), CombatVisuals.Density));
                surface.SetPropertyBlock(pose);
                surface.enabled = true;
            }

            internal void Hide()
            {
                if (surface) surface.enabled = false;
            }
        }
    }
}
