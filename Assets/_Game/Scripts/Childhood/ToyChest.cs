using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using UnityEngine;
using static FamilyPortrait.Combat.AttackEffectMesh;

namespace FamilyPortrait.Childhood
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class ToyChest : MonoBehaviour
    {
        internal enum Outcome { None, Medicine, Healed, Warning }
        private enum State { Closed, Medicine, Warning, Spent }

        private const float SafeRadius = 1.15f, WarningSeconds = 1.30f;
        private const float Bandage = 1f;
        private AttackEffectMesh inkMesh;
        private Transform lidSource;
        private PlayerCombat actor;
        private bool trap;
        private State state;
        private float timeLeft, aftershock;

        internal bool TrapPending => state == State.Warning;
        internal bool Spent => state == State.Spent;
        internal bool MedicineAvailable => state == State.Medicine;

        private void Awake() => inkMesh = new AttackEffectMesh(this, "Wind-up chest warning", 230, hazard: true);
        private void OnDestroy() => inkMesh?.Release();

        internal void Configure(Transform model, bool springLoaded)
        {
            lidSource = model;
            trap = springLoaded;
            // Put the warning in front of the box and at floor height. Keep the
            // model's own transform and colliders independent of the marker.
            Vector3 at = model.position - model.forward * .50f;
            at.y = transform.parent.position.y + .048f;
            transform.position = at;
            transform.rotation = Quaternion.identity;
        }

        internal string NearbyAction(PlayerCombat player)
        {
            if (player == null || !player.CanControl || lidSource == null ||
                !RunPickup.Within(player.transform, transform.position, 1.42f))
                return null;
            return state switch
            {
                State.Closed => "Открыть сундук",
                State.Medicine when player.Health.Current < player.Health.Max => "Взять пластырь",
                _ => null
            };
        }

        internal Outcome Use(PlayerCombat player, out float restored)
        {
            restored = 0f;
            if (NearbyAction(player) == null)
                return Outcome.None;
            if (state == State.Closed)
            {
                RoomPropView.ShowAlternate(lidSource, "ToyTrunkOpen");
                Stage02Audio.Active?.PlayDoor(lidSource.position, false);
                if (trap)
                {
                    timeLeft = WarningSeconds;
                    actor = player;
                    state = State.Warning;
                    Stage02Audio.Active?.PlayToyChestCue(transform.position, false);
                    Draw(false);
                    return Outcome.Warning;
                }
                state = State.Medicine;
            }
            float before = player.Health.Current;
            player.Health.Heal(Bandage);
            restored = player.Health.Current - before;
            if (restored <= 0f)
                return Outcome.Medicine;
            state = State.Spent;
            Stage02Audio.Active?.PlayPickup(transform.position);
            return Outcome.Healed;
        }

        internal bool CanRestoreMedicine => !trap;
        internal void RestoreOpened(bool spent)
        {
            state = spent ? State.Spent : State.Medicine;
            RoomPropView.ShowAlternate(lidSource, "ToyTrunkOpen");
        }

        // Leaving the room can disarm the toy, but never refreshes its loot.
        internal void CancelTrap()
        {
            if (state == State.Warning)
                state = State.Spent;
            actor = null;
            aftershock = 0f;
            inkMesh?.Hide();
        }

        // Tick only for the current room. Let FloorSession update the checkpoint
        // after the timed effect resolves, including any health change.
        internal bool TickActive()
        {
            if (Time.deltaTime <= 0f)
                return false;
            if (state == State.Warning)
            {
                timeLeft -= Time.deltaTime;
                if (timeLeft > 0f)
                {
                    Draw(false);
                    return false;
                }

                state = State.Spent;
                if (actor != null && !actor.Health.IsDead &&
                    RunPickup.Within(actor.transform, transform.position, SafeRadius))
                {
                    Vector3 away = Vector3.ProjectOnPlane(actor.transform.position - transform.position, Vector3.up);
                    if (away.sqrMagnitude < .01f)
                        away = actor.transform.forward;
                    actor.Health.ApplyDirectedDamage(1f, away.normalized * 2.8f, gameObject, away.normalized);
                }
                actor = null;
                aftershock = .23f;
                Stage02Audio.Active?.PlayToyChestCue(transform.position, true);
                Draw(true);
                return true;
            }
            if (aftershock > 0f)
            {
                aftershock -= Time.deltaTime;
                if (aftershock > 0f)
                    Draw(true);
                else
                    inkMesh?.Hide();
            }
            return false;
        }

        private static Vector3 Bearing(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        private void Draw(bool impact)
        {
            if (inkMesh == null)
                return;
            float age = impact ? 1f - aftershock / .23f : 1f - timeLeft / WarningSeconds;
            float radius = impact ? Mathf.Lerp(.35f, SafeRadius, age) : SafeRadius;
            var color = impact ? Ink(new Color(1f, .52f, .27f), (1f - age) * .79f) :
                Ink(new Color(.98f, .64f, .28f), Mathf.Lerp(.50f, .88f, age));
            inkMesh.Begin();
            const int segments = 36;
            for (int i = 0; i < segments; i++)
            {
                if (!impact && i % 3 == 2)
                    continue;
                float a = i * (2f * Mathf.PI / segments);
                float b = (i + 1) * (2f * Mathf.PI / segments);
                inkMesh.Line(Bearing(a) * radius, Bearing(b) * radius, impact ? .045f : .039f, color);
            }
            inkMesh.Upload();
        }
    }
}
