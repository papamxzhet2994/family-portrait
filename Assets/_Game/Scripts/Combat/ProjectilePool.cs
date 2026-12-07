using FamilyPortrait.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    public enum HostileShot { Shard, Spit, Laughter, Shockwave, Mockery }

    [DisallowMultipleComponent]
    public sealed class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Material ribbonMaterial;
        [SerializeField] private LayerMask blockingMask = ~0;
        [SerializeField, Range(12, 96)] private int capacity = 40;
        [SerializeField] private Color pickupGlowColor = new(1f, .43f, .19f);
        [SerializeField, Min(0f)] private float pickupGlowIntensity = 4.6f;

        private const float ResonanceReach = 3.15f;
        private readonly Collider[] resonanceCandidates = new Collider[48];
        private readonly RaycastHit[] resonancePathHits = new RaycastHit[32];
        private CombatProjectile[] projectiles;
        private Material temporaryMaterial;
        private Light pickupGlow;
        private int cursor;

        internal EnemyAttackEffects Effects { get; private set; }

        private void Awake()
        {
            if (ribbonMaterial == null)
            {
                Shader shader = Shader.Find("FamilyPortrait/CombatPressure");
                if (shader != null)
                {
                    temporaryMaterial = new Material(shader) { name = "Pooled pressure ribbon" };
                    ribbonMaterial = temporaryMaterial;
                }
            }

            if (pickupGlowIntensity > 0f)
            {
                pickupGlow = new GameObject("Pickup glow").AddComponent<Light>();
                pickupGlow.enabled = false;
                pickupGlow.transform.SetParent(transform, false);
                pickupGlow.type = LightType.Point;
                pickupGlow.color = pickupGlowColor;
                pickupGlow.range = 4.1f;
                pickupGlow.shadows = LightShadows.None;
            }

            var effects = new GameObject("Enemy attack effects");
            effects.transform.SetParent(transform, false);
            Effects = effects.AddComponent<EnemyAttackEffects>();

            projectiles = new CombatProjectile[Mathf.Clamp(capacity, 12, 96)];
            for (int i = 0; i < projectiles.Length; i++)
            {
                var item = new GameObject("Impulse " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                item.SetActive(false);
                item.transform.SetParent(transform, false);
                var renderer = item.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = ribbonMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                projectiles[i] = item.AddComponent<CombatProjectile>();
                projectiles[i].Initialize(this);
            }
        }

        public void SpawnPlayer(Vector3 origin, Vector3 direction, GameObject owner, PlayerStatValues values,
            bool overloaded, LayerMask mask, int wallBounces = 0, bool distorted = false, bool subPulse = false, bool resonates = false)
        {
            var slot = Rent();
            if (slot != null)
                slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range,
                    values.Radius, values.Knockback, false, overloaded, blockingMask.value & mask.value,
                    wallBounces: wallBounces, distort: distorted, bass: subPulse, resonance: resonates);
        }

        internal void TryResonance(Health original, Vector3 start, GameObject owner, float damage, int mask)
        {
            if (owner == null || !(damage > 0) || original.GetComponent<Stage02Enemy>() == null)
                return;

            Health nearest = null;
            Vector3 offset = default;
            float best = ResonanceReach * ResonanceReach;
            int count = Physics.OverlapSphereNonAlloc(start, ResonanceReach, resonanceCandidates, mask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = resonanceCandidates[i].GetComponentInParent<Stage02Enemy>();
                if (other == null || !other.isActiveAndEnabled)
                    continue;
                Health health = other.EnemyHealth;
                if (health == null || health == original || health == nearest || health.IsDead ||
                    health.Invulnerable || !health.DamageEnabled)
                    continue;
                Vector3 delta = ResonancePoint(health) - start;
                float distance = delta.sqrMagnitude;
                if (distance < .001f || distance > best ||
                    distance == best && nearest != null && health.GetInstanceID() > nearest.GetInstanceID() ||
                    !ResonanceHasPath(start, delta, mask))
                    continue;
                nearest = health;
                best = distance;
                offset = delta;
            }
            if (nearest == null)
                return;

            Vector3 direction = offset.normalized;
            // Direct secondary damage, not another projectile: it cannot jump again
            // or trigger an echo. Enemy invulnerability and armor still apply.
            if (nearest.ApplyDirectedDamage(damage, direction * .65f, owner, direction))
                Effects?.Play(EnemyAttackFx.ResonanceLink, owner, start, direction, offset.magnitude);
        }

        internal static Vector3 ResonancePoint(Health target) =>
            target.transform.position + Vector3.up * .74f;

        private bool ResonanceHasPath(Vector3 start, Vector3 offset, int mask)
        {
            float length = offset.magnitude;
            int count = Physics.RaycastNonAlloc(start, offset / length, resonancePathHits, length, mask,
                QueryTriggerInteraction.Ignore);
            // Reject a saturated query rather than jumping through a wall omitted from the buffer.
            if (count == resonancePathHits.Length)
                return false;
            for (int i = 0; i < count; i++)
            {
                var hit = resonancePathHits[i].collider.GetComponentInParent<Health>();
                // Ignore combatants, not walls, furniture or breakable props with health.
                if (hit == null || hit.GetComponent<Stage02Enemy>() == null && hit.GetComponent<PlayerCombat>() == null)
                    return false;
            }
            return true;
        }

        public void SpawnEnemy(Vector3 origin, Vector3 direction, GameObject owner,
            float damage = 1f, float speed = 6f, float range = 9f, float knockback = 2f,
            HostileShot style = HostileShot.Shard, float radius = .18f, float arcHeight = 0f)
        {
            var slot = Rent();
            if (slot != null)
                slot.Launch(origin, direction, owner, damage, speed, range,
                    radius, knockback, true, false, blockingMask, style, arcHeight);
        }

        public void ClearHostile(GameObject owner)
        {
            if (projectiles == null || owner == null)
                return;
            foreach (var projectile in projectiles)
                if (projectile.gameObject.activeSelf && projectile.BelongsToHostile(owner))
                    projectile.gameObject.SetActive(false);
            Effects?.Clear(owner);
        }

        public void PlayPickupSurge(Vector3 position)
        {
            var slot = Rent();
            if (slot != null)
                slot.Surge(position, pickupGlow, pickupGlowIntensity);
        }

        public void Clear(bool hostileOnly = false)
        {
            if (projectiles == null)
                return;
            foreach (var projectile in projectiles)
                if (!hostileOnly || projectile.IsHostile)
                    projectile.gameObject.SetActive(false);
            Effects?.Clear();
        }

        private CombatProjectile Rent()
        {
            if (projectiles == null)
                return null;
            for (int i = 0; i < projectiles.Length; i++)
            {
                int index = (cursor + i) % projectiles.Length;
                if (projectiles[index].gameObject.activeSelf)
                    continue;
                cursor = (index + 1) % projectiles.Length;
                return projectiles[index];
            }
            return null;
        }

        private void OnDestroy()
        {
            if (temporaryMaterial != null)
                Destroy(temporaryMaterial);
        }
    }
}
