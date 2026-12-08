using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    /// <summary>
    /// Adds a vignette (under the UI) and animated film grain (over the UI, under the fade curtain)
    /// to the menu canvas. Textures are generated at runtime, no assets needed.
    /// Grain stops jittering when "Reduced flashes" is enabled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuScreenOverlay : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float vignette = 0.6f;
        [SerializeField, Range(0f, 0.3f)] private float grain = 0.1f;
        [SerializeField, Range(1, 30)] private int grainFps = 12;
        [SerializeField] private string curtainName = "Fade to black";

        private const int GrainSize = 256;
        private const float GrainPixel = 2f;

        private readonly System.Random visualNoise = new();
        private RawImage grainImage;
        private Texture2D vignetteTexture;
        private Texture2D grainTexture;
        private float nextGrain;
        private bool shuffled;

        private void Awake()
        {
            vignetteTexture = MakeVignette();
            grainTexture = MakeGrain();

            RawImage vignetteImage = Create("Vignette", vignetteTexture, Color.white);
            vignetteImage.transform.SetAsFirstSibling();

            grainImage = Create("Film grain", grainTexture, new Color(1f, 1f, 1f, grain));
            Transform curtain = transform.Find(curtainName);
            if (curtain != null)
                grainImage.transform.SetSiblingIndex(curtain.GetSiblingIndex());
        }

        private void Update()
        {
            float comfort = AccessibilitySettings.FlashIntensity;
            grainImage.color = new Color(1f, 1f, 1f, grain * Mathf.Lerp(.55f, 1f, comfort));
            if (comfort <= .25f && shuffled)
                return;
            if (Time.unscaledTime < nextGrain)
                return;

            Rect rect = grainImage.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            nextGrain = Time.unscaledTime + 1f / (grainFps * Mathf.Max(.1f, comfort));
            float size = GrainSize * GrainPixel;
            grainImage.uvRect = new Rect((float)visualNoise.NextDouble(), (float)visualNoise.NextDouble(), rect.width / size, rect.height / size);
            shuffled = true;
        }

        private void OnDestroy()
        {
            if (vignetteTexture != null)
                Destroy(vignetteTexture);
            if (grainTexture != null)
                Destroy(grainTexture);
        }

        private RawImage Create(string objectName, Texture texture, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(RawImage));
            go.layer = gameObject.layer;

            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Texture2D MakeVignette()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                    float s = Mathf.Clamp01((distance - 0.35f) / 0.65f);
                    s = s * s * (3f - 2f * s);
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(s * vignette) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private Texture2D MakeGrain()
        {
            var texture = new Texture2D(GrainSize, GrainSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[GrainSize * GrainSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte value = (byte)((float)visualNoise.NextDouble() > 0.5f ? 255 : 0);
                pixels[i] = new Color32(value, value, value, (byte)visualNoise.Next(0, 256));
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
