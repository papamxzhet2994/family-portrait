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
                projectiles[i].Initialize();
            }
        }

        public void SpawnPlayer(Vector3 origin, Vector3 direction, GameObject owner, PlayerStatValues values,
            bool overloaded, LayerMask mask, int wallBounces = 0, bool distorted = false, bool subPulse = false)
        {
            var slot = Rent();
            if (slot != null)
                slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range,
                    values.Radius, values.Knockback, false, overloaded, blockingMask.value & mask.value,
                    wallBounces: wallBounces, distort: distorted, bass: subPulse);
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
