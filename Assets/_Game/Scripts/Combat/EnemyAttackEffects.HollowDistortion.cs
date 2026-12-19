using UnityEngine;
namespace FamilyPortrait.Combat
{
    internal sealed partial class EnemyAttackEffects
    {
        private const string HollowResource = "FPHollowLocal/HollowDistortion";
        private readonly ParticleSystem[] hollowWaves = new ParticleSystem[4];
        private readonly GameObject[] hollowOwners = new GameObject[4];
        private GameObject hollowTemplate;
        private bool hollowLoaded;
        private int hollowNext;

        private void PlayHollowDistortion(GameObject owner, Vector3 position, Vector3 forward, float size, float span)
        {
            if (span < .18f || AccessibilitySettings.FlashIntensity < .65f || CombatVisuals.Density < .54f)
                return;
            if (!hollowLoaded)
            {
                hollowLoaded = true;
                hollowTemplate = Resources.Load<GameObject>(HollowResource);
            }
            if (hollowTemplate == null) return;
            int slot = hollowNext++ & 3;
            var wave = hollowWaves[slot];
            if (wave == null)
            {
                var obj = Instantiate(hollowTemplate, transform);
                obj.name = "Hollow distortion";
                wave = hollowWaves[slot] = obj.GetComponent<ParticleSystem>();
                if (wave == null) { Destroy(obj); return; }
            }
            hollowOwners[slot] = owner;
            wave.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            wave.transform.SetPositionAndRotation(position + forward * Mathf.Min(.23f, span * .24f), Quaternion.LookRotation(forward));
            wave.transform.localScale = Vector3.one * Mathf.Min(size * .9f, span * .46f);
            wave.Play(true);
        }

        private void ClearHollowDistortion(GameObject owner)
        {
            for (int i = 0; i < hollowWaves.Length; i++)
            {
                if (owner != null && hollowOwners[i] != owner) continue;
                if (hollowWaves[i] != null)
                    hollowWaves[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                hollowOwners[i] = null;
            }
        }
    }
}
