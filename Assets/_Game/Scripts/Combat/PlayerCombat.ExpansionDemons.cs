using FamilyPortrait.Characters;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const string InnerDemonsId = "inner_demons";
        private const int DemonLimit = 2, DemonAttackLimit = 5;
        private const float DemonLifetime = 6.8f, DemonReach = 5.8f;
        private readonly RunDemon[] expansionDemons = new RunDemon[DemonLimit];

        private struct RunDemon
        {
            public GameObject Actor;
            public Transform Mask;
            public Stage02Room Room;
            public float Age, FireAt, KickAt, Angle;
            public int Remaining;
        }

        // Called only for a lethal primary projectile. Delayed echoes, companions, reactions,
        // pulses sent by these shades and non-combat targets cannot recursively make allies.
        internal void OnExpansionDefeat(Health target)
        {
            if (!roomFight || !CanControl || projectilePool == null || !OwnsItem(InnerDemonsId) ||
                target == null || !target.IsDead ||
                target.GetComponentInParent<Stage02Enemy>() is not Stage02Enemy enemy || enemy.IsSplitterWhelp ||
                enemy.GetComponentInParent<Stage02Room>() is not Stage02Room room ||
                room.State != Stage02Room.Progress.Active || (!room.BetweenWaves && !HasAnotherDemonTarget(room, enemy)))
                return;

            uint key = DemonIdentity(room.ExpansionEncounterSeed, enemy.transform, room.transform,
                (int)enemy.EnemyType);
            if (key % 100u >= Mathf.RoundToInt(Stats.EffectChance * 100f))
                return;

            for (int i = 0; i < expansionDemons.Length; i++)
            {
                if (expansionDemons[i].Actor != null)
                    continue;
                var actor = new GameObject("Inner Demons · temporary shade");
                actor.transform.SetParent(room.transform, true);
                actor.transform.position = enemy.transform.position;
                RunCombatTelemetry.BindSource(actor, this);
                Transform art = ExpansionCharacterLook.MakeShade(actor.transform, (int)enemy.EnemyType % 3);
                expansionDemons[i] = new RunDemon
                {
                    Actor = actor, Mask = art, Room = room, FireAt = .43f, KickAt = -1f,
                    Remaining = DemonAttackLimit, Angle = (key % 3600u) * (Mathf.PI / 1800f)
                };
                ExpansionItemArt.Play(InnerDemonsId, actor.transform.position, transform.forward, .57f);
                return;
            }
        }

        private static bool HasAnotherDemonTarget(Stage02Room room, Stage02Enemy defeated)
        {
            foreach (var actor in room.ActiveCombatEnemies)
                if (actor != null && actor != defeated && actor.isActiveAndEnabled &&
                    actor.EnemyHealth is Health enemy && !enemy.IsDead)
                    return true;
            return false;
        }

        private static uint DemonIdentity(int roomSeed, Transform enemy, Transform room, int kind)
        {
            uint state = unchecked((uint)roomSeed ^ ((uint)kind + 1u) * 0x9E3779B9u);
            for (Transform cursor = enemy; cursor != null && cursor != room; cursor = cursor.parent)
                state = unchecked((state ^ ((uint)cursor.GetSiblingIndex() + 1u)) * 0x01000193u);
            unchecked
            {
                state ^= state >> 16;
                state *= 0x7FEB352Du;
                state ^= state >> 15;
                state *= 0x846CA68Bu;
                return state ^ (state >> 16);
            }
        }

        internal static bool DemonRoll(uint stableKey) => stableKey % 100u < 40u;

        private void TickExpansionDemons(float dt)
        {
            if (dt <= 0f)
                return;
            if (!roomFight || !CanControl || projectilePool == null)
            {
                ClearExpansionDemons();
                return;
            }

            int walls = LayerMask.GetMask("EnvironmentSolid");
            for (int i = 0; i < expansionDemons.Length; i++)
            {
                ref RunDemon shade = ref expansionDemons[i];
                if (shade.Actor == null)
                    continue;
                shade.Age += dt;
                if (shade.Age >= DemonLifetime || shade.Room == null ||
                    shade.Room.State != Stage02Room.Progress.Active)
                {
                    RemoveExpansionDemon(ref shade);
                    continue;
                }

                Transform actor = shade.Actor.transform;
                Vector3 center = transform.position;
                float angle = shade.Angle + shade.Age * (i == 0 ? .7f : -.6f);
                Vector3 orbit = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (i == 0 ? 1.15f : 1.48f);
                Vector3 opposite = actor.position - center;
                opposite.y = 0f;
                Vector3 candidate = Vector3.MoveTowards(opposite, orbit, dt * 5.6f);
                float distance = candidate.magnitude;
                if (distance > .01f && Physics.SphereCast(center + Vector3.up * .74f, .16f, candidate / distance,
                    out RaycastHit wall, distance, walls, QueryTriggerInteraction.Ignore))
                    candidate *= Mathf.Clamp01((wall.distance - .045f) / distance);
                actor.position = center + candidate;
                float enter = Mathf.SmoothStep(0f, 1f, shade.Age / .28f);
                float leave = Mathf.SmoothStep(0f, 1f, (DemonLifetime - shade.Age) / .56f);
                float bob = .06f * Mathf.Sin(shade.Age * 5.5f + shade.Angle);
                float kick = Mathf.Clamp01((shade.KickAt - shade.Age) / .15f);
                shade.Mask.localPosition = Vector3.up * (.64f + .18f * enter + bob - .09f * kick);
                shade.Mask.localScale = Vector3.one * Mathf.Max(.015f, enter * leave);
                shade.Mask.localRotation = Quaternion.Euler(-16f * kick, 0f, 7f * Mathf.Sin(angle * 2f));

                if (shade.Remaining == 0 || shade.Age < shade.FireAt || shade.Room.BetweenWaves)
                    continue;
                Vector3 muzzle = shade.Mask.position;
                Health target = ChooseDemonTarget(shade.Room, muzzle, walls, out Vector3 direction);
                if (target == null)
                {
                    shade.FireAt = shade.Age + .16f;
                    continue;
                }

                var pulse = PlayerStatValues.Defaults;
                // Give a bounded benefit without duplicating multishot and on-hit item effects.
                pulse.Damage = Mathf.Clamp(Stats.Damage * .51f, .65f, 3.25f);
                pulse.ProjectileSpeed = 11.6f;
                pulse.Range = DemonReach + .28f;
                pulse.Radius = .16f;
                pulse.Knockback = .48f;
                if (projectilePool.SpawnExpansionPulse(muzzle + direction * .11f, direction, shade.Actor, pulse, blockingMask))
                {
                    shade.KickAt = shade.Age + .15f;
                    shade.Remaining--;
                    actor.rotation = Quaternion.LookRotation(direction, Vector3.up);
                }
                shade.FireAt = shade.Age + 1.13f;
            }
        }

        private static Health ChooseDemonTarget(Stage02Room room, Vector3 muzzle, int walls, out Vector3 direction)
        {
            direction = Vector3.zero;
            float best = DemonReach * DemonReach;
            Health answer = null;
            foreach (Stage02Enemy enemy in room.ActiveCombatEnemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.EnemyHealth is not Health target ||
                    target.IsDead || !target.DamageEnabled)
                    continue;
                Vector3 delta = target.transform.position - muzzle;
                delta.y = 0f;
                float squared = delta.sqrMagnitude;
                if (squared <= .015f || squared >= best)
                    continue;
                float length = Mathf.Sqrt(squared);
                Vector3 ray = delta / length;
                if (Physics.Raycast(muzzle, ray, Mathf.Max(.01f, length - .19f), walls, QueryTriggerInteraction.Ignore))
                    continue;
                answer = target;
                direction = ray;
                best = squared;
            }
            return answer;
        }

        private void ClearExpansionDemons()
        {
            for (int i = 0; i < expansionDemons.Length; i++)
                RemoveExpansionDemon(ref expansionDemons[i]);
        }

        private static void RemoveExpansionDemon(ref RunDemon shade)
        {
            if (shade.Actor != null)
            {
                shade.Actor.SetActive(false);
                Destroy(shade.Actor);
            }
            shade = default;
        }
    }
}

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Room
    {
        internal int ExpansionEncounterSeed => contentSeed;
    }
}
