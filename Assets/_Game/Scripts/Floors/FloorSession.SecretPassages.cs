using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Combat;
using FamilyPortrait.Audio;
using FamilyPortrait.Environment;
using FamilyPortrait.Childhood;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private sealed class SecretPassage
        {
            public FloorRoom Destination;
            public RoomOpening Opening;
            public BreakableTarget Panel;
            public Health Integrity;
            public Light Sliver;
            public bool WrongDoor, Heard;
        }

        private readonly HashSet<int> revealedSecrets = new();

        private bool CanTraverse(FloorRoom room) =>
            !IsHiddenWing(room) || revealedSecrets.Contains(room.Id);

        private void ConfigureSecretPassage(RoomInstance source, RoomOpening opening, FloorRoom destination)
        {
            bool wrong = SpecialKind(destination) == ChildhoodIISpecialRoomKind.WrongDoor;
            GameObject prefab = wrong ? null : Resources.Load<GameObject>("ChildhoodWallCrack");
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            if (!wrong && (prefab == null || layer < 0))
                return;

            var host = new GameObject(wrong ? "Hollow threshold" : "Cracked wall panel");
            host.layer = layer < 0 ? 0 : layer;
            host.transform.SetParent(opening.transform, false);
            float front = opening.WallFrontLocalZ();
            host.transform.localPosition = new Vector3(0f, 0f, front - .028f);
            var panel = host.AddComponent<BreakableTarget>();
            Health integrity = host.GetComponent<Health>();
            integrity.Configure(6f, 0f);
            integrity.DamageEnabled = false;
            Light sliver = null;
            if (wrong)
            {
                // A reflected sliver and a hollow latch, not a crack or an explicit map pin.
                var glint = new GameObject("Light under an absent door");
                glint.transform.SetParent(host.transform, false);
                glint.transform.localPosition = new Vector3(.29f, .18f, -.21f);
                sliver = glint.AddComponent<Light>();
                sliver.color = new Color(.64f, .72f, .74f);
                sliver.intensity = .62f;
                sliver.range = 1.12f;
                sliver.shadows = LightShadows.None;
                sliver.enabled = false;
            }
            else
            {
                var view = Instantiate(prefab, host.transform, false);
                foreach (Transform node in view.GetComponentsInChildren<Transform>(true))
                    node.gameObject.layer = layer;
                var target = host.AddComponent<BoxCollider>();
                target.isTrigger = true;
                target.center = new Vector3(0f, .83f, -.074f);
                target.size = new Vector3(.84f, 1.18f, .19f);
                panel.ConfigureVisuals(view, null, target);
            }

            var gate = new SecretPassage { Destination = destination, Opening = opening, Panel = panel,
                Integrity = integrity, WrongDoor = wrong, Sliver = sliver };
            source.SecretPassages ??= new List<SecretPassage>(1);
            source.SecretPassages.Add(gate);
            panel.BrokenForCheckpoint += () => RevealSecret(gate, true);
        }

        private void RevealSecret(SecretPassage gate, bool notify)
        {
            if (!revealedSecrets.Add(gate.Destination.Id))
                return;
            gate.Opening.Door.SetState(DoorState.Open, false);
            gate.Opening.SetDoorEnabled(true);
            if (!notify)
                return;
            if (gate.WrongDoor)
            {
                Vector3 threshold = gate.Opening.transform.TransformPoint(new Vector3(0f, .06f,
                    gate.Opening.WallFrontLocalZ() - .18f));
                RoomInteractionAccent.Emit(gate.Opening.transform, threshold, RoomInteractionAccent.Kind.Threshold);
                Stage02Audio.Active?.PlayWardrobeLatch(gate.Opening.transform.position);
            }
            var kind = SpecialKind(gate.Destination);
            bool standard = kind == ChildhoodIISpecialRoomKind.None;
            string secret = standard ? gate.Destination.Template.Identifier : SpecialProfileId(kind);
            ProfileProgress.SecretFound(secret);
            run.RecordRunSecret(secret);
            run.OnSecretPassageOpened(subtle: !standard);
            Changed?.Invoke();
        }

        internal void ArmSecretPassages(Stage02Room current)
        {
            if (Current == null || instances[Current.Id]?.Combat != current || current.State != Stage02Room.Progress.Cleared)
                return;

            var gates = instances[Current.Id].SecretPassages;
            if (gates == null)
                return;
            foreach (var gate in gates)
                if (!gate.WrongDoor && !gate.Panel.CheckpointBroken)
                    gate.Integrity.DamageEnabled = true;
        }

        private bool WrongDoorResponds() =>
            run.Player.ActiveItem != null || run.Player.OwnsItem("broken_microphone") ||
            run.Player.OwnsItem("feedback") || run.Player.OwnsItem("delay") ||
            run.Player.OwnsItem("broken_frequency");

        private SecretPassage NearbySpecialEntrance(RoomInstance current, float reach)
        {
            if (current.SecretPassages == null || current.Combat.State != Stage02Room.Progress.Cleared ||
                !run.Player.CanControl || !WrongDoorResponds())
                return null;
            foreach (var gate in current.SecretPassages)
            {
                if (!gate.WrongDoor || gate.Panel.CheckpointBroken)
                    continue;
                var p = gate.Opening.transform.InverseTransformPoint(motor.transform.position);
                if (Mathf.Abs(p.x) < 1.02f && p.z >= -reach && p.z <= .28f)
                    return gate;
            }
            return null;
        }

        private void TickSpecialEntranceCue(RoomInstance current)
        {
            if (current.SecretPassages == null)
                return;
            var near = NearbySpecialEntrance(current, 2.45f);
            foreach (var gate in current.SecretPassages)
            {
                if (gate.WrongDoor && gate.Sliver != null)
                    gate.Sliver.enabled = gate == near;
                if (gate.Heard || gate.Panel.CheckpointBroken || current.Combat.State != Stage02Room.Progress.Cleared)
                    continue;
                var p = gate.Opening.transform.InverseTransformPoint(motor.transform.position);
                if (gate == near || SpecialKind(gate.Destination) == ChildhoodIISpecialRoomKind.BehindTheWall &&
                    Mathf.Abs(p.x) < 1.45f && p.z >= -2.35f && p.z <= .28f)
                {
                    gate.Heard = true;
                    Stage02Audio.Active?.PlayWardrobeLatch(gate.Opening.transform.position);
                }
            }
        }

        private bool CheckpointHasSecretEntrance(FloorRoom room, Dictionary<string, RoomSnapshot> saved)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var parent) ||
                    instances[parent.Id] is not RoomInstance prior || prior.SecretPassages == null)
                    continue;

                var state = saved[CheckpointId(parent)];
                foreach (var gate in prior.SecretPassages)
                    if (gate.Destination == room && state.destroyedBreakableIds.Contains(
                        StableNodeId(prior, gate.Panel), StringComparer.Ordinal))
                        return true;
            }
            return false;
        }

        private void RestoreOpenedSecretPassages(RoomInstance entry)
        {
            if (entry.SecretPassages == null)
                return;
            foreach (var gate in entry.SecretPassages)
                if (gate.Panel.CheckpointBroken)
                    RevealSecret(gate, false);
        }
    }
}
