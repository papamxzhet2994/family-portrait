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
    public sealed class AlternateBossPlayModeTests
    {
        private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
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
        public IEnumerator NoSignalIsProtectedDuringIntroductionAndAwardsOnce()
        {
            var encounter = Create("no-signal", "NoSignalEncounter");
            Component health = (Component)Get(encounter, "Health");
            Assert.That((bool)Get(health, "DamageEnabled"), Is.False);
            Call(encounter, "Begin", actor.transform, shots.GetComponent(GameType("FamilyPortrait.Combat.ProjectilePool")),
                new Bounds(Vector3.up, new Vector3(16f, 3.75f, 12f)), 7632);
            Assert.That((bool)Get(encounter, "IntroActive"), Is.True);
            Assert.That((bool)Call(health, "ApplyDamage", 1f, Vector3.zero, actor), Is.False);
            Assert.That((bool)Call(encounter, "FinishIntro"), Is.False);
            encounter.GetType().GetField("fightAt", Methods).SetValue(encounter, Time.time - 1f);
            Assert.That((bool)Call(encounter, "FinishIntro"), Is.True);

            int finished = 0;
            ObserveCompletion(encounter, () => finished++);
            Assert.That((bool)Call(health, "ApplyDamage", 1000f, Vector3.zero, actor), Is.True);
            Assert.That(((Component)Get(encounter, "Reward")).gameObject.activeSelf, Is.False);
            Time.timeScale = 6f;
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!(bool)Get(encounter, "Cleared") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That((bool)Get(encounter, "Cleared"), Is.True);
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(((Component)Get(encounter, "Reward")).gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator CuddlesCheckpointDoesNotAwardOrStartTheFightAgain()
        {
            var encounter = Create("mr-cuddles", "MrCuddlesEncounter");
            int events = 0;
            ObserveCompletion(encounter, () => events++);
            Call(encounter, "RestoreCheckpoint", actor.transform, true);
            yield return null;
            Assert.That((bool)Get(encounter, "Cleared"), Is.True);
            Assert.That((bool)Get(encounter, "IntroActive"), Is.False);
            Assert.That(((Component)Get(encounter, "Health")).gameObject.activeSelf, Is.False);
            Assert.That(((Component)Get(encounter, "Reward")).gameObject.activeSelf, Is.False);
            var hatch = (GameObject)encounter.GetType().GetField("exit", Methods).GetValue(encounter);
            Assert.That(hatch.activeInHierarchy, Is.True);
            Assert.That((bool)Get(encounter, "NearExit"), Is.False);
            var reels = hatch.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("FilmReel")).ToArray();
            Assert.That(reels.Length, Is.EqualTo(2));
            Vector3 stand = (reels[0].position + reels[1].position) * .5f;
            stand.y = actor.transform.position.y;
            actor.transform.position = stand + Vector3.back * .8f;
            Assert.That((bool)Get(encounter, "NearExit"), Is.True, "In front of the projector controls");
            actor.transform.position = stand + Vector3.back * 1.3f;
            Assert.That((bool)Get(encounter, "NearExit"), Is.False);
            actor.transform.position = hatch.transform.position;
            Assert.That((bool)Get(encounter, "NearExit"), Is.True, "Original interaction point");
            Assert.That(events, Is.Zero);
        }

        [Test]
        public void CuddlesLeapStartsAndLandsOnFloorWithAnEarlyHeavyArc()
        {
            var timing = GameType("FamilyPortrait.Enemies.CuddlesTiming");
            var height = timing.GetMethod("LeapHeight", BindingFlags.Static | BindingFlags.NonPublic);
            float At(float t) => (float)height.Invoke(null, new object[] { t });
            Assert.That(At(0f), Is.Zero.Within(.0001f));
            Assert.That(At(1f), Is.Zero.Within(.0001f));
            Assert.That(At(.40f), Is.EqualTo(1.72f).Within(.0001f));
            Assert.That(At(.2f), Is.GreaterThan(At(.1f)));
            Assert.That(At(.7f), Is.GreaterThan(At(.9f)));
            Assert.That(At(.5f), Is.LessThan(At(.4f)));
            var windup = timing.GetMethod("Windup", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (object attack in Enum.GetValues(GameType("FamilyPortrait.Enemies.CuddlesAttack")))
            {
                float duration = (float)windup.Invoke(null, new[] { attack });
                Assert.That(duration, Is.InRange(.20f, .40f));
            }
        }

        [Test]
        public void CuddlesStitchesAndOuterStompAdvanceInsteadOfDamagingAheadOfTheirEffects()
        {
            var timing = GameType("FamilyPortrait.Enemies.CuddlesTiming");
            var reach = timing.GetMethod("StitchReach", BindingFlags.Static | BindingFlags.NonPublic);
            var crosses = timing.GetMethod("OuterWaveCrosses", BindingFlags.Static | BindingFlags.NonPublic);
            float Reach(float age) => (float)reach.Invoke(null, new object[] { age });
            bool Cross(float a, float b, float r) => (bool)crosses.Invoke(null, new object[] { a,b,r });
            Assert.That(Reach(-1f), Is.Zero);
            Assert.That(Reach(.08f), Is.InRange(.73f,.77f));
            Assert.That(Reach(.16f), Is.EqualTo(1f).Within(.0001f));
            Assert.That(Cross(.50f,.60f,4f), Is.False);
            Assert.That(Cross(.50f,.60f,2.4f), Is.True);
            Assert.That(Cross(.60f,.76f,4f), Is.True);
            Assert.That(Cross(.50f,.80f,2f), Is.False);
            Assert.That(Cross(.50f,.80f,4.3f), Is.False);
            foreach (float dt in new[] { 1f/15f,1f/30f,1f/60f,1f/144f })
                for (float radius = 2.26f; radius < 4.17f; radius += .047f)
                {
                    bool hit = false;
                    for (float age = .43f; age < .85f; age += dt)
                        hit |= Cross(age,age+dt,radius);
                    Assert.That(hit, Is.True, $"dt={dt} radius={radius}");
                }
        }

        [Test]
        public void CuddlesContactMotionUsesPhysicalDistanceAndAClosingGrip()
        {
            var timing = GameType("FamilyPortrait.Enemies.CuddlesTiming");
            var scuffs = timing.GetMethod("ScuffCount",BindingFlags.Static|BindingFlags.NonPublic);
            var grip = timing.GetMethod("Grip",BindingFlags.Static|BindingFlags.NonPublic);
            int Scuffs(float d) => (int)scuffs.Invoke(null,new object[]{d});
            float Grip(float t,float contact) => (float)grip.Invoke(null,new object[]{t,contact});
            Assert.That(Scuffs(0f),Is.Zero);
            Assert.That(Scuffs(4.64f),Is.EqualTo(4));
            Assert.That(Scuffs(100f),Is.EqualTo(4));
            Assert.That(Grip(.13f,.20f),Is.Zero);
            Assert.That(Grip(.28f,.20f),Is.EqualTo(1f).Within(.0001f));
            Assert.That(Grip(.40f,-1f),Is.Zero);
            Assert.That(Grip(.56f,-1f),Is.EqualTo(1f).Within(.0001f));
            Assert.That(Grip(.72f,.20f),Is.Zero.Within(.0001f));
        }

        [Test]
        public void CuddlesHasElevenDedicatedFoleyResources()
        {
            var names = Enum.GetNames(GameType("FamilyPortrait.Audio.CuddlesSound"));
            Assert.That(names.Length,Is.EqualTo(11));
            foreach (string cue in names)
            {
                var clip = Resources.Load<AudioClip>("CuddlesFoley/"+cue);
                Assert.That(clip,Is.Not.Null,cue);
                Assert.That(clip.channels,Is.EqualTo(1),cue);
                Assert.That(clip.length,Is.InRange(.20f,1.10f),cue);
            }
        }

        [Test]
        public void CuddlesHugEasesAtBothEndsAndKeepsItsTravelAcrossFrameRates()
        {
            var distanceAt = GameType("FamilyPortrait.Enemies.CuddlesTiming").GetMethod(
                "HugDistanceAt", BindingFlags.Static | BindingFlags.NonPublic);
            float Distance(float age) => (float)distanceAt.Invoke(null, new object[] { age });
            Assert.That(Distance(.16f), Is.Zero);
            Assert.That(Distance(.60f), Is.EqualTo(4.64f).Within(.0001f));
            Assert.That(Distance(.17f) - Distance(.16f), Is.LessThan(.012f));
            Assert.That(Distance(.56f) - Distance(.55f), Is.LessThan(.012f));
            Assert.That(Distance(.32f) - Distance(.31f), Is.GreaterThan(.13f));
            foreach (float frame in new[] { 1f / 30f, 1f / 60f, 1f / 144f, .103f })
            {
                float travelled = 0f;
                for (float age = .01f; age < .75f; age += frame)
                {
                    float step = Distance(age + frame) - Distance(age);
                    Assert.That(step, Is.GreaterThanOrEqualTo(-.00001f));
                    travelled += step;
                }
                Assert.That(travelled, Is.EqualTo(4.64f).Within(.0001f));
            }
        }

        [UnityTest]
        public IEnumerator NoSignalCableAndEchoRetainDifferentReadableShapesWithoutFlashes()
        {
            Type settings = GameType("FamilyPortrait.AccessibilitySettings");
            var flash = settings.GetProperty("FlashIntensity");
            var density = settings.GetProperty("EffectsIntensity");
            float oldFlash = (float)flash.GetValue(null), oldDensity = (float)density.GetValue(null);
            shots = new GameObject("Test boss effect pool");
            var pool = shots.AddComponent(GameType("FamilyPortrait.Combat.ProjectilePool"));
            Transform view = shots.transform.Find("Enemy attack effects");
            var effects = view.GetComponent(GameType("FamilyPortrait.Combat.EnemyAttackEffects"));
            var mesh = view.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                flash.SetValue(null, 0f);
                density.SetValue(null, .5f);
                Call(effects, "PlaySignalCable", shots, Vector3.zero, Vector3.forward, 5f, false);
                yield return null;
                Assert.That(mesh.vertexCount, Is.Positive);
                Assert.That(mesh.colors.Any(c => c.b - c.r > .50f && c.a > .035f), Is.True);

                Call(pool, "ClearHostile", shots);
                Call(effects, "PlaySignalCable", shots, Vector3.zero, Vector3.forward, 5f, true);
                yield return null;
                Assert.That(mesh.vertexCount, Is.Positive);
                Assert.That(mesh.colors.Any(c => c.r > .6f && c.b - c.r < .30f && c.a > .035f), Is.True);
                Assert.That(mesh.bounds.max.z, Is.EqualTo(5f).Within(.09f));
                Call(pool, "ClearHostile", shots);
                Assert.That(view.GetComponent<MeshRenderer>().enabled, Is.False);
            }
            finally
            {
                flash.SetValue(null, oldFlash);
                density.SetValue(null, oldDensity);
            }
        }

        private Component Create(string id, string component)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/_Game/Floors/ChildhoodI/Rooms/{id}-arena.prefab");
            Assert.That(prefab, Is.Not.Null);
            environment = UnityEngine.Object.Instantiate(prefab);
            Component encounter = environment.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(item => item != null && item.GetType().Name == component);
            actor = new GameObject("Test player");
            actor.transform.position = new Vector3(6f, .03f, 0f);
            actor.AddComponent(GameType("FamilyPortrait.Combat.Health"));
            shots = new GameObject("Test projectile pool");
            shots.AddComponent(GameType("FamilyPortrait.Combat.ProjectilePool"));
            return encounter;
        }

        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static void ObserveCompletion(Component instance, Action callback) =>
            instance.GetType().GetEvent("Completed", Methods).GetAddMethod(true)
                .Invoke(instance, new object[] { callback });
        private static object Get(Component instance, string name) =>
            instance.GetType().GetProperty(name, Methods).GetValue(instance);
        private static object Call(Component instance, string name, params object[] arguments) =>
            instance.GetType().GetMethod(name, Methods).Invoke(instance, arguments);
    }
}
#endif
