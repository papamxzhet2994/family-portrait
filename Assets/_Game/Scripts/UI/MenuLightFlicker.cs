using FamilyPortrait.Audio;
using UnityEngine;

namespace FamilyPortrait.UI
{
    /// <summary>
    /// Soft living-bulb flicker plus a rare slow dip. Smooth by design (no strobing),
    /// and almost completely calm when "Reduced flashes" is enabled.
    /// Works on realtime lights only: a baked light will not change.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class MenuLightFlicker : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.5f)] private float variation = 0.07f;
        [SerializeField, Min(0.1f)] private float speed = 2.4f;
        [SerializeField] private Vector2 dipInterval = new Vector2(7f, 16f);
        [SerializeField, Range(0f, 1f)] private float dipDepth = 0.55f;
        [SerializeField, Min(0.05f)] private float dipSeconds = 0.18f;

        private Light target;
        private float baseIntensity;
        private float seed;
        private float nextDip;
        private float dipStart = -1f;

        private void Awake()
        {
            target = GetComponent<Light>();
            baseIntensity = target.intensity;
            seed = Random.value * 100f;
            ScheduleDip();
        }

        private void OnDisable()
        {
            if (target != null)
                target.intensity = baseIntensity;
        }

        private void Update()
        {
            bool calm = AudioPreferences.ReducedFlashes;
            float now = Time.unscaledTime;

            float noise = Mathf.PerlinNoise(seed, now * speed) * 2f - 1f;
            float k = 1f + noise * variation * (calm ? 0.2f : 1f);

            if (!calm && dipStart < 0f && now >= nextDip)
            {
                dipStart = now;
                ScheduleDip();
            }

            if (dipStart >= 0f)
            {
                float p = (now - dipStart) / dipSeconds;
                if (p >= 1f || calm)
                    dipStart = -1f;
                else
                    k *= 1f - dipDepth * Mathf.Sin(p * Mathf.PI);
            }

            target.intensity = baseIntensity * k;
        }

        private void ScheduleDip()
        {
            nextDip = Time.unscaledTime + Random.Range(dipInterval.x, dipInterval.y);
        }
    }
}
