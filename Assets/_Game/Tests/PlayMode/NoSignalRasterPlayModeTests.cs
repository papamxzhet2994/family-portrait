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

        [Test]
        public void StaticInterferenceNeverFillsSafeTilesAndKeepsLowEffectsReadable()
        {
            environment = new GameObject("Static cue test");
            var cue = environment.AddComponent(GameType("Enemies.NoSignalCue"));
            var pattern = GameType("Enemies.NoSignalPattern");
            var tileFn = pattern.GetMethod("Tile", BindingFlags.Static | BindingFlags.NonPublic);
            var mode = Enum.Parse(GameType("Enemies.NoSignalAttack"), "Static");
            var stage = Enum.Parse(GameType("Enemies.CableCueStage"), "Single");
            var settings = GameType("AccessibilitySettings");
            var effects = settings.GetProperty("EffectsIntensity", BindingFlags.Static | BindingFlags.Public);
            var flashes = settings.GetProperty("FlashIntensity", BindingFlags.Static | BindingFlags.Public);
            object oldEffects = effects.GetValue(null), oldFlash = flashes.GetValue(null);
            var area = Rect.MinMaxRect(-7.35f, -5.35f, 7.35f, 5.35f);
            try
            {
                foreach (float density in new[] { 0f, .55f, 1f })
                foreach (float comfort in new[] { 0f, 1f })
                foreach (bool flip in new[] { false, true })
                foreach (int channel in new[] { 1, 2, 3 })
                {
                    effects.SetValue(null, density);
                    flashes.SetValue(null, comfort);
                    var tiles = Enumerable.Range(0, 4)
                        .Where(i => channel != 1 || i == 1 || i == 2)
                        .Select(i => (Rect)tileFn.Invoke(null, new object[] { area, i, flip })).ToArray();
                    // Preserve the formerly failing moments; also sweep the entire live
                    // effect, including the end terminals and sparks at the moving front.
                    var checkpoints = new[] { .18f, .30f, .68f };
                    foreach (float progress in Enumerable.Range(0, 21).Select(i => i / 20f)
                        .Concat(checkpoints).Distinct())
                    {
                        Call(cue, "Draw", mode, area, Vector2.zero, Vector2.zero,
                            0f, progress, true, flip, .58f, channel, Vector2.zero, stage);
                        var mesh = environment.GetComponent<MeshFilter>().sharedMesh;
                        Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                        Assert.That(environment.GetComponent<MeshRenderer>().enabled, Is.True);
                        var vertices = mesh.vertices.Select(cue.transform.TransformPoint).ToArray();
                        var raised = vertices.Where(v => v.y > .075f).ToArray();
                        if (density == 0f)
                            Assert.That(raised, Is.Empty);
                        else if (checkpoints.Contains(progress))
                            Assert.That(raised, Is.Not.Empty);
                        Assert.That(vertices.All(v => tiles.Any(tile => v.x >= tile.xMin - .001f &&
                            v.x <= tile.xMax + .001f && v.z >= tile.yMin - .001f && v.z <= tile.yMax + .001f)),
                            Is.True, $"All wire geometry must stay within the true damaging tiles: density={density}, " +
                                $"comfort={comfort}, flip={flip}, channel={channel}, progress={progress}.");
                    }
                    Call(cue, "Draw", mode, area, Vector2.zero, Vector2.zero,
                        0f, .7f, false, flip, .58f, channel, Vector2.zero, stage);
                    var warning = environment.GetComponent<MeshFilter>().sharedMesh.vertices
                        .Select(cue.transform.TransformPoint).ToArray();
                    Assert.That(warning.All(v => v.y < .075f),
                        Is.True, "Warning is flat and never looks like an active strike.");
                    Assert.That(warning.All(v => tiles.Any(tile => v.x >= tile.xMin - .001f &&
                        v.x <= tile.xMax + .001f && v.z >= tile.yMin - .001f && v.z <= tile.yMax + .001f)),
                        Is.True, "The flat warning must also stay inside the true tiles.");
                }
            }
            finally
            {
                effects.SetValue(null, oldEffects);
                flashes.SetValue(null, oldFlash);
            }
            Call(cue, "Clear");
            Assert.That(environment.GetComponent<MeshRenderer>().enabled, Is.False);
        }

        [Test]
        public void BroadcastApertureAppearsOnShotAndClearsInRecovery()
        {
            environment = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/no-signal-arena.prefab"));
            var boss = environment.GetComponentInChildren(GameType("Enemies.NoSignalBoss"));
            var settings = GameType("AccessibilitySettings");
            var effects = settings.GetProperty("EffectsIntensity", BindingFlags.Static | BindingFlags.Public);
            object previous = effects.GetValue(null);
            try
            {
                effects.SetValue(null, 1f);
                SetEnum(boss, "state", "Attack");
                SetEnum(boss, "mode", "Broadcast");
                SetField(boss, "stageFloor", 0f);
                SetField(boss, "facing", Vector3.forward);
                SetField(boss, "broadcastOrigin", new Vector3(0f, 1.2f, 0f));
                SetField(boss, "emitted", 1);
                SetField(boss, "started", Time.time - .10f);
                SetField(boss, "due", Time.time + .21f);
                Call(boss, "DrawVoltage");
                var visual = boss.GetComponentsInChildren<MeshFilter>(true)
                    .FirstOrDefault(m => m.gameObject.name == "NO SIGNAL / line transformer");
                Assert.That(visual, Is.Not.Null);
                Assert.That(visual.sharedMesh.vertexCount, Is.GreaterThan(0));
                SetEnum(boss, "state", "Recover");
                Call(boss, "DrawVoltage");
                Assert.That(visual.GetComponent<MeshRenderer>().enabled, Is.False);
            }
            finally
            {
                // Prevent a test-only uninitialised combat state from surviving to later tests.
                SetEnum(boss, "state", "Idle");
                effects.SetValue(null, previous);
            }
        }

        private static void SetField(Component item, string name, object value) =>
            item.GetType().GetField(name, Members).SetValue(item, value);

        private static void SetEnum(Component item, string name, string value)
        {
            var field = item.GetType().GetField(name, Members);
            field.SetValue(item, Enum.Parse(field.FieldType, value));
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
