using System;
using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait
{
    // One foreground presentation at a time, whether launched from a room or the album.
    // Time and music belong to the caller; this overlay plays entirely in unscaled time.
    internal sealed class ChildhoodIIStoryPlayer : MonoBehaviour
    {
        private static ChildhoodIIStoryPlayer active;
        private static int closedFrame = -1;
        private ChildhoodIIStory.Entry entry;
        private ChildhoodIIStoryVisual visual;
        private AudioSource voice, foley;
        private Text subtitle, hint;
        private Image progress, veil;
        private GameObject focusBefore;
        private Canvas hostCanvas;
        private Action finished, interrupted;
        private bool mounted, focusSuspended;
        private int index, startedFrame;
        private float timeInBeat, duration;
        private bool closing;
        internal static bool IsPlaying => active != null;
        internal static bool BlocksInput => IsPlaying || closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPlayback()
        {
            active = null;
            closedFrame = -1;
        }

        internal static bool TryPlay(Transform parent, string id, Action finished = null, Action interrupted = null)
        {
            var entry = ChildhoodIIStory.Find(id);
            if (parent == null || entry == null || BlocksInput) return false;
            var canvas = parent.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) return false;
            var rect = Rect("CHILDHOOD II — " + entry.Title, canvas.rootCanvas.transform, Vector2.zero, Vector2.one);
            var player = rect.gameObject.AddComponent<ChildhoodIIStoryPlayer>();
            active = player;
            player.entry = entry;
            player.hostCanvas = canvas;
            player.finished = finished;
            player.interrupted = interrupted;
            player.startedFrame = Time.frameCount;
            try
            {
                player.Build(rect);
                player.BeginBeat();
                player.mounted = true;
                return true;
            }
            catch (Exception problem)
            {
                Debug.LogWarning("Memory playback unavailable: " + problem.Message, player);
                player.TearDown(false);
                return false;
            }
        }

        private void Build(RectTransform root)
        {
            var back = root.gameObject.AddComponent<Image>();
            back.color = new Color(.032f, .039f, .045f);
            var ink = new Color(.91f, .86f, .77f);
            var paper = new Color(.115f, .118f, .121f);
            var backing = Fill("Torn edge", root, new Vector2(.118f, .218f), new Vector2(.882f, .913f),
                new Color32(230, 202, 164, 255));
            backing.sprite = UI.AlbumKit.Art.leaf;
            backing.rectTransform.localRotation = Quaternion.Euler(0, 0, .7f);
            Fill("Photo mount", root, new Vector2(.13f, .24f), new Vector2(.87f, .89f), paper);
            var print = Rect("Memory staging", root, new Vector2(.14f, .255f), new Vector2(.86f, .875f))
                .gameObject.AddComponent<RawImage>();
            print.raycastTarget = false;
            try { visual = new ChildhoodIIStoryVisual(entry.Medium); }
            catch (Exception problem) { Debug.LogWarning("Memory art unavailable: " + problem.Message, this); }
            print.texture = visual?.Texture;
            print.enabled = print.texture != null;
            print.uvRect = new Rect(0f, 0f, 1f, 1f);
            var fit = print.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = print.texture == null ? 16f / 9f : (float)print.texture.width / print.texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            // Keep the fitter inside the mount, never across the whole root canvas.
            Transform mount = root.Find("Photo mount");
            print.transform.SetParent(mount, false);
            var screen = (RectTransform)print.transform;
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.offsetMin = screen.offsetMax = Vector2.zero;
            veil = Fill("Stage fade", root, new Vector2(.13f, .24f), new Vector2(.87f, .89f), Color.clear);
            var title = Label("Title", root, new Vector2(.12f, .905f), new Vector2(.88f, .975f), entry.Title, 32, ink);
            title.font = UI.AlbumKit.Art.hand;
            subtitle = Label("Subtitles", root, new Vector2(.1f, .095f), new Vector2(.9f, .229f), "", 26, ink);
            var rail = Fill("Timeline", root, new Vector2(.24f, .087f), new Vector2(.76f, .092f), paper);
            progress = Fill("Position", rail.transform, Vector2.zero, Vector2.one, new Color(.57f, .39f, .30f));
            var skipRect = Rect("Skip memory", root, new Vector2(.35f, .012f), new Vector2(.65f, .077f));
            var button = skipRect.gameObject.AddComponent<Button>();
            var key = skipRect.gameObject.AddComponent<Image>();
            rail.sprite = progress.sprite = UI.AlbumKit.Art.scratch;
            key.sprite = UI.AlbumKit.Art.brush;
            key.color = UI.MenuPaper.Accent;
            button.targetGraphic = key;
            button.onClick.AddListener(Close);
            hint = Label("Binding", skipRect, Vector2.zero, Vector2.one, "", 19, ink);
            var events = EventSystem.current;
            if (events != null)
            {
                focusBefore = events.currentSelectedGameObject;
                events.SetSelectedGameObject(null);
            }
            var preferences = FindFirstObjectByType<FamilyPortrait.Audio.AudioPreferences>();
            float volume = preferences == null ? .72f : preferences.Master * preferences.Effects;
            voice = MakeSource(volume);
            foley = MakeSource(volume * .67f);
        }

        private AudioSource MakeSource(float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.volume = volume;
            return source;
        }

        private void BeginBeat()
        {
            var beat = entry.beats[index];
            timeInBeat = 0f;
            voice.Stop();
            voice.clip = string.IsNullOrEmpty(beat.speaker) ? null :
                Resources.Load<AudioClip>(ChildhoodIIStory.VoiceResource(entry.Id, index));
            duration = Mathf.Max(Mathf.Max(.65f, beat.seconds),
                Mathf.Max((beat.line?.Length ?? 0) / 19f, voice.clip == null ? 0f : voice.clip.length + .15f));
            var cue = Resources.Load<AudioClip>($"Story/ChildhoodII/Foley/{entry.id}-{index + 1}");
            if (cue != null) foley.PlayOneShot(cue);
            if (voice.clip != null) voice.Play();
            // Always retain captions for unvoiced lines and environmental actions.
            subtitle.text = voice.clip != null && !AccessibilitySettings.SubtitlesEnabled ? "" :
                string.IsNullOrEmpty(beat.speaker) ? beat.line : $"{beat.speaker}: {beat.line}";
            subtitle.resizeTextMaxSize = Mathf.RoundToInt(27f * AccessibilitySettings.SubtitleScale);
            ShowVisual(index, 0f);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!mounted || closing || Application.isBatchMode) return;
            focusSuspended = !hasFocus;
            if (focusSuspended)
            {
                voice.Pause();
                foley.Pause();
            }
            else
            {
                voice.UnPause();
                foley.UnPause();
            }
        }

        private void Update()
        {
            // Canvas.enabled can change without disabling the overlay GameObject.
            if (hostCanvas == null || !hostCanvas.isActiveAndEnabled)
            {
                TearDown(false);
                return;
            }
            if (focusSuspended) return;
            string binding = GameControls.Prompt(ControlAction.Back);
            if (binding is "−" or "") binding = GameControls.Prompt(ControlAction.Pause);
            hint.text = binding is "−" or "" ? "Пропустить" : $"Пропустить  [{binding}]";
            if (Time.frameCount != startedFrame &&
                (GameControls.Pressed(ControlAction.Back) || GameControls.Pressed(ControlAction.Pause)))
            {
                Close();
                return;
            }

            timeInBeat += Time.unscaledDeltaTime;
            if (timeInBeat >= duration)
            {
                if (++index >= entry.beats.Length) { Close(); return; }
                BeginBeat();
            }
            float percent = (index + Mathf.Clamp01(timeInBeat / duration)) / entry.beats.Length;
            progress.rectTransform.anchorMax = new Vector2(percent, 1f);
            float fade = index == 0 ? 1f - Mathf.Clamp01(timeInBeat / .32f) : 0f;
            if (index == entry.beats.Length - 1)
                fade = Mathf.Max(fade, 1f - Mathf.Clamp01((duration - timeInBeat) / .32f));
            veil.color = new Color(.032f, .039f, .045f, fade);
            ShowVisual(index, timeInBeat);
        }

        private void ShowVisual(int beat, float elapsed)
        {
            if (visual == null) return;
            try { visual.Show(beat, elapsed); }
            catch (Exception problem)
            {
                // A failed piece of art cannot strand Adam or block completion of a run.
                Debug.LogWarning("Memory art unavailable: " + problem.Message, this);
                visual.Dispose();
                visual = null;
                if (GetComponentInChildren<RawImage>() is RawImage print)
                {
                    print.texture = null;
                    print.enabled = false;
                }
            }
        }

        private void Close() => TearDown(true);

        private void TearDown(bool completed)
        {
            if (closing) return;
            closing = true;
            var done = mounted ? (completed ? finished : interrupted) : null;
            if (active == this)
            {
                active = null;
                closedFrame = Time.frameCount;
            }
            finished = interrupted = null;
            if (voice != null) voice.Stop();
            if (foley != null) foley.Stop();
            visual?.Dispose();
            visual = null;
            if (gameObject.activeSelf) gameObject.SetActive(false);
            if (EventSystem.current != null && focusBefore != null && focusBefore.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(focusBefore);
            Destroy(gameObject);
            done?.Invoke();
        }

        // Scene/Canvas teardown is not a skip. It restores the caller, but never opens the next floor.
        private void OnDisable() => TearDown(false);

        private static RectTransform Rect(string label, Transform parent, Vector2 min, Vector2 max)
        {
            var t = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
            t.SetParent(parent, false);
            t.anchorMin = min; t.anchorMax = max;
            t.offsetMin = t.offsetMax = Vector2.zero;
            return t;
        }

        private static Image Fill(string label, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var image = Rect(label, parent, min, max).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string label, Transform parent, Vector2 min, Vector2 max, string text, int size, Color ink)
        {
            var t = Rect(label, parent, min, max).gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = size;
            t.color = ink;
            t.raycastTarget = false;
            return t;
        }
    }
}
