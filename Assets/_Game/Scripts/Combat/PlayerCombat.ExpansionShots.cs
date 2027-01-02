using FamilyPortrait.Childhood;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Combat
{
    public sealed partial class PlayerCombat
    {
        private const string ExpansionMirror = "screaming_mirror", ExpansionFrequency = "broken_frequency",
            ExpansionNerves = "nervous_system", ExpansionAnger = "uncontrolled_anger";
        private const float ExpansionMirrorWindup = .19f, ExpansionMirrorLife = .47f, ExpansionMirrorPeriod = 1.10f;
        private const float ExpansionNerveStep = .125f, ExpansionNerveRateBonus = .42f, ExpansionAngerLife = 3.4f;
        private static readonly int ExpansionMirrorInk = Shader.PropertyToID("_Ink");

        private float expansionNerves, expansionNerveUntil, expansionAngerUntil, expansionAngerBurstAt,
            expansionMirrorAt, expansionMirrorNext;
        private int expansionFrequencyBeat, expansionMirrorSide;
        private bool expansionMirrorPending, expansionMirrorFork;
        private Vector3 expansionMirrorFoot, expansionMirrorMouth, expansionMirrorHeading, expansionMirrorInitialHeading;
        private PlayerStatValues expansionMirrorShot;
        private Transform expansionMirrorView, expansionMirrorBody;
        private Renderer expansionMirrorRenderer;
        private Mesh expansionMirrorMesh;
        private Material expansionMirrorMaterial;
        private Material[] expansionMirrorSlots;
        private MaterialPropertyBlock expansionMirrorBlock;
        private Vector3 expansionMirrorBodyPosition;
        private Quaternion expansionMirrorBodyRotation;

        internal float ExpansionNerveCharge => loadout.Has(ExpansionNerves) ? expansionNerves : 0f;
        internal bool ExpansionAngerActive => expansionAngerUntil > Time.time && loadout.Has(ExpansionAnger);

        private PlayerStatValues ApplyExpansionShotStats(PlayerStatValues value)
        {
            float nerves = ExpansionNerveCharge;
            bool angry = ExpansionAngerActive;
            if (nerves <= 0f && !angry)
                return value;
            value.FireRate = Mathf.Clamp(value.FireRate * (1f + nerves * (BuildRecipeEnabled ? .28f : ExpansionNerveRateBonus)) *
                (angry ? (BuildRecipeEnabled ? 1.10f : 1.16f) : 1f), .1f, 20f);
            value.Range = Mathf.Max(.2f, value.Range * (1f - (BuildRecipeEnabled ? .35f : .30f) * nerves));
            if (angry)
            {
                value.Damage *= BuildRecipeEnabled ? 1.15f : 1.23f;
                value.MoveSpeed *= BuildRecipeEnabled ? 1.05f : 1.10f;
                value.Radius *= BuildRecipeEnabled ? 1.07f : 1.14f;
                value.Knockback *= BuildRecipeEnabled ? 1.10f : 1.20f;
            }
            return value;
        }

        private void TickExpansionShots(float dt)
        {
            if (expansionNerves > 0f && Time.time > expansionNerveUntil)
                expansionNerves = Mathf.Max(0f, expansionNerves - dt * .52f);
            if (expansionMirrorView == null || !expansionMirrorView.gameObject.activeSelf)
                return;

            float age = Time.time - expansionMirrorAt;
            if (expansionMirrorPending && age >= ExpansionMirrorWindup)
            {
                expansionMirrorPending = false;
                if (!ScreamDisabled && projectilePool != null)
                {
                    if (OpenMirrorFoot(expansionMirrorFoot))
                        ReleaseExpansionMirror();
                    else
                    {
                        // A moving prop took the echo's spot during the wind-up. Keep the
                        // already-earned Frequency split, but emit it from Adam's clear origin.
                        if (expansionMirrorFork)
                            ReleaseExpansionFork(MouthOrigin(), expansionMirrorInitialHeading, expansionMirrorShot, false);
                        expansionMirrorView.gameObject.SetActive(false);
                        return;
                    }
                }
            }
            if (age >= ExpansionMirrorLife)
            {
                expansionMirrorView.gameObject.SetActive(false);
                return;
            }

            // Start as translucent glass, pull into the recorded attack pose, then recede.
            // There are no renderers with collider, AI, or Health components in the reflection.
            if (expansionMirrorRenderer == null)
                return;
            float appear = Mathf.SmoothStep(0f, 1f, age / .095f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, ExpansionMirrorLife, age));
            float recoil = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(ExpansionMirrorWindup, .36f, age));
            expansionMirrorBody.localPosition = expansionMirrorBodyPosition + Vector3.up * (.055f * appear) -
                Vector3.forward * (.105f * recoil);
            expansionMirrorBody.localRotation = expansionMirrorBodyRotation * Quaternion.Euler(-8f * recoil, 0f, 0f);
            Color tint = CombatVisuals.Informative(new Color(.42f, .75f, .87f, .68f * fade * appear));
            expansionMirrorBlock.SetColor(ExpansionMirrorInk, tint);
            expansionMirrorRenderer.SetPropertyBlock(expansionMirrorBlock);
        }

        private void FireExpansionExtras(Vector3 origin, Vector3 direction, PlayerStatValues shot)
        {
            if (projectilePool == null || ScreamDisabled)
                return;

            direction.y = 0f;
            if (direction.sqrMagnitude < .01f)
                return;
            direction.Normalize();

            if (loadout.Has(ExpansionNerves))
            {
                float before = expansionNerves;
                expansionNerves = Mathf.Min(1f, before + ExpansionNerveStep);
                // Very slow builds such as Mute can still ramp by firing on cadence.
                float sustain = Mathf.Clamp(1.56f / Mathf.Max(.1f, shot.FireRate), .36f, 2.8f);
                expansionNerveUntil = Time.time + sustain;
                if (before < .5f && expansionNerves >= .5f || before < .99f && expansionNerves >= .99f)
                    ExpansionItemArt.Play(ExpansionNerves, origin, direction, .56f + .30f * expansionNerves);
            }

            bool split = false;
            if (loadout.Has(ExpansionFrequency))
            {
                split = ++expansionFrequencyBeat == 3;
                if (split)
                    expansionFrequencyBeat = 0;
            }

            // The overlap cannot depend on two independent periods lining up forever: a
            // prismatic beat may bring the reflection forward, never below .63 s apart.
            float mirrorReady = expansionMirrorNext - (split ? .47f : 0f);
            bool mirrored = loadout.Has(ExpansionMirror) && Time.time >= mirrorReady &&
                QueueExpansionMirror(origin, direction, shot, split);
            if (split && !mirrored)
                ReleaseExpansionFork(origin, direction, shot, false);

            if (!ExpansionAngerActive || Time.time < expansionAngerBurstAt)
                return;

            // The broad short-range breath is additive; never replace the central attack, its
            // existing echoes/bounces, or the user's item procs. Bound it to one pair per beat.
            expansionAngerBurstAt = Time.time + .46f;
            var blow = ExpansionPulse(shot, .34f, .68f, .96f, 2.35f, .71f, 1.36f);
            bool one = LaunchExpansionWave(origin, RotateExpansionHeading(direction, -19f), blow);
            bool two = LaunchExpansionWave(origin, RotateExpansionHeading(direction, 19f), blow);
            if (one || two)
                ExpansionItemArt.Play(ExpansionAnger, origin, direction, .91f);
        }

        private void OnExpansionHeroHit(DamageHit hit)
        {
            if (!loadout.Has(ExpansionAnger) || !CanControl || Time.deltaTime <= 0f || hit.Amount <= 0f)
                return;
            bool entering = !ExpansionAngerActive;
            expansionAngerUntil = Time.time + ExpansionAngerLife;
            if (entering)
            {
                expansionAngerBurstAt = Time.time;
                Vector3 source = -hit.IncomingDirection;
                source.y = 0f;
                ExpansionItemArt.Play(ExpansionAnger, transform.position + Vector3.up * .86f,
                    source.sqrMagnitude > .025f ? source.normalized : transform.forward, 1.13f);
            }
        }

        private bool QueueExpansionMirror(Vector3 origin, Vector3 heading, PlayerStatValues shot, bool fork)
        {
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            float firstSide = (expansionMirrorSide & 1) == 0 ? 1f : -1f;
            Vector3 foot = transform.position;
            Vector3 offset = firstSide * side * 1.58f - heading * .26f;
            if (!UsableMirrorSite(foot, offset))
            {
                offset = -firstSide * side * 1.58f - heading * .26f;
                if (!UsableMirrorSite(foot, offset))
                    return false;
            }

            expansionMirrorFoot = foot + offset;
            expansionMirrorMouth = origin + offset;
            expansionMirrorHeading = (origin + heading * Mathf.Max(3.2f, shot.Range * .60f) -
                expansionMirrorMouth).normalized;
            expansionMirrorShot = shot;
            expansionMirrorInitialHeading = heading;
            expansionMirrorFork = fork;
            expansionMirrorAt = Time.time;
            expansionMirrorNext = Time.time + ExpansionMirrorPeriod;
            ShowExpansionMirror(foot, offset, heading);
            // Without a visible copy there must be no invisible echo or lost Frequency split.
            if (expansionMirrorView == null || !expansionMirrorView.gameObject.activeSelf)
                return false;
            expansionMirrorPending = true;
            expansionMirrorSide++;
            return true;
        }

        private static bool OpenMirrorFoot(Vector3 foot)
        {
            int solid = LayerMask.NameToLayer("EnvironmentSolid");
            int mask = solid < 0 ? 0 : 1 << solid;
            return mask == 0 || !Physics.CheckCapsule(foot + Vector3.up * .35f, foot + Vector3.up * 1.44f,
                .28f, mask, QueryTriggerInteraction.Ignore);
        }

        private static bool UsableMirrorSite(Vector3 origin, Vector3 offset)
        {
            int solid = LayerMask.NameToLayer("EnvironmentSolid");
            int mask = solid < 0 ? 0 : 1 << solid;
            return OpenMirrorFoot(origin + offset) && (mask == 0 ||
                !Physics.SphereCast(origin + Vector3.up * .78f, .24f, offset.normalized,
                    out _, offset.magnitude, mask, QueryTriggerInteraction.Ignore));
        }

        private void ReleaseExpansionMirror()
        {
            PlayerStatValues shot = expansionMirrorShot;
            Vector3 heading = expansionMirrorHeading;
            Vector3 origin = expansionMirrorMouth;
            var echo = ExpansionPulse(shot, .49f, .90f, .88f, 9.0f, .93f, .59f);
            if (expansionMirrorFork)
            {
                // A forked reflection raises a cross-angle instead of copying another fan.
                // Keep one main echo plus the two smaller prismatic bands.
                LaunchExpansionWave(origin, heading, echo);
                ReleaseExpansionFork(origin, heading, shot, true);
            }
            else
            {
                int count = Mathf.Clamp(shot.Impulses, 1, 3);
                echo.Damage /= Mathf.Lerp(1f, 1.46f, (count - 1f) * .5f);
                for (int i = 0; i < count; i++)
                {
                    float angle = count == 1 ? 0f :
                        Mathf.Lerp(-Mathf.Min(shot.Spread, 22f), Mathf.Min(shot.Spread, 22f), i / (count - 1f));
                    LaunchExpansionWave(origin, RotateExpansionHeading(heading, angle), echo);
                }
            }

            ExpansionItemArt.Play(ExpansionMirror, origin, heading, .92f);
        }

        private void ReleaseExpansionFork(Vector3 origin, Vector3 heading, PlayerStatValues shot, bool reflected)
        {
            // The strong forward wave keeps the original build's procs; the split bands are
            // deliberately weaker, shorter, and can't spawn children. Reflected bands cross aim.
            float angle = reflected ? 23f : 15f;
            var shard = ExpansionPulse(shot, .36f, .72f, .73f, 6.3f, 1.08f, .43f);
            bool one = LaunchExpansionWave(origin, RotateExpansionHeading(heading, -angle), shard);
            bool two = LaunchExpansionWave(origin, RotateExpansionHeading(heading, angle), shard);
            if (one || two)
                ExpansionItemArt.Play(ExpansionFrequency, origin, heading, reflected ? 1.14f : .91f);
        }

        private bool LaunchExpansionWave(Vector3 origin, Vector3 direction, PlayerStatValues shot) =>
            projectilePool.SpawnExpansionPulse(origin + direction * .055f, direction, gameObject, shot, blockingMask);

        private static PlayerStatValues ExpansionPulse(PlayerStatValues shot, float damage, float radius,
            float range, float rangeCap, float speed, float knockback)
        {
            shot.Damage *= damage;
            shot.Radius = Mathf.Clamp(shot.Radius * radius, .065f, .82f);
            shot.Range = Mathf.Clamp(shot.Range * range, .25f, rangeCap);
            shot.ProjectileSpeed = Mathf.Clamp(shot.ProjectileSpeed * speed, 1.2f, 32f);
            shot.Knockback *= knockback;
            shot.Impulses = 1;
            shot.Spread = 0f;
            return shot;
        }

        private static Vector3 RotateExpansionHeading(Vector3 direction, float degrees) =>
            Quaternion.AngleAxis(degrees, Vector3.up) * direction;

        private void ShowExpansionMirror(Vector3 foot, Vector3 offset, Vector3 heading)
        {
            if (expansionMirrorView == null)
            {
                var stage = new GameObject("Screaming Mirror · reflected Adam");
                expansionMirrorView = stage.transform;
                expansionMirrorView.SetParent(projectilePool.transform, false);
                Transform prop = ExpansionItemArt.Model(ExpansionMirror, expansionMirrorView);
                if (prop != null)
                {
                    prop.localScale *= .61f;
                    prop.localPosition = new Vector3(.28f, 0f, -.19f);
                }

                Shader shader = Resources.Load<Shader>("RunModifierEffects/ParanoiaSilhouette");
                if (shader != null)
                {
                    var copy = new GameObject("Baked attack pose", typeof(MeshFilter), typeof(MeshRenderer));
                    expansionMirrorBody = copy.transform;
                    expansionMirrorBody.SetParent(expansionMirrorView, false);
                    expansionMirrorRenderer = copy.GetComponent<MeshRenderer>();
                    expansionMirrorRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    expansionMirrorRenderer.receiveShadows = false;
                    expansionMirrorRenderer.lightProbeUsage = LightProbeUsage.Off;
                    expansionMirrorRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    expansionMirrorMesh = new Mesh { name = "Adam reflected pose", hideFlags = HideFlags.HideAndDontSave };
                    expansionMirrorMesh.MarkDynamic();
                    copy.GetComponent<MeshFilter>().sharedMesh = expansionMirrorMesh;
                    expansionMirrorMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    expansionMirrorBlock = new MaterialPropertyBlock();
                }
            }

            expansionMirrorView.SetPositionAndRotation(foot + offset, Quaternion.LookRotation(heading, Vector3.up));
            expansionMirrorView.gameObject.SetActive(true);
            var source = hero != null ? hero.Face : null;
            if (expansionMirrorRenderer == null || source == null || source.sharedMesh == null)
                return;
            source.BakeMesh(expansionMirrorMesh, false);
            if (expansionMirrorSlots == null || expansionMirrorSlots.Length != expansionMirrorMesh.subMeshCount)
            {
                expansionMirrorSlots = new Material[expansionMirrorMesh.subMeshCount];
                for (int i = 0; i < expansionMirrorSlots.Length; i++)
                    expansionMirrorSlots[i] = expansionMirrorMaterial;
                expansionMirrorRenderer.sharedMaterials = expansionMirrorSlots;
            }
            expansionMirrorBody.SetPositionAndRotation(source.transform.position + offset, source.transform.rotation);
            expansionMirrorBody.localScale = source.transform.lossyScale;
            expansionMirrorBodyPosition = expansionMirrorBody.localPosition;
            expansionMirrorBodyRotation = expansionMirrorBody.localRotation;
            expansionMirrorBlock.SetColor(ExpansionMirrorInk, new Color(.42f, .75f, .87f, .10f));
            expansionMirrorRenderer.SetPropertyBlock(expansionMirrorBlock);
        }

        private void ClearExpansionShots()
        {
            expansionNerves = expansionNerveUntil = expansionAngerUntil = expansionAngerBurstAt = 0f;
            expansionFrequencyBeat = expansionMirrorSide = 0;
            expansionMirrorAt = expansionMirrorNext = 0f;
            expansionMirrorPending = expansionMirrorFork = false;
            if (expansionMirrorView != null)
            {
                expansionMirrorView.gameObject.SetActive(false);
                Destroy(expansionMirrorView.gameObject);
            }
            if (expansionMirrorMesh != null) Destroy(expansionMirrorMesh);
            if (expansionMirrorMaterial != null) Destroy(expansionMirrorMaterial);
            expansionMirrorView = expansionMirrorBody = null;
            expansionMirrorRenderer = null;
            expansionMirrorMesh = null;
            expansionMirrorMaterial = null;
            expansionMirrorSlots = null;
            expansionMirrorBlock = null;
        }
    }
}
