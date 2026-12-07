using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal sealed class CassetteAmplifier
    {
        internal const string PropName = "CassetteRecorder";
        private readonly Transform recorder;
        private Light pilot;
        internal bool IsOn { get; private set; }
        internal Vector3 Position => recorder.position;

        internal CassetteAmplifier(Transform recorder) => this.recorder = recorder;

        internal bool IsNearby(PlayerCombat player) =>
            !IsOn && recorder != null && recorder.gameObject.activeInHierarchy && player.CanControl &&
            RunPickup.Within(player.transform, recorder.position, 1.75f);

        internal void SetPowered(bool powered)
        {
            IsOn = powered;
            if (powered && pilot == null)
            {
                pilot = new GameObject("Cassette · amber pilot").AddComponent<Light>();
                pilot.transform.SetParent(recorder, false);
                pilot.transform.localPosition = new Vector3(0f, .29f, -.10f);
                pilot.type = LightType.Point;
                pilot.color = new Color(1f, .66f, .32f);
                pilot.range = 1.6f;
                pilot.intensity = 1.1f;
                pilot.shadows = LightShadows.None;
            }
            if (pilot != null)
                pilot.enabled = powered;
        }
    }
}
