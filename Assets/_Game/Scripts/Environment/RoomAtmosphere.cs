using UnityEngine;

namespace FamilyPortrait.Environment
{
    [DisallowMultipleComponent]
    public sealed class RoomAtmosphere : MonoBehaviour
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int TextureTransform = Shader.PropertyToID("_BaseMap_ST");

        [SerializeField] private Light lamp;
        [SerializeField] private Transform curtain;
        [SerializeField] private Renderer television;
        [SerializeField] private AudioSource building;
        [SerializeField] private AudioSource distantVoices;
        [SerializeField, Min(3f)] private float settlingInterval = 31f;

        private Quaternion curtainRest;
        private MaterialPropertyBlock screen;
        private Color screenBase;
        private float lampLevel;
        private float enterTime;
        private float nextCreak;
        private float nextVoices;
        private int lastTelevisionTick = -1;
        private float lastFlash = -1f;

        private void Awake()
        {
            enterTime = Time.time;
            nextCreak = .44f * settlingInterval;
            nextVoices = .64f * settlingInterval;
            if (lamp) lampLevel = lamp.intensity;
            if (curtain) curtainRest = curtain.localRotation;
            if (television)
            {
                screen = new MaterialPropertyBlock();
                television.GetPropertyBlock(screen);
                screenBase = television.sharedMaterial.GetColor(Emission);
            }
        }

        private void Update()
        {
            float time = Time.time - enterTime;
            float flash = AccessibilitySettings.FlashIntensity;
            float cycle = Mathf.Lerp(66f, 29f, flash);
            float tremor = (time + 7f) % cycle;
            if (lamp)
                lamp.intensity = lampLevel * (tremor < .29f ? Mathf.Lerp(1f, Mathf.Lerp(.65f, .98f, Mathf.PerlinNoise(tremor * 47f * flash, 3f)), flash) : 1f);
            if (curtain)
                curtain.localRotation = curtainRest * Quaternion.Euler(.9f * Mathf.Sin(time * .65f), .45f * Mathf.Sin(time * .43f), 0);

            int tick = Mathf.FloorToInt(time * 10f * flash);
            if (television && (tick != lastTelevisionTick || flash != lastFlash))
            {
                lastTelevisionTick = tick;
                lastFlash = flash;
                screen.SetColor(Emission, screenBase * Mathf.Lerp(1f, 0.92f + .15f * Mathf.PerlinNoise(tick * .44f, 2f), flash));
                screen.SetVector(TextureTransform, new Vector4(1f, 1f, 0f, tick % 16 * .002f));
                television.SetPropertyBlock(screen);
            }

            if (building && time >= nextCreak)
            {
                building.Play();
                nextCreak = time + settlingInterval;
            }
            if (distantVoices && time >= nextVoices)
            {
                distantVoices.Play();
                nextVoices = time + settlingInterval * 1.65f;
            }
        }
    }
}
