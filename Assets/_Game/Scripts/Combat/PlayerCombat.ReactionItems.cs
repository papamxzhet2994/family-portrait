using UnityEngine;
using FamilyPortrait.Childhood;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const float WhiteNoisePeriod = 4.5f;
        private const float StoredScreamPerHealth = .20f, StoredScreamLimit = .60f;
        private const int WhiteNoiseWaveCount = 6;
        private bool roomFight;
        private float noiseClock, storedScream;
        private float nextHurtPulse;

        internal bool LastShotWhiteNoise { get; private set; }
        internal float LastShotStoredScream { get; private set; }
        internal float WhiteNoiseCharge => noiseClock / WhiteNoisePeriod;
        internal float StoredScreamCharge => storedScream / (BuildRecipeEnabled ? .45f : StoredScreamLimit);

        private void ClearExpansionRoomEffects()
        {
            ClearExpansionHits();
            ClearExpansionShots();
            ClearExpansionDemons();
            projectilePool?.ClearExpansionPulses(gameObject);
            FamilyPortrait.Childhood.ExpansionItemArt.ClearEffects();
        }

        internal void SetRoomBattle(bool active)
        {
            if (!active)
            {
                if (breathing || BreathActive)
                    CancelPendingShot();
                ResetToothPulse();
                ClearExpansionRoomEffects();
            }
            if (roomFight == active)
                return;
            roomFight = active;
            noiseClock = storedScream = tinnitusClock = 0f;
            nextHurtPulse = 0f;
            if (!active)
                projectilePool?.ClearOrbits(gameObject);
        }

        private void TickWhiteNoise(float delta)
        {
            if (roomFight && loadout.Has(RunItemLoadout.WhiteNoise))
                noiseClock = Mathf.Min(WhiteNoisePeriod, noiseClock + delta);
        }

        private void StoreScream(DamageHit hit)
        {
            if (roomFight && CanControl && loadout.Has(RunItemLoadout.ScreamingInside))
            {
                storedScream = Mathf.Min(BuildRecipeEnabled ? .45f : StoredScreamLimit, storedScream + (BuildRecipeEnabled ? .15f : StoredScreamPerHealth) * hit.Amount);
                if (HasBuildTrait(BuildAttackTrait.HurtPulse) && projectilePool != null && !Health.IsDead && Time.time >= nextHurtPulse)
                {
                    nextHurtPulse = Time.time + 1.2f;
                    FamilyPortrait.Audio.Stage02Audio.Active?.PlayWhiteNoiseBurst(transform.position, .30f);
                    var pulse = Stats;
                    // On-hit reactions cannot create echoes or procs. The stored scream remains
                    // available for the player's next attack, including the White Noise synergy.
                    pulse.Damage *= BuildRecipeEnabled ? .18f : .24f;
                    pulse.Range = Mathf.Min(pulse.Range, 2.45f);
                    pulse.Radius *= .55f;
                    pulse.Knockback *= .35f;
                    Vector3 center = transform.position + Vector3.up * .86f;
                    for (int i = 0; i < WhiteNoiseWaveCount; i++)
                    {
                        var direction = Quaternion.Euler(0, i * 60f, 0) * transform.forward;
                        projectilePool.SpawnPlayer(center + direction * .11f, direction, gameObject, pulse, false, blockingMask, distorted: true);
                    }
                }
            }
        }

        private void TakeStoredScream(ref PlayerStatValues wave, ref float primaryDamage)
        {
            LastShotStoredScream = storedScream;
            storedScream = 0f;
            wave.Damage *= 1f + LastShotStoredScream;
            primaryDamage *= 1f + LastShotStoredScream;
        }

        private void ReleaseWhiteNoise(Vector3 aimDirection, PlayerStatValues wave)
        {
            bool discharge = LastShotStoredScream > 0f && loadout.Has(RunItemLoadout.ScreamingInside);
            LastShotWhiteNoise = roomFight && loadout.Has(RunItemLoadout.WhiteNoise) &&
                (discharge || noiseClock >= WhiteNoisePeriod);
            if (!LastShotWhiteNoise)
                return;
            noiseClock = 0f;
            if (discharge)
                projectilePool.ClearHostileAt(transform.position, 1.65f);

            // These are supplemental short pulses, not six new scream events.
            // They use the normal pool and collision masks, without chaining on hit.
            wave.Damage *= BuildRecipeEnabled ? .18f : .24f;
            wave.Range = Mathf.Min(wave.Range, 2.7f);
            wave.Radius *= .50f;
            wave.ProjectileSpeed *= .83f;
            wave.Knockback *= .38f;
            Vector3 center = transform.position + Vector3.up * .86f;
            for (int i = 0; i < WhiteNoiseWaveCount; i++)
            {
                float angle = (i + .5f) * (360f / WhiteNoiseWaveCount);
                var direction = Quaternion.AngleAxis(angle, Vector3.up) * aimDirection;
                projectilePool.SpawnPlayer(center + direction * .11f, direction, gameObject, wave, false,
                    blockingMask, distorted: true);
            }
        }
    }
}
