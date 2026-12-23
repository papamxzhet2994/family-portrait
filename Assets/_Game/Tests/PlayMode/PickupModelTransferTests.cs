using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class PickupModelTransferTests
    {
        [UnityTest]
        public IEnumerator TransferOnlyCopiesVisibleGeometryAndCancelsWithRoom()
        {
            var settings = Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
            if (Convert.ToSingle(settings.GetProperty("EffectsIntensity").GetValue(null)) <= .01f)
                Assert.Ignore("Effects disabled by the user's settings.");
            var room = new GameObject("test room");
            var hero = new GameObject("test recipient");
            try
            {
                var source = new GameObject("item visual");
                source.transform.SetParent(room.transform, false);
                var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.transform.SetParent(source.transform, false);
                var old = GameObject.CreatePrimitive(PrimitiveType.Cube);
                old.transform.SetParent(source.transform, false);
                old.GetComponent<Renderer>().enabled = false;

                Type flight = Type.GetType("FamilyPortrait.Childhood.PickupModelTransfer, Assembly-CSharp", true);
                var play = flight.GetMethod("TryPlay", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(play.Invoke(null, new object[] { source.transform, room.transform, hero.transform }), Is.EqualTo(true));
                var proxy = room.transform.Find("Collected item · visual only");
                Assert.That(proxy, Is.Not.Null);
                Assert.That(proxy.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1));
                Assert.That(proxy.GetComponentsInChildren<Collider>().Length, Is.Zero);
                source.SetActive(false);
                Assert.That(proxy.gameObject.activeInHierarchy, Is.True);

                room.SetActive(false);
                yield return null;
                yield return null;
                room.SetActive(true);
                Assert.That(proxy == null, Is.True, "An old transfer must not reappear after reentry.");
            }
            finally
            {
                UnityEngine.Object.Destroy(room);
                UnityEngine.Object.Destroy(hero);
            }
        }
    }
}
