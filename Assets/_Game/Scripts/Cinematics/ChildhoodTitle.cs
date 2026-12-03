using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class ChildhoodTitle : MonoBehaviour
    {
        private CanvasGroup panel;
        private float age;

        private void OnEnable()
        {
            panel = GetComponent<CanvasGroup>();
            panel.alpha = 0f;
            age = 0f;
        }

        private void Update()
        {
            age += Mathf.Min(Time.unscaledDeltaTime, .1f);
            panel.alpha = Time.timeScale > 0f
                ? Mathf.Clamp01(age / .25f) * (1f - Mathf.InverseLerp(1.7f, 2.45f, age))
                : 0f;
            if (age >= 2.45f)
                gameObject.SetActive(false);
        }
    }
}
