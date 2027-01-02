using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const float TrailInterval = .12f;
        private const int TrailSize = 44;
        private readonly PoseSample[] rewindTrail = new PoseSample[TrailSize];
        private readonly Collider[] activeItemTargets = new Collider[96];
        private readonly RaycastHit[] activeItemHits = new RaycastHit[48];
        private readonly Health[] activeItemDamaged = new Health[32];
        private int rewindHead, rewindCount;
        private float trailNext, boostUntil, boostPower, rateUntil, ratePower, shieldUntil, slowUntil;
        private float speakerUntil, speakerNext, speakerRadius, speakerPower;
        private GameObject speakerActor;
        private ActiveItemPressure activeItemVisual;

        private struct PoseSample
        {
            public float Time;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        internal bool MegaphoneBoostActive => Time.time < boostUntil;
        internal bool ActiveItemShieldReady => Time.time < shieldUntil;
        internal bool HasActiveSpeaker => speakerActor != null && Time.time < speakerUntil;

        private float BuildActivePower(ActiveItemDefinition item) => BuildRecipeEnabled && buildCatalog.Rule(item.Id)?.activePower > 0 ? buildCatalog.Rule(item.Id).activePower : item.Power;
        private float BuildActiveDuration(ActiveItemDefinition item) => BuildRecipeEnabled && buildCatalog.Rule(item.Id)?.activeDuration > 0 ? buildCatalog.Rule(item.Id).activeDuration : item.Duration;

        private PlayerStatValues ApplyActiveItemModifiers(PlayerStatValues current)
        {
            bool boost = MegaphoneBoostActive;
            bool fast = Time.time < rateUntil;
            if (!boost && !fast)
                return current;
            var active = new StatModifiers
            {
                DamageRatio = boost ? boostPower : 0f,
                RadiusRatio = boost ? (BuildRecipeEnabled ? .12f : .25f) : 0f,
                FireRateRatio = fast ? ratePower : 0f
            };
            return active.Apply(current);
        }

        internal bool TryActivateItemEffect(ActiveItemDefinition item, Stage02Room room)
        {
            if (item == null || room == null || !CanControl || Time.deltaTime <= 0f || room.Boss?.IntroActive == true)
                return false;
            bool inCombat = room.State == Stage02Room.Progress.Active;
            float now = Time.time;
            Vector3 at = transform.position;
            bool follow = true;
            float visualSize = Mathf.Max(.9f, item.Radius);
            switch (item.Kind)
            {
                case ActiveItemKind.PanicButton:
                    if (!inCombat || projectilePool == null)
                        return false;
                    projectilePool.ClearHostileAt(at, item.Radius);
                    PanicDamage(room, at, item.Radius, BuildActivePower(item));
                    follow = false;
                    break;
                case ActiveItemKind.BrokenMegaphone:
                    if (!inCombat || MegaphoneBoostActive)
                        return false;
                    boostUntil = now + BuildActiveDuration(item);
                    boostPower = BuildActivePower(item);
                    break;
                case ActiveItemKind.CassetteRewind:
                    if (!inCombat || !TryRewind(item.Duration, room, out var from))
                        return false;
                    Pulse(item.Kind, from, 1.65f, false);
                    at = transform.position;
                    follow = false;
                    visualSize = 1.23f;
                    break;
                case ActiveItemKind.DeadSilence:
                    if (!inCombat || now < slowUntil)
                        return false;
                    slowUntil = now + BuildActiveDuration(item);
                    Health.HostileClockScale = 1f - Mathf.Clamp(BuildActivePower(item), .05f, .8f);
                    if (projectilePool != null)
                        projectilePool.ActiveItemHostileClock = Health.HostileClockScale;
                    visualSize = item.Radius > 0f ? item.Radius : 4.6f;
                    follow = false;
                    break;
                case ActiveItemKind.ComfortBlanket:
                    if (!inCombat || ActiveItemShieldReady)
                        return false;
                    shieldUntil = now + item.Duration;
                    break;
                case ActiveItemKind.DeadPixels:
                    if (!inCombat || projectilePool == null || !projectilePool.TryFreezeHostileProjectiles(item.Duration))
                        return false;
                    follow = false;
                    break;
                case ActiveItemKind.MemoryLoss:
                    if (inCombat || room.GetComponentInParent<FloorSession>() is not FloorSession floor ||
                        !floor.TryRerollRoomReward(room, this, out at))
                        return false;
                    follow = false;
                    visualSize = Mathf.Clamp(item.Radius, .9f, 1.65f);
                    break;
                case ActiveItemKind.EmergencyBattery:
                    if (!inCombat || now < rateUntil)
                        return false;
                    rateUntil = now + BuildActiveDuration(item);
                    ratePower = BuildActivePower(item);
                    canFireAt = Mathf.Min(canFireAt, now + 1f / Stats.FireRate);
                    break;
                case ActiveItemKind.OldPhotograph:
                    if (Health.Current >= Health.Max - .001f || item.Power <= 0f)
                        return false;
                    Health.Heal(BuildActivePower(item));
                    break;
                case ActiveItemKind.FaultySpeaker:
                    if (!inCombat || projectilePool == null || HasActiveSpeaker)
                        return false;
                    DeploySpeaker(item, room, at);
                    visualSize = .9f;
                    follow = false;
                    break;
                default:
                    return false;
            }
            if (item.Kind is ActiveItemKind.DeadPixels or ActiveItemKind.MemoryLoss)
                ExpansionItemArt.Play(item.Id, at, transform.forward, visualSize, false);
            else
                Pulse(item.Kind, at, visualSize, follow);
            return true;
        }

        internal void ResetActiveItemEffects()
        {
            rewindHead = rewindCount = 0;
            trailNext = boostUntil = rateUntil = shieldUntil = slowUntil = speakerUntil = 0f;
            if (health != null)
                health.HostileClockScale = 1f;
            if (projectilePool != null)
                projectilePool.ActiveItemHostileClock = 1f;
            StopSpeaker();
            activeItemVisual?.Clear();
        }

        private void TickActiveItemEffects()
        {
            float now = Time.time;
            if (now >= trailNext)
            {
                rewindTrail[rewindHead] = new PoseSample
                {
                    Time = now,
                    Position = transform.position,
                    Rotation = transform.rotation
                };
                rewindHead = (rewindHead + 1) % TrailSize;
                rewindCount = Mathf.Min(rewindCount + 1, TrailSize);
                trailNext = now + TrailInterval;
            }
            if (slowUntil > 0f && now >= slowUntil)
            {
                slowUntil = 0f;
                Health.HostileClockScale = 1f;
                if (projectilePool != null)
                    projectilePool.ActiveItemHostileClock = 1f;
            }
            if (speakerActor != null)
            {
                if (now >= speakerUntil)
                    StopSpeaker();
                else if (now >= speakerNext)
                {
                    speakerNext = now + .56f;
                    FireSpeaker();
                }
            }
        }

        private bool TryAbsorbActiveItemHit()
        {
            if (!ActiveItemShieldReady)
                return false;
            shieldUntil = 0f;
            Pulse(ActiveItemKind.ComfortBlanket, transform.position, 1.65f, true);
            return true;
        }

        private bool TryRewind(float seconds, Stage02Room room, out Vector3 from)
        {
            from = transform.position;
            float now = Time.time;
            float desired = now - Mathf.Clamp(seconds, .7f, (TrailSize - 2) * TrailInterval);
            var controller = GetComponent<CharacterController>();
            if (controller == null)
                return false;
            int obstacles = LayerMask.GetMask("Default", "EnvironmentSolid", "EnvironmentBreakable");
            Bounds area = room.CameraBounds;
            int best = -1;
            float bestError = .53f;
            for (int i = 0; i < rewindCount; ++i)
            {
                PoseSample sample = rewindTrail[i];
                float error = Mathf.Abs(desired - sample.Time);
                if (error >= bestError || sample.Time > now - .55f ||
                    (sample.Position - from).sqrMagnitude < .35f * .35f ||
                    sample.Position.x <= area.min.x + .35f || sample.Position.x >= area.max.x - .35f ||
                    sample.Position.z <= area.min.z + .35f || sample.Position.z >= area.max.z - .35f)
                    continue;
                Vector3 center = sample.Position + sample.Rotation * controller.center;
                float r = controller.radius + .025f;
                float vertical = Mathf.Max(0f, controller.height * .5f - controller.radius);
                if (!RewindClear(center - Vector3.up * vertical, center + Vector3.up * vertical, r, obstacles))
                    continue;
                best = i;
                bestError = error;
            }

            if (best < 0)
                return false;
            var target = rewindTrail[best];
            motor.PlaceInRoom(target.Position, target.Rotation);
            rewindCount = rewindHead = 0;
            trailNext = now;
            return true;
        }

        private bool RewindClear(Vector3 bottom, Vector3 top, float radius, int mask)
        {
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, activeItemTargets, mask,
                QueryTriggerInteraction.Ignore);
            if (count == activeItemTargets.Length)
                return false;
            for (int i = 0; i < count; ++i)
            {
                var collider = activeItemTargets[i];
                if (collider == null || collider.transform.IsChildOf(transform))
                    continue;
                // The motor samples a legitimate grounded pose; ignore a floor touching the capsule's sole.
                if (collider.bounds.max.y < bottom.y - radius + .065f)
                    continue;
                return false;
            }
            return true;
        }

        private void PanicDamage(Stage02Room room, Vector3 position, float radius, float damage)
        {
            int found = ItemHostileOverlap(position + Vector3.up * .55f, radius);
            int handled = 0;
            for (int i = 0; i < found && handled < activeItemDamaged.Length; ++i)
            {
                Health enemy = TargetHealth(activeItemTargets[i]);
                if (enemy == null || !enemy.transform.IsChildOf(room.transform))
                    continue;
                bool duplicate = false;
                for (int j = 0; j < handled; ++j)
                    duplicate |= activeItemDamaged[j] == enemy;
                if (duplicate || !CanReachTarget(position, enemy))
                    continue;
                activeItemDamaged[handled++] = enemy;
                var shove = Vector3.ProjectOnPlane(enemy.transform.position - position, Vector3.up).normalized;
                enemy.ApplyDirectedDamage(damage, shove * 2.8f, gameObject, shove);
            }
            System.Array.Clear(activeItemDamaged, 0, handled);
        }

        private void DeploySpeaker(ActiveItemDefinition item, Stage02Room room, Vector3 at)
        {
            speakerActor = new GameObject("Active item · Faulty Speaker");
            RunCombatTelemetry.BindSource(speakerActor, this);
            speakerActor.transform.SetParent(room.transform, true);
            speakerActor.transform.position = at;
            if (item.Model != null)
            {
                GameObject prop = Instantiate(item.Model, speakerActor.transform);
                prop.transform.localPosition = Vector3.up * .18f;
                foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
            speakerUntil = Time.time + BuildActiveDuration(item);
            speakerNext = Time.time + .22f;
            speakerPower = BuildActivePower(item);
            speakerRadius = item.Radius;
        }

        private void StopSpeaker()
        {
            if (speakerActor == null)
                return;
            speakerActor.SetActive(false);
            Destroy(speakerActor);
            speakerActor = null;
        }

        private void FireSpeaker()
        {
            if (projectilePool == null)
                return;
            Vector3 at = speakerActor.transform.position;
            Health target = null;
            float closest = speakerRadius * speakerRadius;
            int count = ItemHostileOverlap(at + Vector3.up * .58f, speakerRadius);
            for (int i = 0; i < count; ++i)
            {
                Health candidate = TargetHealth(activeItemTargets[i]);
                if (candidate == null || !candidate.transform.IsChildOf(speakerActor.transform.parent))
                    continue;
                float distance = Vector3.ProjectOnPlane(candidate.transform.position - at, Vector3.up).sqrMagnitude;
                if (distance < closest && distance > .03f && CanReachTarget(at, candidate))
                {
                    target = candidate;
                    closest = distance;
                }
            }
            if (target == null)
                return;
            Vector3 direction = Vector3.ProjectOnPlane(target.transform.position - at, Vector3.up).normalized;
            var values = Stats;
            values.Damage *= speakerPower;
            values.Range = speakerRadius + .16f;
            values.Knockback *= .30f;
            values.Radius = .22f;
            projectilePool.SpawnPlayer(at + Vector3.up * .55f, direction, speakerActor,
                values, false, blockingMask, subPulse: true);
            Pulse(ActiveItemKind.FaultySpeaker, at, .65f, false);
        }

        // The second-floor bosses use nonblocking trigger hurtboxes. TargetHealth still
        // rejects scenery, interactables, and Adam; walls are checked separately.
        private int ItemHostileOverlap(Vector3 position, float radius) =>
            Physics.OverlapSphereNonAlloc(position, radius, activeItemTargets, ~0, QueryTriggerInteraction.Collide);

        private static Health TargetHealth(Collider collider)
        {
            var target = collider != null ? collider.GetComponentInParent<Health>() : null;
            if (target == null || target.IsDead || !target.DamageEnabled || !target.isActiveAndEnabled)
                return null;
            // Do not turn interactive scenery or Adam into damage targets.
            return target.GetComponent<Stage02Enemy>() != null || target.GetComponent<BigMouth>() != null ||
                target.GetComponent<NoSignalBoss>() != null || target.GetComponent<MrCuddlesBoss>() != null ||
                target.GetComponentInParent<Stage04BossEncounter>() != null ? target : null;
        }

        private bool CanReachTarget(Vector3 from, Health target)
        {
            from.y += .65f;
            Vector3 to = target.transform.position + Vector3.up * .65f - from;
            float length = to.magnitude;
            if (length < .025f)
                return true;
            int count = Physics.RaycastNonAlloc(from, to / length, activeItemHits, length, blockingMask,
                QueryTriggerInteraction.Ignore);
            if (count == activeItemHits.Length)
                return false;
            for (int i = 0; i < count; ++i)
            {
                var collider = activeItemHits[i].collider;
                if (collider != null && !collider.transform.IsChildOf(transform) &&
                    !collider.transform.IsChildOf(target.transform) &&
                    collider.GetComponentInParent<Health>() == null)
                    return false;
            }
            return true;
        }

        private void Pulse(ActiveItemKind kind, Vector3 at, float radius, bool follow)
        {
            Material material = projectilePool != null ? projectilePool.ActiveItemRibbonMaterial : null;
            if (material == null)
                return;
            if (activeItemVisual == null)
            {
                var effect = new GameObject("Active item pressure traces");
                effect.transform.SetParent(transform, true);
                activeItemVisual = effect.AddComponent<ActiveItemPressure>();
                activeItemVisual.Configure(material);
            }
            activeItemVisual.Trigger(kind, at, radius, follow ? transform : null);
        }
    }
}
