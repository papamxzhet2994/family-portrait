using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using FamilyPortrait.Controls;
using FamilyPortrait.Characters;
using UnityEngine;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private DeepBreathStream breath;
        private bool breathing, breathButton, waitForNeutralAim;
        private int breathContext;
        private Vector3 breathHeading;
        private float breathUntil, breathDuration;

        internal bool HasDeepBreath => loadout.Has(RunItemLoadout.DeepBreath);
        internal float BreathCharge { get; private set; }
        internal bool BreathActive => breathDuration > 0f;
        internal float LastBreathCharge { get; private set; }

        private void UpdateBreath(bool pressed, bool held)
        {
            if (breathing && breathContext != GameControls.InputContextRevision)
                CancelBreath();
            // A trigger can take over a stick-started inhale. Releasing it while
            // tracking a target must not require dropping aim or fire a second time.
            if (!AccessibilitySettings.ToggleAttack)
            {
                if (!held || GameControls.AttackButtonHeld)
                    waitForNeutralAim = false;
                if (waitForNeutralAim)
                    return;
                if (GameControls.AttackButtonHeld)
                    breathButton = true;
                if (breathButton && !GameControls.AttackButtonHeld)
                {
                    waitForNeutralAim = held;
                    breathButton = false;
                    held = false;
                }
            }
            if (HasUnsentMessage && !held && !breathing && !BreathActive)
                silenceTime = Mathf.Min(SilenceSeconds, silenceTime + Time.deltaTime);
            if (pressed)
                bufferedUntil = Time.time + AttackBuffer;
            if (BreathActive || projectilePool == null || shotPending || Time.time < canFireAt)
                return;
            if (!breathing)
            {
                if (!held && Time.time > bufferedUntil)
                    return;
                bufferedUntil = -1f;
                breath ??= new DeepBreathStream(this);
                breathing = true;
                breathContext = GameControls.InputContextRevision;
                breathHeading = transform.forward;
                Stage02Audio.Active?.PlayDeepBreath(MouthOrigin(), true, 0f, InhaleSeconds());
            }
            // Retain the final stick direction when it springs back to neutral.
            if (hasAim)
                breathHeading = aim;
            if (held)
            {
                BreathCharge = Mathf.Min(1f, BreathCharge + Time.deltaTime / InhaleSeconds());
                hero?.SetBreathPose(Mathf.SmoothStep(0f, 1f, BreathCharge), 0f);
                return;
            }
            breathing = false;
            releaseAt = Time.time;
            shotPending = true;
            hero?.BeginImpulse(.01f);
        }

        private float InhaleSeconds() => Mathf.Clamp(1.9f / Stats.FireRate, .32f, 1.65f);

        private void ReleaseBreath(Vector3 origin, Vector3 direct, ref PlayerStatValues values, ref float primaryDamage)
        {
            float charge = LastBreathCharge = BreathCharge;
            BreathCharge = 0f;
            breathDuration = Mathf.Lerp(.18f, .52f, charge);
            breathUntil = Time.time + breathDuration;
            canFireAt = Time.time + Mathf.Max(breathDuration, .86f / values.FireRate);
            aimPoseUntil = breathUntil;
            float power = Mathf.Lerp(.68f, BuildRecipeEnabled ? 2.85f : 3.85f, charge * charge);
            values.Damage *= power;
            values.Range *= Mathf.Lerp(.45f, 1.26f, charge);
            values.Radius = Mathf.Clamp(values.Radius * Mathf.Lerp(.84f, 2.25f, charge), .16f, .95f);
            values.Knockback *= Mathf.Lerp(.48f, 1.7f, charge);
            Stage02Audio.Active?.PlayDeepBreath(origin, false, charge, breathDuration);
            hero?.SetBreathPose(0f, 1f);
            breath.Begin(direct, values);
            // Secondary voices inherit a bounded snapshot, never a second stream.
            values.Damage *= .64f;
            values.Radius *= .72f;
            primaryDamage *= power * .64f;
            if (loadout.RearVoice)
                EmitBreathSatellite(origin, -direct, values, .70f);
            if (loadout.Fans)
            {
                EmitBreathSatellite(origin, Quaternion.AngleAxis(values.Spread, Vector3.up) * direct, values, .56f);
                EmitBreathSatellite(origin, Quaternion.AngleAxis(-values.Spread, Vector3.up) * direct, values, .56f);
            }
            TickBreath();
        }

        private void EmitBreathSatellite(Vector3 at, Vector3 heading, PlayerStatValues shot, float multiplier)
        {
            shot.Damage *= multiplier;
            projectilePool.SpawnExpansionPulse(at, heading, gameObject, shot, blockingMask);
        }

        private void TickBreath()
        {
            if (breathing)
                breath.DrawInhale(MouthOrigin(), breathHeading, BreathCharge);
            if (!BreathActive)
                return;
            float age = 1f - (breathUntil - Time.time) / breathDuration;
            if (age >= 1f || projectilePool == null)
            {
                breathDuration = 0f;
                breath.Hide();
                hero?.SetBreathPose(0f, 0f);
                return;
            }
            hero?.SetBreathPose(0f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1f, age)));
            breath.Flow(MouthOrigin(), age, blockingMask.value & projectilePool.PressureMask);
        }

        private void CancelBreath()
        {
            if (breath == null)
                return;
            if (breathing || BreathActive || BreathCharge > 0f)
                Stage02Audio.Active?.StopDeepBreath();
            breathing = breathButton = waitForNeutralAim = false;
            breathDuration = BreathCharge = 0f;
            breath.Hide();
            hero?.SetBreathPose(0f, 0f);
        }

        private sealed class DeepBreathStream
        {
            private readonly PlayerCombat player;
            private readonly BreathPressure view;
            private readonly RaycastHit[] surfaces = new RaycastHit[48];
            private readonly Collider[] contacts = new Collider[64];
            private readonly Health[] struck = new Health[64];
            private int count;
            private bool reflected;
            private Vector3 direction;
            private PlayerStatValues wave;

            internal DeepBreathStream(PlayerCombat owner)
            {
                player = owner;
                Transform mouth = null;
                if (owner.hero != null)
                    owner.hero.TryGetSocket(HeroSocket.Mouth, out mouth);
                view = BreathPressure.Create(owner.transform, mouth, owner.projectilePool.RibbonFor(false));
            }

            internal void Begin(Vector3 heading, PlayerStatValues shot)
            {
                direction = heading;
                wave = shot;
                reflected = false;
                count = 0;
            }

            internal void Hide()
            {
                if (view != null)
                    view.gameObject.SetActive(false);
                System.Array.Clear(struck, 0, count);
                count = 0;
            }

            internal void DrawInhale(Vector3 at, Vector3 heading, float charge) =>
                view.Draw(at, heading, 0f, 0f, 0f, charge);

            private bool Blocked(Vector3 from, Vector3 ray, int mask, out RaycastHit nearest)
            {
                float distance = ray.magnitude;
                nearest = default;
                if (distance < .001f)
                    return false;
                int hits = Physics.RaycastNonAlloc(from, ray / distance, surfaces, distance, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits; i++)
                {
                    var hit = surfaces[i];
                    if (hit.distance >= distance || hit.collider.transform.IsChildOf(player.transform) ||
                        hit.collider.GetComponentInParent<Health>() != null)
                        continue;
                    nearest = hit;
                    distance = hit.distance;
                }
                return nearest.collider != null;
            }

            internal void Flow(Vector3 mouth, float age, int mask)
            {
                Vector3 start = player.transform.position + Vector3.up * .63f;
                float length = wave.Range * Mathf.SmoothStep(.12f, 1f, Mathf.Clamp01(age * 5f));
                bool wall = Blocked(start, direction * length, mask, out var hit);
                if (wall)
                    length = hit.distance;
                Vector3 end = start + direction * length;
                view.Draw(mouth, direction, Vector3.Dot(end - mouth, direction), wave.Radius, age, player.LastBreathCharge);
                if (wall && !reflected && Mathf.Abs(hit.normal.y) < .6f)
                {
                    reflected = true;
                    Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                    Vector3 at = end + normal * .32f;
                    if (player.WallBounceBudget > 0)
                        player.EmitBreathSatellite(at, Vector3.Reflect(direction, normal), wave, .44f);
                    if (player.loadout.Has(RunItemLoadout.UnstableFrequency))
                    {
                        Vector3 tangent = Vector3.Cross(Vector3.up, normal);
                        player.EmitBreathSatellite(at, tangent, wave, .32f);
                        player.EmitBreathSatellite(at, -tangent, wave, .32f);
                    }
                }
                int found = Physics.OverlapCapsuleNonAlloc(start, end, wave.Radius, contacts, mask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < found && count < struck.Length && player.BreathActive; i++)
                {
                    var actor = contacts[i].GetComponentInParent<Health>();
                    if (actor == null || actor.IsDead || actor.GetComponent<PlayerCombat>() != null ||
                        System.Array.IndexOf(struck, actor, 0, count) >= 0)
                        continue;
                    Vector3 offset = Vector3.ProjectOnPlane(actor.transform.position - start, Vector3.up);
                    if (Vector3.Dot(offset, direction) < 0f || Blocked(start, offset, mask, out _))
                        continue;
                    Strike(actor, offset.magnitude);
                }
            }

            private void Strike(Health target, float distance)
            {
                Vector3 point = ProjectilePool.ResonancePoint(target);
                float before = target.Current;
                float damage = player.AdjustExpansionHit(target, wave.Damage, distance);
                if (!target.ApplyDirectedDamage(damage, direction * wave.Knockback, player.gameObject, direction) ||
                    !player.BreathActive)
                    return;
                struck[count++] = target;
                float dealt = before - target.Current;
                if (target.IsDead)
                    player.OnExpansionDefeat(target);
                // One primary event per exhalation even if it pierces a whole row.
                if (count != 1 || dealt <= 0f)
                    return;
                player.OnExpansionHit(target, point, dealt, distance);
                if (player.loadout.Has(RunItemLoadout.LooseTooth))
                    player.TryQueueToothPulse(target, point, dealt);
                bool resonance = player.loadout.Has(RunItemLoadout.Resonance);
                bool speaker = player.loadout.Has(RunItemLoadout.BrokenSpeaker);
                if (resonance || speaker)
                {
                    bool cascade = target.IsDead && player.HasBuildTrait(BuildAttackTrait.Cascade);
                    player.projectilePool.ResolveScreamImpact(target, point, player.gameObject,
                        cascade ? Mathf.Max(dealt, damage * .85f) : dealt, player.blockingMask, resonance, speaker, cascade: cascade);
                }
            }
        }
    }
}
