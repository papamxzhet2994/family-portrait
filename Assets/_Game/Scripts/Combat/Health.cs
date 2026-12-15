using System;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public readonly struct DamageHit
    {
        public readonly float Amount;
        public readonly Vector3 Knockback;
        public readonly GameObject Source;
        public readonly Vector3 IncomingDirection;

        public DamageHit(float amount, Vector3 knockback, GameObject source, Vector3 incomingDirection = default)
        {
            Amount = amount;
            Knockback = knockback;
            Source = source;
            IncomingDirection = incomingDirection;
        }
    }

    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float maximum = 6f;
        [SerializeField, Min(0f)] private float invulnerability = .8f;

        private float current;
        private float vulnerableAt;
        private bool initialized;
        internal float HostileClockScale { get; set; } = 1f;
        internal float EncounterClockMultiplier { get; set; } = 1f;
        internal float BossClockScale => Mathf.Lerp(1f, HostileClockScale, .5f) *
            Mathf.Lerp(1f, EncounterClockMultiplier, .35f);
        internal bool UnwantedAttention { get; set; }
        internal RunCombatTelemetry RunTelemetry { get; set; }

        public float Max => maximum;
        public float Current => initialized ? current : maximum;
        public bool IsDead => Current <= 0f;
        public bool Invulnerable => !IsDead && Time.time < vulnerableAt;
        public bool DamageEnabled { get; set; } = true;

        public event Action<Health> Changed;
        public event Action<Health> Died;
        internal event Action<Health> Healed;
        public event Action<DamageHit> Hit;
        public event Action<Health> SavedFromDeath;
        // A reserve is evaluated only for otherwise lethal damage, before any observer sees zero HP.
        internal Func<float> LethalReserve { private get; set; }
        internal Func<DamageHit, float> IncomingScale { private get; set; }
        internal Func<bool> AbsorbHit { private get; set; }

        private void Awake()
        {
            if (!initialized)
                Configure(maximum, invulnerability);
        }

        public void Configure(float max, float invulnerability)
        {
            maximum = Mathf.Max(.1f, max);
            this.invulnerability = Mathf.Max(0f, invulnerability);
            current = maximum;
            initialized = true;
            vulnerableAt = 0f;
            Changed?.Invoke(this);
        }

        // Recompute the run's HP cap without accidentally resetting current health/invulnerability.
        internal void RestoreCheckpoint(float max, float protection, float hp)
        {
            maximum = Mathf.Max(.1f, max);
            invulnerability = Mathf.Max(0, protection);
            current = Mathf.Clamp(hp, 0, maximum);
            initialized = true;
            vulnerableAt = 0;
            Changed?.Invoke(this);
        }

        public void SetMaximum(float max)
        {
            if (!initialized)
            {
                Configure(max, invulnerability);
                return;
            }

            maximum = Mathf.Max(.1f, max);
            current = Mathf.Min(current, maximum);
            Changed?.Invoke(this);
        }

        public bool ApplyDamage(float damage, Vector3 knockback, GameObject source = null) =>
            ApplyDirectedDamage(damage, knockback, source, default);

        internal bool ApplyDirectedDamage(float damage, Vector3 knockback, GameObject source, Vector3 incomingDirection) =>
            ApplyAttributedDamage(damage, knockback, source, incomingDirection, default);

        internal bool ApplyAttributedDamage(float damage, Vector3 knockback, GameObject source, Vector3 incomingDirection,
            RunDamageOrigin origin)
        {
            if (!initialized)
                Configure(maximum, invulnerability);
            if (!DamageEnabled || IsDead || Invulnerable || !(damage > 0f))
                return false;

            if (AbsorbHit?.Invoke() == true)
            {
                vulnerableAt = Time.time + Mathf.Max(.35f, invulnerability);
                return false; // No HP change, reaction effect or lethal reserve is consumed.
            }

            incomingDirection = incomingDirection.sqrMagnitude > .0001f ? incomingDirection : knockback;
            float scale = IncomingScale != null
                ? Mathf.Clamp(IncomingScale(new DamageHit(damage, knockback, source, incomingDirection)), .05f, 1f) : 1f;
            float actual = Mathf.Min(damage * scale, current);
            float reserve = actual >= current ? LethalReserve?.Invoke() ?? 0f : 0f;
            bool saved = reserve > 0f;
            current = saved ? Mathf.Min(reserve, maximum) : current - actual;
            vulnerableAt = Time.time + (saved ? Mathf.Max(invulnerability, 1.2f) : invulnerability);
            var hit = new DamageHit(actual, knockback * scale, source, incomingDirection);
            RunCombatTelemetry.Record(this, hit, !saved && current <= 0f, origin);
            Hit?.Invoke(hit);
            Changed?.Invoke(this);
            if (saved)
                SavedFromDeath?.Invoke(this);
            else if (IsDead)
                Died?.Invoke(this);
            return true;
        }

        // An agreed price isn't a hit: no invulnerability, knockback or lethal-reserve consumption.
        internal bool CanSpendHealth(float amount, float remaining) =>
            amount > 0f && Current - amount >= Mathf.Max(.1f, remaining);

        internal bool TrySpendHealth(float amount, float remaining)
        {
            if (!CanSpendHealth(amount, remaining))
                return false;
            current = Current - amount;
            initialized = true;
            Changed?.Invoke(this);
            return true;
        }

        // A self-spent combatant is not a player kill and does not send on-hit procs.
        internal void ExpireFromOwnAbility()
        {
            if (IsDead)
                return;
            initialized = true;
            current = 0f;
            Changed?.Invoke(this);
            Died?.Invoke(this);
        }

        public void Heal(float amount)
        {
            if (IsDead || !(amount > 0f))
                return;
            if (!initialized)
                Configure(maximum, invulnerability);
            float next = Mathf.Min(current + amount, maximum);
            if (Mathf.Approximately(next, current))
                return;
            current = next;
            Changed?.Invoke(this);
            Healed?.Invoke(this);
        }
    }
}
