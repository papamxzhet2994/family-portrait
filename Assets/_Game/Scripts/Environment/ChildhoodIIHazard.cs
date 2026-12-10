using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;

namespace FamilyPortrait.Environment
{
    internal enum ChildhoodIIHazardKind
    {
        Wire, Television, Furniture, Mirror, Floor, Toy, MovingObstacle, Explosive
    }

    /// <summary>A bounded room mechanism. Positions and directions supplied by the floor are in world XZ.</summary>
    [DisallowMultipleComponent]
    internal sealed class ChildhoodIIHazard : MonoBehaviour
    {
        private enum Phase { Rest, Warning, Active, Off }

        private readonly HashSet<Health> hit = new();
        private readonly Collider[] movementContacts = new Collider[32];
        private readonly RaycastHit[] sightHits = new RaycastHit[12];
        private ChildhoodIIHazardPresentation view;
        private Transform model;
        private Quaternion modelBind;
        private Vector3 modelHome, heading, origin, aim;
        private BoxCollider blocker, durabilitySurface;
        private Health durability, player;
        private Func<Stage02Enemy[]> enemies;
        private Action used, changed;
        private bool combat, spent, restoring, valid, moveHalted;
        private Phase phase;
        private float timeLeft, phaseLength, reach, travel, moveFrom, moveTo;
        private int solidMask;
        private Func<float> adamSpeed;
        private float acceleration, reaction, entranceGrace;
        private const float EscapePadding = .16f;

        internal void ConfigurePacing(Func<float> movementSpeed, float heroAcceleration,
            float reactionTime, float initialGrace)
        {
            adamSpeed = movementSpeed;
            acceleration = heroAcceleration;
            reaction = reactionTime;
            entranceGrace = Mathf.Max(0f, initialGrace);
        }

        // Worst radial start is at the center. Include acceleration from rest, not
        // just radius / top speed. Keep existing directional tells and impact timing.
        internal static float EscapeWarningSeconds(ChildhoodIIHazardKind kind, float baseline,
            float speed, float acceleration, float reaction)
        {
            if (kind is not (ChildhoodIIHazardKind.Wire or ChildhoodIIHazardKind.Floor or
                ChildhoodIIHazardKind.Toy or ChildhoodIIHazardKind.Mirror or ChildhoodIIHazardKind.Explosive) ||
                speed <= 0f || acceleration <= 0f || float.IsNaN(speed) || float.IsNaN(acceleration))
                return baseline;

            float target = RadiusFor(kind) + EscapePadding;
            float timeToSpeed = speed / acceleration;
            float acceleratedDistance = speed * timeToSpeed * .5f;
            float travelTime = target <= acceleratedDistance ? Mathf.Sqrt(2f * target / acceleration)
                : timeToSpeed + (target - acceleratedDistance) / speed;
            return Mathf.Max(baseline, Mathf.Min(1.65f, travelTime + Mathf.Max(0f, reaction)));
        }

        internal ChildhoodIIHazardKind Kind { get; private set; }
        internal bool Spent => spent;
        internal float RemainingHealth => durability == null ? 0f : durability.Current;
        internal float MaxDurability => durability == null ? 0f : durability.Max;
        internal bool CanBeSpent => Kind is ChildhoodIIHazardKind.Furniture or ChildhoodIIHazardKind.Mirror or
            ChildhoodIIHazardKind.Toy or ChildhoodIIHazardKind.Explosive;
        internal bool ToyProximityEnabled { get; set; } = true;
        internal Func<ChildhoodIIHazard, bool> CanStartAmbient { get; set; }
        internal bool IsBusy => phase is Phase.Warning or Phase.Active;

        internal static float RadiusFor(ChildhoodIIHazardKind kind) => kind switch
        {
            ChildhoodIIHazardKind.Wire => 1.15f,
            ChildhoodIIHazardKind.Mirror => 1.45f,
            ChildhoodIIHazardKind.Floor => 1.30f,
            ChildhoodIIHazardKind.Toy => 1.25f,
            ChildhoodIIHazardKind.Explosive => 1.48f,
            _ => HalfWidthFor(kind)
        };

