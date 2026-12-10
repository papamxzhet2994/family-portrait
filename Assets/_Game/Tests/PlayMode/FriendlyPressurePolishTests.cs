using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class FriendlyPressurePolishTests
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic |
            BindingFlags.Public;
        private static Type Combat(string name) => Type.GetType("FamilyPortrait.Combat." + name + ", Assembly-CSharp", true);
        private static Type Settings => Type.GetType("FamilyPortrait.AccessibilitySettings, Assembly-CSharp", true);
        private static MeshRenderer View(Component c) => c.GetComponent<MeshRenderer>();
        private static Mesh Geometry(Component c) => c.GetComponent<MeshFilter>().sharedMesh;

        [UnityTest]
        public IEnumerator FriendlyRushSuppressesOnlyDecorationAndAlwaysDrawsBehindHostileShots()
        {
            var root = new GameObject("Polish pool test");
            var owner = new GameObject("Fixture emitter");
            root.transform.position = owner.transform.position = new Vector3(700f, 80f, 700f);
            PropertyInfo density = Settings.GetProperty("EffectsIntensity", Flags);
            PropertyInfo flash = Settings.GetProperty("FlashIntensity", Flags);
            object oldDensity = density.GetValue(null), oldFlash = flash.GetValue(null);
            try
            {
                density.SetValue(null, 1f);
                flash.SetValue(null, 1f);

                var poolType = Combat("ProjectilePool");
                var projectileType = Combat("CombatProjectile");
                Component pool = root.AddComponent(poolType);
                Func<Component[]> shotViews = () => root.GetComponentsInChildren(projectileType)
                    .OrderBy(x => x.transform.GetSiblingIndex()).ToArray();
                var spawn = poolType.GetMethod("SpawnPlayer", Flags);
                var stats = Combat("PlayerStatValues").GetProperty("Defaults", Flags).GetValue(null);
                Vector3 at = owner.transform.position + Vector3.up * .74f;
                object[] normal = { at, Vector3.forward, owner, stats, true, (LayerMask)~0, 0, true,
                    false, false, false, false, false };
                spawn.Invoke(pool, normal);
                var lead = shotViews().Single();
                int richVertices = Geometry(lead).vertexCount;
                Assert.That(NonzeroRefraction(Geometry(lead)), Is.True, "An uncrowded overdrive refracts the room.");
                var leadMotion = projectileType.GetField("power", Flags);
                float launchPower = (float)leadMotion.GetValue(lead);

                var enemySpawn = poolType.GetMethod("SpawnEnemy", Flags);
                object hostileStyle = Enum.Parse(Combat("HostileShot"), "Shard");
                enemySpawn.Invoke(pool, new object[] { at, Vector3.right, owner, 1f, 6f, 9f, 2f, hostileStyle, .18f, 0f });
                var hostile = shotViews().Single(x => x != lead);
                Assert.That(View(lead).sharedMaterial.renderQueue, Is.LessThan(View(hostile).sharedMaterial.renderQueue));

                var pulse = poolType.GetMethod("SpawnExpansionPulse", Flags);
                Assert.That(pulse.Invoke(pool, new object[] { at, Vector3.forward, owner, stats, (LayerMask)~0 }), Is.True);
                var split = shotViews().Single(x => x != lead && x != hostile);
                Assert.That(Geometry(split).vertexCount, Is.GreaterThan(0));
                Assert.That(NonzeroRefraction(Geometry(split)), Is.False);

                for (int i = 0; i < 17; i++)
                    spawn.Invoke(pool, normal);
                yield return null;
                // Draw explicitly to check the frame's common budget regardless of
                // coroutine/script execution ordering.
                projectileType.GetMethod("Draw", Flags).Invoke(lead, null);
                Assert.That(Geometry(lead).vertexCount, Is.InRange(12, richVertices - 1));
                Assert.That(NonzeroRefraction(Geometry(lead)), Is.False);
                Assert.That(Geometry(hostile).vertexCount, Is.GreaterThan(0));
                Assert.That((float)leadMotion.GetValue(lead), Is.EqualTo(launchPower));
            }
            finally
            {
                density.SetValue(null, oldDensity);
                flash.SetValue(null, oldFlash);
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(owner);
            }
        }

        private static bool NonzeroRefraction(Mesh mesh)
        {
            var values = new List<Vector4>();
            mesh.GetUVs(0, values);
            return values.Any(x => Mathf.Abs(x.w) > .5f);
        }
    }
}
