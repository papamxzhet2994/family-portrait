using FamilyPortrait.Art;
using UnityEngine;

namespace FamilyPortrait.Characters
{
    public sealed class HeroVoiceEffect : MonoBehaviour
    {
        [SerializeField] private HeroRig hero;
        [SerializeField] private ScreamWavePreview pulse;
        [SerializeField] private ScreamWaveStyle style = ScreamWaveStyle.Arcs;

        private ScreamWavePreview activePulse;

        private void OnEnable() => hero.ScreamReleased += Release;

        private void OnDisable()
        {
            hero.ScreamReleased -= Release;
            if (activePulse != null)
                activePulse.Stop();
        }

        private void OnDestroy()
        {
            if (activePulse != null)
                Destroy(activePulse.gameObject);
        }

        private void Release()
        {
            if (!hero.TryGetSocket(HeroSocket.Mouth, out Transform mouth))
                return;

            if (activePulse == null)
                activePulse = Instantiate(pulse);

            activePulse.Emit(mouth.position + mouth.forward * 0.04f, mouth.forward, style);
        }
    }
}