        internal static float ReachFor(ChildhoodIIHazardKind kind) => kind switch
        {
            ChildhoodIIHazardKind.Television => 3.10f,
            ChildhoodIIHazardKind.Furniture => 1.65f,
            ChildhoodIIHazardKind.MovingObstacle => 2.30f,
            _ => 0f
        };

        internal static float HalfWidthFor(ChildhoodIIHazardKind kind) => kind switch
        {
            ChildhoodIIHazardKind.Television => .52f,
            ChildhoodIIHazardKind.Furniture => .58f,
            ChildhoodIIHazardKind.MovingObstacle => .51f,
            _ => 0f
        };

        internal const float MovingHalfDepth = .40f;
        internal const float FurnitureContact = .52f;
        internal const float TelevisionHalfDepth = .30f;
        internal static float DurabilityFor(ChildhoodIIHazardKind kind) => kind switch
        {
            ChildhoodIIHazardKind.Furniture => 6f,
            ChildhoodIIHazardKind.Mirror => 3.5f,
            ChildhoodIIHazardKind.Explosive => 3.5f,
            _ => 0f
        };

        internal void Initialize(ChildhoodIIHazardKind kind, Transform model, Vector3 direction,
            Action interacted, Action changed = null)
        {
            if (valid)
                return;
            valid = true;
            Kind = kind;
            this.model = model;
            modelBind = model != null ? model.localRotation : Quaternion.identity;
            modelHome = model != null ? model.position : transform.position;
            heading = Planar(direction).normalized;
            if (heading.sqrMagnitude < .5f)
                heading = Vector3.forward;
            solidMask = LayerMask.GetMask("EnvironmentSolid");
            used = interacted;
            this.changed = changed;
            view = gameObject.AddComponent<ChildhoodIIHazardPresentation>();
            view.Initialize(kind, model);

            if (kind == ChildhoodIIHazardKind.MovingObstacle)
            {
                var physical = new GameObject("Moving hazard collider");
                physical.transform.SetParent(transform, false);
                physical.transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
                int layer = LayerMask.NameToLayer("EnvironmentSolid");
                if (layer >= 0)
                    physical.layer = layer;
                blocker = physical.AddComponent<BoxCollider>();
                blocker.size = new Vector3(HalfWidthFor(kind) * 2f, .98f, MovingHalfDepth * 2f);
                blocker.center = Vector3.up * .49f;
                blocker.enabled = false;
            }
            else if (DurabilityFor(kind) > 0f)
            {
                // Use the ordinary Scream and companion projectile contact path. The prop does not impede walking.
                int layer = LayerMask.NameToLayer("EnvironmentSolid");
                if (layer >= 0)
                    gameObject.layer = layer;
                var surface = durabilitySurface = gameObject.AddComponent<BoxCollider>();
                surface.center = Vector3.up * (kind == ChildhoodIIHazardKind.Furniture ? .67f : .52f);
                surface.size = new Vector3(.80f, kind == ChildhoodIIHazardKind.Furniture ? 1.10f : .72f, .66f);
                surface.isTrigger = true;
                var target = gameObject.AddComponent<BreakableTarget>();
                durability = GetComponent<Health>();
                durability.Configure(DurabilityFor(kind), 0f);
                durability.DamageEnabled = false;
                // Keep the host alive for its warning and spent-state restore.
                var broken = new GameObject("Damaged prop state");
                broken.transform.SetParent(transform, false);
                target.ConfigureVisuals(null, broken, surface);
                surface.enabled = false;
                target.BrokenForCheckpoint += DurabilityBroken;
                durability.Changed += DurabilityChanged;
            }
            SetPhase(Phase.Off, 0f);
        }

