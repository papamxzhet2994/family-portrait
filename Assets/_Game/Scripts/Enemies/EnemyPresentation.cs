using FamilyPortrait.Combat;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    internal sealed class EnemyPresentation
    {
        private readonly struct Surface
        {
            public readonly Renderer Renderer;
            public readonly int Slot;
            public readonly Color Base;
            public readonly Color RestLight;

            public Surface(Renderer renderer, int slot, Material material)
            {
                Renderer = renderer;
                Slot = slot;
                Base = material.GetColor(BaseColor);
                RestLight = material.HasProperty(Emission) ? material.GetColor(Emission) : Color.clear;
            }
        }

        private const float HitDuration = .15f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private readonly Color windupTint;
        private float charge;
        private readonly bool articulated;
        private AnimationState timedClip;
        private float clipDuration, facingYaw, facingVelocity;
        private float contactStart, contactLength, recoverAt, recoveryDuration;
        private bool finishingSwing;
        private static readonly string[] Names = Enum.GetNames(typeof(Stage02Enemy.State));
        private static readonly int[] Hashes = Array.ConvertAll(Names, Animator.StringToHash);
        private static readonly int[] FullHashes = Array.ConvertAll(Names, name => Animator.StringToHash("Base Layer." + name));
        private readonly Transform root, visual, iris;
        private readonly Renderer[] originalBodyRenderers;
        private readonly Animator animator;
        private readonly Animation animation;
        private readonly Quaternion orientation;
        private readonly Vector3 position, scale, irisRest;
        private readonly List<Surface> surfaces = new();
        private readonly MaterialPropertyBlock block;
        private readonly Stage02Enemy.Archetype kind;
        private bool hasClip;
        private float hitLeft, bodyRoll, bodyPitch, stride, moveReference, deathDuration;
        private AnimationState locomotionClip, wingLoop;
        private float gaitPhase, gaitRate, wingPhase;
        private readonly bool hasToyPose;
        private bool MinorRig => articulated && kind is >= Stage02Enemy.Archetype.Mite and <= Stage02Enemy.Archetype.SplitterWhelp;
        private bool LungingMinor => MinorRig && kind is Stage02Enemy.Archetype.Mite or Stage02Enemy.Archetype.Fly
            or Stage02Enemy.Archetype.WindUp or Stage02Enemy.Archetype.Splitter or Stage02Enemy.Archetype.SplitterWhelp;
        private const float ImpactHold = .028f;
        private float hitColorLeft, nextHitFlash, holdUntil, nextPoseHold;
        private float poseLift, posePitch, poseYaw, poseRoll;

        public EnemyPresentation(Transform root, Transform visual, Animator animator, Animation legacy,
            float yaw, Stage02Enemy.Archetype kind, Color windupTint, bool articulated, bool hasToyPose = false)
        {
            this.windupTint = windupTint;
            this.articulated = articulated;
            this.hasToyPose = hasToyPose;
            facingYaw = root.eulerAngles.y;
            this.root = root;
            this.kind = kind;
            originalBodyRenderers = (visual != null ? visual : root).GetComponentsInChildren<Renderer>(true);
            if (visual == null || visual == root)
                return;
            block = new MaterialPropertyBlock();
            this.visual = visual;
            position = visual.localPosition;
            orientation = visual.localRotation * Quaternion.Euler(0f, yaw, 0f);
            scale = visual.localScale;
            this.animator = animator != null ? animator : visual.GetComponentInChildren<Animator>(true);
            if (this.animator != null)
                this.animator.applyRootMotion = false;
            animation = legacy != null ? legacy : visual.GetComponentInChildren<Animation>(true);
            SecondWaveActingAccent.Attach(animation, kind);
            if (MinorRig && kind == Stage02Enemy.Archetype.Fly && animation != null)
                BindWings();
            if (kind == Stage02Enemy.Archetype.Watcher)
            {
                foreach (Transform bone in visual.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name != "Iris")
                        continue;
                    iris = bone;
                    irisRest = iris.localPosition;
                    break;
                }
            }

            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material != null && material.HasProperty(BaseColor))
                        surfaces.Add(new Surface(renderer, i, material));
                }
            }
        }

        // A separate masked layer keeps the four authored wingbeats in phase
        // through a bank, a stationary hover, a hit or a change of gait.
        private void BindWings()
        {
            AnimationClip flight = animation.GetClip("Chase");
            var bones = animation.GetComponentsInChildren<Transform>(true);
            Transform left = Array.Find(bones, b => b.name == "WingL");
            Transform right = Array.Find(bones, b => b.name == "WingR");
            if (!flight || !left || !right) return;
            const string layer = "Hover";
            animation.AddClip(flight, layer);
            wingLoop = animation[layer];
            wingLoop.layer = 1;
            wingLoop.AddMixingTransform(left);
            wingLoop.AddMixingTransform(right);
            wingLoop.wrapMode = WrapMode.Loop;
            wingLoop.speed = 0f;
            wingLoop.weight = 1f;
            wingLoop.enabled = true;
        }

        // Only the original mesh/skinned body receives the reading hall's fill.
        // Do not tint damage cues, trails, projectiles, materials or physics.
        internal void AddBodyLightLayer(uint layer)
        {
            foreach (Renderer renderer in originalBodyRenderers)
                if (renderer != null && (renderer is MeshRenderer or SkinnedMeshRenderer))
                    renderer.renderingLayerMask |= layer;
        }

        internal void HideBody()
        {
            // Do not disable the enemy root: encounter accounting and the physical
            // Unstable/Popper strike are still live during the old death window.
            var renderers = visual != null ? visual.GetComponentsInChildren<Renderer>(true) : originalBodyRenderers;
            foreach (Renderer renderer in renderers)
                if (renderer != null && (renderer is MeshRenderer or SkinnedMeshRenderer))
                    renderer.forceRenderingOff = true;
            if (animator != null) animator.enabled = false;
            if (animation != null) animation.Stop();
        }

        internal Vector3 AimOrigin(Vector3 aim, Transform socket) => iris != null ? iris.position + aim * .106f
            : socket != null ? socket.position : root.position + Vector3.up * 1.07f + aim * .48f;

        internal void TrackEye(Vector3 direction)
        {
            if (iris == null)
                return;
            float lateral = Mathf.Clamp(Vector3.Dot(root.right, direction), -.7f, .7f);
            iris.localPosition = irisRest + iris.parent.InverseTransformVector(root.right * lateral * .082f);
        }

        // Seed the resting feet and wing phase once at activation, not on every state
        // change. Actors placed from the same seed keep their gait without marching in sync.
        internal void SetStartingPhase(float spawnPhase)
        {
            gaitPhase = Mathf.Repeat(spawnPhase, 1f);
            wingPhase = gaitPhase;
            // Room placement can turn a newly instantiated actor after Awake. Start
            // inertia from that orientation instead of swinging through the prefab yaw.
            if (kind is >= Stage02Enemy.Archetype.Puppet and <= Stage02Enemy.Archetype.Reflection)
            {
                facingYaw = root.eulerAngles.y;
                facingVelocity = 0f;
            }
        }

        internal void Enter(Stage02Enemy.State state, float duration, float moveSpeed, bool fitDuration = false)
        {
            moveReference = Mathf.Max(.2f, moveSpeed);
            // gaitPhase is the planted foot, retained across interruptions.
            float phase = gaitPhase;
            locomotionClip = null;
            gaitRate = 0f;
            recoverAt = 0f;
            finishingSwing = false;
            if (articulated && state == Stage02Enemy.State.Recovery && timedClip != null &&
                timedClip.name == "Attack" && timedClip.normalizedTime < .68f && duration > .20f &&
                (LungingMinor || kind is Stage02Enemy.Archetype.Whisper or Stage02Enemy.Archetype.Crawler or Stage02Enemy.Archetype.Tantrum))
            {
                // Blocking a dash stops the controller immediately. Finish the upper-body
                // action in the first part of the existing recovery, preserving the cooldown.
                finishingSwing = true;
                contactStart = Mathf.Clamp01(timedClip.normalizedTime);
                contactLength = Mathf.Min(LungingMinor ? .24f : .34f, clipDuration);
                recoverAt = Mathf.Min(duration * .52f, (.78f-contactStart) * contactLength);
                recoveryDuration = duration - recoverAt;
                return;
            }
            timedClip = null;
            // Do not carry frames of the locomotion hold into telegraphs, strikes or death.
            holdUntil = 0f;
            if (state == Stage02Enemy.State.Death)
                deathDuration = Mathf.Max(.1f, duration);
            hasClip = Play(state, duration, moveSpeed, phase, fitDuration);
        }

        private bool Play(Stage02Enemy.State state, float duration, float moveSpeed, float phase, bool fitDuration)
        {
            int index = (int)state;
            bool gait = state is Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition;
            float blend = gait || state is Stage02Enemy.State.Idle or Stage02Enemy.State.Recovery ? .105f : .065f;
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                int hash = animator.HasState(0, FullHashes[index]) ? FullHashes[index] : Hashes[index];
                if (!animator.HasState(0, hash))
                    return false;
                if (gait)
                    animator.CrossFade(hash, .11f, 0, phase);
                else
                    animator.CrossFadeInFixedTime(hash, blend, 0, 0f);
                return true;
            }

            AnimationState legacy = animation != null ? animation[Names[index]] : null;
            if (legacy == null)
                return false;
            bool loop = state is Stage02Enemy.State.Idle or Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition;
            if (gait)
                locomotionClip = legacy;
            legacy.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            legacy.speed = state switch
            {
                Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition => 0f, // sampled from actual travel in Pose
                // Shortened tells and enraged strikes still need to reach their final authored pose.
                _ when fitDuration && !loop && duration > .01f => legacy.length / duration,
                _ => duration > .01f ? Mathf.Clamp(legacy.length / duration, .45f, 1.65f) : 1f
            };
            if (articulated)
            {
                blend = state switch
                {
                    Stage02Enemy.State.Attack when MinorRig => kind == Stage02Enemy.Archetype.Spitter
                        ? .033f : Mathf.Min(.078f, duration * .21f),
                    Stage02Enemy.State.Recovery when MinorRig => kind == Stage02Enemy.Archetype.Tick ? .048f : .086f,
                    Stage02Enemy.State.Attack => Mathf.Min(.11f, duration * .29f),
                    Stage02Enemy.State.Hurt => .06f,
                    Stage02Enemy.State.Telegraph => .105f,
                    Stage02Enemy.State.Death => .085f,
                    _ => .16f
                };
                if (!loop && duration > .01f)
                {
                    timedClip = legacy;
                    clipDuration = duration;
                    timedClip.speed = 0f;
                }
            }
            animation.CrossFade(Names[index], blend);
            legacy.normalizedTime = gait ? phase : 0f;
            return true;
        }

        internal void Impact()
        {
            hitLeft = HitDuration;
            float now = Time.time;
            if (!articulated && locomotionClip != null && now >= nextPoseHold && gaitRate > .12f)
            {
                holdUntil = now + ImpactHold;
                nextPoseHold = now + .18f;
            }
            if (CombatVisuals.TryFlash(Time.time, ref nextHitFlash))
            {
                hitColorLeft = HitDuration;
                SetHitColor(1f);
            }
        }

        internal void Pose(Stage02Enemy.State state, float age, float attackTime, float dt,
            Vector3 movement = default, float warningTime = 0f, float side = 0f)
        {
            if (visual == null)
                return;
            // The simulation may slow independently of Unity's animation clock.
            if (finishingSwing && age >= recoverAt)
            {
                finishingSwing = false;
                timedClip = null;
                hasClip = Play(Stage02Enemy.State.Recovery, recoveryDuration, moveReference, 0f, true);
            }
            if (timedClip != null)
                timedClip.normalizedTime = finishingSwing
                    ? Mathf.Clamp01(contactStart + age / contactLength)
                    : Mathf.Clamp01((age - recoverAt) / clipDuration);
            if (wingLoop != null && dt > 0f)
            {
                bool dying = state == Stage02Enemy.State.Death;
                float frequency = dying ? 5f : state == Stage02Enemy.State.Attack ? 12f : 8.5f + 1.7f * stride;
                wingPhase = Mathf.Repeat(wingPhase + dt * frequency * .25f, 1f);
                wingLoop.normalizedTime = wingPhase;
                wingLoop.weight = dying ? 1f - Mathf.SmoothStep(0f, 1f, age / .14f) : 1f;
            }
            if (windupTint.a > 0f && dt > 0f)
                LightWindup(state, age, warningTime, dt);
            float lift = 0f, pitch = 0f, roll = 0f, yaw = 0f;
            bool walking = state is Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition or Stage02Enemy.State.Recovery;
            if (dt > 0f)
            {
                float smoothing = 1f - Mathf.Exp(-dt * 13f);
                float lateral = walking ? Vector3.Dot(movement, root.right) : 0f;
                float forward = walking ? Vector3.Dot(movement, root.forward) : 0f;
                // The long-legged rigs already shift weight in their planted clips.
                // Keep the extra steering tilt small enough for the outside feet.
                bool planted = MinorRig && kind != Stage02Enemy.Archetype.Fly;
                float rollLimit = planted ? 2f : kind == Stage02Enemy.Archetype.Crawler ? 4.5f : 12f;
                bodyRoll = Mathf.Lerp(bodyRoll, -Mathf.Clamp(lateral / moveReference, -1f, 1f) * rollLimit, smoothing);
                bodyPitch = Mathf.Lerp(bodyPitch, Mathf.Clamp(forward / moveReference, -.5f, 1f) *
                    (planted ? 1.3f : kind == Stage02Enemy.Archetype.Crawler ? 1.8f : 6f), smoothing);
                float walked = walking ? movement.magnitude / moveReference : 0f;
                stride = Mathf.Lerp(stride, Mathf.Min(walked, 1.65f), smoothing);
                if (locomotionClip != null)
                {
                    // movement is the post-collision displacement divided by the simulation
                    // step. Use that same step, not Animation's wall clock or the smoothed lean.
                    // This plants the feet immediately when blocked or under hostile slow time.
                    gaitRate = Time.time < holdUntil ? 0f : StrideRate(walked, moveReference);
                    gaitPhase = TravelPhase(gaitPhase, gaitRate, dt, locomotionClip.length);
                    locomotionClip.normalizedTime = gaitPhase;
                }
            }
            if (kind == Stage02Enemy.Archetype.Toy && state == Stage02Enemy.State.Attack)
            {
                float phase = Mathf.Clamp01(age / Mathf.Max(.03f, attackTime));
                lift = articulated ? 2.72f * phase * (1f - phase) : Mathf.Sin(phase * Mathf.PI) * .68f;
                pitch = Mathf.Lerp(-13f, 12f, phase);
            }
            else if (kind == Stage02Enemy.Archetype.Toy && state == Stage02Enemy.State.Telegraph && warningTime > 0f)
            {
                float feint = Mathf.Clamp01(age / (warningTime * EnemyTactics.ToyTrackFraction));
                float beat = Mathf.Sin(feint * Mathf.PI);
                lift = .085f * beat;
                yaw = 19f * beat * side;
                roll = -13f * beat * side;
            }
            else if (kind == Stage02Enemy.Archetype.Tantrum && state == Stage02Enemy.State.Frenzy)
            {
                float shake = Mathf.Sin(Mathf.Clamp01(age / .94f) * Mathf.PI);
                roll = Mathf.Sin(age * (articulated ? 14f : 44f)) * shake * (articulated ? 5f : 9f);
                yaw = Mathf.Cos(age * (articulated ? 14f : 39f)) * shake * (articulated ? 6f : 12f);
            }
            else if (!hasClip)
            {
                pitch = state switch
                {
                    Stage02Enemy.State.Telegraph when !hasToyPose => -18f,
                    Stage02Enemy.State.Attack when !hasToyPose => 19f,
                    Stage02Enemy.State.Hurt => -12f,
                    Stage02Enemy.State.Death => 69f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .8f, age / deathDuration)),
                    _ => 0f
                };
            }
            if (state == Stage02Enemy.State.Death && !hasClip)
            {
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.21f, .94f, age / deathDuration));
                roll = -14f * fall;
                lift = -.18f * fall;
            }
            if (hitLeft > 0f && dt > 0f)
            {
                hitLeft = Mathf.Max(0f, hitLeft - dt);
                if (hitColorLeft > 0f)
                {
                    hitColorLeft = Mathf.Max(0f, hitColorLeft - dt);
                    float fade = hitColorLeft / HitDuration;
                    SetHitColor(fade * fade);
                }
            }
            float recoil = hitLeft / HitDuration;
            recoil *= recoil;
            if (state != Stage02Enemy.State.Death)
            {
                pitch += bodyPitch;
                roll += bodyRoll + 5.2f * recoil;
            }
            // Keep the procedural overlay continuous when Enter samples the new clip at dt = 0.
            float poseBlend = 1f - Mathf.Exp(-Mathf.Max(0f, dt) * 23f);
            poseLift = Mathf.Lerp(poseLift, lift, poseBlend);
            posePitch = Mathf.Lerp(posePitch, pitch, poseBlend);
            poseYaw = Mathf.Lerp(poseYaw, yaw, poseBlend);
            poseRoll = Mathf.Lerp(poseRoll, roll, poseBlend);
            float turnLag = 0f;
            if (articulated)
            {
                // Inertia belongs to the skin only. Collision and aim keep their committed heading.
                float heading = root.eulerAngles.y;
                float settle = state is Stage02Enemy.State.Telegraph or Stage02Enemy.State.Attack ? .052f : .103f;
                if (dt > 0f)
                    facingYaw = Mathf.SmoothDampAngle(facingYaw, heading, ref facingVelocity, settle, 980f, dt);
                turnLag = Mathf.DeltaAngle(heading, facingYaw);
                // Touch down on the damage frame, without floating through the recovery.
                if (kind == Stage02Enemy.Archetype.Toy && state == Stage02Enemy.State.Attack)
                    poseLift = lift;
            }
            visual.localPosition = position + Vector3.up * poseLift;
            visual.localRotation = orientation * Quaternion.Euler(posePitch, poseYaw + turnLag, poseRoll);
            float compression = articulated || state == Stage02Enemy.State.Death ? 0f : .03f * recoil;
            visual.localScale = Vector3.Scale(scale, new Vector3(1f + compression, 1f - compression, 1f + compression));
        }

        // StrideRate is clip seconds per simulation second (not cycles per second).
        internal static float TravelPhase(float phase, float rate, float dt, float clipLength)
            => rate > 0f && dt > 0f && clipLength > .0001f
                ? Mathf.Repeat(phase + rate * dt / clipLength, 1f) : phase;

        internal static float StrideRate(float walkedFraction, float moveReference)
            => walkedFraction < .035f ? 0f : Mathf.Clamp((.62f + moveReference * .18f) * walkedFraction, 0f, 1.72f);

        // The skin's own albedo masks the light, keeping the folds and eye sockets dark.
        private void LightWindup(Stage02Enemy.State state, float age, float warningTime, float dt)
        {
            float previous = charge;
            charge = state == Stage02Enemy.State.Telegraph && warningTime > 0f
                ? Mathf.SmoothStep(0f, 1f, age / warningTime)
                : Mathf.MoveTowards(charge, 0f, dt * 5f);
            if (previous == 0f && charge == 0f) return;
            Color light = CombatVisuals.Hazard(windupTint) *
                (windupTint.a * charge * CombatVisuals.Flash() * CombatVisuals.Density);
            foreach (Surface surface in surfaces)
            {
                if (!surface.Renderer) continue;
                surface.Renderer.GetPropertyBlock(block, surface.Slot);
                block.SetVector(Emission, surface.RestLight + light);
                surface.Renderer.SetPropertyBlock(block, surface.Slot);
            }
        }

        private void SetHitColor(float strength)
        {
            float blend = strength * (.42f * AccessibilitySettings.FlashIntensity);
            foreach (Surface surface in surfaces)
            {
                if (surface.Renderer == null)
                    continue;
                surface.Renderer.GetPropertyBlock(block, surface.Slot);
                Color flash = new(1f, .79f, .65f, surface.Base.a);
                block.SetColor(BaseColor, Color.Lerp(surface.Base, flash, blend));
                surface.Renderer.SetPropertyBlock(block, surface.Slot);
            }
        }
    }
}
