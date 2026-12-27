using UnityEngine;

namespace FamilyPortrait.Enemies
{
    // Cosmetic rig.  The combat body never reads the strings or their attachment points.
    [DefaultExecutionOrder(80), DisallowMultipleComponent]
    public sealed class PuppetStrings : MonoBehaviour
    {
        private const int Samples = 7;

        [SerializeField] private Transform crossbar;
        [SerializeField] private Transform[] anchors;
        [SerializeField] private LineRenderer[] threads;
        [SerializeField] private Vector3[] pegs;

        // Also used by the editor's sampled motion review, where LateUpdate is not running.
        public void Refresh()
        {
            if (crossbar == null || anchors == null || threads == null || pegs == null)
                return;
            int count = Mathf.Min(anchors.Length, Mathf.Min(threads.Length, pegs.Length));
            for (int i = 0; i < count; i++)
            {
                var thread = threads[i];
                var anchor = anchors[i];
                if (thread == null || anchor == null)
                    continue;

                var frame = thread.transform;
                Vector3 first = frame.InverseTransformPoint(crossbar.TransformPoint(pegs[i]));
                Vector3 last = frame.InverseTransformPoint(anchor.position);
                float span = Vector3.Distance(first, last);
                float slack = Mathf.Lerp(.16f, .013f, Mathf.InverseLerp(.36f, .81f, span));
                Vector3 bend = new((last.x - first.x) * .10f, -slack, -slack * .45f);
                if (thread.positionCount != Samples)
                    thread.positionCount = Samples;

                for (int j = 0; j < Samples; j++)
                {
                    float t = (float)j / (Samples - 1);
                    thread.SetPosition(j, Vector3.Lerp(first, last, t) + 4f * t * (1f - t) * bend);
                }
            }
        }

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();
    }
}
