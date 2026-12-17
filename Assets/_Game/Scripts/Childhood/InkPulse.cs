using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class InkPulse : MonoBehaviour
    {
        private float start, direction;
        internal static void Play(RectTransform target, bool loss = false)
        {
            if (AccessibilitySettings.EffectsIntensity <= 0) return;
            if (!target.TryGetComponent(out InkPulse pulse)) pulse = target.gameObject.AddComponent<InkPulse>();
            pulse.start = Time.unscaledTime;
            pulse.direction = loss ? -1 : 1;
            pulse.enabled = true;
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / .25f);
            float strength = AccessibilitySettings.EffectsIntensity * Mathf.Sin(t * Mathf.PI) * (1 - t);
            transform.localScale = Vector3.one * (1 + direction * strength * .43f);
            if (t >= 1) enabled = false;
        }

        private void OnDisable() => transform.localScale = Vector3.one;
    }
}
