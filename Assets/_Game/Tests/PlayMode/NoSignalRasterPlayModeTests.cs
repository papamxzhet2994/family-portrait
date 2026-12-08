#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class NoSignalRasterPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private GameObject environment, actor, shots;

        [TearDown]
        public void Cleanup()
        {
            Time.timeScale = 1f;
            foreach (var item in new[] { environment, actor, shots })
                if (item != null)
                    UnityEngine.Object.DestroyImmediate(item);
        }

        [UnityTest]
        public IEnumerator ThirdChannelShiftsTheSafeLaneAndHitsOnceOutsideIt()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/no-signal-arena.prefab");
            Assert.That(asset, Is.Not.Null);
            environment = UnityEngine.Object.Instantiate(asset);
            var boss = environment.GetComponentInChildren(GameType("Enemies.NoSignalBoss"));
            var cue = environment.GetComponentInChildren(GameType("Enemies.NoSignalCue"));
            Assert.That(boss, Is.Not.Null);
            Assert.That(cue, Is.Not.Null);
            const float floor = .03f;
            actor = new GameObject("Raster test actor");
            actor.transform.position = new Vector3(0f, floor, 0f);
            var actorHealth = actor.AddComponent(GameType("Combat.Health"));
            Call(actorHealth, "Configure", 6f, 0f);
            shots = new GameObject("Raster test projectile pool");
            var pool = shots.AddComponent(GameType("Combat.ProjectilePool"));
            var bounds = new Bounds(Vector3.up, new Vector3(16f, 3.75f, 12f));
            Call(boss, "Begin", actor.transform, pool, bounds, 7632);
            Call(boss, "Activate");
            var bossHealth = (Component)Get(boss, "Health");
            Assert.That((bool)Call(bossHealth, "ApplyDamage", (float)Get(bossHealth, "Max") * .72f,
                Vector3.zero, actor), Is.True);

            Time.timeScale = 2f;
            var pattern = GameType("Enemies.NoSignalPattern");
            var safeFn = pattern.GetMethod("RasterSafe", BindingFlags.Static | BindingFlags.NonPublic);
            var area = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            Rect prior = default;
            bool reversePrior = false;
            for (int pass = 0; pass < 3; pass++)
            {
                yield return WaitFor(() => Field(boss, "state").ToString() == "RasterWarn" &&
                    (int)Field(boss, "rasterPass") == pass, "warning " + pass);
                Assert.That((int)Get(boss, "Channel"), Is.EqualTo(3));
                Rect safe = (Rect)safeFn.Invoke(null, new object[] { area, Field(boss, "rasterFirstLane"), pass });
                bool reverse = (bool)Get(boss, "RasterReverse");
                Assert.That(safe.width, Is.EqualTo(area.width / 3f).Within(.0001f));
                if (pass > 0)
                {
                    Assert.That(Mathf.Abs(safe.xMin - prior.xMin), Is.EqualTo(area.width / 6f).Within(.0001f));
                    Assert.That(reverse, Is.Not.EqualTo(reversePrior));
                }
                prior = safe;
                reversePrior = reverse;
                // Stand in the real gap on passes 1 and 3, in the real danger band on pass 2.
                float x = pass == 1 ? (safe.xMin > area.xMin ? area.xMin + .2f : area.xMax - .2f) : safe.center.x;
                actor.transform.position = new Vector3(x, floor, 0f);
                yield return WaitFor(() => Field(boss, "state").ToString() == "RasterPass" &&
                    (float)Field(boss, "rasterPrevious") > .30f, "moving wall " + pass);

                var mesh = cue.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(cue.GetComponent<MeshRenderer>().enabled, Is.True);
                var high = mesh.vertices.Select(cue.transform.TransformPoint)
                    .Where(v => v.y > boss.transform.position.y + .28f).ToArray();
                Assert.That(high, Is.Not.Empty);
                Assert.That(high.All(v => v.x <= safe.xMin + .005f || v.x >= safe.xMax - .005f), Is.True,
                    "Tall interference must not occupy the safe passage.");
                yield return WaitFor(() => (int)Field(boss, "rasterPass") > pass, "completed wave " + pass);
                Assert.That((float)Get(actorHealth, "Current"), Is.EqualTo(pass == 0 ? 6f : 5f));
            }
            Assert.That(Field(boss, "state").ToString(), Is.EqualTo("Recover"));
            Assert.That(cue.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, Is.LessThan(3f),
                "Only the recovery marker remains; the wall is gone.");
        }

        private static IEnumerator WaitFor(Func<bool> ready, string condition)
        {
            float until = Time.realtimeSinceStartup + 7f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True, condition);
        }

        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Get(Component item, string name) => item.GetType().GetProperty(name, Members).GetValue(item);
        private static object Field(Component item, string name) => item.GetType().GetField(name, Members).GetValue(item);
        private static object Call(Component item, string name, params object[] args) =>
            item.GetType().GetMethod(name, Members).Invoke(item, args);
    }
}
#endif
