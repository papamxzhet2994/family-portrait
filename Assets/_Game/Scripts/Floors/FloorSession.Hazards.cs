using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const int CurrentHazardVersion = 1;
        private int hazardVersion;
        private EnemyEncounter.Plan[] hazardLayoutPlans;

        private void PrepareStableHazardLayout()
        {
            if (hazardVersion == 0 || !IsSecondFloor)
                return;
            var size = roomFormatVersion == 0 ? null : (Func<FloorRoom, Vector2>)RoomDimensions;
            // Keep the exact pre-balance layout stream. Changing which foes show up
            // must not rename or remove hazards already serialized in Continue.
            hazardLayoutPlans = EnemyEncounter.PlanSecondFloorLegacyLayout(Layout, configuration.Encounters,
                FloorModifier.None, 0, size, difficulty, true);
        }

        private List<HazardSite> PlanRoomHazardSites(FloorRoom room, RoomInstance entry, Transform environment)
        {
            if (hazardVersion == 0 || room.Kind != RoomKind.Combat)
                return new List<HazardSite>(0);

            // Placement is independent of entry, temporary modifiers and visit history.
            // Those may affect the live roster, but never change checkpoint object IDs.
            EncounterStyle baseStyle = hazardLayoutPlans?[room.Id]?.Style ?? EncounterStyle.Group;
            uint layout = RouteRoll(room, 0xBF1703CFu);
            bool triggerSite = baseStyle == EncounterStyle.Ambush || room.Depth >= 2 && layout % 7u == 0u;
            bool shifting = !triggerSite && room.Depth >= 2 && (baseStyle == EncounterStyle.Waves || layout % 5u == 1u);
            entry.ShiftingHazards = shifting;
            return BuildHazardSites(room, entry, environment, triggerSite, shifting);
        }

        private void ConfigureRoomHazards(FloorRoom room, RoomInstance entry, Transform environment, int enemyCount)
        {
            var sites = entry.PreparedHazardSites ?? PlanRoomHazardSites(room, entry, environment);
            entry.PreparedHazardSites = null;
            if (sites.Count == 0)
                return;
            entry.HazardEnemies = () => entry.Combat.ActiveCombatEnemies;
            entry.HazardStartEnemyCount = enemyCount;
            var hazards = new List<ChildhoodIIHazard>(sites.Count);
            Func<ChildhoodIIHazard, bool> ambientSlot = sites.Count > 1 ?
                candidate => IsAmbientSlotFree(entry.Hazards, candidate) : null;
            for (int i = 0; i < sites.Count; i++)
            {
                HazardSite site = sites[i];
                var prop = new GameObject("hazard-" + (int)site.Kind + "-" + i);
                prop.transform.SetParent(entry.Root.transform, false);
                prop.transform.localPosition = site.Position;
                prop.transform.localRotation = Quaternion.LookRotation(site.Forward.sqrMagnitude > .01f
                    ? site.Forward : Vector3.forward);
                Transform art = BuildHazardArt(site.Source, prop.transform, site.Kind);
                if (site.Kind != ChildhoodIIHazardKind.Floor && art == null)
                {
                    Destroy(prop);
                    continue;
                }

                var hazard = prop.AddComponent<ChildhoodIIHazard>();
                hazard.CanStartAmbient = ambientSlot;
                bool ambushTrigger = entry.AmbushTrigger == null && entry.Combat.StyleOfEncounter == EncounterStyle.Ambush &&
                    site.Kind is ChildhoodIIHazardKind.Toy or ChildhoodIIHazardKind.Explosive;
                hazard.Initialize(site.Kind, art, prop.transform.forward,
                    ambushTrigger ? () => entry.Combat.NotifyEnvironmentInteraction() : null, run.MarkCheckpointDirty);
                if (challenge == null && replayRecipe == null)
                    hazard.ConfigurePacing(() => run.Player.Stats.MoveSpeed, motor.CombatAcceleration,
                        difficulty.HazardReactionSeconds, room.Depth <= 2 ? difficulty.EarlyHazardGrace : 0f);
                if (ambushTrigger)
                {
                    entry.AmbushTrigger = hazard;
                    hazard.ToyProximityEnabled = false;
                }
                hazards.Add(hazard);
            }
            entry.Hazards = hazards.ToArray();
            entry.Combat.ConfigureEnvironmentAmbush(entry.AmbushTrigger != null);
            if (entry.AmbushTrigger != null)
                entry.Combat.SetEnvironmentAmbushAnchor(entry.AmbushTrigger.transform);
        }

        private static bool IsAmbientSlotFree(ChildhoodIIHazard[] hazards, ChildhoodIIHazard candidate)
        {
            foreach (var other in hazards)
                if (other != candidate && other.IsBusy)
                    return false;
            return true;
        }

        private void RefreshHazards(RoomInstance entry)
        {
            if (entry.Hazards.Length == 0)
                return;
            var combat = entry.Combat;
            bool fighting = entry.State == Visit.Active && combat.State == Childhood.Stage02Room.Progress.Active &&
                run.Health != null && !run.Health.IsDead;
            fighting = fighting && combat.EnemyActionsReady();
            bool attackWindow = fighting && !combat.BetweenWaves;
            bool changedRoom = combat.WaveCount > 1 ? combat.ChallengeWave >= 2 :
                combat.Remaining < Mathf.Max(1, entry.HazardStartEnemyCount);
            for (int i = 0; i < entry.Hazards.Length; i++)
            {
                var hazard = entry.Hazards[i];
                bool staged = !entry.ShiftingHazards || i == 0 || changedRoom;
                bool trigger = fighting && entry.AmbushTrigger == hazard &&
                    (combat.EnvironmentAmbushArmed || hazard.IsBusy);
                bool movingBetweenWaves = fighting && combat.ChallengeWave > 0 && staged &&
                    hazard.Kind == ChildhoodIIHazardKind.MovingObstacle;
                hazard.SetCombat(run.Health, entry.HazardEnemies, (attackWindow && staged) || trigger || movingBetweenWaves);
            }
        }

        private static bool SafeHazardReinforcement(RoomInstance entry, Vector3 localPoint)
        {
            foreach (var hazard in entry.Hazards)
            {
                if (!hazard.IsBusy && hazard.Kind != ChildhoodIIHazardKind.MovingObstacle)
                    continue;
                var shape = new HazardFootprint(hazard.transform.localPosition,
                    hazard.transform.localRotation * Vector3.forward, hazard.Kind);
                if (shape.Within(localPoint, .30f))
                    return false;
            }
            return true;
        }

        private static void StopHazards(RoomInstance entry)
        {
            foreach (var hazard in entry.Hazards)
                hazard.SetCombat(null, null, false);
        }

        internal string NearbyHazardAction => NearbyHazard() is ChildhoodIIHazard hazard
            ? hazard.Kind == ChildhoodIIHazardKind.Explosive ? "Поджечь фитиль" : "Завести игрушку"
            : null;

        internal bool TryInteractHazard() => NearbyHazard()?.Interact() == true;

        private ChildhoodIIHazard NearbyHazard()
        {
            if (Current == null || instances[Current.Id] is not RoomInstance { State: Visit.Active } room)
                return null;
            Vector3 position = motor.transform.position;
            ChildhoodIIHazard nearest = null;
            float best = float.PositiveInfinity;
            foreach (var hazard in room.Hazards)
                if (hazard.CanInteract(position) && (position - hazard.transform.position).sqrMagnitude < best)
                {
                    nearest = hazard;
                    best = (position - hazard.transform.position).sqrMagnitude;
                }
            return nearest;
        }

        private static bool IsHazardBreakable(BreakableTarget target) =>
            target != null && target.GetComponentInParent<ChildhoodIIHazard>(true) != null;

        private static RoomHazardSnapshot[] CaptureHazards(RoomInstance entry) =>
            entry.Hazards.Where(h => h.Spent || h.MaxDurability > 0f && h.RemainingHealth < h.MaxDurability)
                .Select(h => new RoomHazardSnapshot
                {
                    hazardId = h.name,
                    spent = h.Spent,
                    remainingHealth = h.Spent ? 0f : h.RemainingHealth
                }).OrderBy(h => h.hazardId, StringComparer.Ordinal).ToArray();

        private static bool ValidateHazardStates(RoomInstance entry, RoomHazardSnapshot[] saved)
        {
            if (saved == null)
                return entry.Hazards.Length == 0;
            foreach (var state in saved)
            {
                var hazard = Array.Find(entry.Hazards, h => h.name == state.hazardId);
                if (hazard == null || state.spent && !hazard.CanBeSpent ||
                    !state.spent && (state.remainingHealth <= 0f || state.remainingHealth > hazard.MaxDurability))
                    return false;
            }
            return true;
        }

        private static void RestoreHazards(RoomInstance entry, RoomHazardSnapshot[] saved)
        {
            if (saved == null)
                return;
            foreach (var state in saved)
                Array.Find(entry.Hazards, h => h.name == state.hazardId)
                    .RestoreState(state.spent, state.remainingHealth);
        }

        // Copy render geometry from existing room props, not the prefab's scripts, lights,
        // physics or interactions. The hazard owns its collision and art pose independently.
        private static Transform BuildHazardArt(Transform source, Transform host, ChildhoodIIHazardKind kind)
        {
            if (source == null)
                return null;
            var pivot = new GameObject("Authored prop").transform;
            pivot.SetParent(host, false);
            var sizing = new GameObject("Prop geometry").transform;
            sizing.SetParent(pivot, false);
            var measured = new Bounds();
            bool hasMesh = false;
            Copy(source, sizing, true);
            if (!hasMesh)
            {
                Destroy(pivot.gameObject);
                return null;
            }

            Vector3 size = measured.size;
            float maxWidth, maxHeight, maxDepth;
            switch (kind)
            {
                case ChildhoodIIHazardKind.Wire: (maxWidth, maxHeight, maxDepth) = (.83f, .52f, .76f); break;
                case ChildhoodIIHazardKind.Television: (maxWidth, maxHeight, maxDepth) = (1.03f, .89f, .83f); break;
                case ChildhoodIIHazardKind.Furniture: (maxWidth, maxHeight, maxDepth) = (1.08f, 1.65f, .79f); break;
                case ChildhoodIIHazardKind.Mirror: (maxWidth, maxHeight, maxDepth) = (.86f, 1.12f, .52f); break;
                case ChildhoodIIHazardKind.Toy: (maxWidth, maxHeight, maxDepth) = (.65f, .70f, .64f); break;
                case ChildhoodIIHazardKind.MovingObstacle: (maxWidth, maxHeight, maxDepth) = (.91f, 1.22f, .72f); break;
                default: (maxWidth, maxHeight, maxDepth) = (.63f, .73f, .60f); break;
            }
            float scale = Mathf.Min(maxWidth / Mathf.Max(.005f, size.x),
                Mathf.Min(maxHeight / Mathf.Max(.005f, size.y), maxDepth / Mathf.Max(.005f, size.z)));
            sizing.localScale = Vector3.one * scale;
            sizing.localPosition = new Vector3(-measured.center.x, -measured.min.y, -measured.center.z) * scale;
            if (kind == ChildhoodIIHazardKind.Television)
            {
                sizing.localRotation = Quaternion.Euler(0f, 180f, 0f);
                sizing.localPosition = sizing.localRotation * sizing.localPosition;
            }
            ChildhoodIIHazardArt.TryReplace(source.name, sizing, measured);
            return pivot;

            void Copy(Transform authored, Transform parent, bool top)
            {
                var visible = new GameObject(authored.name).transform;
                visible.SetParent(parent, false);
                if (!top)
                {
                    visible.localPosition = authored.localPosition;
                    visible.localRotation = authored.localRotation;
                    visible.localScale = authored.localScale;
                }
                if (authored.TryGetComponent(out MeshFilter mesh) && mesh.sharedMesh != null &&
                    authored.TryGetComponent(out MeshRenderer original) && original.enabled)
                {
                    visible.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    var renderer = visible.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = original.sharedMaterials;
                    renderer.shadowCastingMode = original.shadowCastingMode;
                    renderer.receiveShadows = original.receiveShadows;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    Matrix4x4 projection = sizing.worldToLocalMatrix * visible.localToWorldMatrix;
                    Bounds bounds = mesh.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 e = bounds.extents;
                        var point = projection.MultiplyPoint3x4(bounds.center + new Vector3(
                            (i & 1) == 0 ? -e.x : e.x,
                            (i & 2) == 0 ? -e.y : e.y,
                            (i & 4) == 0 ? -e.z : e.z));
                        if (hasMesh) measured.Encapsulate(point);
                        else { measured = new Bounds(point, Vector3.zero); hasMesh = true; }
                    }
                }
                foreach (Transform child in authored)
                    if (child.gameObject.activeSelf)
                        Copy(child, visible, false);
            }
        }
    }
}
