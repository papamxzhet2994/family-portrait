using System;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    public enum HeroSocket { Head, Face, Mouth, Eyes, Neck, Back, Chest, LeftHand, RightHand, Waist }
    public enum HeroExpression { Neutral, Blink, Fear, Anger, Scream, Hurt }

    public sealed class HeroRig : MonoBehaviour
    {
        [Serializable]
        private struct Socket
        {
            public HeroSocket type;
            public Transform anchor;
        }

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int LocomotionRate = Animator.StringToHash("LocomotionRate");
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Death = Animator.StringToHash("Death");
        private static readonly int Scream = Animator.StringToHash("Scream");
        private const int UpperBody = 1;

        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer face;
        [SerializeField] private GameObject headphones;
        [SerializeField] private Socket[] sockets;
        [SerializeField, Min(0.1f)] private float screamDuration = 1f;
        [SerializeField, Range(0.08f, 0.6f)] private float releaseAt = 0.24f;

        private int[] shapeIndices;
        private float[] expressionWeights;
        private bool gameplayPresentation;
        private float impulseLayerWeight;
        private bool hasLocomotionRate;
        private AdamStride stride;
        private HeroExpression manualExpression;
        private float screamAge = -1f;
        private float hurtAge = -1f;
        private float impulseAge = -1f;
        private float impulseRelease;
        private float mouthAtIntake;
        private float blinkClock;
        private float blinkDelay = 2.8f;
        private bool releaseSent;
        private bool fallen;

        public event Action ScreamReleased;
        public SkinnedMeshRenderer Face => face;
        public bool CanMove => !fallen && hurtAge < 0f;

        private void Awake()
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                hasLocomotionRate |= parameter.nameHash == LocomotionRate;
            shapeIndices = new int[Enum.GetValues(typeof(HeroExpression)).Length];
            shapeIndices[0] = -1;
            expressionWeights = new float[shapeIndices.Length];
            Mesh mesh = face.sharedMesh;
            for (int i = 1; i < shapeIndices.Length; i++)
            {
                string name = ((HeroExpression)i).ToString();
                shapeIndices[i] = -1;
                for (int slot = 0; slot < mesh.blendShapeCount; slot++)
                {
                    string imported = mesh.GetBlendShapeName(slot);
                    if (imported == name || imported.EndsWith("." + name, StringComparison.Ordinal))
                    {
                        shapeIndices[i] = slot;
                        face.SetBlendShapeWeight(slot, 0f);
                        break;
                    }
                }
            }

            animator.SetLayerWeight(UpperBody, 0f);
        }

        public bool TryGetSocket(HeroSocket type, out Transform point)
        {
            foreach (Socket socket in sockets)
            {
                if (socket.type != type)
                    continue;

                point = socket.anchor;
                return point != null;
            }

            point = null;
            return false;
        }

        internal void EnableGameplayPresentation()
        {
            gameplayPresentation = true;
            Transform pelvis = animator.transform.Find("Hero_Rig/Root/Pelvis");
            if (pelvis != null)
                stride = new AdamStride(animator.transform, pelvis);
        }

        internal void SetTravel(Vector3 displacement, float gait) => stride?.SetTravel(displacement, gait);

        internal bool TryGetStepPhase(out float phase)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            phase = Mathf.Repeat(state.normalizedTime * 2f, 1f);
            return stride != null && state.shortNameHash == Locomotion && !animator.IsInTransition(0);
        }

        public void SetGait(float speed, float playbackRate = 1f)
        {
            animator.SetFloat(Speed, Mathf.Clamp01(speed));
            if (hasLocomotionRate)
                animator.SetFloat(LocomotionRate, playbackRate);
        }

        public void SetLocomotion(float speed)
        {
            SetGait(speed);
            if (fallen || hurtAge >= 0f)
                animator.CrossFadeInFixedTime(Locomotion, 0.12f, 0);

            fallen = false;
            hurtAge = -1f;
        }

        public void SetExpression(HeroExpression expression)
        {
            manualExpression = expression;
            blinkClock = 0f;
        }

        public void SetHeadphonesVisible(bool visible) => headphones.SetActive(visible);

        public bool PlayScream()
        {
            if (fallen || hurtAge >= 0f || screamAge >= 0f)
                return false;

            screamAge = 0f;
            releaseSent = false;
            animator.Play(Scream, UpperBody, 0f);
            return true;
        }

        public void PlayImpulse() => BeginImpulse(.06f);

        // Drive the upper body from the existing shot clock. The legs keep their phase.
        internal void BeginImpulse(float windup)
        {
            if (fallen)
                return;
            mouthAtIntake = gameplayPresentation && impulseAge >= 0f
                ? .8f * expressionWeights[(int)HeroExpression.Scream] / 100f : 0f;
            impulseAge = 0f;
            impulseRelease = Mathf.Max(.001f, windup);
            if (!gameplayPresentation)
            {
                animator.Play(Scream, UpperBody, .17f);
                return;
            }

            // The forward accent in AdamPlayable/Scream is at 160 ms. During a
            // rapid volley keep the chest open and blend into a shorter recoil.
            float start = Mathf.Max(0f, .16f - impulseRelease);
            if (impulseLayerWeight > .05f)
                animator.CrossFadeInFixedTime(Scream, .055f, UpperBody,
                    Mathf.Lerp(start, .134f, impulseLayerWeight));
            else
                animator.PlayInFixedTime(Scream, UpperBody, start);
        }

        private void Update()
        {
            if (!gameplayPresentation || screamAge >= 0f || Time.deltaTime <= 0f)
                return;

            // Update precedes Animator evaluation, so even short releases get a
            // shoulder response on the same frame as the mouth socket is sampled.
            float target = 0f;
            if (impulseAge >= 0f && !fallen)
            {
                float after = impulseAge - impulseRelease;
                float recover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.09f, .34f, after));
                float hurtMix = hurtAge < 0f ? 1f : Mathf.SmoothStep(.32f, 1f, Mathf.InverseLerp(.08f, .29f, hurtAge));
                target = .89f * (1f - recover) * hurtMix;
            }
            float rate = fallen ? 46f : target > impulseLayerWeight ? 31f : 24f;
            impulseLayerWeight = Mathf.Lerp(impulseLayerWeight, target, 1f - Mathf.Exp(-Time.deltaTime * rate));
            animator.SetLayerWeight(UpperBody, impulseLayerWeight);
        }

        public void PlayHurt()
        {
            CancelScream();
            hurtAge = 0f;
            fallen = false;
            animator.CrossFadeInFixedTime(Hurt, gameplayPresentation ? .105f : .07f, 0);
        }

        public void PlayDeath()
        {
            CancelScream();
            hurtAge = -1f;
            fallen = true;
            animator.CrossFadeInFixedTime(Death, 0.10f, 0);
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;
            if (stride != null && delta > 0f && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Locomotion)
                stride.Apply(animator.IsInTransition(0) ? 1f - animator.GetAnimatorTransitionInfo(0).normalizedTime : 1f);

            HeroExpression expression = manualExpression;
            float weight = 1f;
            bool release = false;
            bool longScream = screamAge >= 0f;

            if (screamAge >= 0f)
            {
                screamAge += delta;
                float progress = Mathf.Clamp01(screamAge / screamDuration);
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, releaseAt, progress));
                float recover = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.47f, 0.92f, progress));
                animator.SetLayerWeight(UpperBody, Mathf.Min(1f, Mathf.Min(progress * 16f, (1f - progress) * 7f)));
                expression = HeroExpression.Scream;
                weight = rise * recover;
                if (!releaseSent && progress >= releaseAt)
                {
                    releaseSent = true;
                    release = true;
                }

                if (progress >= 1f)
                    CancelScream();
            }
            else if (impulseAge >= 0f && !fallen)
            {
                impulseAge += delta;
                float duration = gameplayPresentation ? impulseRelease + .34f : .35f;
                float rise = Mathf.SmoothStep(mouthAtIntake, 1f, Mathf.InverseLerp(0f, impulseRelease, impulseAge));
                float recover = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(impulseRelease + .065f, duration, impulseAge));
                weight = rise * recover;
                expression = HeroExpression.Scream;
                if (gameplayPresentation)
                {
                    if (hurtAge >= 0f && hurtAge < .19f)
                    {
                        expression = HeroExpression.Hurt;
                        weight = Mathf.SmoothStep(0f, .9f, Mathf.InverseLerp(0f, .06f, hurtAge));
                    }
                }
                else
                    animator.SetLayerWeight(UpperBody, .61f * weight);
                if (impulseAge >= duration)
                    impulseAge = -1f;
                // Hurt can overlap the brief upper-body response without blocking movement or shots.
                if (hurtAge >= 0f && (hurtAge += delta) >= .74f)
                    hurtAge = -1f;
            }
            else if (hurtAge >= 0f)
            {
                hurtAge += delta;
                expression = HeroExpression.Hurt;
                weight = Mathf.Min(hurtAge / 0.10f, 1f - Mathf.InverseLerp(0.23f, 0.69f, hurtAge));
                if (hurtAge >= 0.74f)
                    hurtAge = -1f;
            }
            else if (fallen)
            {
                expression = HeroExpression.Blink;
            }
            else if (manualExpression == HeroExpression.Neutral)
            {
                blinkClock += delta;
                float blink = (blinkClock - blinkDelay) / 0.17f;
                if (blink >= 1f)
                {
                    blinkClock = 0f;
                    blinkDelay = blinkDelay > 3.2f ? 2.82f : 4.12f;
                }
                else if (blink > 0f)
                {
                    expression = HeroExpression.Blink;
                    weight = Mathf.Sin(blink * Mathf.PI);
                }
            }

            for (int i = 1; i < shapeIndices.Length; i++)
            {
                if (shapeIndices[i] < 0)
                    continue;
                float target = i == (int)expression ? 100f * weight : 0f;
                expressionWeights[i] = gameplayPresentation && !longScream
                    ? Mathf.Lerp(expressionWeights[i], target, 1f - Mathf.Exp(-delta *
                        (i == (int)HeroExpression.Scream && target > expressionWeights[i] ? 55f : 31f)))
                    : target;
                face.SetBlendShapeWeight(shapeIndices[i], expressionWeights[i]);
            }

            if (release)
                ScreamReleased?.Invoke();
        }

        private void CancelScream()
        {
            screamAge = -1f;
            impulseAge = -1f;
            if (!gameplayPresentation)
                animator.SetLayerWeight(UpperBody, 0f);
        }
    }
}
