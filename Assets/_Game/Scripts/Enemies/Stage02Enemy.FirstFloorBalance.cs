using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private bool firstFloorBalance;

        internal bool UsesFirstFloorBalance => firstFloorBalance;

        // The room director opts in before Activate; older snapshots and arena scripts keep their old profiles.
        internal void EnableFirstFloorBalance()
        {
            if (!activated && !IsChildhoodII)
                firstFloorBalance = true;
        }

        // Values include post-strike lockout, not just animation recovery. Avoid lowering readability
        // windows to make Hard harder: its existing encounter clock and room composition still apply.
        private static (float hp, float pace, float warning, float rest, float shove, float resistance)
            FirstFloorTuning(Archetype archetype) => archetype switch
        {
            Archetype.Whisper => (6.6f, 1.96f, .46f, .68f, 2.15f, 1.02f),
            Archetype.Watcher => (8.8f, 1.26f, .57f, 1.06f, 1.30f, .94f),
            Archetype.Toy => (12.2f, 1.43f, .62f, .78f, 2.55f, .72f),
            Archetype.Crawler => (5.7f, 2.43f, .43f, .70f, 1.75f, 1.20f),
            Archetype.Mockery => (10.4f, .91f, .65f, 1.17f, 1.25f, .88f),
            Archetype.Tantrum => (13.5f, 1.13f, .57f, .78f, 2.15f, .70f),
            Archetype.Mite => (3.15f, 2.90f, .37f, .55f, 1.35f, 1.20f),
            Archetype.Fly => (3.85f, 2.37f, .41f, .63f, 1.30f, 1.17f),
            Archetype.Dustling => (3.5f, 1.17f, .35f, .72f, .95f, 1.12f),
            Archetype.WindUp => (6.2f, 1.66f, .49f, .73f, 2.05f, .86f),
            Archetype.Tick => (5.35f, 1.78f, .52f, .76f, 1.55f, 1.11f),
            Archetype.Spitter => (5.45f, 1.42f, .53f, 1.26f, 1.05f, 1.00f),
            Archetype.Popper => (4.65f, 1.60f, .82f, .57f, 1.95f, 1.10f),
            Archetype.Splitter => (4.9f, 1.36f, .39f, .69f, 1.19f, 1.05f),
            Archetype.SplitterWhelp => (1.7f, 1.57f, .39f, .71f, .88f, 1.23f),
            _ => default
        };

        private void TuneFirstFloorBalance()
        {
            if (!firstFloorBalance || overrideTuning)
                return;
            var tuning = FirstFloorTuning(archetype);
            if (tuning.hp <= 0f)
                return;

            // Preserve any variant and challenge multiplier already applied to the live actor.
            float maximum = health.Max * tuning.hp / profile.health;
            profile.health = tuning.hp;
            profile.move = tuning.pace;
            profile.warning = tuning.warning;
            profile.releaseDelay = tuning.rest;
            profile.knockback = tuning.shove;
            // Keep a hit at one heart unit. Pressure comes from the attack, not a surprise damage multiplier.
            profile.damage = 1f;
            receivedImpulseScale = tuning.resistance;
            health.Configure(Mathf.Max(1f, maximum), .05f);
        }

        private float receivedImpulseScale = 1f;
    }
}
