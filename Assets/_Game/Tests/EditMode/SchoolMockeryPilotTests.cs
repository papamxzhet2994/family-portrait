using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolMockeryPilotTests
    {
        private const string Source = "Assets/_Game/Prefabs/Characters/Stage02/Mockery.prefab";
        private const string ModernModel = "Assets/_Game/Floors/ChildhoodI/ClassicArt/Mockery.fbx";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void SchoolMockeryReusesTheAuthoredModelButPreservesTheLegacyCarrier()
        {
            var school = Resources.Load<GameObject>("SchoolI/Enemies/Mockery");
            var previous = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            Assert.That(school && previous, Is.True);
            string[] dependencies = AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(school));
            Assert.That(dependencies, Does.Contain(ModernModel).And.Not.Contain("Assets/_Game/Art/Stage02/Mockery.fbx"));
            var existing = previous.GetComponent<CharacterController>();
            var current = school.GetComponent<CharacterController>();
            Assert.That((current.height, current.radius, current.skinWidth, current.stepOffset, current.center),
                Is.EqualTo((existing.height, existing.radius, existing.skinWidth, existing.stepOffset, existing.center)));
            var motions = school.GetComponentInChildren<Animation>(true);
            Assert.That(motions, Is.Not.Null);
            foreach (string clip in new[] { "Idle", "Chase", "Telegraph", "Attack", "Recovery", "Hurt", "Death" })
                Assert.That(motions.GetClip(clip), Is.Not.Null, clip);
            Assert.That(school.transform.Find("Attack origin").localPosition,
                Is.EqualTo(previous.transform.Find("Attack origin").localPosition));
            var enemy = EnemyType();
            var oldBehavior = new SerializedObject(previous.GetComponent(enemy));
            var newBehavior = new SerializedObject(school.GetComponent(enemy));
            foreach (string field in new[] { "health", "move", "reach", "warning", "dash", "attack", "recovery",
                "damage", "knockback", "shotSpeed", "impactRadius", "staggerThreshold", "staggerInterval", "releaseDelay" })
                Assert.That(newBehavior.FindProperty("tuning." + field).floatValue,
                    Is.EqualTo(oldBehavior.FindProperty("tuning." + field).floatValue), field);
            foreach (string field in new[] { "strikeMesh", "strikeMaterial", "shotMesh", "shotMaterial", "sound.strike", "sound.tell" })
                Assert.That(newBehavior.FindProperty(field).objectReferenceValue,
                    Is.EqualTo(oldBehavior.FindProperty(field).objectReferenceValue), field);
        }

        [Test]
        public void SchoolLookupReplacesOnlyMockeryAndDoesNotUseItInAnApartment()
        {
            var school = Resources.Load<GameObject>("SchoolI/Enemies/Mockery");
            var previous = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var whisper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Stage02/Whisper.prefab");
            var root = new GameObject("School mockery lookup fixture");
            root.SetActive(false);
            try
            {
                var sessionType = System.Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
                var session = root.AddComponent(sessionType);
                var enemy = EnemyType();
                var kind = enemy.GetNestedType("Archetype", BindingFlags.Public | BindingFlags.NonPublic);
                var prefabs = System.Array.CreateInstance(enemy, 2);
                prefabs.SetValue(previous.GetComponent(enemy), 0);
                prefabs.SetValue(whisper.GetComponent(enemy), 1);
                sessionType.GetField("enemyPrefabs", Members).SetValue(session, prefabs);
                sessionType.GetField("schoolMockeryArt", Members).SetValue(session, school.GetComponent(enemy));
                object Find(string name) => sessionType.GetMethod("FindEncounterEnemy", Members).Invoke(session,
                    new[] { System.Enum.Parse(kind, name) });
                Assert.That(Find("Mockery"), Is.SameAs(previous.GetComponent(enemy)));
                sessionType.GetProperty("IsThirdFloor", Members).GetSetMethod(true).Invoke(session, new object[] { true });
                Assert.That(Find("Mockery"), Is.SameAs(school.GetComponent(enemy)));
                Assert.That(Find("Whisper"), Is.SameAs(whisper.GetComponent(enemy)));
                sessionType.GetField("schoolMockeryArt", Members).SetValue(session, null);
                Assert.That(Find("Mockery"), Is.SameAs(previous.GetComponent(enemy)));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static System.Type EnemyType() =>
            System.Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
    }
}
