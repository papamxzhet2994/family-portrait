using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private void ConfigureChildhoodIISpecialCombat(FloorRoom room, RoomInstance result,
            ChildhoodIISpecialRoomKind kind, Vector3 localInteraction, Transform environment)
        {
            bool trial = kind == ChildhoodIISpecialRoomKind.DoubleTrouble;
            if (environment == null || !trial && kind != ChildhoodIISpecialRoomKind.WrongDoor)
                return;

            var close = FindEncounterEnemy(trial ? Kind.Puppet : Kind.Reflection);
            var far = FindEncounterEnemy(trial ? Kind.Hollow : Kind.Reflection);
            if (close == null || far == null)
                return;

            var root = result.Root.transform;
            var space = result.SpawnSpace ??= new EncounterSpace(root, room, RoomDimensions(room),
                EntryPointsFor(room), roomFormatVersion != 0);
            space.ProtectEnemyEntrances(result.Openings);
            var door = space.PlayerEntry(FirstOpenSide(room));
            var clearance = Mathf.Max(3.2f, configuration.Encounters.EntryClearance);
            Vector3 activation = trial ? localInteraction : door;
            if (!space.TrySpecialPair(activation, door, clearance, trial, out Vector3 first, out Vector3 second))
                return; // A custom layout without two legal cells never traps Adam or issues free combat loot.

            var actors = new[]
            {
                MakeDormant(close, root, first, 0f),
                MakeDormant(far, root, second, 0f)
            };
            for (int i = 0; i < actors.Length; i++)
            {
                actors[i].EnableRoomRoles();
                if (trial)
                    actors[i].SetVariant(i == 0 ? EnemyVariant.Aggressive : EnemyVariant.Armored);
            }

            ConfigureEnemyApproach(room, result, actors);
            if (trial)
            {
                var bellHost = new GameObject("Double Trouble · challenge");
                bellHost.transform.SetParent(root, false);
                bellHost.transform.localPosition = localInteraction;
                var bell = bellHost.AddComponent<ChallengeBell>();
                if (TryInstallDoubleTroubleBellVisual(bellHost.transform))
                    HideLegacyDoubleTroubleDrum(environment);
                result.Combat.ConfigureSingleChallenge(bell, actors, configuration.Encounters, actor =>
                {
                    Vector3 caller = root.InverseTransformPoint(actor.position);
                    // Recheck relative to Adam, not just the bell. If either safe position is
                    // missing, leave the challenge dormant and the exit open.
                    if (!space.TrySpecialPair(caller, door, clearance, true, out var a, out var b))
                        return false;
                    actors[0].transform.localPosition = a;
                    actors[1].transform.localPosition = b;
                    return true;
                });
                result.Combat.ChallengeWaveStarted += run.OnChallengeWaveStarted;
            }
            else
                result.Combat.ConfigureMirroredCrossfire(actors, configuration.Encounters);

            // ConfigureEncounter applies the regular pack's opening timing; apply the curated
            // stagger afterward so the pair never opens on the same beat at the doorway.
            actors[0].SetOpeningAttackDelay(trial ? .32f : .45f);
            actors[1].SetOpeningAttackDelay(trial ? .91f : 1.21f);

            // Keep the offer site stable even when this inventory has no eligible prize.
            // A saved pickup can then be restored to the same point independently of ownership.
            result.SpecialOfferPoint = space.ItemLocation(FirstOpenSide(room), result.SpecialOfferPoint,
                trial ? localInteraction : new Vector3(100f, 0f, 100f), door)
                ?? (trial ? localInteraction : first);
            CatalogPickup prize = PickChildhoodIISpecialPrize(room, trial ? 0xC19BDA31u : 0xAB1E5407u, rare: true);
            if (prize == null)
                return;
            result.Bonus = Instantiate(prize, root);
            result.Bonus.transform.localPosition = result.SpecialOfferPoint;
            result.Bonus.gameObject.SetActive(false);
        }

        // The inherited empty-stage template has an old bell and light at its own position.
        // Hide only the misleading duplicate art after the real station is successfully dressed.
        // Keep the legacy component, hierarchy, transforms and colliders untouched.
        private static void HideLegacyDoubleTroubleDrum(Transform environment)
        {
            Transform old = environment.Find("Authored set/Rehearsal drum") ?? environment.Find("Rehearsal drum");
            if (old == null || !old.TryGetComponent<ChallengeBell>(out _))
                return;
            foreach (var renderer in old.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            Transform light = old.Find("Rehearsal light");
            if (light != null && light.TryGetComponent<Light>(out var lamp))
                lamp.enabled = false;
        }

        // The second-floor challenge host is the real interaction anchor, previously invisible.
        // Reuse only the approved static rehearsal drum art, exactly as the first-floor visual
        // does. The bell, reach radius, challenge placement, reward and state remain unchanged.
        private static bool TryInstallDoubleTroubleBellVisual(Transform host)
        {
            const string name = "Challenge drum visual";
            if (host.Find(name) != null)
                return true;
            var asset = Resources.Load<GameObject>("ChildhoodIFurniture/ToyDrum/Model");
            if (asset == null || asset.GetComponentsInChildren<MeshFilter>(true).Length == 0)
                return false;
            // Do not clone any gameplay, physics, animation or light components.
            foreach (Component component in asset.GetComponentsInChildren<Component>(true))
                if (!(component is Transform || component is MeshFilter || component is MeshRenderer))
                    return false;
            foreach (var filter in asset.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh == null || filter.GetComponent<MeshRenderer>() == null)
                    return false;

            var model = UnityEngine.Object.Instantiate(asset, host, false);
            model.name = name;
            model.transform.localScale *= 1.8f;
            Vector3 min = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 max = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            // Fit to the real grounded visual bounds in the bell's own local coordinate system,
            // not the origin/axis of the imported FBX or the room's world bounding box.
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds bounds = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = host.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            Vector3 center = (min + max) * .5f;
            model.transform.localPosition -= new Vector3(center.x, min.y, center.z);
            int layer = LayerMask.NameToLayer("EnvironmentDecoration");
            foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
                if (layer >= 0) node.gameObject.layer = layer;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Static decorative shadow policy: no new lights or additional shadow map artifacts.
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return true;
        }

        private sealed partial class EncounterSpace
        {
            // Search pairs jointly; greedily choosing the first cell can eliminate the only
            // valid pair in a cluttered room. The group is always branch-local and bounded.
            internal bool TrySpecialPair(Vector3 origin, Vector3 door, float clearance, bool trial,
                out Vector3 first, out Vector3 second)
            {
                origin.y = door.y = 0f;
                first = second = default;
                Vector3 across = Vector3.Cross(Vector3.up, -door).normalized;
                if (across.sqrMagnitude < .01f)
                    across = Vector3.right;
                var seen = ReachableFrom(origin);
                var reserved = EnemyEntranceCells;
                var cells = new List<(Vector3 p, float distance, float offset)>();
                float threshold = clearance * clearance;
                for (int i = 0; i < seen.Length; i++)
                {
                    if (!seen[i] || reserved[i])
                        continue;
                    Vector3 p = Point(i);
                    float distance = (p - origin).sqrMagnitude;
                    if (distance + .00001f < threshold)
                        continue;
                    cells.Add((p, Mathf.Sqrt(distance), Vector3.Dot(p - door, across)));
                }
                float best = float.NegativeInfinity;
                for (int i = 0; i < cells.Count; i++)
                for (int j = i + 1; j < cells.Count; j++)
                {
                    var a = cells[i];
                    var b = cells[j];
                    float sqrSeparation = (a.p - b.p).sqrMagnitude;
                    if (sqrSeparation < 2.45f * 2.45f)
                        continue;
                    float score = Mathf.Min(Mathf.Sqrt(sqrSeparation), 8f) * .85f -
                        Mathf.Abs(a.distance - b.distance) * .45f;
                    if (!trial)
                        score += (a.offset * b.offset < -.35f ? 3f : 0f) -
                            Mathf.Abs(a.offset + b.offset) * .5f;
                    else
                        score -= (Mathf.Abs(a.distance - 4.1f) + Mathf.Abs(b.distance - 5.55f)) * .2f;
                    if (score <= best)
                        continue;
                    best = score;
                    bool exchange = trial ? a.distance > b.distance : a.offset > b.offset;
                    first = exchange ? b.p : a.p;
                    second = exchange ? a.p : b.p;
                }
                return best != float.NegativeInfinity;
            }
        }
    }
}