        internal void SetCombat(Health actor, Func<Stage02Enemy[]> activeEnemies, bool active)
        {
            if (!valid)
                return;
            if (active && combat && player == actor)
            {
                enemies = activeEnemies;
                return;
            }
            if (!active || actor == null || actor.IsDead)
            {
                Stop();
                return;
            }
            player = actor;
            enemies = activeEnemies;
            combat = true;
            SetDurabilityEnabled(!spent);
            if (blocker != null)
                blocker.enabled = CanMoveTo(travel);
            if (spent)
                return;
            // Deliberately offset the cycles of neighbouring mechanisms. Never damage on entrance.
            float stagger = Mathf.Repeat(Mathf.Abs(transform.localPosition.x * .67f + transform.localPosition.z * .37f), .85f);
            bool automatic = Kind is ChildhoodIIHazardKind.Wire or ChildhoodIIHazardKind.Television or
                ChildhoodIIHazardKind.Floor or ChildhoodIIHazardKind.MovingObstacle;
            SetPhase(Phase.Rest, 1.55f + stagger + (Kind == ChildhoodIIHazardKind.MovingObstacle ? .48f : 0f) +
                (automatic ? entranceGrace : 0f));
        }

        internal bool CanInteract(Vector3 at) => combat && !spent && phase == Phase.Rest &&
            Kind is (ChildhoodIIHazardKind.Toy or ChildhoodIIHazardKind.Explosive) &&
            Mathf.Abs(at.y - transform.position.y) <= 1.3f &&
            Planar(at - transform.position).sqrMagnitude <= 1.62f * 1.62f &&
            ClearSight(transform.position, at);

        internal bool Interact()
        {
            if (player == null || !CanInteract(player.transform.position))
                return false;
            if (Kind == ChildhoodIIHazardKind.Explosive && durability != null)
                return durability.ApplyDamage(durability.Current, Vector3.zero, player.gameObject);
            SetSpentAndWarn();
            return true;
        }

        internal void RestoreSpent(bool value) => RestoreState(value, DurabilityFor(Kind));

        internal void RestoreState(bool value, float remainingHealth)
        {
            restoring = true;
            if (durability != null)
            {
                if (value)
                    GetComponent<BreakableTarget>().RestoreCheckpointBroken();
                else
                    durability.RestoreCheckpoint(durability.Max, 0f,
                        remainingHealth > 0f && remainingHealth <= durability.Max ? remainingHealth : durability.Max);
            }
            spent = value;
            if (value)
            {
                ApplySpentPose();
                SetPhase(Phase.Off, 0f);
            }
            SetDurabilityEnabled(combat && !spent);
            view?.SetSpent(value);
            restoring = false;
        }

        private void DurabilityChanged(Health health)
        {
            // Health.Changed is fired before Died. Never serialize a half-committed lethal hit.
            if (combat && !restoring && !health.IsDead)
                changed?.Invoke();
        }

        private void DurabilityBroken()
        {
            if (restoring || spent)
                return;
            if (combat)
                SetSpentAndWarn();
            else
                RestoreSpent(true);
        }

        private void SetSpentAndWarn()
        {
            spent = true;
            SetDurabilityEnabled(false);
            BeginWarning();
            // The interaction may start a pending ambush; the warning is already established.
            used?.Invoke();
            changed?.Invoke();
        }

        private void Update()
        {
            if (!combat)
                return;
            if (player == null || player.IsDead)
            {
                Stop();
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f || phase == Phase.Off)
                return;
            float previous = PhaseProgress;
            timeLeft = Mathf.Max(0f, timeLeft - dt);
            float progress = PhaseProgress;
            switch (phase)
            {
                case Phase.Rest:
                    if (timeLeft > 0f)
                        break;
                    if (Kind == ChildhoodIIHazardKind.Toy)
                    {
                        if (ToyProximityEnabled && CanInteract(player.transform.position))
                            SetSpentAndWarn();
                    }
                    else if (!spent && Kind is not (ChildhoodIIHazardKind.Furniture or ChildhoodIIHazardKind.Mirror or ChildhoodIIHazardKind.Explosive))
                    {
                        if (CanStartAmbient == null || CanStartAmbient(this))
                            BeginWarning();
                        else
                            timeLeft = .14f; // Yield to the room's existing warning, not to the frame rate.
                    }
                    break;
                case Phase.Warning:
                    if (timeLeft <= 0f)
                        BeginActive();
                    else
                        Draw(false, progress);
                    break;
                case Phase.Active:
                    TickActive(previous, progress);
                    if (combat && phase == Phase.Active && timeLeft <= 0f)
                        FinishActive();
                    break;
            }
        }

