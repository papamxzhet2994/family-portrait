using System;
using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FamilyPortrait.Core
{
    // One scene-local overlay. The caller owns run progression and the black scene curtain beneath it.
    [DisallowMultipleComponent]
    internal sealed class FloorTransitionPlayer : MonoBehaviour
    {
        private enum State { Preparing, Prepared, WaitingForFrame, Playing, Fading, Closed }

        private const float SkipGuard = .55f;
        private const float FadeIn = .30f, FadeOut = .34f;
        private const double StartupTimeout = 8d, StallTimeout = 4d;
        private static FloorTransitionPlayer active;

        private VideoPlayer player;
        private AudioSource score;
        private Image background;
        private CanvasGroup reveal;
        private RawImage screen;
        private GameObject skip;
        private Sprite thoughtFrame;
        private RenderTexture surface;
        private Transform owner;
        private Canvas owningCanvas, overlayCanvas;
        private Action onStarted, onCompleted, onInterrupted;
        private State state;
        private double deadline, visibleAt, fadeAt;
        private float gain, fadeAlpha, fadeGain, fadeLength;
        private long lastFrame = -1;
        private bool presentationRequested, startedFrame, begun, unlocked, focusedLast, completedByFade;

        internal static bool IsPlaying => active != null && active.state != State.Closed;

        internal static bool TryPlay(Transform parent, VideoClip clip, AudioClip music, string fromLabel, string toLabel,
            AudioMixerGroup musicOutput, Action started, Action completed, Action interrupted,
            int artworkWidth = 0, int artworkHeight = 0) =>
            Open(parent, clip, music, fromLabel, toLabel, musicOutput, started, completed, interrupted,
                artworkWidth, artworkHeight, true) != null;

        internal static FloorTransitionPlayer PrepareDuringFade(Transform parent, VideoClip clip, AudioClip music,
            string fromLabel, string toLabel, AudioMixerGroup musicOutput, Action started, Action completed,
            Action interrupted, int artworkWidth, int artworkHeight) =>
            Open(parent, clip, music, fromLabel, toLabel, musicOutput, started, completed, interrupted,
                artworkWidth, artworkHeight, false);

        private static FloorTransitionPlayer Open(Transform parent, VideoClip clip, AudioClip music,
            string fromLabel, string toLabel, AudioMixerGroup musicOutput, Action started, Action completed,
            Action interrupted, int artworkWidth, int artworkHeight, bool showImmediately)
        {
            if (IsPlaying || parent == null || !parent.gameObject.activeInHierarchy ||
                clip == null || clip.width == 0 || clip.height == 0)
                return null;

            Canvas local = parent.GetComponentInParent<Canvas>(true);
            Canvas canvas = local != null ? local.rootCanvas : null;
            if (local == null || !local.isActiveAndEnabled || canvas == null || !canvas.isActiveAndEnabled)
                return null;

            RectTransform panel = NewRect(canvas.transform, "Between floors · film", stretch: true);
            panel.SetAsLastSibling();
            var view = panel.gameObject.AddComponent<FloorTransitionPlayer>();
            try
            {
                view.presentationRequested = showImmediately;
                view.Initialize(parent, local, canvas, clip, music, musicOutput, fromLabel, toLabel,
                    artworkWidth, artworkHeight);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Cannot open the transition film: {ex.Message}", view);
                view.Close(false, false);
                return null;
            }

            view.onStarted = started;
            view.onCompleted = completed;
            view.onInterrupted = interrupted;
            active = view;
            return view;
        }

        private void Initialize(Transform parent, Canvas local, Canvas root, VideoClip clip, AudioClip music,
            AudioMixerGroup musicOutput, string fromLabel, string toLabel, int artworkWidth, int artworkHeight)
        {
            owner = parent;
            owningCanvas = local;
            overlayCanvas = root;
            background = gameObject.AddComponent<Image>();
            background.color = Color.black;
            background.raycastTarget = true;
            background.enabled = presentationRequested;

            RectTransform contents = NewRect(transform, "Film and marks", stretch: true);
            reveal = contents.gameObject.AddComponent<CanvasGroup>();
            reveal.alpha = 0f;
            reveal.interactable = false;
            reveal.blocksRaycasts = false;

            RectTransform safeStage = null;
            RectTransform pictureArea = contents;
            if (!string.IsNullOrEmpty(fromLabel) && !string.IsNullOrEmpty(toLabel))
            {
                safeStage = NewRect(contents, "Memory stage · centered canvas", stretch: true);
                var safeFit = safeStage.gameObject.AddComponent<AspectRatioFitter>();
                safeFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                safeFit.aspectRatio = FloorTransitionLayout.Aspect;
                RectTransform art = NewRect(safeStage, "Seated Adam and spotlight", stretch: true);
                FloorTransitionLayout.AddTexture(art, "Stage");

                pictureArea = NewRect(safeStage, "Memory thought window", stretch: true);
                Anchor(pictureArea, FloorTransitionLayout.WindowMin, FloorTransitionLayout.WindowMax);
                var backing = AlbumKit.Scrap(pictureArea, "Torn memory", 0, 0, 43, 36, -.7f);
                backing.rectTransform.anchorMin = Vector2.zero;
                backing.rectTransform.anchorMax = Vector2.one;
                backing.color = new Color32(194, 169, 139, 255);
                var label = AlbumKit.Paste(safeStage, "Destination", AlbumKit.Art.strip, 0, 0, 253, 56, 4);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.185f, .157f);
                MenuPaper.Text(label.transform, "Next floor", toLabel, AlbumKit.Art.hand, 32, 19, 3, 202, 47)
                    .alignment = TextAnchor.MiddleCenter;
                AlbumKit.Paste(label.transform, "Threshold", AlbumKit.Mark(24), 108, 6, 62, 62, 4);
                var cue = AlbumKit.Paste(safeStage, "Skip", AlbumKit.Art.brush, 0, 0, 204, 40, -2);
                cue.rectTransform.anchorMin = cue.rectTransform.anchorMax = new Vector2(.842f, .115f);
                cue.color = MenuPaper.Accent;
                var text = MenuPaper.Text(cue.transform, "Skip label", "Пропустить", AlbumKit.Art.hand, 27, 8, 0, 188, 40);
                text.alignment = TextAnchor.MiddleCenter;
                text.color = new Color32(255, 235, 198, 255);
                skip = cue.gameObject;
                skip.SetActive(false);
                RectTransform top = NewRect(safeStage, "Handwritten floor marks", stretch: true);
                Anchor(top, FloorTransitionLayout.MapMin, FloorTransitionLayout.MapMax);
                FloorTransitionLayout.AddRoute(top, toLabel);
            }

            RectTransform movie = NewRect(pictureArea, "Uncropped frame", stretch: false);
            var fitter = movie.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            // Decode in the coded dimensions. Display in the authored pixel aspect if the file carries one.
            uint pictureWidth = artworkWidth > 0 && (uint)artworkWidth <= clip.width ? (uint)artworkWidth : clip.width;
            uint pictureHeight = artworkHeight > 0 && (uint)artworkHeight <= clip.height ? (uint)artworkHeight : clip.height;
            float aspect = (float)pictureWidth / pictureHeight;
            uint sarX = clip.pixelAspectRatioNumerator, sarY = clip.pixelAspectRatioDenominator;
            if (sarX > 0 && sarY > 0)
                aspect *= (float)sarX / sarY;
            fitter.aspectRatio = aspect;
            screen = movie.gameObject.AddComponent<RawImage>();
            screen.color = Color.white;
            // H.264 requires an even canvas. Ignore only the added right/bottom pixels, never crop original art.
            screen.uvRect = new Rect(0f, (float)(clip.height - pictureHeight) / clip.height,
                (float)pictureWidth / clip.width, (float)pictureHeight / clip.height);
            screen.raycastTarget = false;
            screen.enabled = false;

            int limit = Mathf.Max(1, SystemInfo.maxTextureSize);
            float scale = Mathf.Min(1f, (float)limit / Mathf.Max((float)clip.width, clip.height));
            surface = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(clip.width * scale)),
                Mathf.Max(1, Mathf.RoundToInt(clip.height * scale)), 0, RenderTextureFormat.ARGB32)
            {
                name = "Between floors · decoded frames",
                useMipMap = false,
                autoGenerateMips = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!surface.Create())
                throw new InvalidOperationException("The video render surface could not be created.");
            screen.texture = surface;

            if (safeStage != null)
            {
                RectTransform line = NewRect(movie, "Graphite thought outline", stretch: true);
                line.offsetMin = new Vector2(-7f, -7f);
                line.offsetMax = new Vector2(7f, 7f);
                thoughtFrame = FloorTransitionLayout.AddFrame(line);
            }

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.skipOnDrop = false;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = surface;
            player.aspectRatio = VideoAspectRatio.Stretch;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.sendFrameReadyEvents = true;
            player.prepareCompleted += DecoderPrepared;
            player.frameReady += FrameDecoded;
            player.errorReceived += Fail;
            player.loopPointReached += ReachedEnd;

            if (music != null)
            {
                score = gameObject.AddComponent<AudioSource>();
                score.playOnAwake = false;
                score.loop = false;
                score.spatialBlend = 0f;
                score.outputAudioMixerGroup = musicOutput;
                score.ignoreListenerPause = true;
                score.clip = music;
                score.volume = 0f;
                gain = musicOutput != null ? 1f :
                    Mathf.Clamp01(PlayerPrefs.GetFloat("FamilyPortrait.MasterVolume", .85f)) *
                    Mathf.Clamp01(PlayerPrefs.GetFloat("FamilyPortrait.MusicVolume", .75f));
            }
        }

        private void Start()
        {
            if (state == State.Closed || player == null)
                return;
            state = State.Preparing;
            deadline = Time.realtimeSinceStartupAsDouble + StartupTimeout;
            try { player.Prepare(); }
            catch (Exception ex) { Fail(player, ex.Message); }
        }

        private void DecoderPrepared(VideoPlayer source)
        {
            if (state != State.Preparing)
                return;
            state = State.Prepared;
            if (presentationRequested)
                PlayPrepared();
        }

        // The decoder may be ready while the scene curtain is still fading.
        // Do not advance the authored video clock or play its score until the handoff is black.
        internal void PresentAfterFade()
        {
            if (state == State.Closed || presentationRequested)
                return;
            presentationRequested = true;
            background.enabled = true;
            if (state == State.Prepared)
                PlayPrepared();
        }

        private void PlayPrepared()
        {
            state = State.WaitingForFrame;
            // Prepare plus first-frame wait share a single startup budget.
            try { player.Play(); }
            catch (Exception ex) { Fail(player, ex.Message); }
        }

        private void FrameDecoded(VideoPlayer source, long frame)
        {
            if (state == State.WaitingForFrame && frame >= 0)
            {
                startedFrame = true;
                // Poll progression after the first frame; avoid paying for a native C# event for every decoded frame.
                source.sendFrameReadyEvents = false;
            }
        }

        private void ReachedEnd(VideoPlayer source)
        {
            if (state == State.Playing)
                BeginFade(natural: true);
            else if (state == State.WaitingForFrame && !startedFrame)
                Fail(source, "The video ended without returning a displayable frame.");
        }

        private void Fail(VideoPlayer source, string message)
        {
            if (state == State.Closed)
                return;
            Debug.LogWarning($"Transition film unavailable: {message}", this);
            if (state is State.Playing or State.Fading)
            {
                completedByFade = false;
                if (state == State.Playing)
                    BeginFade(natural: false, success: false);
            }
            else
                Close(false, true);
        }

        private void Update()
        {
            if (state == State.Closed)
                return;
            if (owner == null || !owner.gameObject.activeInHierarchy || owningCanvas == null ||
                !owningCanvas.isActiveAndEnabled || overlayCanvas == null || !overlayCanvas.isActiveAndEnabled)
            {
                Close(false, true);
                return;
            }
            double now = Time.realtimeSinceStartupAsDouble;
            switch (state)
            {
                case State.Preparing:
                case State.WaitingForFrame:
                    if (startedFrame)
                        FirstVisibleFrame(now);
                    else if (now >= deadline)
                        Fail(player, "Timed out waiting for the first frame.");
                    break;

                case State.Playing:
                    float elapsed = (float)(now - visibleAt);
                    float opacity = Ease(elapsed / FadeIn);
                    reveal.alpha = opacity;
                    if (score != null)
                        score.volume = gain * opacity;

                    // A held button never counts; guard the frame that opens the skip window and
                    // the first frame after regaining focus to discard edges delivered during either boundary.
                    bool focused = Application.isFocused;
                    if (unlocked && focused && focusedLast && Pressed())
                    {
                        BeginFade(natural: false);
                        return;
                    }
                    focusedLast = focused;
                    if (!unlocked && now - visibleAt >= SkipGuard)
                    {
                        unlocked = true;
                        if (skip) skip.SetActive(true);
                    }

                    if (lastFrame != player.frame)
                    {
                        lastFrame = player.frame;
                        deadline = now + StallTimeout;
                    }
                    double remaining = player.length - player.time;
                    if (player.length > .01d && remaining <= FadeOut && remaining >= 0d)
                        BeginFade(natural: true);
                    else if (now >= deadline)
                        Fail(player, "Playback stopped returning frames.");
                    break;

                case State.Fading:
                    float t = Mathf.Clamp01((float)(now - fadeAt) / fadeLength);
                    float tail = 1f - Ease(t);
                    reveal.alpha = fadeAlpha * tail;
                    if (score != null)
                        score.volume = fadeGain * tail;
                    if (t >= 1f)
                        Close(completedByFade, true);
                    break;
            }
        }

        private void FirstVisibleFrame(double now)
        {
            if (begun)
                return;
            begun = true;
            state = State.Playing;
            visibleAt = now;
            deadline = now + StallTimeout;
            lastFrame = player.frame;
            focusedLast = Application.isFocused;
            screen.enabled = true;
            reveal.alpha = Ease(Mathf.Clamp(Time.unscaledDeltaTime, .001f, .033f) / FadeIn);
            if (score != null)
            {
                score.volume = gain * reveal.alpha;
                score.Play();
            }
            var started = onStarted;
            onStarted = null;
            started?.Invoke();
        }

        private void BeginFade(bool natural, bool success = true)
        {
            if (state != State.Playing)
                return;
            state = State.Fading;
            completedByFade = success;
            fadeAt = Time.realtimeSinceStartupAsDouble;
            fadeAlpha = reveal.alpha;
            fadeGain = score != null ? score.volume : 0f;
            fadeLength = FadeOut;
            if (natural)
                fadeLength = Mathf.Clamp((float)(player.length - player.time), .14f, FadeOut);
            else
                player.Pause();
        }

        private static bool Pressed()
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is Mouse mouse && Down(mouse.leftButton)) return true;
                if (device is Keyboard keys)
                {
                    foreach (var key in keys.allKeys)
                        if (key.wasPressedThisFrame)
                            return true;
                }
                else if (device is Gamepad pad)
                {
                    // Stick direction controls can synthesize button presses from drift.
                    // Stick *clicks*, D-pad directions, and full trigger presses still count.
                    if (Down(pad.buttonSouth) || Down(pad.buttonEast) || Down(pad.buttonNorth) || Down(pad.buttonWest) ||
                        Down(pad.leftShoulder) || Down(pad.rightShoulder) || Down(pad.leftTrigger) || Down(pad.rightTrigger) ||
                        Down(pad.leftStickButton) || Down(pad.rightStickButton) || Down(pad.startButton) || Down(pad.selectButton) ||
                        Down(pad.dpad.up) || Down(pad.dpad.down) || Down(pad.dpad.left) || Down(pad.dpad.right))
                        return true;
                }
            }
            return false;
        }

        private static bool Down(ButtonControl button) => button != null && button.wasPressedThisFrame;
        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));

        private void OnApplicationFocus(bool focused)
        {
            // Even a very fast focus loss/return between Update calls must re-arm input.
            if (!focused)
                focusedLast = false;
        }

        private void OnDisable()
        {
            if (state != State.Closed)
                Close(false, true);
        }

        private void OnDestroy()
        {
            if (state != State.Closed)
                Close(false, true, destroy: false);
        }

        private void Close(bool success, bool notify, bool destroy = true)
        {
            if (state == State.Closed)
                return;
            state = State.Closed;
            if (active == this)
                active = null;
            if (reveal != null)
                reveal.alpha = 0f;
            if (thoughtFrame != null)
            {
                Destroy(thoughtFrame);
                thoughtFrame = null;
            }
            if (score != null)
            {
                score.volume = 0f;
                score.Stop();
                score.clip = null;
            }
            if (player != null)
            {
                player.prepareCompleted -= DecoderPrepared;
                player.frameReady -= FrameDecoded;
                player.errorReceived -= Fail;
                player.loopPointReached -= ReachedEnd;
                player.sendFrameReadyEvents = false;
                player.Stop();
                player.targetTexture = null;
            }
            if (screen != null)
                screen.texture = null;
            if (surface != null)
            {
                surface.Release();
                Destroy(surface);
                surface = null;
            }

            var callback = success ? onCompleted : onInterrupted;
            onStarted = onCompleted = onInterrupted = null;
            if (destroy)
                Destroy(gameObject);
            if (notify)
                callback?.Invoke();
        }

        private static void Anchor(RectTransform frame, Vector2 min, Vector2 max)
        {
            frame.anchorMin = min;
            frame.anchorMax = max;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
        }

        private static RectTransform NewRect(Transform parent, string title, bool stretch)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = stretch ? Vector2.zero : new Vector2(.5f, .5f);
            rect.anchorMax = stretch ? Vector2.one : new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }

}
