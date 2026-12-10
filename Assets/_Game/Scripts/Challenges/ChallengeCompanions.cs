using System.Collections.Generic;
using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Challenges
{
    /// <summary>Floating keepsakes that use the standard friendly pulse and room lifecycle.</summary>
    [DisallowMultipleComponent]
    public sealed class ChallengeCompanions : MonoBehaviour
    {
        private const float BodyHeight = .63f;
        private const float AttackRange = 7.25f;
        private const float SearchInterval = .105f;

        private struct Follower
        {
            public GameObject Actor;
            public Transform Visual;
            public Vector3 VisualRest;
            public Quaternion VisualRotation, ShownRotation;
            public Vector3 RecoilDirection;
            public float FireAt, KickUntil;
        }

        private readonly List<Stage02Enemy> candidates = new(12);
        private Follower[] followers = System.Array.Empty<Follower>();
        private ProjectilePool shots;
        private PlayerCombat hero;
        private Stage02Room previousRoom;
        private float refreshAt, damage, interval;
        private int wallMask;

        public void Configure(PlayerCombat player, ProjectilePool projectiles, int count,
            float pulseDamage = 4.4f, float pulseInterval = .72f)
        {
            Release();
            hero = player;
            shots = projectiles;
            if (hero == null)
                return;
            wallMask = LayerMask.GetMask("EnvironmentSolid");
            damage = Mathf.Clamp(pulseDamage, .2f, 20f);
            interval = Mathf.Clamp(pulseInterval, .25f, 3f);
            followers = new Follower[Mathf.Clamp(count, 0, 3)];
            hero.SetCompanionCount(followers.Length);

            var art = Resources.Load<ChallengeCompanionSkins>("ChildhoodRewards/ChallengeCompanionSkins");
            for (int i = 0; i < followers.Length; ++i)
            {
                var actor = new GameObject(i % 2 == 0 ? "Друг · Кролик" : "Друг · Лиса");
                RunCombatTelemetry.BindSource(actor, hero);
                actor.transform.SetParent(transform, true);
                actor.transform.position = hero.transform.position;
                var visual = new GameObject("Companion visual").transform;
                visual.SetParent(actor.transform, false);
                if (art != null && art.Pick(i, out var orientation) is GameObject prefab)
                    PrepareArt(prefab, visual, orientation);
                else
                    MakeFallbackArt(visual);
                visual.localPosition = Vector3.up * .32f;
                followers[i] = new Follower
                {
                    Actor = actor, Visual = visual,
                    VisualRest = visual.localPosition, VisualRotation = visual.localRotation,
                    ShownRotation = actor.transform.rotation,
                    FireAt = Time.time + .2f + i * .24f
                };
            }
            previousRoom = null;
            refreshAt = 0f;
        }

        /// <summary>Tick only after the floor has moved Adam and advanced the current room.</summary>
        public void Tick(Stage02Room current)
        {
            if (hero == null || followers.Length == 0 || Time.deltaTime <= 0f)
                return;

            float time = Time.time;
            bool swapped = current != previousRoom;
            if (swapped)
            {
                previousRoom = current;
                candidates.Clear();
                refreshAt = 0f;
            }

            bool canFire = shots != null && hero.CanControl && current != null &&
                current.State == Stage02Room.Progress.Active && current.Boss?.IntroActive != true;
            if (canFire && current.Boss == null && time >= refreshAt)
            {
                current.GetComponentsInChildren(false, candidates);
                refreshAt = time + .18f;
            }

            for (int i = 0; i < followers.Length; ++i)
            {
                ref var follower = ref followers[i];
                float angle = time * .48f + 6.283185f * i / followers.Length;
                float radius = 1.13f + .2f * Mathf.Cos(time * 1.19f + i * 1.7f);
                Vector3 center = hero.transform.position;
                Vector3 desired = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Transform actor = follower.Actor.transform;
                Vector3 settled = swapped || (actor.position - center).sqrMagnitude > 9f
                    ? center + desired
                    : Vector3.MoveTowards(actor.position, center + desired, Time.deltaTime * 6.25f);
                // Keep the decorative follower outside walls without adding a player collision.
                actor.position = GroundedOrbit(center, Vector3.ProjectOnPlane(settled - center, Vector3.up));
                UpdateToyPose(ref follower, time, i);

                if (swapped)
                    follower.FireAt = time + .21f + i * (interval / followers.Length);
                if (!canFire || time < follower.FireAt)
                    continue;

                Vector3 muzzle = actor.position + Vector3.up * BodyHeight;
                var target = FindTarget(current, muzzle);
                if (target == null)
                {
                    follower.FireAt = time + SearchInterval;
                    continue;
                }

                Vector3 direction = Vector3.ProjectOnPlane(target.transform.position - muzzle, Vector3.up).normalized;
                follower.FireAt = time + interval;
                follower.KickUntil = time + .16f;
                actor.rotation = Quaternion.LookRotation(direction, Vector3.up);
                follower.RecoilDirection = direction;
                UpdateToyPose(ref follower, time, i, turn: false);

                var pulse = PlayerStatValues.Defaults;
                pulse.Damage = damage;
                pulse.Knockback = .65f;
                pulse.Range = AttackRange + .35f;
                pulse.ProjectileSpeed = 14f;
                pulse.Radius = .3f;
                shots.SpawnPlayer(muzzle + direction * .09f, direction, follower.Actor, pulse, false, ~0,
                    subPulse: true);
                Stage02Audio.Active?.PlaySpeakerBurst(muzzle);
            }
        }

        private static void UpdateToyPose(ref Follower follower, float time, int index, bool turn = true)
        {
            // Projectile origin, targeting and orbit retain their existing transforms.
            // Only the toy mesh rocks back as its own report plays.
            float remaining = Mathf.Clamp01((follower.KickUntil - time) / .16f);
            float recoil = remaining * remaining;
            float bob = Mathf.Sin(time * 3.65f + index * 2.4f) * .053f;
            float lean = Mathf.Sin(time * 2.85f + index * 1.7f) * 5f;
            Transform actor = follower.Actor.transform;
            follower.Visual.localPosition = follower.VisualRest + Vector3.up * (bob + .035f * recoil) -
                actor.InverseTransformDirection(follower.RecoilDirection) * (.064f * recoil);
            if (turn)
                follower.ShownRotation = Quaternion.Slerp(follower.ShownRotation, actor.rotation,
                    1f - Mathf.Exp(-20f * Time.deltaTime));
            follower.Visual.rotation = follower.ShownRotation * follower.VisualRotation *
                Quaternion.Euler(-16f * recoil, 0f, lean * (1f - recoil));
        }

        private Health FindTarget(Stage02Room current, Vector3 muzzle)
        {
            if (current.Boss != null)
            {
                Health boss = current.Boss.Health;
                return Reachable(boss, muzzle, AttackRange * AttackRange, out _) ? boss : null;
            }
            Health nearest = null;
            float best = AttackRange * AttackRange;
            foreach (var actor in candidates)
            {
                if (actor == null || !actor.isActiveAndEnabled || !Reachable(actor.EnemyHealth, muzzle, best, out float distance))
                    continue;
                nearest = actor.EnemyHealth;
                best = distance;
            }
            return nearest;
        }

        private bool Reachable(Health target, Vector3 muzzle, float maxDistanceSquared, out float distance)
        {
            distance = maxDistanceSquared;
            if (target == null || target.IsDead || !target.DamageEnabled || !target.isActiveAndEnabled)
                return false;
            Vector3 offset = Vector3.ProjectOnPlane(target.transform.position - muzzle, Vector3.up);
            distance = offset.sqrMagnitude;
            if (distance < .0125f || distance >= maxDistanceSquared)
                return false;
            float range = Mathf.Sqrt(distance);
            // The real pulse still collides with obstacles, other targets, and destructibles.
            return !Physics.Raycast(muzzle, offset / range, Mathf.Max(0f, range - .16f),
                wallMask, QueryTriggerInteraction.Ignore);
        }

        private Vector3 GroundedOrbit(Vector3 center, Vector3 offset)
        {
            float distance = offset.magnitude;
            if (distance > .01f && Physics.SphereCast(center + Vector3.up * BodyHeight, .25f, offset / distance,
                out var hit, distance, wallMask, QueryTriggerInteraction.Ignore))
                offset *= Mathf.Clamp01((hit.distance - .045f) / distance);
            return center + offset;
        }

        private static void PrepareArt(GameObject prefab, Transform holder, Quaternion orientation)
        {
            GameObject model = Instantiate(prefab, holder, false);
            model.transform.localRotation = orientation * model.transform.localRotation;
            model.SetActive(true);
            foreach (Collider shape in model.GetComponentsInChildren<Collider>(true))
                shape.enabled = false;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; ++i)
                bounds.Encapsulate(renderers[i].bounds);
            float scale = .69f / Mathf.Max(.05f, bounds.size.y);
            model.transform.localScale *= scale;
            var foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            model.transform.localPosition -= holder.InverseTransformPoint(foot) * scale;
        }

        private static void MakeFallbackArt(Transform holder)
        {
            var simple = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            simple.name = "Keepsake";
            simple.GetComponent<Collider>().enabled = false;
            simple.transform.SetParent(holder, false);
            simple.transform.localPosition = Vector3.up * .26f;
            simple.transform.localScale = new Vector3(.38f, .52f, .32f);
        }

        private void OnDestroy() => Release();

        private void Release()
        {
            if (hero != null)
                hero.SetCompanionCount(0);
            foreach (var follower in followers)
                if (follower.Actor != null)
                {
                    follower.Actor.SetActive(false);
                    Destroy(follower.Actor);
                }
            followers = System.Array.Empty<Follower>();
            candidates.Clear();
        }
    }
}