        private void BeginWarning()
        {
            origin = transform.position;
            aim = heading;
            reach = ReachFor(Kind);
            if (Kind == ChildhoodIIHazardKind.MovingObstacle)
            {
                moveHalted = false;
                moveFrom = travel;
                moveTo = travel >= reach * .5f ? 0f : reach;
                origin += heading * moveFrom;
                aim *= moveTo < moveFrom ? -1f : 1f;
                reach = Mathf.Abs(moveTo - moveFrom);
            }
            else if (Kind == ChildhoodIIHazardKind.Television)
                reach = Mathf.Min(reach, VisibleDistance(origin, heading, reach));
            float authoredWarning = Kind switch
            {
                ChildhoodIIHazardKind.Television => .81f,
                ChildhoodIIHazardKind.Furniture => .92f,
                ChildhoodIIHazardKind.Mirror => .79f,
                ChildhoodIIHazardKind.Toy => .77f,
                ChildhoodIIHazardKind.MovingObstacle => .69f,
                ChildhoodIIHazardKind.Explosive => .91f,
                _ => .78f
            };
            SetPhase(Phase.Warning, adamSpeed == null ? authoredWarning :
                EscapeWarningSeconds(Kind, authoredWarning, adamSpeed(), acceleration, reaction));
            view?.Cue(false, origin);
            Draw(false, 0f);
        }

        private void BeginActive()
        {
            hit.Clear();
            SetPhase(Phase.Active, Kind switch
            {
                ChildhoodIIHazardKind.Television => .46f,
                ChildhoodIIHazardKind.Floor => .72f,
                ChildhoodIIHazardKind.MovingObstacle => .86f,
                ChildhoodIIHazardKind.Furniture => .52f,
                ChildhoodIIHazardKind.Explosive => .57f,
                _ => .46f
            });
            if (Kind != ChildhoodIIHazardKind.Furniture)
                view?.Cue(true, origin);
            if (Kind is ChildhoodIIHazardKind.Mirror or ChildhoodIIHazardKind.Explosive)
                ApplySpentPose();
            TickActive(0f, 0f);
        }

        private void TickActive(float previous, float progress)
        {
            if (Kind == ChildhoodIIHazardKind.MovingObstacle)
            {
                AdvanceObstacle(progress);
                progress = Mathf.InverseLerp(moveFrom, moveTo, travel);
            }
            else if (Kind == ChildhoodIIHazardKind.Furniture)
            {
                SetFurnitureAngle(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, FurnitureContact, progress)));
                if (previous < FurnitureContact && progress >= FurnitureContact)
                {
                    view?.Cue(true, origin);
                    DamageRoster(previous, progress);
                }
            }
            else if (Kind is ChildhoodIIHazardKind.Floor or ChildhoodIIHazardKind.Television || progress <= 0f)
                DamageRoster(previous, progress);

