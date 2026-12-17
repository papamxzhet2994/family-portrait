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
        private RectTransform meter;
        private bool listening;
        private string targetPath;
        private AsyncOperation sceneLoad;
        private double activatedAt = -1d;
        private double revealAt = -1d;
        private float revealOpacity, revealElapsed;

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
            var bg = Panel(transform, "Umber", ColorOf(16, 13, 12));
            RectTransform fill = bg.rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            var print = new GameObject("Two album prints", typeof(RectTransform), typeof(RawImage))
                .GetComponent<RawImage>();
            Place(print.rectTransform, transform, 0, 62, 208, 152);
            print.texture = Resources.Load<Texture2D>("Ink/OpeningPrint");
            print.enabled = print.texture != null;
            print.raycastTarget = false;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var title = Write("Album label", "FAMILY PORTRAIT", font, 21, -42, ColorOf(220, 196, 159));
            title.fontStyle = FontStyle.Bold;
            Write("Load status", "Загрузка…", font, 22, -86, ColorOf(168, 139, 112));

            var track = Panel(transform, "Progress rail", ColorOf(62, 49, 39)).rectTransform;
            Place(track, transform, 0, -129, 184, 2);
            meter = Panel(track, "Scene progress", ColorOf(188, 135, 95)).rectTransform;
            meter.anchorMin = Vector2.zero;
            meter.anchorMax = new Vector2(0, 1);
            meter.offsetMin = meter.offsetMax = Vector2.zero;
        }

        private Text Write(string name, string body, Font font, int size, float y, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Place(text.rectTransform, transform, 0, y, 400, 48);
            text.text = body;
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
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
            meter.anchorMax = Vector2.one;
            revealOpacity = cover.alpha;
            revealAt = Time.realtimeSinceStartupAsDouble;
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (revealAt >= 0d)
            {
                // Don't jump from opaque to clear in one frame if additive asset
                // integration stalls just after we reveal the camera.
                revealElapsed += Mathf.Min(Time.unscaledDeltaTime, .06f);
                float t = Mathf.Clamp01(revealElapsed / RevealSeconds);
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
                meter.anchorMax = new Vector2(Mathf.Clamp01(sceneLoad.progress / .9f), 1f);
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
