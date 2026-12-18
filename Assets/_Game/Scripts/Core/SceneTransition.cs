using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;

namespace FamilyPortrait.Core
{
    [DisallowMultipleComponent]
    public sealed class SceneTransition : MonoBehaviour
    {
        [SerializeField] private CanvasGroup curtain;
        [SerializeField, Min(0.01f)] private float entrySeconds = 0.65f;
        [SerializeField, Min(0.01f)] private float exitSeconds = 0.85f;
        [SerializeField] private bool startRevealed;

        private Coroutine entry;
        private bool leaving;
        private AsyncOperation heldSceneLoad;
        private const float ChapterExitSeconds = .65f;
        private const float ChapterRevealSeconds = .68f;

        internal bool GameplayRevealed => !leaving && (curtain == null || curtain.alpha <= .02f);
        public float ExitProgress => leaving ? curtain.alpha : 0f;

        private void Awake()
        {
            curtain.alpha = startRevealed ? 0f : 1f;
            curtain.blocksRaycasts = !startRevealed;
        }

        private void Start()
        {
            if (!startRevealed && entry == null)
                entry = StartCoroutine(Reveal());
        }

        public bool Load(string scenePath) => LoadPrepared(scenePath, null);

        public bool LoadPrepared(string scenePath, System.Func<bool> prepare) =>
            LoadPrepared(scenePath, prepare, false, null, null, null, null, null);

        internal bool LoadIntro(string scenePath, Func<bool> prepare) =>
            LoadPrepared(scenePath, prepare, false, null, null, null, null, null, warmUnderExit: true);

        internal bool LoadChapter(string scenePath, Func<bool> prepare, FloorTransitionCatalog.Entry cinematic,
            string from, string to, AudioMixerGroup musicOutput, Action silenceOutgoing) =>
            LoadPrepared(scenePath, prepare, true, cinematic, from, to, musicOutput, silenceOutgoing);

        private bool LoadPrepared(string scenePath, Func<bool> prepare, bool chapter,
            FloorTransitionCatalog.Entry cinematic, string from, string to, AudioMixerGroup musicOutput,
            Action silenceOutgoing, bool warmUnderExit = false)
        {
            if (leaving)
                return false;

            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
            bool canLoad = sceneIndex >= 0;
#if UNITY_EDITOR
            if (!canLoad)
                canLoad = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(scenePath) != null;
#endif
            if (!canLoad)
            {
                Debug.LogError($"Scene is missing from the enabled build list: {scenePath}", this);
                return false;
            }

            if (prepare != null && !prepare())
                return false;

            leaving = true;
            if (entry != null)
                StopCoroutine(entry);

            curtain.blocksRaycasts = true;
            StartCoroutine(FadeAndLoad(sceneIndex, scenePath, chapter, cinematic, from, to, musicOutput, silenceOutgoing,
                warmUnderExit));
            return true;
        }

        internal void RevealChapter()
        {
            if (leaving || curtain == null)
                return;
            if (entry != null)
                StopCoroutine(entry);
            curtain.alpha = 1f;
            curtain.blocksRaycasts = true;
            entry = StartCoroutine(Reveal(chapter: true));
        }

        // The arrival title lives exclusively in the paper HUD notification.
        private IEnumerator Reveal(bool chapter = false)
        {
            yield return FadeTo(0f, chapter ? ChapterRevealSeconds : entrySeconds, smooth: chapter);
            curtain.blocksRaycasts = false;
            entry = null;
        }

        private IEnumerator FadeAndLoad(int sceneIndex, string scenePath, bool chapter,
            FloorTransitionCatalog.Entry cinematic, string from, string to, AudioMixerGroup musicOutput,
            Action silenceOutgoing, bool warmUnderExit)
        {
            bool started = false, closed = false;
            FloorTransitionPlayer film = null;
            if (cinematic != null)
            {
                // Decoder initialization runs under the outgoing fade, not between two black screens.
                film = FloorTransitionPlayer.PrepareDuringFade(curtain.transform, cinematic.Clip, FloorTransitionCatalog.Music,
                    from, to, musicOutput, () =>
                    {
                        started = true;
                        FloorTransitionCatalog.MarkShown(cinematic);
                    }, () => closed = true, () => closed = true, cinematic.Width, cinematic.Height);
            }
            // Once the checkpoint is validated, load under the outgoing curtain.
            // A film needs the same queue until its first frame, so defer that case below.
            if (warmUnderExit || (chapter && film == null))
            {
                var cover = warmUnderExit ? IntroLoadingOverlay.Open(scenePath) : null;
                AsyncOperation opening = null;
                try
                {
                    opening = HoldPreload(LoadScene(sceneIndex, scenePath));
                    if (cover) cover.Track(opening);
                    yield return FadeTo(1f, chapter ? ChapterExitSeconds : exitSeconds, smooth: true, introCover: cover);
                }
                finally
                {
                    ReleasePreload();
                    if (opening == null && cover)
                        cover.Abort();
                }
                yield return opening ?? LoadScene(sceneIndex, scenePath);
                yield break;
            }

            yield return FadeTo(1f, chapter ? ChapterExitSeconds : exitSeconds, smooth: chapter);
            if (film != null && !closed)
            {
                silenceOutgoing?.Invoke();
                film.PresentAfterFade();
                // Some platforms complete VideoPlayer prep on Unity's loading queue. Holding the
                // scene earlier can stall the decoder; only hold it once a real frame has played.
                while (!started && !closed) yield return null;
                AsyncOperation preload = null;
                if (started && !closed)
                {
                    preload = HoldPreload(LoadScene(sceneIndex, scenePath));
                }
                try
                {
                    while (!closed) yield return null;
                }
                finally
                {
                    // Never leave Unity's async queue gated, even if this coroutine is stopped.
                    ReleasePreload();
                }
                if (preload != null)
                {
                    yield return preload;
                    yield break;
                }
            }
            yield return LoadScene(sceneIndex, scenePath);
        }

        private void OnDisable() => ReleasePreload();
        private void OnDestroy() => ReleasePreload();

        private AsyncOperation HoldPreload(AsyncOperation loading)
        {
            if (loading == null) return null;
            heldSceneLoad = loading;
            loading.allowSceneActivation = false;
            return loading;
        }

        private void ReleasePreload()
        {
            if (heldSceneLoad == null) return;
            heldSceneLoad.allowSceneActivation = true;
            heldSceneLoad = null;
        }

        private static AsyncOperation LoadScene(int sceneIndex, string scenePath)
        {
#if UNITY_EDITOR
            if (sceneIndex < 0)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(sceneIndex, LoadSceneMode.Single);
        }

        private IEnumerator FadeTo(float target, float seconds, bool smooth = false, IntroLoadingOverlay introCover = null)
        {
            float initial = curtain.alpha;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                float fraction = Mathf.Clamp01(elapsed / seconds);
                curtain.alpha = Mathf.Lerp(initial, target, smooth ? Mathf.SmoothStep(0f, 1f, fraction) : fraction);
                if (introCover) introCover.Cover(fraction);
            }

            curtain.alpha = target;
            if (introCover) introCover.Cover(1f);
        }
    }
}