            if (combat && phase == Phase.Active)
                Draw(true, progress);
        }

        private void FinishActive()
        {
            hit.Clear();
            view?.Clear();
            if (spent)
            {
                ApplySpentPose();
                view?.SetSpent(true);
                SetPhase(Phase.Off, 0f);
                return;
            }
            SetPhase(Phase.Rest, Kind switch
            {
                ChildhoodIIHazardKind.Television => 3.9f,
                ChildhoodIIHazardKind.Wire => 3.3f,
                ChildhoodIIHazardKind.Floor => 4.25f,
                _ => 3.1f
            });
        }

        private void DamageRoster(float previous, float progress)
        {
            Hurt(player, true, previous, progress);
            if (!combat)
                return;
            var roster = enemies?.Invoke();
            if (roster == null)
                return;
            for (int i = 0; i < roster.Length && combat; i++)
            {
                Stage02Enemy enemy = roster[i];
                if (enemy != null && enemy.isActiveAndEnabled)
                    Hurt(enemy.EnemyHealth, false, previous, progress);
            }
        }

        private void Hurt(Health actor, bool isPlayer, float previous, float progress)
        {
            if (actor == null || actor.IsDead || !actor.DamageEnabled || hit.Contains(actor))
                return;
            Vector3 position = actor.transform.position;
            Vector3 offset = position - origin;
            if (Mathf.Abs(offset.y) > 1.30f)
                return;
            offset.y = 0f;
            float projection = Vector3.Dot(offset, aim);
            float across = Mathf.Abs(Vector3.Dot(offset, Vector3.Cross(Vector3.up, aim)));
            bool inside = Kind switch
            {
                ChildhoodIIHazardKind.Television => reach > .15f && across <= HalfWidthFor(Kind) &&
                    projection >= Mathf.Max(0f, previous * reach - TelevisionHalfDepth) &&
                    projection <= Mathf.Min(reach, progress * reach + TelevisionHalfDepth),
                ChildhoodIIHazardKind.Furniture => projection >= 0f && projection <= reach && across <= HalfWidthFor(Kind),
                _ => ChildhoodElectricalFault.TryRadialOffset(origin, position, RadiusFor(Kind), 1.30f, out _)
            };
            if (!inside || !ClearSight(origin, position))
                return;
            hit.Add(actor);
            float amount = isPlayer ? 1f : Kind switch
            {
                ChildhoodIIHazardKind.Furniture => 5.5f,
                ChildhoodIIHazardKind.Explosive => 7f,
                ChildhoodIIHazardKind.Mirror => 3.6f,
                _ => 2.6f
            };
            Vector3 push = Kind is ChildhoodIIHazardKind.Furniture or ChildhoodIIHazardKind.Television ? aim : offset.normalized;
            string id = Kind switch
            {
                ChildhoodIIHazardKind.Wire => "ii_wire",
                ChildhoodIIHazardKind.Television => "ii_television",
                ChildhoodIIHazardKind.Furniture => "ii_furniture",
                ChildhoodIIHazardKind.Mirror => "ii_mirror",
                ChildhoodIIHazardKind.Floor => "ii_floor",
                ChildhoodIIHazardKind.Toy => "ii_toy",
                _ => "ii_explosive"
            };
            actor.ApplyAttributedDamage(amount, push * (isPlayer ? .65f : 1.55f), gameObject, push,
                new RunDamageOrigin(null, id, "hazard"));
        }

        private void AdvanceObstacle(float progress)
        {
            float desired = Mathf.Lerp(moveFrom, moveTo, Mathf.SmoothStep(0f, 1f, progress));
            if (blocker == null || moveHalted)
                return;
            if (!CanMoveTo(desired))
            {
                // Yield this entire leg. Returning to the original absolute timeline would
                // make it lurch through the route as soon as the player steps aside.
                moveHalted = true;
                return;
            }
            blocker.enabled = true;
            travel = desired;
            blocker.transform.position = transform.position + heading * travel;
            if (model != null)
                model.position = modelHome + heading * travel;
        }

        private bool CanMoveTo(float next)
        {
            float halfWidth = HalfWidthFor(Kind);
            float halfSweep = Mathf.Abs(next - travel) * .5f;
            Vector3 center = transform.position + heading * ((next + travel) * .5f);
            // Character bounds and solid intersections are checked over the entire swept segment;
            // a skipped frame never teleports the obstacle through an actor or a wall.
            if (BlockedByActor(player, center, halfWidth, halfSweep + MovingHalfDepth))
                return false;
            var roster = enemies?.Invoke();
            if (roster != null)
                foreach (var actor in roster)
                    if (actor != null && actor.isActiveAndEnabled &&
                        BlockedByActor(actor.EnemyHealth, center, halfWidth, halfSweep + MovingHalfDepth))
                        return false;
            int n = Physics.OverlapBoxNonAlloc(center + Vector3.up * .53f,
                new Vector3(halfWidth + .035f, .44f, halfSweep + MovingHalfDepth + .035f),
                movementContacts, Quaternion.LookRotation(heading, Vector3.up), ~0, QueryTriggerInteraction.Ignore);
            if (n >= movementContacts.Length)
                return false;
            for (int i = 0; i < n; i++)
            {
                Collider other = movementContacts[i];
                if (other == null || other.transform.IsChildOf(transform))
                    continue;
                if ((solidMask & (1 << other.gameObject.layer)) != 0 ||
                    other is CharacterController || other.GetComponentInParent<Health>() != null)
                    return false;
            }
            return true;
        }

        private bool BlockedByActor(Health actor, Vector3 center, float halfWidth, float halfDepth)
        {
            if (actor == null || actor.IsDead)
                return false;
            Vector3 offset = actor.transform.position - center;
            if (Mathf.Abs(offset.y) > 1.35f)
                return false;
            var controller = actor.GetComponent<CharacterController>();
            float margin = controller != null ? Mathf.Max(.34f, controller.radius) + .09f : .50f;
            return Mathf.Abs(Vector3.Dot(offset, heading)) <= halfDepth + margin &&
                Mathf.Abs(Vector3.Dot(offset, Vector3.Cross(Vector3.up, heading))) <= halfWidth + margin;
        }

        private bool ClearSight(Vector3 start, Vector3 end)
        {
            Vector3 offset = Planar(end - start);
            float distance = offset.magnitude;
            return distance <= .08f || VisibleDistance(start, offset / distance, distance) >= distance - .035f;
        }

        private float VisibleDistance(Vector3 start, Vector3 direction, float maximum)
        {
            int n = Physics.RaycastNonAlloc(start + Vector3.up * .58f, direction, sightHits,
                maximum, solidMask, QueryTriggerInteraction.Ignore);
            if (n >= sightHits.Length)
                return 0f; // Overflow must never permit a hit through cover.
            float nearest = maximum;
            for (int i = 0; i < n; i++)
            {
                var other = sightHits[i].collider;
                if (other != null && !other.transform.IsChildOf(transform))
                    nearest = Mathf.Min(nearest, Mathf.Max(0f, sightHits[i].distance - .04f));
            }
            return nearest;
        }

        private void ApplySpentPose()
        {
            if (Kind == ChildhoodIIHazardKind.Furniture)
                SetFurnitureAngle(1f);
            else if (Kind is (ChildhoodIIHazardKind.Mirror or ChildhoodIIHazardKind.Explosive) && model != null)
                model.gameObject.SetActive(false);
        }

        private void SetFurnitureAngle(float amount)
        {
            if (model == null)
                return;
            Vector3 axis = model.parent != null
                ? model.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, heading))
                : Vector3.Cross(Vector3.up, heading);
            model.localRotation = Quaternion.AngleAxis(88f * amount, axis) * modelBind;
        }

        private void Draw(bool live, float progress)
        {
            float radius = Kind == ChildhoodIIHazardKind.MovingObstacle ? MovingHalfDepth : RadiusFor(Kind);
            view?.Draw(origin, aim, reach, HalfWidthFor(Kind), radius, live, progress);
        }

        private float PhaseProgress => phaseLength <= 0f ? 0f : Mathf.Clamp01(1f - timeLeft / phaseLength);

        private void SetPhase(Phase value, float duration)
        {
            phase = value;
            timeLeft = phaseLength = duration;
        }

        private void SetDurabilityEnabled(bool value)
        {
            if (durability != null)
                durability.DamageEnabled = value;
            if (durabilitySurface != null)
                durabilitySurface.enabled = value;
        }

        private void Stop()
        {
            if (!combat && phase == Phase.Off)
                return;
            combat = false;
            player = null;
            enemies = null;
            SetDurabilityEnabled(false);
            if (blocker != null)
            {
                blocker.enabled = false;
                blocker.transform.position = transform.position;
                travel = 0f;
                if (model != null)
                    model.position = modelHome;
            }
            view?.Clear();
            if (spent)
            {
                ApplySpentPose();
                view?.SetSpent(true);
            }
            hit.Clear();
            SetPhase(Phase.Off, 0f);
        }

        private void OnDisable()
        {
            if (valid)
                Stop();
        }

        private void OnDestroy()
        {
            if (durability != null)
                durability.Changed -= DurabilityChanged;
        }

        private static Vector3 Planar(Vector3 point) => new(point.x, 0f, point.z);
    }
}
