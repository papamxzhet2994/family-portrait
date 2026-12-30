#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        [UnityTest]
        public IEnumerator DoubleTroubleRealBellHasGroundedExistingDrumAndStartsOriginalSingleWave()
        {
            var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            int[] candidates = Enumerable.Range(1, 500).Where(i =>
            {
                FloorLayout plan = PreviewSecondFloor(config, i);
                return plan.Rooms.Any(r => plan.SpecialRooms.KindFor(r.Id) == ChildhoodIISpecialRoomKind.DoubleTrouble);
            }).ToArray();
            Assert.That(candidates, Is.Not.Empty);
            // The empty-stage template is the confirmed real visual-before fixture; prefer it
            // when the generated campaign has this same legal special presentation.
            int seed = candidates.FirstOrDefault(i =>
            {
                FloorLayout plan = PreviewSecondFloor(config, i);
                return plan.Rooms.Any(r => r.Template.Identifier == "ch2-empty-stage" &&
                    plan.SpecialRooms.KindFor(r.Id) == ChildhoodIISpecialRoomKind.DoubleTrouble);
            });
            if (seed == 0) seed = candidates[0];

            yield return StartRun(RoomKind.Boss, fixedSeed: seed);
            Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Assert.That(Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f,
                Vector3.zero, player.gameObject), Is.True);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            yield return WaitUntil(() => System.IO.File.Exists(SlotPath) && ReadSlot().floorId == "childhood-ii", 25f);
            Bind();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));

            FloorLayout level = Prop<FloorLayout>(floor, "Layout");
            var target = level.Rooms.Single(r => level.SpecialRooms.KindFor(r.Id) == ChildhoodIISpecialRoomKind.DoubleTrouble);
            Call(floor, "Enter", target, FloorGrid.Opposite(target.Exits));
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            var rooms = (Array)floor.GetType().GetField("instances", Members).GetValue(floor);
            var instance = rooms.GetValue(target.Id);
            var root = (GameObject)instance.GetType().GetField("Root", Members).GetValue(instance);
            var station = (Vector3?)instance.GetType().GetField("SpecialActionPoint", Members).GetValue(instance);
            Assert.That(station.HasValue, Is.True, "Generated legal bell position.");
            Transform host = root.transform.Find("Double Trouble · challenge");
            Assert.That(host, Is.Not.Null, "The real ChallengeBell host, not scenery.");
            Assert.That(host.localPosition, Is.EqualTo(station.Value));
            var bellType = Type.GetType("FamilyPortrait.Childhood.ChallengeBell, Assembly-CSharp", true);
            Component bell = host.GetComponent(bellType);
            Assert.That(bell, Is.Not.Null);
            Assert.That(host.GetComponents<MonoBehaviour>(), Has.Length.EqualTo(1));
            Assert.That((float)bellType.GetField("interactionRadius", Members).GetValue(bell), Is.EqualTo(1.65f));
            Assert.That(bellType.GetField("lamp", Members).GetValue(bell), Is.Null);
            Transform visual = host.Find("Challenge drum visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(host.childCount, Is.EqualTo(1), "Exactly one approved visual child.");
            Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(visual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            foreach (var part in visual.GetComponentsInChildren<Component>(true))
                Assert.That(part is Transform || part is MeshFilter || part is MeshRenderer, Is.True);
            Assert.That(visual.GetComponentsInChildren<MeshRenderer>(true)
                .Count(r => r.enabled && r.gameObject.activeInHierarchy), Is.GreaterThan(0));
            // The empty-stage template inherits an old, non-active challenge station.
            // Retain its component and hierarchy, but never display two competing drums.
            var old = root.GetComponentsInChildren<Transform>(true)
                .SingleOrDefault(t => t.name == "Rehearsal drum" && t.GetComponent(bellType) != null);
            if (target.Template.Identifier == "ch2-empty-stage")
                Assert.That(old, Is.Not.Null, "Preserve the authored rehearsal station.");
            if (old != null)
            {
                Assert.That(old.GetComponent(bellType), Is.Not.SameAs(bell));
                Assert.That(old.GetComponentsInChildren<Renderer>(true), Is.Not.Empty);
                Assert.That(old.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), Is.True,
                    "No visible duplicate rehearsal drum.");
                var lamp = old.Find("Rehearsal light");
                Assert.That(lamp, Is.Not.Null);
                Assert.That(lamp.GetComponent<Light>().enabled, Is.False);
            }
            Vector3 min = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 max = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.That(filter.sharedMesh, Is.Not.Null);
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 local = host.InverseTransformPoint(filter.transform.TransformPoint(c));
                    min = Vector3.Min(min, local); max = Vector3.Max(max, local);
                }
            }
            Assert.That(min.y, Is.EqualTo(0f).Within(.002f));
            Assert.That((max - min).x, Is.EqualTo(.5743f).Within(.015f));
            Assert.That((max - min).y, Is.EqualTo(.3672f).Within(.015f));
            Assert.That((max - min).z, Is.EqualTo(.5743f).Within(.015f));

            var combat = Prop<Component>(run, "CurrentRoom");
            Assert.That(combat.GetType().GetField("bell", Members).GetValue(combat), Is.SameAs(bell));
            Assert.That(Prop<bool>(combat, "ChallengePending"), Is.True);
            Assert.That(Prop<int>(combat, "ChallengeWave"), Is.Zero);
            Place(host.position);
            Assert.That(Call(combat, "CanStartChallenge", player.transform), Is.True);
            yield return Tap();
            yield return WaitUntil(() => !Prop<bool>(combat, "ChallengePending"));
            Assert.That(Prop<int>(combat, "ChallengeWave"), Is.EqualTo(1));
            Assert.That(Prop<int>(combat, "Remaining"), Is.EqualTo(2));
            Assert.That(host.localPosition, Is.EqualTo(station.Value), "Visual never changed the gameplay anchor.");
        }
    }
}
#endif
