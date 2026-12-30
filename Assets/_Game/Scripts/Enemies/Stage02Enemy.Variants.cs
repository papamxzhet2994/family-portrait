using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    public sealed partial class Stage02Enemy
    {
        private struct Trail
        {
            internal EnemyVariantCue Cue;
            internal StrikeView Spill;
            internal Vector3 Center;
            internal float Born;
            internal bool Spent;
        }

        private const float CorpseWarning = 1.05f;
        private const float CorpseBurstLength = .27f;
        private const float CorpseRange = 2.25f;
        private const float TrailWarmup = .40f;
        private const float TrailLength = 2.70f;
        private const float TrailRadius = .81f;
        private const float CounterRange = 5.2f;
        private static readonly Color AmberInk = new(1f, .58f, .26f);
        private static readonly Color VioletInk = new(.89f, .62f, 1f);
        private static readonly Color GreenInk = new(.65f, .83f, .29f);

        private EnemyVariant variant;
        private EnemyVariantCue variantCue;
        private Trail[] traces;
        private int traceIndex;
        private bool variantReady, deathBurstSpent;
        private float counterQueuedUntil, counterFiresAt, counterStartedAt, counterReadyAt;
        private Vector3 counterAim;

        public string BaseBestiaryId => archetype switch
        {
            Archetype.Whisper => "whisper",
            Archetype.Watcher => "watcher",
            Archetype.Toy => "toy",
            Archetype.Crawler => "crawler",
            Archetype.Mockery => "mockery",
            Archetype.Tantrum => "tantrum",
            Archetype.Puppet => "puppet",
            Archetype.Hollow => "hollow",
            Archetype.Twins => "twins",
            Archetype.Grudge => "grudge",
            Archetype.Reflection => "reflection",
            Archetype.BrokenDoll => "broken_doll",
            Archetype.Mite => "mite",
            Archetype.Fly => "fly",
            Archetype.Dustling => "dustling",
            Archetype.WindUp => "wind_up",
            Archetype.Tick => "tick",
            Archetype.Spitter => "spitter",
            Archetype.Popper => "popper",
            Archetype.Splitter or Archetype.SplitterWhelp => "splitter",
            Archetype.ButtonEye => "button_eye",
            Archetype.JackSpring => "jack_spring",
            Archetype.TinSkate => "tin_skate",
            Archetype.Viewfinder => "viewfinder",
            Archetype.SeamDoll or Archetype.SeamScrap => "seam_doll",
            Archetype.PullCord => "pull_cord",
            _ => string.Empty
        };

        // Stable catalogue keys are explicit, not derived from localized display names or enum order.
        public string VariantId => variant switch
        {
            EnemyVariant.Aggressive => "aggressive",
            EnemyVariant.Unstable => "unstable",
            EnemyVariant.Resonant => "resonant",
            EnemyVariant.Armored => "armored",
            EnemyVariant.Infected => "infected",
            EnemyVariant.Elite => "elite",
            _ => string.Empty
        };

        public string BestiaryId => VariantId.Length == 0 ? BaseBestiaryId : BaseBestiaryId + "_" + VariantId;

        internal void SetVariant(EnemyVariant value)
        {
            if (variantReady || activated)
                return;
            variant = value;
            if (body != null)
                BuildVariant();
        }

        private bool Faster => variant is EnemyVariant.Aggressive or EnemyVariant.Elite;
        private bool CanCounter => variant is EnemyVariant.Resonant or EnemyVariant.Elite;
        private float VariantPace => variant == EnemyVariant.Aggressive ? 1.15f : variant == EnemyVariant.Elite ? 1.09f : 1f;
        private float VariantRest => variant == EnemyVariant.Aggressive ? .76f : variant == EnemyVariant.Elite ? .90f : 1f;
        private float VariantDeathTime => variant == EnemyVariant.Unstable ? CorpseWarning + CorpseBurstLength : DeathTime;

        private void BindVariantMesh()
        {
            if (CanCounter) variantMesh = Resources.Load<Mesh>("ChildhoodStrikes/Counter");
            if (variant == EnemyVariant.Unstable) variantMesh = Resources.Load<Mesh>("ChildhoodStrikes/Popper");
            if (variant == EnemyVariant.Infected) variantMesh = Resources.Load<Mesh>("ChildhoodStrikes/Infection");
        }

        private void BuildVariant()
        {
            if (variantReady || variant == EnemyVariant.None)
                return;
            variantReady = true;
            if (SolidStrikes) BindVariantMesh();
            if (variant == EnemyVariant.Elite)
                health.Configure(health.Max * 1.18f, .05f);
            if (variant == EnemyVariant.Armored)
                health.IncomingScale = ScaleArmor;
            var shell = Resources.Load<GameObject>($"EnemyVariants/{variant}");
            if (shell != null)
            {
                var fit = Instantiate(shell, transform, false);
                fit.name = $"{variant} · costume";
                var controller = GetComponent<CharacterController>();
                // Source mesh lower origin is at the floor; fit using the same body capsule as combat.
                float scale = Mathf.Clamp(controller.height / 1.22f, .47f, 1.45f);
                fit.transform.localScale = Vector3.one * scale;
                if (visual != null)
                {
                    foreach (var bone in visual.GetComponentsInChildren<Transform>(true))
                    {
                        if (bone.name != "Chest")
                            continue;
                        fit.transform.SetParent(bone, true);
                        break;
                    }
                }
            }
            if (variant != EnemyVariant.Armored)
                variantCue = VariantMark("Variant tell");
            if (variant == EnemyVariant.Infected)
                traces = new[] { new Trail { Cue = VariantMark("Infection trace A") }, new Trail { Cue = VariantMark("Infection trace B") } };
        }

        private EnemyVariantCue VariantMark(string label)
        {
            var marker = new GameObject(label);
            marker.transform.SetParent(transform, false);
            return marker.AddComponent<EnemyVariantCue>();
        }

        private float ScaleArmor(DamageHit hit)
        {
            if (!PlayerStrike(hit))
                return 1f;
            Vector3 direction = hit.IncomingDirection.sqrMagnitude > .0001f ? hit.IncomingDirection
                : transform.position - hit.Source.transform.position;
            return EnemyVariantRules.ArmorScale(transform.forward, direction);
        }

        private static bool PlayerStrike(DamageHit hit) =>
            hit.Source != null && hit.Source.GetComponentInParent<PlayerCombat>() != null;

        private void ObserveVariantHit(DamageHit hit)
        {
            if (!CanCounter || Time.time < counterReadyAt || !PlayerStrike(hit) || counterFiresAt > 0f)
                return;
            // Do not stack charges on repeats, an item burst, or additional projectiles.
            if (counterQueuedUntil <= Time.time)
                counterQueuedUntil = Time.time + 1.2f;
        }

        private void InterruptCounter()
        {
            if (counterFiresAt <= 0f)
                return;
            counterQueuedUntil = counterFiresAt = 0f;
            variantCue?.Hide();
        }

        private bool CounterTick(float dt)
        {
            if (!CanCounter || projectiles == null)
                return false;
            if (counterFiresAt <= 0f)
            {
                if (!EntryAttackReady || counterQueuedUntil <= Time.time || CurrentState is not (State.Chase or State.Idle or State.Recovery or State.Reposition))
                    return false;
                Vector3 path = Flatten(player.position - transform.position);
                if (path.magnitude > CounterRange || path.sqrMagnitude < (continuousCombat ? 1f : .04f) ||
                    !body.Sight(transform.position, path.normalized, path.magnitude) ||
                    attackPermission != null && !attackPermission(this))
                    return false;
                counterAim = path.normalized;
                counterStartedAt = Time.time;
                counterFiresAt = continuousCombat ? Time.time : Time.time + (variant == EnemyVariant.Elite ? 1f : .86f);
                counterReadyAt = Time.time + 3.7f;
                counterQueuedUntil = 0f;
                cue.Hide();
                if (!continuousCombat)
                {
                    presentation.Enter(State.Telegraph, counterFiresAt - counterStartedAt, Speed);
                    if (UsesSecondFloorAssignedVariantFoley && sound.tell != null) PlayCue(sound.tell, .59f);
                    else Stage02Audio.Active?.PlayEnemyTell(transform.position, (int)archetype);
                }
            }

            Face(counterAim, dt, true);
            body.Move(Vector3.zero, dt);
            float length = body.Clearance(transform.position, counterAim, CounterRange, .17f);
            if (!continuousCombat)
            {
                float t = Mathf.InverseLerp(counterStartedAt, counterFiresAt, Time.time);
                if (!SolidStrikes && !UsesSecondFloorCombat)
                    variantCue.Lane(transform.position, counterAim, length, VioletInk, t, false);
                presentation.Pose(State.Telegraph, Time.time - counterStartedAt, AttackTime, dt);
            }
            if (Time.time >= counterFiresAt)
            {
                if (length > .26f)
                    projectiles.SpawnEnemy(transform.position + Vector3.up * .09f, counterAim, gameObject,
                        1f, 4.65f, length, 1.15f, HostileShot.Shockwave, .14f);
                AttackEndedAt = Time.time;
                counterFiresAt = 0f;
                if (UsesSecondFloorAssignedVariantFoley && sound.strike != null) PlayStrike();
                else Stage02Audio.Active?.PlayEnemyAttack(transform.position, (int)archetype);
                variantCue.Hide();
                ChangeState(State.Recovery, .33f);
                attackDelay = Mathf.Max(attackDelay, .45f);
            }
            return true;
        }

        private void PlantTrace()
        {
            if (traces == null || !body.HasGround(transform.position))
                return;
            int slot = traceIndex++ % traces.Length;
            traces[slot].Center = transform.position;
            traces[slot].Born = Time.time;
            traces[slot].Spent = false;
        }

        private void TraceTick()
        {
            if (traces == null)
                return;
            for (int i = 0; i < traces.Length; ++i)
            {
                ref var trace = ref traces[i];
                float age = Time.time - trace.Born;
                if (trace.Born <= 0f || age >= TrailLength)
                {
                    trace.Cue.Hide();
                    trace.Spill?.Hide();
                    continue;
                }
                bool live = age >= TrailWarmup;
                if (SolidStrikes && variantMesh)
                {
                    trace.Spill ??= new StrikeView(transform, strikeMaterial);
                    trace.Spill.Draw(variantMesh, trace.Center + Vector3.up*.016f, Vector3.forward,
                        TrailRadius * Mathf.SmoothStep(.15f, 1f, age / TrailWarmup), GreenInk, age);
                }
                else if (UsesSecondFloorCombat)
                    trace.Cue.PhysicalHazard(trace.Center, TrailRadius, GreenInk, age / TrailWarmup, live, cloth: false);
                else trace.Cue.Circle(trace.Center, TrailRadius, GreenInk, age / TrailWarmup, live);
                if (live && !trace.Spent && TryAreaHit(trace.Center, TrailRadius, 1f))
                    trace.Spent = true;
            }
        }

        private void TellVariant(Vector3 aim, float length, float progress)
        {
            if (!UsesSecondFloorCombat && Faster && variantCue != null)
                variantCue.Lane(transform.position, aim, length, AmberInk, progress, true);
        }

        private void CleanupVariant()
        {
            variantCue?.Hide();
            if (traces != null)
                foreach (var trace in traces)
                {
                    trace.Cue.Hide();
                    trace.Spill?.Hide();
                }
        }

        private void DeathVariantTick()
        {
            if (variant != EnemyVariant.Unstable)
                return;
            bool pending = stateAge < CorpseWarning;
            float progress = pending ? stateAge / CorpseWarning : (stateAge - CorpseWarning) / CorpseBurstLength;
            if (UsesSecondFloorCombat)
                variantCue.PhysicalRupture(transform.position, CorpseRange, AmberInk, progress, pending);
            else if (!SolidStrikes) variantCue.Circle(transform.position, CorpseRange, AmberInk, progress, !pending, !pending);
            if (pending || deathBurstSpent)
                return;
            deathBurstSpent = true;
            if (UsesSecondFloorAssignedVariantFoley && sound.strike != null) PlayStrike();
            else Stage02Audio.Active?.PlayEnemyAttack(transform.position, (int)archetype);
            TryAreaHit(transform.position, CorpseRange, 1f);
        }

        private bool TryAreaHit(Vector3 center, float radius, float damage)
        {
            if (player == null || playerHealth == null || playerHealth.IsDead || !HostileActionsReady)
                return false;
            Vector3 delta = Flatten(player.position - center);
            float distance = delta.magnitude;
            if (distance > radius || distance > .005f && !body.Sight(center, delta / distance, distance))
                return false;
            Vector3 away = distance > .005f ? delta / distance : transform.forward;
            return playerHealth.ApplyDirectedDamage(damage, away * 1.55f, gameObject, away);
        }
    }
}
