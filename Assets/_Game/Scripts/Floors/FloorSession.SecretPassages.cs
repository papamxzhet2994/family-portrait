using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Combat;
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
        }

        private readonly HashSet<int> revealedSecrets = new();

        private bool CanTraverse(FloorRoom room) =>
            room.Kind != RoomKind.Secret || revealedSecrets.Contains(room.Id);

        private void ConfigureSecretPassage(RoomInstance source, RoomOpening opening, FloorRoom destination)
        {
            GameObject prefab = Resources.Load<GameObject>("ChildhoodWallCrack");
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            if (prefab == null || layer < 0)
                return;

            var host = new GameObject("Cracked wall panel");
            host.layer = layer;
            host.transform.SetParent(opening.transform, false);
            float front = opening.WallFrontLocalZ();
            host.transform.localPosition = new Vector3(0f, 0f, front - .028f);
            var view = Instantiate(prefab, host.transform, false);
            foreach (Transform node in view.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = layer;

            var target = host.AddComponent<BoxCollider>();
            target.isTrigger = true;
            target.center = new Vector3(0f, .83f, -.074f);
            target.size = new Vector3(.84f, 1.18f, .19f);
            var panel = host.AddComponent<BreakableTarget>();
            Health integrity = host.GetComponent<Health>();
            integrity.Configure(6f, 0f);
            integrity.DamageEnabled = false;
            panel.ConfigureVisuals(view, null, target);

            var gate = new SecretPassage { Destination = destination, Opening = opening, Panel = panel, Integrity = integrity };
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
            ProfileProgress.SecretFound(gate.Destination.Template.Identifier);
            run.RecordRunSecret(gate.Destination.Template.Identifier);
            run.OnSecretPassageOpened();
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
                if (!gate.Panel.CheckpointBroken)
                    gate.Integrity.DamageEnabled = true;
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
