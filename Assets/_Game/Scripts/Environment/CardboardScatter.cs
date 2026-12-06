using UnityEngine;

namespace FamilyPortrait.Environment
{
    // Prefab-authored cardboard pieces. No rigidbodies, colliders or per-break allocations.
    [DisallowMultipleComponent]
    public sealed class CardboardScatter : MonoBehaviour
    {
        [SerializeField] private Transform[] pieces;
        [SerializeField, Min(.01f)] private float duration = .42f;
        private float time;

        private void Update()
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            for (int i = 0; i < pieces.Length; i++)
            {
                float angle = 2.4f * i + .4f;
                Vector3 direction = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float slide = 1f - (1f - t) * (1f - t);
                float rise = t * (1f - t) * (1.55f + i * .12f);
                pieces[i].localPosition = direction * (.09f + slide * (.36f + i * .046f)) +
                    Vector3.up * (.027f + rise + .22f * (1f - t));
                pieces[i].localRotation = Quaternion.Euler((1f - t) * (35f + i * 41f),
                    i * 63f + slide * 29f, (1f - t) * (18f - i * 29f));
            }

            // Keep the flattened cardboard silhouette, not the airborne animation.
            if (t >= 1f)
                enabled = false;
        }
    }
}