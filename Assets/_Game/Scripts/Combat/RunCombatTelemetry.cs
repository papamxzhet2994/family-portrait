using System;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    // Captured at launch as well as read at the hit. The pool can finish a flight
    // after its speaker, companion, or enemy has already left the scene.
    internal readonly struct RunDamageOrigin
    {
        internal readonly RunCombatTelemetry Hero;
        internal readonly string Attacker, Kind;

        internal RunDamageOrigin(RunCombatTelemetry hero, string attacker, string kind)
        {
            Hero = hero;
            Attacker = attacker;
            Kind = kind;
        }
    }

    /// <summary>Damage and source identifiers for one Adam instance. All callbacks run on Unity's main thread.</summary>
    public sealed class RunCombatTelemetry : IDisposable
    {
        private Health playerHealth;

        public float DamageDealt { get; private set; }
        public float DamageTaken { get; private set; }
        public int Kills { get; private set; }
        public string LastAttackerId { get; private set; }
        public string DeathReason { get; private set; }

        public RunCombatTelemetry(PlayerCombat player)
        {
            if (player == null)
                throw new ArgumentNullException(nameof(player));
            playerHealth = player.Health;
            if (playerHealth == null)
                throw new InvalidOperationException("Run combat telemetry requires Adam's Health component.");
            playerHealth.RunTelemetry = this;
        }

        public void Restore(float damageDealt, float damageTaken, string lastAttackerId, string deathReason = null, int kills = 0)
        {
            DamageDealt = FiniteNonnegative(damageDealt);
            DamageTaken = FiniteNonnegative(damageTaken);
            LastAttackerId = StableId(lastAttackerId);
            DeathReason = StableId(deathReason);
            Kills = Math.Max(0, kills);
        }

        public void SetDeathReason(string reason) => DeathReason = StableId(reason);

        public void Dispose()
        {
            if (playerHealth != null && ReferenceEquals(playerHealth.RunTelemetry, this))
                playerHealth.RunTelemetry = null;
            playerHealth = null;
        }

        private bool Live => playerHealth != null && ReferenceEquals(playerHealth.RunTelemetry, this);

        internal static void BindSource(GameObject source, PlayerCombat owner)
        {
            if (source == null)
                return;
            var marker = source.GetComponent<RunDamageOwner>() ?? source.AddComponent<RunDamageOwner>();
            marker.Owner = owner;
        }

        internal static RunDamageOrigin Identify(GameObject source)
        {
            if (source == null)
                return new RunDamageOrigin(null, "unknown", "unknown");

            var marker = source.GetComponentInParent<RunDamageOwner>();
            PlayerCombat player = marker != null ? marker.Owner : source.GetComponentInParent<PlayerCombat>();
            if (player != null)
                return new RunDamageOrigin(player.Health?.RunTelemetry, "adam", "self");
            if (IdentifyOpponent(source, out string opponent, out string kind))
                return new RunDamageOrigin(null, opponent, kind);
            if (source.GetComponentInParent<ChildhoodElectricalFault>() != null)
                return new RunDamageOrigin(null, "electrical_fault", "hazard");
            if (source.GetComponentInParent<ToyChest>() != null)
                return new RunDamageOrigin(null, "toy_chest", "hazard");
            return new RunDamageOrigin(null, "unknown", "unknown");
        }

        internal static void Record(Health victim, DamageHit hit, bool lethal, RunDamageOrigin origin)
        {
            float amount = FiniteNonnegative(hit.Amount);
            if (amount <= 0f)
                return;
            if (origin.Kind == null)
                origin = Identify(hit.Source);
            var receiver = victim.RunTelemetry;
            if (receiver != null && receiver.Live)
            {
                receiver.DamageTaken = Add(receiver.DamageTaken, amount);
                receiver.LastAttackerId = origin.Attacker;
                if (lethal)
                    receiver.DeathReason = origin.Kind;
            }

            var owner = origin.Hero;
            if (owner != null && owner.Live && receiver != owner &&
                IdentifyOpponent(victim.gameObject, out _, out _))
            {
                owner.DamageDealt = Add(owner.DamageDealt, amount);
                // Only final blows from Adam or his emitters count; hazards do not.
                if (lethal && owner.Kills < int.MaxValue)
                    owner.Kills++;
            }
        }

        private static bool IdentifyOpponent(GameObject actor, out string id, out string kind)
        {
            if (actor.GetComponentInParent<Stage02Enemy>() is Stage02Enemy enemy)
            {
                id = enemy.BaseBestiaryId;
                kind = "enemy";
                return true;
            }
            if (actor.GetComponentInParent<BossEncounter>() is BossEncounter boss)
            {
                id = boss.EncounterId;
                kind = "boss";
                return true;
            }

            // Preview and isolated tests can mount the boss body without its room encounter.
            id = actor.GetComponentInParent<BigMouth>() != null ? "big_mouth" :
                actor.GetComponentInParent<NoSignalBoss>() != null ? "no_signal" :
                actor.GetComponentInParent<MrCuddlesBoss>() != null ? "mr_cuddles" : null;
            kind = id != null ? "boss" : null;
            return id != null;
        }

        private static float Add(float first, float second) =>
            (float)Math.Min(float.MaxValue, (double)first + second);

        private static float FiniteNonnegative(float value) =>
            float.IsInfinity(value) || float.IsNaN(value) ? 0f : Math.Max(0f, value);

        private static string StableId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 64)
                return null;
            foreach (char ch in value)
                if (!(ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-' or '.'))
                    return null;
            return value;
        }
    }
}
