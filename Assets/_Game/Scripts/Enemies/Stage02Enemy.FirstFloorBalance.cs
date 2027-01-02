using UnityEngine;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Floors;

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

        // Applied once after room HP and difficulty. Keep damage per hit and
        // use movement and the intervals between attacks to control pressure.
        private void TuneRoomPace()
        {
            if (overrideTuning) return;
            if (archetype == Archetype.Popper)
            {
                // Starts a short committed run outside the blast radius.
                profile.reach = PopperRadius + .61f;
                profile.attack = .48f;
            }
            if (archetype is Archetype.Splitter or Archetype.SplitterWhelp &&
                player.TryGetComponent(out CharacterController target))
            {
                // Their needles used to stop inside the two colliding capsules.
                float contact = body.Radius + target.radius + target.skinWidth + .025f;
                profile.impactRadius = Mathf.Max(profile.impactRadius, contact);
            }
            float pace = archetype switch
            {
                Archetype.Watcher or Archetype.Mockery or Archetype.Spitter => 1.28f,
                Archetype.Tantrum or Archetype.Toy or Archetype.Dustling => 1.22f,
                Archetype.Crawler or Archetype.Mite => 1.08f,
                _ => 1.13f
            };
            profile.move *= pace;
            profile.shotSpeed *= 1.08f;
            profile.recovery *= IsMinorEnemy ? .66f : UsesFirstFloorPressure || IsChildhoodII ? .73f : .58f;
            profile.releaseDelay *= CombatBackline ? .74f : .68f;
        }

        private DifficultyDefinition tacticalDifficulty;
        private ProceduralEncounterTuning.Actor tacticalActor;
        internal void EnableTacticalBalance(DifficultyDefinition rules, ProceduralEncounterTuning.Actor actor)
        {
            if (!activated)
            {
                tacticalDifficulty = rules;
                tacticalActor = actor;
            }
        }

        private void TuneTacticalBalance()
        {
            if (tacticalDifficulty == null) return;
            float old = profile.health;
            // Apply this recipe even to the earlier classic prefabs with serialized tuning overrides.
            // Earlier runs, School, previews and authored challenge encounters keep their original values.
            float hp = tacticalActor != null && tacticalActor.tacticalHealth > 0f ? tacticalActor.tacticalHealth : old;
            profile.health = hp;
            health.Configure(Mathf.Max(1f, health.Max * hp / old), .05f);
            bool heavy = tacticalActor != null ? tacticalActor.tacticalHeavy :
                archetype is Archetype.Toy or Archetype.Tantrum or Archetype.Popper or Archetype.Grudge or Archetype.BrokenDoll;
            profile.damage = heavy || variant == EnemyVariant.Elite ? tacticalDifficulty.TacticalHeavyDamage : tacticalDifficulty.TacticalRegularDamage;
            profile.move *= tacticalDifficulty.TacticalEnemyPace * (tacticalActor?.tacticalMoveMultiplier ?? 1f);
            if (overrideTuning && archetype <= Archetype.Tantrum)
            {
                // The old classic prefab override bypassed both room pace and the recipe-6 balance.
                // Keep its animation/weapon reach and readable tell, but reduce passive recovery.
                profile.warning *= .94f;
                profile.recovery *= .84f;
                profile.releaseDelay *= .90f;
                receivedImpulseScale = FirstFloorTuning(archetype).resistance;
            }
            profile.recovery *= tacticalDifficulty.TacticalEnemyRecovery;
            profile.releaseDelay *= tacticalDifficulty.TacticalEnemyRecovery;
            // Preserve the actor's telegraph, and prevent easy infinite stagger by stock scream.
            profile.warning = Mathf.Max(.40f, profile.warning);
            receivedImpulseScale *= .90f;
        }

        private float receivedImpulseScale = 1f;
    }
}
