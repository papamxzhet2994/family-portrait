using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolDutyPupilTests
    {
        private const string Original = "Assets/_Game/Prefabs/Characters/Stage02/";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static System.Type EnemyType => System.Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
        private static GameObject Whisper => AssetDatabase.LoadAssetAtPath<GameObject>(Original + "Whisper.prefab");
        private static GameObject Pupil => Resources.Load<GameObject>("SchoolI/Enemies/DutyPupil");

        [Test]
        public void OnlyWhisperInTheThreePilotRoomsUsesDutyPupil()
        {
            var root = new GameObject("School pupil lookup fixture");
            root.SetActive(false);
            try
            {
                var sessionType = System.Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
                var session = root.AddComponent(sessionType);
                var kind = EnemyType.GetNestedType("Archetype", BindingFlags.Public | BindingFlags.NonPublic);
                var whisper = Whisper.GetComponent(EnemyType);
                var watcher = AssetDatabase.LoadAssetAtPath<GameObject>(Original + "Watcher.prefab").GetComponent(EnemyType);
                var pupil = Pupil.GetComponent(EnemyType);
                var roster = System.Array.CreateInstance(EnemyType, 2);
                roster.SetValue(whisper, 0);
                roster.SetValue(watcher, 1);
                sessionType.GetField("enemyPrefabs", Members).SetValue(session, roster);
                var lookup = sessionType.GetMethod("FindRoomEnemy", Members);
                object Find(string id, string name = "Whisper") =>
                    lookup.Invoke(session, new object[] { id, System.Enum.Parse(kind, name) });
                Assert.That(Find("school1-gym"), Is.SameAs(whisper));
                sessionType.GetProperty("IsThirdFloor", Members).GetSetMethod(true).Invoke(session, new object[] { true });
                var school = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
                var pilot = new[] { "school1-reading-room", "school1-computer-lab", "school1-gym" };
                foreach (string id in pilot)
                    Assert.That(Find(id), Is.SameAs(pupil), id);
                foreach (var template in school.Templates)
                {
                    string id = template.Identifier;
                    if (System.Array.IndexOf(pilot, id) < 0)
                        Assert.That(Find(id), Is.SameAs(whisper), id);
                    Assert.That(Find(id, "Watcher"), Is.SameAs(watcher), id);
                }
                sessionType.GetField("schoolDutyPupilArt", Members).SetValue(session, watcher);
                Assert.That(Find("school1-gym"), Is.SameAs(whisper), "Mistyped replacement must fall back to Whisper.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PupilKeepsWhisperProfileControllerAndAttackOrigin()
        {
            var original = Whisper;
            var pupil = Pupil;
            Assert.That(pupil, Is.Not.Null);
            var before = new SerializedObject(original.GetComponent(EnemyType));
            var after = new SerializedObject(pupil.GetComponent(EnemyType));
            Assert.That(after.FindProperty("archetype").enumValueIndex, Is.EqualTo(before.FindProperty("archetype").enumValueIndex));
            Assert.That(after.FindProperty("overrideTuning").boolValue, Is.EqualTo(before.FindProperty("overrideTuning").boolValue));
            foreach (string field in new[] { "health", "move", "reach", "warning", "dash", "attack", "recovery",
                "damage", "knockback", "shotSpeed", "impactRadius", "staggerThreshold", "staggerInterval", "releaseDelay" })
                Assert.That(after.FindProperty("tuning." + field).floatValue,
                    Is.EqualTo(before.FindProperty("tuning." + field).floatValue), field);
            var a = original.GetComponent<CharacterController>();
            var b = pupil.GetComponent<CharacterController>();
            Assert.That(pupil.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(1));
            Assert.That((b.height, b.radius, b.center, b.skinWidth, b.stepOffset, b.slopeLimit, b.minMoveDistance),
                Is.EqualTo((a.height, a.radius, a.center, a.skinWidth, a.stepOffset, a.slopeLimit, a.minMoveDistance)));
            Assert.That(pupil.transform.localScale, Is.EqualTo(original.transform.localScale));
            var origin = (Transform)after.FindProperty("offenseOrigin").objectReferenceValue;
            Assert.That(origin, Is.EqualTo(pupil.transform.Find("Attack origin")));
            Assert.That(origin.localPosition, Is.EqualTo(original.transform.Find("Attack origin").localPosition));
        }

        [Test]
        public void NewSkinUsesTheOriginalNineAnimationClips()
        {
            var pupil = Pupil;
            var body = pupil.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.That(AssetDatabase.GetAssetPath(body.sharedMesh), Is.EqualTo("Assets/_Game/Floors/SchoolI/Art/DutyPupil.fbx"));
            Assert.That(body.bones, Has.Length.EqualTo(body.sharedMesh.bindposes.Length));
            Assert.That(body.bones, Has.None.Null);
            var before = Whisper.GetComponentInChildren<Animation>(true);
            var after = pupil.GetComponentInChildren<Animation>(true);
            foreach (string clip in new[] { "Idle", "Chase", "Telegraph", "Attack", "Recovery", "Hurt", "Death", "Spawn", "Reposition" })
            {
                Assert.That(before.GetClip(clip), Is.Not.Null, clip);
                Assert.That(after.GetClip(clip), Is.EqualTo(before.GetClip(clip)), clip);
            }
        }
    }
}
