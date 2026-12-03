using FamilyPortrait.Art;
using UnityEngine;
using UnityEngine.Playables;

namespace FamilyPortrait.Cinematics
{
    [DisallowMultipleComponent]
    public sealed class IntroPulseCue : MonoBehaviour
    {
        [SerializeField] private PlayableDirector director;
        [SerializeField] private Transform mouth;
        [SerializeField] private Vector3 aim;
        [SerializeField] private ScreamWavePreview pulse;
        [SerializeField] private float startTime;

        private void LateUpdate()
        {
            if (!director.playableGraph.IsValid())
            {
                pulse.Stop();
                return;
            }

            Vector3 direction = (aim - mouth.position).normalized;
            pulse.Sample(mouth.position + direction * .045f, direction, ScreamWaveStyle.Arcs,
                (float)director.time - startTime);
        }
    }
}
