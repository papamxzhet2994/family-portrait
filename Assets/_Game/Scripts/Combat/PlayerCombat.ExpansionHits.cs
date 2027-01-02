using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const string SoundCollapseId = "sound_collapse";
        private const string DeadChannelId = "dead_channel";
        private const string PressurePointId = "pressure_point";
        private const string DamagedEardrumId = "damaged_eardrum";
        private const string AftershockId = "aftershock";

        private const int PressureMaximum = 3;
        private const float PressureWindow = 1.55f;
        private const float CollapseRadius = 2.08f;
        private const float CollapseDuration = .42f;
        private const float AftershockDelay = .39f;
        private const float AftershockRadius = 1.34f;

        private struct ExpansionImpact
        {
            internal bool Occupied, Collapse, Aftershock, Channel;
            internal Vector3 Center;
            internal Stage02Room Room;
            internal int Wave;
            internal float Age, PullAt, Damage;
        }

        // Secondary emissions never use the primary projectile branch. Bound the total count and
        // spatial queries separately; wide and fast older builds can still fire every pulse.
        private readonly ExpansionImpact[] expansionImpacts = new ExpansionImpact[6];
        private readonly Collider[] expansionContacts = new Collider[48];
        private readonly Health[] expansionRecipients = new Health[48];
        private readonly RaycastHit[] expansionCover = new RaycastHit[32];
        private readonly Stage02Enemy[] expansionSlowed = new Stage02Enemy[24];
        private Health pressureTarget;
        private float pressureUntil, nextCollapseAt, nextAftershockAt, nextEardrumCue;
        private int pressureStacks, channelCounter;

        internal float AdjustExpansionHit(Health target, float damage, float traveled)
        {
            if (!roomFight || !(damage > 0f) || target == null)
                return damage;
            bool eardrum = loadout.Has(DamagedEardrumId);
            bool pressure = target == pressureTarget && Time.time <= pressureUntil && loadout.Has(PressurePointId);
            if ((!eardrum && !pressure) || !IsExpansionOpponent(target))
                return damage;

            if (eardrum)
                damage *= BuildRecipeEnabled ? Mathf.Lerp(1.38f,.75f,Mathf.InverseLerp(.60f,7.7f,traveled)) : EardrumMultiplier(traveled);
            if (pressure)
                damage *= BuildRecipeEnabled ? 1f + Mathf.Clamp(pressureStacks,0,PressureMaximum) * (IsExpansionEnemy(target) ? .085f : .05f) :
                    PressureMultiplier(pressureStacks, !IsExpansionEnemy(target));
            return damage;
        }

        internal static float EardrumMultiplier(float distance) => Mathf.Lerp(1.62f, .75f,
            Mathf.InverseLerp(.60f, 7.7f, distance));

        internal static float PressureMultiplier(int stacks, bool boss) =>
            1f + Mathf.Clamp(stacks, 0, PressureMaximum) * (boss ? .075f : .115f);

        internal void OnExpansionHit(Health target, Vector3 contact, float actualDamage, float traveled)
        {
            if (!roomFight || !CanControl || !(actualDamage > 0f))
                return;
            bool pressure = loadout.Has(PressurePointId), eardrum = loadout.Has(DamagedEardrumId);
            bool channelOwned = loadout.Has(DeadChannelId);
            bool collapse = Time.time >= nextCollapseAt && loadout.Has(SoundCollapseId);
            bool aftershock = Time.time >= nextAftershockAt && loadout.Has(AftershockId);
            if ((!pressure && !eardrum && !channelOwned && !collapse && !aftershock) || !IsExpansionOpponent(target))
                return;
            Vector3 center = new(contact.x, target.transform.position.y, contact.z);
            Vector3 direction = Vector3.ProjectOnPlane(center - transform.position, Vector3.up).normalized;
            if (direction.sqrMagnitude < .01f)
                direction = Vector3.forward;

            if (pressure)
            {
                int previous = target == pressureTarget && Time.time <= pressureUntil ? pressureStacks : 0;
                pressureStacks = Mathf.Min(PressureMaximum, previous + 1);
                pressureTarget = target;
                pressureUntil = Time.time + PressureWindow;
                if (previous != pressureStacks && pressureStacks is (1 or PressureMaximum))
                    ExpansionItemArt.Play(PressurePointId, center, direction, .46f);
            }

            if (eardrum && traveled >= 0f && Time.time >= nextEardrumCue)
            {
                // A close impact cue follows the distance the wave actually traveled, not Adam's
                // position when it hits. Stepping forward cannot falsely sell a long-range strike.
                float emphasis = Mathf.InverseLerp(1.34f, 1.62f, EardrumMultiplier(traveled));
                if (emphasis > 0f)
                {
                    nextEardrumCue = Time.time + .12f;
                    ExpansionItemArt.Play(DamagedEardrumId, center, direction, Mathf.Lerp(.48f, .68f, emphasis));
                }
            }

            var enemy = target.GetComponentInParent<Stage02Enemy>();
            bool channel = false;
            if (channelOwned && enemy != null && !enemy.IsDefeated)
            {
                channel = channelCounter == 0;
                channelCounter = (channelCounter + 1) % 3;
                if (channel)
                {
                    SlowExpansionEnemy(enemy, .63f, 1.15f, carried: false);
                    ExpansionItemArt.Play(DeadChannelId, center, direction, .64f);
                }
            }

            var secondBoss = target.GetComponentInParent<Stage04BossEncounter>();
            if (channelOwned && secondBoss != null && target.DamageEnabled && !target.IsDead)
            {
                channel = channelCounter == 0;
                channelCounter = (channelCounter + 1) % 3;
                if (channel)
                {
                    secondBoss.ApplyChannelSlow(1.05f);
                    ExpansionItemArt.Play(DeadChannelId, center, direction, .56f);
                }
            }

            if (!collapse && !aftershock)
                return;

            Stage02Room room = target.GetComponentInParent<Stage02Room>();
            if (room != null && (room.State != Stage02Room.Progress.Active || room.BetweenWaves))
                return;
            for (int i = 0; i < expansionImpacts.Length; i++)
            {
                if (expansionImpacts[i].Occupied)
                    continue;
                expansionImpacts[i] = new ExpansionImpact
                {
                    Occupied = true,
                    Collapse = collapse,
                    Aftershock = aftershock,
                    Channel = channel,
                    Center = center,
                    Room = room,
                    Wave = room != null ? room.ChallengeWave : 0,
                    Damage = BuildRecipeEnabled ? Mathf.Clamp(.50f + .30f * actualDamage,.75f,5.5f) : Mathf.Clamp(.58f + .38f * actualDamage, .86f, 7f)
                };
                if (collapse)
                {
                    nextCollapseAt = Time.time + .30f;
                    ExpansionItemArt.Play(SoundCollapseId, center, direction, CollapseRadius);
                }
                if (aftershock)
                {
                    nextAftershockAt = Time.time + .24f;
                    ExpansionItemArt.PlayAftershockLeadIn(center, direction, AftershockRadius, AftershockDelay);
                }
                break;
            }
        }

        private void TickExpansionHits(float dt)
        {
            if (!roomFight || dt <= 0f)
                return;
            for (int i = 0; i < expansionImpacts.Length && roomFight; i++)
            {
                var value = expansionImpacts[i];
                if (!value.Occupied)
                    continue;
                if (!ExpansionAreaIsCurrent(value))
                {
                    expansionImpacts[i] = default;
                    continue;
                }
                value.Age += dt;
                bool pull = value.Collapse && value.Age <= CollapseDuration && value.Age >= value.PullAt;
                if (pull)
                    value.PullAt = value.Age + .062f;
                bool detonate = value.Aftershock && value.Age >= AftershockDelay;
                if (detonate)
                    value.Aftershock = false;
                if (value.Age >= CollapseDuration)
                    value.Collapse = false;
                value.Occupied = value.Collapse || value.Aftershock;
                // Write before invoking Health, since killing the last opponent can end the room.
                expansionImpacts[i] = value.Occupied ? value : default;

                if (pull)
                    PullExpansionOpponents(value);
                if (detonate && roomFight)
                    DetonateExpansionImpact(value);
            }
        }

        private void PullExpansionOpponents(ExpansionImpact area)
        {
            int count = FillExpansionRecipients(area, CollapseRadius);
            for (int i = 0; i < count; i++)
            {
                Health victim = expansionRecipients[i];
                expansionRecipients[i] = null;
                if (victim == null || !CanExpansionReach(area.Center, victim))
                    continue;
                var enemy = victim.GetComponentInParent<Stage02Enemy>();
                if (enemy == null || enemy.IsDefeated)
                    continue;
                // When paired with Dead Channel, the pull transports the brief movement lockout
                // to neighbours instead of adding more projectiles or more damage.
                if (area.Channel)
                    SlowExpansionEnemy(enemy, .78f, .44f, carried: true);
                enemy.PullExpansionImpact(area.Center);
            }
        }

        private void DetonateExpansionImpact(ExpansionImpact area)
        {
            ExpansionItemArt.Play(AftershockId, area.Center, Vector3.forward, AftershockRadius);
            int count = FillExpansionRecipients(area, AftershockRadius);
            for (int i = 0; i < count; i++)
            {
                Health victim = expansionRecipients[i];
                expansionRecipients[i] = null;
                if (!roomFight || !ExpansionAreaIsCurrent(area) || victim == null ||
                    !CanExpansionReach(area.Center, victim))
                    continue;
                Vector3 direction = Vector3.ProjectOnPlane(victim.transform.position - area.Center, Vector3.up).normalized;
                // This path respects armor, invulnerability, statistics and room clear rules, but
                // intentionally never calls any primary impact or projectile-synergy hooks.
                victim.ApplyDirectedDamage(area.Damage, direction * .84f, gameObject, direction);
            }
        }

        private static bool ExpansionAreaIsCurrent(ExpansionImpact area) => area.Room == null
            ? ReferenceEquals(area.Room, null)
            : area.Room.State == Stage02Room.Progress.Active && !area.Room.BetweenWaves &&
                area.Wave == area.Room.ChallengeWave;

        private int FillExpansionRecipients(ExpansionImpact area, float radius)
        {
            float square = radius * radius;
            int count = 0;
            if (area.Room != null)
            {
                // Use the room's authored live wave. Many decoration colliders, hitbox shapes
                // and their ordering cannot crowd an actual enemy out of a physics query.
                var roster = area.Room.ActiveCombatEnemies;
                if (roster != null)
                    foreach (var enemy in roster)
                        if (enemy != null && !enemy.IsDefeated)
                            Offer(enemy.EnemyHealth);
                if (area.Room.Boss != null)
                    Offer(area.Room.Boss.Health);
            }
            else
            {
                // Choreography previews may mount actors without a Stage02Room.
                int contacts = Physics.OverlapSphereNonAlloc(area.Center + Vector3.up * .62f, radius + .30f,
                    expansionContacts, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < contacts; i++)
                {
                    Collider collider = expansionContacts[i];
                    expansionContacts[i] = null;
                    Health actor = collider != null ? collider.GetComponentInParent<Health>() : null;
                    if (actor != null && actor.GetComponentInParent<Stage02Room>() == null && IsExpansionOpponent(actor))
                        Offer(actor);
                }
            }
            return count;

            void Offer(Health actor)
            {
                if (count >= expansionRecipients.Length || actor == null || actor.IsDead ||
                    !actor.DamageEnabled || !actor.isActiveAndEnabled)
                    return;
                Vector3 offset = actor.transform.position - area.Center;
                if (Mathf.Abs(offset.y) > 1.3f || Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude > square)
                    return;
                for (int r = 0; r < count; r++)
                    if (expansionRecipients[r] == actor)
                        return;
                expansionRecipients[count++] = actor;
            }
        }

        private bool CanExpansionReach(Vector3 origin, Health target)
        {
            const float height = .65f;
            Vector3 from = origin + Vector3.up * height;
            Vector3 offset = target.transform.position + Vector3.up * height - from;
            float length = offset.magnitude;
            if (length < .025f)
                return true;
            int hits = Physics.RaycastNonAlloc(from, offset / length, expansionCover, length, blockingMask,
                QueryTriggerInteraction.Ignore);
            if (hits == expansionCover.Length)
                return false;
            for (int i = 0; i < hits; i++)
            {
                var collider = expansionCover[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform) ||
                    collider.transform.IsChildOf(target.transform))
                    continue;
                Health owner = collider.GetComponentInParent<Health>();
                // Bodies do not shield neighbours from an area wave, but a solid destructible
                // is still cover. Trigger-only props were filtered by the query.
                if (owner == target || IsExpansionOpponent(owner))
                    continue;
                return false;
            }
            return true;
        }

        private void SlowExpansionEnemy(Stage02Enemy enemy, float rate, float duration, bool carried)
        {
            int available = -1;
            for (int s = 0; s < expansionSlowed.Length; s++)
            {
                var current = expansionSlowed[s];
                if (current == enemy)
                {
                    available = s;
                    break;
                }
                if (available < 0 && (current == null || !current.HasExpansionDisruption))
                    available = s;
            }
            if (available >= 0)
            {
                expansionSlowed[available] = enemy;
                enemy.ApplyExpansionDisruption(rate, duration, carried);
            }
        }

        private void ClearExpansionHits()
        {
            pressureTarget = null;
            pressureStacks = channelCounter = 0;
            pressureUntil = nextCollapseAt = nextAftershockAt = nextEardrumCue = 0f;
            System.Array.Clear(expansionImpacts, 0, expansionImpacts.Length);
            System.Array.Clear(expansionRecipients, 0, expansionRecipients.Length);
            System.Array.Clear(expansionContacts, 0, expansionContacts.Length);
            System.Array.Clear(expansionCover, 0, expansionCover.Length);
            for (int i = 0; i < expansionSlowed.Length; i++)
            {
                if (expansionSlowed[i] != null)
                    expansionSlowed[i].ClearExpansionDisruption();
                expansionSlowed[i] = null;
            }
        }

        private static bool IsExpansionEnemy(Health target) => target.GetComponentInParent<Stage02Enemy>() != null;

        private static bool IsExpansionOpponent(Health target) => target != null &&
            (IsExpansionEnemy(target) || target.GetComponentInParent<BossEncounter>() != null ||
            target.GetComponentInParent<BigMouth>() != null || target.GetComponentInParent<NoSignalBoss>() != null ||
            target.GetComponentInParent<MrCuddlesBoss>() != null);
    }
}
