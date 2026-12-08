using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        public float ExitProgress => leaving ? curtain.alpha : 0f;

        private void Awake()
        {
            curtain.alpha = startRevealed ? 0f : 1f;
            curtain.blocksRaycasts = !startRevealed;
        }

        private void Start()
        {
            if (!startRevealed)
                entry = StartCoroutine(Reveal());
        }

        public bool Load(string scenePath) => LoadPrepared(scenePath, null);

        public bool LoadPrepared(string scenePath, System.Func<bool> prepare)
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
            StartCoroutine(FadeAndLoad(sceneIndex, scenePath));
            return true;
        }

        private IEnumerator Reveal()
        {
            yield return FadeTo(0f, entrySeconds);
            curtain.blocksRaycasts = false;
            entry = null;
        }

        private IEnumerator FadeAndLoad(int sceneIndex, string scenePath)
        {
            yield return FadeTo(1f, exitSeconds);
#if UNITY_EDITOR
            if (sceneIndex < 0)
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield break;
            }
#endif
            yield return SceneManager.LoadSceneAsync(sceneIndex, LoadSceneMode.Single);
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float initial = curtain.alpha;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                curtain.alpha = Mathf.Lerp(initial, target, Mathf.Clamp01(elapsed / seconds));
            }

            curtain.alpha = target;
        }
    }
}
