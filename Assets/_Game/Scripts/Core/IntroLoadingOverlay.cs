using FamilyPortrait.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FamilyPortrait.Core
{
    // One screen, retained from the menu until the posed camera frame is available.
    internal sealed class IntroLoadingOverlay : MonoBehaviour
    {
        private const float RevealSeconds = .48f;
        private const float MissingFrameTimeout = 12f;
        private static readonly ProfilerMarker BuildSample = new("FamilyPortrait.Intro.BuildLoadingOverlay");
        private static IntroLoadingOverlay active;
        private CanvasGroup cover;
        private static ResourceRequest printRequest;
        private ResourceRequest pending;
        private RectTransform page;
        private RawImage photograph;
        private Image meter;
        private Text status;
        private double openedAt;
        private bool listening;
        private string targetPath;
        private AsyncOperation sceneLoad;
        private double activatedAt = -1d;
        private double revealAt = -1d;
        private float revealOpacity;

        internal static IntroLoadingOverlay Open(string target)
        {
            using var sample = BuildSample.Auto();
            if (active)
                active.Abort();

            var root = new GameObject("Opening album · loading cover", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            DontDestroyOnLoad(root);
            var view = active = root.AddComponent<IntroLoadingOverlay>();
            view.targetPath = target;
            try
            {
                view.Build();
            }
            catch (System.Exception exception)
            {
                // UI art is optional; the menu curtain and scene load still work.
                view.Abort();
                Debug.LogWarning($"Cannot open intro loading cover: {exception.Message}");
                return null;
            }
            SceneManager.sceneLoaded += view.SceneLoaded;
            SceneManager.activeSceneChanged += view.ActiveChanged;
            view.listening = true;
            return view;
        }

        private void Build()
        {
            openedAt = Time.realtimeSinceStartupAsDouble;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            cover = GetComponent<CanvasGroup>();
            cover.alpha = 0f;
            cover.interactable = false;
            cover.blocksRaycasts = false;
            var bg = Panel(transform, "Umber", ColorOf(9, 7, 6));
            RectTransform fill = bg.rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            var stage = new GameObject("Album spread", typeof(RectTransform), typeof(AspectRatioFitter));
            var area = stage.GetComponent<RectTransform>();
            area.SetParent(transform, false);
            var fit = stage.GetComponent<AspectRatioFitter>();
            fit.aspectRatio = 16f / 9f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            // Keep the entire photograph and lettering together on narrow and ultrawide displays.
            page = new GameObject("Print and caption", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(page, area, 0, 0, 1920, 1080);
            photograph = new GameObject("Scratched birthday photograph", typeof(RectTransform), typeof(RawImage))
                .GetComponent<RawImage>();
            Place(photograph.rectTransform, page, 0, 0, 1920, 1080);
            photograph.raycastTarget = false;
            photograph.enabled = false;
            PreparePrint();
            pending = printRequest;
            printRequest = null;

            var caption = new GameObject("Pencil lettering", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(caption, page, -535, 0, 630, 600);
            caption.localRotation = Quaternion.Euler(0, 0, 4);
            var art = AlbumKit.Art;
            Write(caption, "Family", "FAMILY", 116, 121, ColorOf(236, 218, 183));
            Write(caption, "Portrait", "PORTRAIT", 114, 22, ColorOf(236, 218, 183));
            AlbumKit.Paste(caption, "Pencil guide", art.scratch, 0, -49, 480, 26, -1)
                .color = ColorOf(78, 55, 42);
            meter = AlbumKit.Paste(caption, "Red crayon", art.scratch, 0, -49, 480, 26, -1);
            meter.color = ColorOf(205, 56, 37);
            meter.type = Image.Type.Filled;
            meter.fillMethod = Image.FillMethod.Horizontal;
            meter.fillAmount = 0f;
            status = Write(caption, "Load status", "Загрузка…", 42, -132, ColorOf(207, 180, 147));
            RefreshPrint();
        }

        private static Text Write(Transform parent, string name, string body, int size, float y, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Place(text.rectTransform, parent, 0, y, 640, size * 1.65f);
            text.text = body;
            text.font = AlbumKit.Art.hand;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        internal static void PreparePrint()
        {
            printRequest ??= Resources.LoadAsync<Texture2D>("Ink/BirthdayPrint");
        }

        internal static void ReleasePrint() => printRequest = null;

        private void RefreshPrint()
        {
            if (pending is { isDone: true })
            {
                photograph.texture = pending.asset as Texture2D;
                photograph.enabled = photograph.texture != null;
                pending = null;
            }
            float pulse = AccessibilitySettings.EffectsIntensity;
            float drift = (float)(Time.realtimeSinceStartupAsDouble - openedAt);
            page.localScale = Vector3.one * (((RectTransform)page.parent).rect.width / 1920f);
            photograph.rectTransform.localScale = Vector3.one * (1f + .024f * pulse * Mathf.Clamp01(drift / 12f));
            status.color = new Color(1f, .86f, .68f, .88f + .12f * pulse * Mathf.Sin(drift * 3f));
        }

        internal void Track(AsyncOperation loading) => sceneLoad = loading;

        internal void Cover(float fraction)
        {
            if (revealAt < 0d)
                cover.alpha = Mathf.SmoothStep(0f, 1f, fraction);
        }

        internal static void FirstFrameReady(Scene scene)
        {
            if (active && scene.IsValid() && scene.path == active.targetPath)
                active.BeginReveal();
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path == targetPath)
                activatedAt = Time.realtimeSinceStartupAsDouble;
            else if (mode == LoadSceneMode.Single && revealAt < 0d)
                Abort();
        }

        private void ActiveChanged(Scene previous, Scene next)
        {
            // Normal skip/handoff may change the active scene during the reveal.
            // If something instead leaves Intro before it could signal, don't cover it.
            if (revealAt < 0d && previous.path == targetPath && next.path != targetPath)
                Abort();
        }

        private void BeginReveal()
        {
            if (revealAt >= 0d)
                return;
            sceneLoad = null;
            meter.fillAmount = 1f;
            revealOpacity = cover.alpha;
            revealAt = Time.realtimeSinceStartupAsDouble;
        }

        private void Update()
        {
            RefreshPrint();
            double now = Time.realtimeSinceStartupAsDouble;
            if (revealAt >= 0d)
            {
                float t = Mathf.Clamp01((float)(now - revealAt) / RevealSeconds);
                cover.alpha = revealOpacity * (1f - Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f)
                    Abort();
                return;
            }
            if (activatedAt >= 0d && now - activatedAt >= MissingFrameTimeout)
            {
                // A failed or modified intro scene must not leave the cover over another UI.
                BeginReveal();
                return;
            }
            if (sceneLoad != null)
                meter.fillAmount = Mathf.MoveTowards(meter.fillAmount, .94f * Mathf.Clamp01(sceneLoad.progress / .9f),
                    2.4f * Time.unscaledDeltaTime);
        }

        internal void Abort()
        {
            Detach();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy() => Detach();

        private void Detach()
        {
            if (active == this)
                active = null;
            if (!listening)
                return;
            listening = false;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.activeSceneChanged -= ActiveChanged;
        }

        private static Image Panel(Transform parent, string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform box, Transform parent, float x, float y, float width, float height)
        {
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = new Vector2(.5f, .5f);
            box.anchoredPosition = new Vector2(x, y);
            box.sizeDelta = new Vector2(width, height);
        }

        private static Color32 ColorOf(byte r, byte g, byte b) => new(r, g, b, 255);
    }

}
