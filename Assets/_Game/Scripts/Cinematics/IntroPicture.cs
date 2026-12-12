using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class IntroPicture : MonoBehaviour
    {
        [SerializeField] private IntroSequence sequence;
        [SerializeField] private Volume apartmentLook;
        [SerializeField] private GameObject photoMatte;
        [SerializeField] private Image flash;
        [SerializeField] private CanvasGroup modernTitle;
        [SerializeField] private GameObject modernLightRig;
        [SerializeField] private Light[] cinematicShadowKeys;
        [SerializeField] private IntroPhoneCamera phone;

        private Camera view;
        private bool showingChildhood;
        private DepthOfField cinematicDepth;
        private ColorAdjustments cinematicExposure;
        private bool resolvedModernLook;
        private int shadowRoom = -2;

        public void GatherPreview(IPropertyCollector properties)
        {
            properties.AddFromComponent(gameObject, transform);
            properties.AddFromComponent(gameObject, GetComponent<Camera>());
            properties.AddFromName(photoMatte, "m_IsActive");
            properties.AddFromComponent(flash.gameObject, flash);
            if (modernTitle != null)
                properties.AddFromComponent(modernTitle.gameObject, modernTitle);
        }

        public void Apply(IntroShotClip.Shot shot, float t, float flashStrength, double timelineTime = -1)
        {
            if (view == null)
                view = GetComponent<Camera>();

            Transform start = shot.Start;
            Transform end = shot.End;
            bool childhood = shot.Childhood;
            bool print = shot.Photo;
            float lens = Mathf.Lerp(shot.Lens, shot.EndLens, t);
            if (Application.isPlaying && sequence.Destination != null && showingChildhood != childhood)
            {
                showingChildhood = childhood;
                sequence.Destination.ShowForIntro(childhood);
                apartmentLook.enabled = !childhood;
            }

            if (modernLightRig != null && Application.isPlaying && modernLightRig.activeSelf == childhood)
                modernLightRig.SetActive(!childhood);
            ApplyModernLook(shot, t, timelineTime);

            view.ResetProjectionMatrix();
            float portraitAspect = Mathf.Min(1f, view.aspect / (16f / 9f));
            view.fieldOfView = print ? 2f * Mathf.Atan(Mathf.Tan(lens * .5f * Mathf.Deg2Rad) /
                Mathf.Max(.1f, portraitAspect)) * Mathf.Rad2Deg : lens;
            view.orthographic = false;
            Vector3 bend = shot.PathBend * (4f * t * (1f - t));
            Vector3 position = Vector3.Lerp(start.position, end.position, t) + (shot.Gameplay ? Vector3.zero : bend);
            Quaternion rotation = Quaternion.Slerp(start.rotation, end.rotation, t);
            if (shot.Gameplay && Application.isPlaying && sequence.Destination != null)
            {
                ChildhoodArrival arrival = sequence.Destination;
                arrival.MatchCamera(view.aspect);
                Camera target = arrival.GameplayCamera;
                position = Vector3.Lerp(start.position, target.transform.position, t) + bend;

                Vector3 face = arrival.SpawnPoint + Vector3.up * 1.45f;
                float startDepth = Vector3.Dot(face - start.position, start.forward);
                float targetDepth = Vector3.Dot(face - target.transform.position, target.transform.forward);
                Vector3 focalPoint = Vector3.Lerp(start.position + start.forward * startDepth,
                    target.transform.position + target.transform.forward * targetDepth, t);
                rotation = Quaternion.LookRotation(focalPoint - position);
                float depth = Mathf.Max(.25f, Vector3.Distance(focalPoint, position));
                float height = Mathf.Lerp(startDepth * Mathf.Tan(lens * .5f * Mathf.Deg2Rad), target.orthographicSize, t);
                view.fieldOfView = 2f * Mathf.Atan(height / depth) * Mathf.Rad2Deg;
                Matrix4x4 perspective = view.projectionMatrix;
                Matrix4x4 ortho = target.projectionMatrix;
                float projectionWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, 1f, t));
                for (int i = 0; i < 16; ++i)
                    perspective[i] = Mathf.Lerp(perspective[i] / depth, ortho[i], projectionWeight);
                view.projectionMatrix = perspective;
            }

            if (phone && !shot.Gameplay && !childhood)
                ApplyShutterShake(timelineTime - phone.ShutterTime, ref position, ref rotation);

            transform.SetPositionAndRotation(position, rotation);
            if (Application.isPlaying && sequence.Destination != null)
                sequence.Destination.FrameBedroom(view);
            photoMatte.SetActive(print);
            if (phone)
                phone.Evaluate(timelineTime);
            Color color = flash.color;
            color.a = flashStrength * (.43f * AccessibilitySettings.FlashIntensity);
            flash.color = color;
        }

        private static void ApplyShutterShake(double elapsed, ref Vector3 position, ref Quaternion rotation)
        {
            // The authored click starts just ahead of the flash. Keep the impact short
            // and evaluate against film time so scrubbing or replay never accumulates an offset.
            const float anticipation = .035f;
            const float duration = .32f;
            float age = (float)elapsed + anticipation;
            if (age <= 0f || age >= duration)
                return;
            float strength = AccessibilitySettings.CameraShake;
            if (strength <= 0f)
                return;

            float attack = Mathf.SmoothStep(0f, 1f, age / .055f);
            float decay = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.045f, duration, age));
            float weight = attack * decay * strength;
            float beat = age * (2f * Mathf.PI * 8f);
            position += rotation * new Vector3(Mathf.Sin(beat) * .024f,
                Mathf.Sin(beat * 1.23f + .8f) * .016f, 0f) * weight;
            rotation *= Quaternion.Euler(Mathf.Sin(beat * 1.10f + .3f) * .50f * weight,
                Mathf.Sin(beat + 1.1f) * .46f * weight, Mathf.Sin(beat * .84f) * .36f * weight);
        }

        private void ApplyModernLook(IntroShotClip.Shot shot, float t, double time)
        {
            if (modernTitle == null)
                return;
            // Directly evaluate the title envelope, so seeks, restarts and the skip path
            // don't depend on accumulating time or a coroutine.
            float enter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(91.08f, 91.59f, (float)time));
            float leave = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(92.64f, 93.22f, (float)time));
            modernTitle.alpha = enter * leave;
            if (Application.isPlaying && cinematicShadowKeys != null && cinematicShadowKeys.Length == 3)
            {
                // Three rooms are loaded together, but only the key light of the
                // current room may take a slot in the additional shadow atlas.
                int target = shot.Childhood || shot.Gameplay ? -1 : time < 50.30 ? 0 : time < 56.24 ? 1 : 2;
                if (target != shadowRoom)
                {
                    for (int i = 0; i < cinematicShadowKeys.Length; i++)
                        if (cinematicShadowKeys[i] != null)
                            cinematicShadowKeys[i].shadows = i == target ? LightShadows.Soft : LightShadows.None;
                    shadowRoom = target;
                }
            }
            if (!Application.isPlaying || shot.Childhood || shot.Gameplay || apartmentLook == null)
                return;
            if (!resolvedModernLook)
            {
                var look = apartmentLook.profile; // Scene-instance copy, not the shared asset.
                look.TryGet(out cinematicDepth);
                look.TryGet(out cinematicExposure);
                resolvedModernLook = true;
            }
            if (cinematicExposure != null)
                cinematicExposure.postExposure.value = Mathf.Lerp(shot.Exposure, shot.EndExposure, t);
            if (cinematicDepth != null)
            {
                float focus = Mathf.Lerp(shot.FocusStart, shot.EndFocusStart, t);
                cinematicDepth.active = focus > 0f && !shot.Photo;
                if (cinematicDepth.active)
                {
                    cinematicDepth.gaussianStart.value = focus;
                    cinematicDepth.gaussianEnd.value = focus + 1.65f;
                }
            }
        }

        private void OnDisable()
        {
            if (view != null)
                view.ResetProjectionMatrix();
        }
    }
}
