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

            public Surface(Renderer renderer, int slot, Color color)
            {
                Renderer = renderer;
                Slot = slot;
                Base = color;
            }
        }

        private const float HitDuration = .15f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly string[] Names = Enum.GetNames(typeof(Stage02Enemy.State));
        private static readonly int[] Hashes = Array.ConvertAll(Names, Animator.StringToHash);
        private static readonly int[] FullHashes = Array.ConvertAll(Names, name => Animator.StringToHash("Base Layer." + name));
        private readonly Transform root, visual, iris;
        private readonly Animator animator;
        private readonly Animation animation;
        private readonly Quaternion orientation;
        private readonly Vector3 position, scale, irisRest;
        private readonly List<Surface> surfaces = new();
        private readonly MaterialPropertyBlock block;
        private readonly Stage02Enemy.Archetype kind;
        private bool hasClip;
        private float hitLeft, bodyRoll, bodyPitch, stride, moveReference;
        private AnimationState locomotionClip;
        private float hitColorLeft, nextHitFlash;
        private float poseLift, posePitch, poseYaw, poseRoll;

        public EnemyPresentation(Transform root, Transform visual, Animator animator, Animation legacy,
            float yaw, Stage02Enemy.Archetype kind)
        {
            this.root = root;
            this.kind = kind;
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
                        surfaces.Add(new Surface(renderer, i, material.GetColor(BaseColor)));
                }
            }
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

        internal void Enter(Stage02Enemy.State state, float duration, float moveSpeed)
        {
            moveReference = Mathf.Max(.2f, moveSpeed);
            locomotionClip = null;
            hasClip = Play(state, duration, moveSpeed);
        }

        private bool Play(Stage02Enemy.State state, float duration, float moveSpeed)
        {
            int index = (int)state;
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                int hash = animator.HasState(0, FullHashes[index]) ? FullHashes[index] : Hashes[index];
                if (!animator.HasState(0, hash))
                    return false;
                animator.CrossFadeInFixedTime(hash, .065f);
                return true;
            }

            AnimationState legacy = animation != null ? animation[Names[index]] : null;
            if (legacy == null)
                return false;
            bool loop = state is Stage02Enemy.State.Idle or Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition;
            if (state is Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition)
                locomotionClip = legacy;
            legacy.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            legacy.speed = state switch
            {
                Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition => Mathf.Clamp(.58f + .22f * moveSpeed, .65f, 1.55f),
                _ => duration > .01f ? Mathf.Clamp(legacy.length / duration, .45f, 1.65f) : 1f
            };
            legacy.time = 0f;
            animation.CrossFade(Names[index], .065f);
            return true;
        }

        internal void Impact()
        {
            hitLeft = HitDuration;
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
            float lift = 0f, pitch = 0f, roll = 0f, yaw = 0f;
            bool walking = state is Stage02Enemy.State.Chase or Stage02Enemy.State.Reposition or Stage02Enemy.State.Recovery;
            if (dt > 0f)
            {
                float smoothing = 1f - Mathf.Exp(-dt * 13f);
                float lateral = walking ? Vector3.Dot(movement, root.right) : 0f;
                float forward = walking ? Vector3.Dot(movement, root.forward) : 0f;
                float rollLimit = kind == Stage02Enemy.Archetype.Crawler ? 4.5f : 12f;
                bodyRoll = Mathf.Lerp(bodyRoll, -Mathf.Clamp(lateral / moveReference, -1f, 1f) * rollLimit, smoothing);
                bodyPitch = Mathf.Lerp(bodyPitch, Mathf.Clamp(forward / moveReference, -.5f, 1f) *
                    (kind == Stage02Enemy.Archetype.Crawler ? 1.8f : 6f), smoothing);
                stride = Mathf.Lerp(stride, movement.magnitude / moveReference, smoothing);
                if (locomotionClip != null)
                    locomotionClip.speed = Mathf.Clamp((.62f + moveReference * .18f) * stride, .24f, 1.85f);
            }
            if (kind == Stage02Enemy.Archetype.Toy && state == Stage02Enemy.State.Attack)
            {
                float phase = Mathf.Clamp01(age / Mathf.Max(.03f, attackTime));
                lift = Mathf.Sin(phase * Mathf.PI) * .68f;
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
                roll = Mathf.Sin(age * 44f) * shake * 9f;
                yaw = Mathf.Cos(age * 39f) * shake * 12f;
            }
            else if (!hasClip)
            {
                pitch = state switch
                {
                    Stage02Enemy.State.Telegraph => -18f,
                    Stage02Enemy.State.Attack => 19f,
                    Stage02Enemy.State.Hurt => -12f,
                    Stage02Enemy.State.Death => Mathf.MoveTowards(0f, 75f, age * 130f),
                    _ => 0f
                };
            }
            if (hitLeft > 0f && dt > 0f)
            {
                hitLeft = Mathf.Max(0f, hitLeft - dt);
                if (hitColorLeft > 0f)
                {
                    hitColorLeft = Mathf.Max(0f, hitColorLeft - dt);
                    SetHitColor(hitColorLeft / HitDuration);
                }
            }
            if (state != Stage02Enemy.State.Death)
            {
                pitch += bodyPitch;
                roll += bodyRoll + 7f * hitLeft / HitDuration;
            }
            // Keep the procedural overlay continuous when Enter samples the new clip at dt = 0.
            float poseBlend = 1f - Mathf.Exp(-Mathf.Max(0f, dt) * 23f);
            poseLift = Mathf.Lerp(poseLift, lift, poseBlend);
            posePitch = Mathf.Lerp(posePitch, pitch, poseBlend);
            poseYaw = Mathf.Lerp(poseYaw, yaw, poseBlend);
            poseRoll = Mathf.Lerp(poseRoll, roll, poseBlend);
            visual.localPosition = position + Vector3.up * poseLift;
            visual.localRotation = orientation * Quaternion.Euler(posePitch, poseYaw, poseRoll);
            float compression = .035f * hitLeft / HitDuration;
            visual.localScale = Vector3.Scale(scale, new Vector3(1f + compression, 1f - compression, 1f + compression));
        }

        private void SetHitColor(float strength)
        {
            float blend = strength * (.52f * AccessibilitySettings.FlashIntensity);
            foreach (Surface surface in surfaces)
            {
                surface.Renderer.GetPropertyBlock(block, surface.Slot);
                Color flash = new(1f, .79f, .65f, surface.Base.a);
                block.SetColor(BaseColor, Color.Lerp(surface.Base, flash, blend));
                surface.Renderer.SetPropertyBlock(block, surface.Slot);
            }
        }
    }
}
