using FamilyPortrait.Audio;
using FamilyPortrait.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    public enum HostileShot { Shard, Spit, Laughter, Shockwave, Mockery, Broadcast }

    [DisallowMultipleComponent]
    public sealed class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Material ribbonMaterial;
        [SerializeField] private LayerMask blockingMask = ~0;
        [SerializeField, Range(12, 96)] private int capacity = 40;
        [SerializeField] private Color pickupGlowColor = new(1f, .43f, .19f);
        [SerializeField, Min(0f)] private float pickupGlowIntensity = 4.6f;

        private const float ResonanceReach = 3.15f;
        private const float SpeakerReach = 1.65f;
        private struct ImpactRecipient
        {
            public Health Health;
            public Vector3 Offset;
        }
        private readonly ImpactRecipient[] impactRecipients = new ImpactRecipient[48];
        private readonly Collider[] impactColliders = new Collider[48];
        private readonly Health[] cascadeSources = new Health[3];
        private readonly Vector3[] cascadeOrigins = new Vector3[3];
        private readonly Health[] cascadeHits = new Health[48];
        private readonly RaycastHit[] impactPathHits = new RaycastHit[32];
        private CombatProjectile[] projectiles, expansionProjectiles;
        private Material temporaryMaterial, friendlyRibbonMaterial;
        private Light pickupGlow;
        private int cursor, expansionCursor;
        private const int HostileReserve = 8;
        private bool keepHostileReserve, reserveInitialized;
        internal void PrepareBuildCapacity(bool enabled)
        {
            keepHostileReserve = enabled;
            if (!enabled || reserveInitialized || projectiles == null) return;
            var extra = BuildPool(HostileReserve, "Threat reserve");
            int old = projectiles.Length;
            System.Array.Resize(ref projectiles, old + extra.Length);
            System.Array.Copy(extra, 0, projectiles, old, extra.Length);
            reserveInitialized = true;
        }
        private CombatProjectile RentFriendly()
        {
            if (keepHostileReserve && projectiles != null)
            {
                int free = 0;
                foreach (var slot in projectiles)
                    if (!slot.gameObject.activeSelf && ++free > HostileReserve) return Rent();
                return null;
            }
            return Rent();
        }

        internal CombatProjectile.DrawingBuffer Geometry { get; } = new();
        internal Material ActiveItemRibbonMaterial => friendlyRibbonMaterial != null ? friendlyRibbonMaterial : ribbonMaterial;
        internal int PressureMask => blockingMask.value;
        internal Material RibbonFor(bool hostile) => hostile ? ribbonMaterial : ActiveItemRibbonMaterial;
        internal float ActiveItemHostileClock { get; set; } = 1f;
        internal EnemyAttackEffects Effects { get; private set; }

        // A single linear sample per frame, shared by every projectile. Short-lived
        // hostile tells are not members of this budget and never lose geometry to it.
        private int friendlySampleFrame = -1;
        private float friendlyVisualDetail = 1f;

        internal float FriendlyVisualDetail
        {
            get
            {
                if (friendlySampleFrame != Time.frameCount)
                {
                    friendlySampleFrame = Time.frameCount;
                    int count = 0;
                    Count(projectiles, ref count);
                    Count(expansionProjectiles, ref count);
                    friendlyVisualDetail = CombatVisuals.FriendlyDetail(count);
                }
                return friendlyVisualDetail;
            }
        }

        private static void Count(CombatProjectile[] slots, ref int result)
        {
            if (slots == null)
                return;
            foreach (var projectile in slots)
                if (projectile.gameObject.activeSelf && !projectile.IsHostile)
                    result++;
        }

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

            if (ribbonMaterial != null)
            {
                // Refraction samples opaque geometry, not transparent bullets. Sort it
                // behind hostile geometry so the lens can never repaint a threat.
                friendlyRibbonMaterial = new Material(ribbonMaterial)
                {
                    name = "Friendly pressure · before hostile ribbons",
                    hideFlags = HideFlags.DontSave,
                    renderQueue = ribbonMaterial.renderQueue - 2
                };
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

            projectiles = BuildPool(Mathf.Clamp(capacity, 12, 96), "Impulse");
        }

        private CombatProjectile[] BuildPool(int size, string label)
        {
            var slots = new CombatProjectile[size];
            for (int i = 0; i < slots.Length; i++)
            {
                var item = new GameObject(label + " " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                item.SetActive(false);
                item.transform.SetParent(transform, false);
                var renderer = item.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = ribbonMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                slots[i] = item.AddComponent<CombatProjectile>();
                slots[i].Initialize(this);
            }
            return slots;
        }

        public void SpawnPlayer(Vector3 origin, Vector3 direction, GameObject owner, PlayerStatValues values,
            bool overloaded, LayerMask mask, int wallBounces = 0, bool distorted = false, bool subPulse = false,
            bool resonates = false, bool speaker = false, bool tooth = false, bool wavering = false)
        {
            var slot = RentFriendly();
            if (slot != null)
                slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range,
                    values.Radius, values.Knockback, false, overloaded, blockingMask.value & mask.value,
                    wallBounces: wallBounces, distort: distorted, bass: subPulse, resonance: resonates,
                    speaker: speaker, tooth: tooth, wavering: wavering);
        }

        internal void SpawnPedalVoice(Vector3 origin, Vector3 direction, GameObject owner, PlayerStatValues values,
            bool overloaded, LayerMask mask, PedalVoice voice, int bounces, bool bass = false, bool primary = false,
            bool resonance = false, bool speaker = false, bool tooth = false, bool wavering = false)
        {
            var slot = RentFriendly();
            if (slot == null) return;
            slot.SetExpansionLaunchMode(primary, false);
            slot.SetPedalVoice(voice);
            slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range, values.Radius,
                values.Knockback, false, overloaded, blockingMask.value & mask.value, wallBounces: bounces,
                distort: voice.Signal.Has(Pedal.Distortion | Pedal.Fuzz), bass: bass, resonance: resonance,
                speaker: speaker, tooth: tooth, wavering: wavering);
        }

        internal void SpawnExpansionPrimary(Vector3 origin, Vector3 direction, GameObject owner, PlayerStatValues values,
            bool overloaded, LayerMask mask, int wallBounces, bool distorted, bool resonates, bool speaker,
            bool tooth, bool wavering)
        {
            var slot = RentFriendly();
            if (slot == null)
                return;
            // Only the lead pulse of actual player input has these new hit procs. Echoes,
            // satellites, flanks and ability shots keep their existing non-recursive routes.
            slot.SetExpansionLaunchMode(true, false);
            slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range, values.Radius,
                values.Knockback, false, overloaded, blockingMask.value & mask.value, wallBounces: wallBounces,
                distort: distorted, resonance: resonates, speaker: speaker, tooth: tooth, wavering: wavering);
        }

        internal bool SpawnExpansionPulse(Vector3 origin, Vector3 direction, GameObject owner,
            PlayerStatValues values, LayerMask mask)
        {
            if (projectiles == null || owner == null || direction.sqrMagnitude < .01f)
                return false;
            // The previous cap still applies, but extras never consume an original slot
            // needed by a hostile volley, the main scream, old synergies or companions.
            expansionProjectiles ??= BuildPool(Mathf.Clamp(projectiles.Length / 5, 2, 12), "Secondary impulse");
            var slot = Rent(expansionProjectiles, ref expansionCursor);
            if (slot == null)
                return false;
            slot.SetExpansionLaunchMode(false, true);
            slot.Launch(origin, direction, owner, values.Damage, values.ProjectileSpeed, values.Range, values.Radius,
                values.Knockback, false, false, blockingMask.value & mask.value);
            return slot.gameObject.activeSelf;
        }

        internal void ClearExpansionPulses(GameObject owner)
        {
            if (expansionProjectiles == null)
                return;
            foreach (var projectile in expansionProjectiles)
                if (projectile != null && projectile.gameObject.activeSelf && (owner == null || projectile.BelongsToExpansionExtra(owner)))
                    projectile.gameObject.SetActive(false);
        }

        internal bool TryFreezeHostileProjectiles(float seconds)
        {
            if (projectiles == null)
                return false;
            bool froze = false;
            foreach (var projectile in projectiles)
                if (projectile.gameObject.activeSelf && projectile.IsHostileFlight)
                    froze |= projectile.TryFreezeDeadPixels(seconds);
            return froze;
        }

        internal void SpawnTinnitus(GameObject owner, float damage, LayerMask mask, bool fuzzy)
        {
            for (int i = 0; i < 2; i++)
            {
                var slot = RentFriendly();
                if (slot != null)
                    slot.LaunchOrbit(owner, damage, blockingMask.value & mask.value, i * Mathf.PI, fuzzy);
            }
        }

        internal void ClearOrbits(GameObject owner)
        {
            if (projectiles == null)
                return;
            foreach (var projectile in projectiles)
                if (projectile.gameObject.activeSelf && projectile.BelongsToOrbit(owner))
                    projectile.gameObject.SetActive(false);
        }

        internal void ResolveScreamImpact(Health original, Vector3 start, GameObject owner, float damage,
            int mask, bool resonance, bool speaker, bool bankLink = false, bool cascade = false)
        {
            if (owner == null || !(damage > 0) || original.GetComponent<Stage02Enemy>() == null)
                return;

            if (speaker)
            {
                Effects?.Play(EnemyAttackFx.SpeakerBurst, owner, start, Vector3.forward, cascade ? 2.05f : SpeakerReach);
                Stage02Audio.Active?.PlaySpeakerBurst(start);
            }

            bool build = owner.TryGetComponent<PlayerCombat>(out var hero) && hero.BuildRecipeEnabled;
            float burstReach = cascade ? 2.05f : SpeakerReach;
            float reach = resonance ? Mathf.Max(burstReach, ResonanceReach + (bankLink ? 1.15f : 0f)) : burstReach;
            int count = CollectImpactRecipients(original, start, reach, mask);
            int linked = -1;
            float best = reach * reach;
            if (resonance)
            {
                for (int i = 0; i < count; i++)
                {
                    var candidate = impactRecipients[i];
                    float distance = candidate.Offset.sqrMagnitude;
                    if (linked < 0 || distance < best ||
                        distance == best && candidate.Health.GetInstanceID() < impactRecipients[linked].Health.GetInstanceID())
                    {
                        best = distance;
                        linked = i;
                    }
                }
            }

            int cascadeCount = 0;
            // The first (lethal) impact is the stronger burst itself. Only secondary deaths
            // are queued, so the first recipient cannot take both hits in the same frame.
            for (int i = 0; i < count; i++)
            {
                var recipient = impactRecipients[i];
                impactRecipients[i] = default;
                bool inBurst = speaker && recipient.Offset.sqrMagnitude <= burstReach * burstReach;
                bool link = i == linked;
                float fraction = (inBurst ? (cascade ? (build ? .38f : .50f) : (build ? .22f : .30f)) : 0f) + (link ? (build ? .32f : .45f) : 0f);
                if (fraction <= 0f || recipient.Health == null)
                    continue;

                // Both modifiers share one hit when they reach the same enemy, so the first
                // cannot cancel the second by enabling the target's temporary immunity.
                Vector3 direction = recipient.Offset.normalized;
                bool damaged = recipient.Health.ApplyDirectedDamage(damage * fraction,
                    direction * (inBurst ? 1f : .65f), owner, direction);
                if (damaged && cascade && speaker && recipient.Health.IsDead && cascadeCount < cascadeSources.Length - 1)
                {
                    cascadeSources[cascadeCount] = recipient.Health;
                    cascadeOrigins[cascadeCount++] = start + recipient.Offset;
                }
                if (damaged && link)
                {
                    Effects?.Play(EnemyAttackFx.ResonanceLink, owner, start, direction, recipient.Offset.magnitude);
                    Stage02Audio.Active?.PedalContact(start, true);
                }
            }
            if (cascadeCount > 0) ResolveDeathCascade(owner, damage, mask, cascadeCount);
        }

        // Death bursts use a fixed-size queue: at most three sources and 48 distinct
        // recipients per primary. No secondary is a primary attack or emits another event.
        private void ResolveDeathCascade(GameObject owner, float damage, int mask, int count)
        {
            int hitCount = 0;
            for (int wave = 0; wave < count; wave++)
            {
                Health source = cascadeSources[wave];
                Vector3 center = cascadeOrigins[wave];
                if (source == null) continue;
                Effects?.Play(EnemyAttackFx.SpeakerBurst, owner, center, Vector3.forward, SpeakerReach);
                Stage02Audio.Active?.PlaySpeakerBurst(center);
                int candidates = CollectImpactRecipients(source, center, SpeakerReach, mask);
                for (int i = 0; i < candidates; i++)
                {
                    var recipient = impactRecipients[i];
                    impactRecipients[i] = default;
                    bool duplicate = false;
                    for (int j = 0; j < hitCount; j++) if (cascadeHits[j] == recipient.Health) { duplicate = true; break; }
                    if (duplicate || hitCount >= cascadeHits.Length || recipient.Health == null) continue;
                    cascadeHits[hitCount++] = recipient.Health;
                    bool build = owner.TryGetComponent<PlayerCombat>(out var hero) && hero.BuildRecipeEnabled;
                    float power = damage * (wave == 0 ? (build ? .25f : .32f) : (build ? .16f : .22f));
                    Vector3 direction = recipient.Offset.normalized;
                    if (recipient.Health.ApplyDirectedDamage(power, direction * .7f, owner, direction) &&
                        recipient.Health.IsDead && count < cascadeSources.Length - 1)
                    {
                        cascadeSources[count] = recipient.Health;
                        cascadeOrigins[count++] = center + recipient.Offset;
                    }
                }
            }
            System.Array.Clear(cascadeSources, 0, cascadeSources.Length);
            System.Array.Clear(cascadeHits, 0, hitCount);
        }

        private int CollectImpactRecipients(Health original, Vector3 start, float reach, int mask)
        {
            int found = 0;
            int count = Physics.OverlapSphereNonAlloc(start, reach, impactColliders, mask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = impactColliders[i].GetComponentInParent<Stage02Enemy>();
                if (other == null || !other.isActiveAndEnabled)
                    continue;
                Health health = other.EnemyHealth;
                if (health == null || health == original || health.IsDead || health.Invulnerable || !health.DamageEnabled)
                    continue;
                Vector3 delta = ResonancePoint(health) - start;
                float distance = delta.sqrMagnitude;
                if (distance > reach * reach)
                    continue;
                bool duplicate = false;
                for (int j = 0; j < found; j++)
                    if (impactRecipients[j].Health == health)
                    {
                        duplicate = true;
                        break;
                    }
                if (duplicate || distance >= .001f && !ImpactHasPath(start, delta, mask))
                    continue;

                impactRecipients[found++] = new ImpactRecipient { Health = health, Offset = delta };
            }
            return found;
        }

        internal static Vector3 ResonancePoint(Health target) =>
            target.transform.position + Vector3.up * .74f;

        private bool ImpactHasPath(Vector3 start, Vector3 offset, int mask)
        {
            float length = offset.magnitude;
            int count = Physics.RaycastNonAlloc(start, offset / length, impactPathHits, length, mask,
                QueryTriggerInteraction.Ignore);
            // Reject a saturated query rather than jumping through a wall omitted from the buffer.
            if (count == impactPathHits.Length)
                return false;
            for (int i = 0; i < count; i++)
            {
                var hit = impactPathHits[i].collider.GetComponentInParent<Health>();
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

#if UNITY_EDITOR
        public void PreviewHostileFlight(Vector3 origin, Vector3 direction, float distance, GameObject previewOwner,
            bool broadcast)
        {
            if (distance < .5f || previewOwner == null)
                return;
            var slot = Rent();
            // The real flight renderer, but an empty collision mask and zero combat stats.
            slot?.Launch(origin + Vector3.up * 1.05f, direction, previewOwner, 0f, 4.1f, distance,
                broadcast ? .16f : .18f, 0f, true, false, 0,
                broadcast ? HostileShot.Broadcast : HostileShot.Shard);
        }

        public void PreviewPlayerFlight(Vector3 origin, Vector3 direction, float distance, GameObject previewOwner,
            float radius, bool overload)
        {
            if (distance < .5f || previewOwner == null)
                return;
            var slot = Rent();
            slot?.Launch(origin + Vector3.up * 1.15f, direction, previewOwner, 0f, 4.1f, distance,
                radius, 0f, false, overload, 0);
        }

        public void PreviewCombatFx(Vector3 origin, Vector3 direction, int sample, float cableLength)
        {
            if (sample >= 13 && sample <= 20)
            {
                var second = (EnemyAttackFx)((int)EnemyAttackFx.IIPuppetCut + sample - 13);
                bool shot = sample is 14 or 16 or 18;
                bool grounded = sample is 17 or 19 or 20;
                float height = shot ? .88f : grounded ? .06f : .44f;
                float previewSize = sample is 17 or 19 or 20 ? .86f : .56f;
                float extent = Mathf.Min(cableLength, shot ? 1.63f : 2.85f);
                Effects?.PlayChildhoodII(second, gameObject, origin + Vector3.up * height, direction, previewSize, extent);
                return;
            }

            EnemyAttackFx kind = sample switch
            {
                1 => EnemyAttackFx.SignalBroadcast,
                2 => EnemyAttackFx.SignalCable,
                3 => EnemyAttackFx.BossShout,
                4 => EnemyAttackFx.WhisperRush,
                5 => EnemyAttackFx.CrawlerClaw,
                6 => EnemyAttackFx.TantrumRush,
                7 => EnemyAttackFx.BossSlam,
                8 => EnemyAttackFx.CuddlesStomp,
                _ => EnemyAttackFx.ToyLanding
            };
            bool high = sample is 1 or 3;
            float size = sample == 2 ? Mathf.Clamp(cableLength, .45f, 4.5f) :
                sample == 1 ? .94f : sample == 3 ? 1.08f : sample is 7 or 8 ? 1.65f : 1.25f;
            float lift = high ? 1.1f : sample is 4 or 6 ? .38f : sample == 5 ? .13f : .07f;
            Effects?.Play(kind, gameObject, origin + Vector3.up * lift, direction, size);
        }
#endif


        internal int ClearHostileAt(Vector3 center, float radius)
        {
            int removed = 0;
            if (projectiles == null)
                return removed;
            foreach (var projectile in projectiles)
            {
                if (!projectile.gameObject.activeSelf || !projectile.IsHostileFlight)
                    continue;
                Vector3 offset = projectile.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > radius * radius)
                    continue;
                projectile.gameObject.SetActive(false);
                removed++;
            }
            return removed;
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

        private float nextImpactFlash, nextDefeatAccent;
        internal bool AdmitDefeatAccent()
        {
            float now = Time.time;
            if (now < nextDefeatAccent)
                return false;
            nextDefeatAccent = now + .13f;
            return true;
        }

        internal bool AdmitImpactFlash() => CombatVisuals.TryFlash(Time.time, ref nextImpactFlash);

        public void PlayPickupSurge(Vector3 position)
        {
            var slot = RentFriendly();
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
            if (!hostileOnly)
                ClearExpansionPulses(null);
            Effects?.Clear();
        }

        private CombatProjectile Rent() => Rent(projectiles, ref cursor);

        private static CombatProjectile Rent(CombatProjectile[] slots, ref int next)
        {
            if (slots == null)
                return null;
            for (int i = 0; i < slots.Length; i++)
            {
                int index = (next + i) % slots.Length;
                if (slots[index].gameObject.activeSelf)
                    continue;
                next = (index + 1) % slots.Length;
                return slots[index];
            }
            return null;
        }

        private void OnDestroy()
        {
            if (friendlyRibbonMaterial != null)
                Destroy(friendlyRibbonMaterial);
            if (temporaryMaterial != null)
                Destroy(temporaryMaterial);
        }
    }
}
