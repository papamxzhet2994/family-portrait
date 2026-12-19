#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class RoomEnvironmentWarmupPlayModeTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Layout = "Assets/_Game/Floors/ChildhoodII/Layout/";
        private GameObject fixture;
        private Component session;

        [SetUp]
        public void SetUp()
        {
            fixture = new GameObject("Room warmup fixture");
            var type = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            session = fixture.AddComponent(type);
        }

        [UnityTearDown]
        public IEnumerator RemoveFixture()
        {
            if (fixture)
                Object.Destroy(fixture);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReadyEnvironmentIsReusedWithoutActivatingColliderHierarchy()
        {
            var room = CombatRoom("ch2-linen-canyon", 1);
            Call("WarmEnvironment", room);
            var operation = Field<AsyncInstantiateOperation<GameObject>>("environmentWarmup");
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var expected = operation.Result[0];
            Assert.That(expected.activeInHierarchy, Is.False);
            Assert.That(expected.GetComponentsInChildren<Collider>(true), Is.Not.Empty);
            Transform parent = InactiveRoomRoot();
            GameObject actual = (GameObject)Call("InstantiateRoomEnvironment", room, parent);
            Assert.That(actual, Is.SameAs(expected));
            Assert.That(actual.transform.parent, Is.SameAs(parent));
            Assert.That(actual.activeInHierarchy, Is.False);
            Assert.That(actual.transform.localPosition, Is.EqualTo(room.Template.Environment.transform.localPosition));
            Assert.That(actual.transform.localRotation, Is.EqualTo(room.Template.Environment.transform.localRotation));
            Assert.That(actual.transform.localScale, Is.EqualTo(room.Template.Environment.transform.localScale));
            Assert.That(Field<AsyncInstantiateOperation<GameObject>>("environmentWarmup"), Is.Null);
        }

        [UnityTest]
        public IEnumerator FirstFloorDoorReusesTheSleepingRoomWithoutSpawningEnemies()
        {
            var room = CombatRoom("storage-stacks", 4, "Assets/_Game/Floors/ChildhoodI/Layout/");
            Call("WarmEnvironment", room);
            var pending = Field<AsyncInstantiateOperation<GameObject>>("environmentWarmup");
            Assert.That(pending, Is.Not.Null);
            yield return pending;
            var sleeping = pending.Result[0];
            Assert.That(sleeping.activeInHierarchy, Is.False);
            var enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            Assert.That(sleeping.GetComponentsInChildren(enemy, true), Is.Empty);
            Transform parent = InactiveRoomRoot();
            var entered = (GameObject)Call("InstantiateRoomEnvironment", room, parent);
            Assert.That(entered, Is.SameAs(sleeping));
            Assert.That(entered.activeInHierarchy, Is.False);
            Assert.That(entered.transform.localPosition, Is.EqualTo(room.Template.Environment.transform.localPosition));
        }

        [UnityTest]
        public IEnumerator ChangingDoorsDiscardsUnusedCopyAndKeepsImmediateFallback()
        {
            var warmed = CombatRoom("ch2-linen-canyon", 1);
            var chosen = CombatRoom("ch2-drawing-wall", 2);
            Call("WarmEnvironment", warmed);
            var operation = Field<AsyncInstantiateOperation<GameObject>>("environmentWarmup");
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var unused = operation.Result[0];
            Transform parent = InactiveRoomRoot();
            GameObject actual = (GameObject)Call("InstantiateRoomEnvironment", chosen, parent);
            Assert.That(actual.name, Is.EqualTo(chosen.Template.Environment.name + "(Clone)"));
            Assert.That(actual.transform.parent, Is.SameAs(parent));
            Assert.That(actual.activeInHierarchy, Is.False);
            yield return null;
            Assert.That(unused == null, Is.True);
            Assert.That(Field<GameObject>("environmentWarmupRoot").transform.childCount, Is.Zero);
        }

        private Transform InactiveRoomRoot()
        {
            var parent = new GameObject("Room");
            parent.SetActive(false);
            parent.transform.SetParent(fixture.transform, false);
            parent.transform.localPosition = new Vector3(23f, 0f, -18f);
            return parent.transform;
        }

        private static FloorRoom CombatRoom(string id, int index, string layout = Layout)
        {
            var template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(layout + id + ".asset");
            Assert.That(template, Is.Not.Null, id);
            Assert.That(template.Environment, Is.Not.Null, id);
            var constructor = typeof(FloorRoom).GetConstructors(Internal)[0];
            return (FloorRoom)constructor.Invoke(new object[]
            {
                index, new Vector2Int(index, 0), RoomKind.Combat, RoomExits.None, index, template, 41
            });
        }

        private object Call(string method, params object[] args) =>
            session.GetType().GetMethod(method, Internal).Invoke(session, args);

        private T Field<T>(string field) =>
            (T)session.GetType().GetField(field, Internal).GetValue(session);
    }
}
#endif
