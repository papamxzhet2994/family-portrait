using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // Retain every existing HUD sprite, position, number and layout. A short
    // local press/release, not a second graphic or a large scale bounce.
    internal sealed class InkPulse : MonoBehaviour
    {
        private float start;
        private bool losing, hasPose;
        private Vector3 restScale;

        internal static void Play(RectTransform target, bool loss = false)
        {
            if (AccessibilitySettings.EffectsIntensity <= 0f || target == null)
                return;
            if (!target.TryGetComponent(out InkPulse pulse))
                pulse = target.gameObject.AddComponent<InkPulse>();
            if (!pulse.hasPose)
            {
                pulse.restScale = target.localScale;
                pulse.hasPose = true;
            }
            else
                target.localScale = pulse.restScale;
            pulse.start = Time.unscaledTime;
            pulse.losing = loss;
            pulse.enabled = true;
        }

        internal static float ScaleAt(float t, bool loss, float intensity)
        {
            t = Mathf.Clamp01(t);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .23f));
            float settle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.23f, 1f, t));
            return 1f + (loss ? -.12f : .095f) * rise * settle * Mathf.Clamp01(intensity);
        }

        private void Update()
        {
            float t = (Time.unscaledTime - start) / .30f;
            if (t >= 1f || AccessibilitySettings.EffectsIntensity <= 0f)
            {
                enabled = false;
                return;
            }
            if (hasPose)
                transform.localScale = restScale * ScaleAt(t, losing, AccessibilitySettings.EffectsIntensity);
        }

        private void OnDisable()
        {
            if (hasPose)
                transform.localScale = restScale;
            hasPose = false;
        }
    }
}
