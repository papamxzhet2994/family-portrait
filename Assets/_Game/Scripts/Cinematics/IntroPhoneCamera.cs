using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Cinematics
{
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed class IntroPhoneCamera : MonoBehaviour
    {
        [SerializeField] private Camera sensor;
        [SerializeField] private RawImage viewfinder;
        [SerializeField] private RawImage print;
        [SerializeField] private GameObject cameraControls;
        [SerializeField] private Text countdown;
        [SerializeField] private Light cameraFlash;
        [SerializeField] private IntroStoryPerformance scriptPerformance;
        [SerializeField] private float opensAt = 33.25f;
        [SerializeField] private float shutterAt = 46.22f;
        [SerializeField] private float closesAt = 48.70f;

        private RenderTexture preview;
        private RenderTexture photograph;
        private double time = -1;
        private double lastPreviewTime = double.NegativeInfinity;
        private bool hasPhotograph;

        public bool HasPhotograph => hasPhotograph;
        public RenderTexture Photograph => hasPhotograph ? photograph : null;
        public Camera Sensor => sensor;

        public void Evaluate(double filmTime)
        {
            if (!Application.isPlaying || !sensor || !viewfinder || !print)
                return;

            if (filmTime < shutterAt)
            {
                hasPhotograph = false;
                print.enabled = false;
            }
            time = filmTime;
            bool cameraOpen = time >= opensAt && time < closesAt;
            bool reviewing = cameraOpen && time >= shutterAt;
            viewfinder.enabled = cameraOpen;
            if (cameraControls)
                cameraControls.SetActive(cameraOpen && !reviewing);
            if (countdown)
            {
                double remaining = shutterAt - time;
                countdown.enabled = cameraOpen && remaining > 0 && remaining <= 3;
                if (countdown.enabled)
                    countdown.text = Mathf.CeilToInt((float)remaining).ToString();
            }

            if (cameraFlash)
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, (float)((time - shutterAt) / .20));
                cameraFlash.intensity = time >= shutterAt && time < closesAt ?
                    fade * 2.8f * AccessibilitySettings.FlashIntensity : 0f;
            }
        }

        private void LateUpdate()
        {
            if (time < opensAt || time >= closesAt || !sensor || !viewfinder || !print)
                return;

            if (time >= shutterAt)
            {
                if (!hasPhotograph)
                {
                    if (!photograph)
                        photograph = Frame(960, 540, "Elena's photograph");
                    if (scriptPerformance)
                        scriptPerformance.WithPhotographSmile(() => Render(photograph));
                    else
                        Render(photograph);
                    print.texture = photograph;
                    hasPhotograph = true;
                }
                print.enabled = true;
                viewfinder.texture = photograph;
                return;
            }

            if (!preview)
                preview = Frame(480, 270, "Elena's viewfinder");
            viewfinder.texture = preview;
            // The readout is a small secondary display. Its refresh need not match the main camera.
            if (time >= lastPreviewTime && time - lastPreviewTime < 1d / 18d)
                return;
            Render(preview);
            lastPreviewTime = time;
        }

        private void Render(RenderTexture target)
        {
            RenderTexture previous = sensor.targetTexture;
            sensor.targetTexture = target;
            try
            {
                sensor.Render();
            }
            finally
            {
                sensor.targetTexture = previous;
            }
        }

        private static RenderTexture Frame(int width, int height, string label)
        {
            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB)
            {
                name = label,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            return texture;
        }

        private void OnDisable()
        {
            time = -1;
            hasPhotograph = false;
            lastPreviewTime = double.NegativeInfinity;
            if (print)
                print.enabled = false;
            if (cameraFlash)
                cameraFlash.intensity = 0f;
        }

        private void OnDestroy()
        {
            if (preview)
                Destroy(preview);
            if (photograph)
                Destroy(photograph);
        }
    }
}
