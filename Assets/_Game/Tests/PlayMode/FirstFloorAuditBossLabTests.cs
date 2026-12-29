#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    // Native first-floor boss regression. Uses the real developer laboratory,
    // its actual difficulty selector, phase transition, target and attack buttons.
    public sealed class FirstFloorAuditBossLabTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private const string ScenePath = "Assets/_Game/Scenes/Development/BossAttackLab.unity";
        private static readonly string[][] Moves =
        {
            new[] { "Shout", "Spit", "Bite", "Laughter", "Outburst", "MilkTeeth", "Knell", "Inhale" },
            new[] { "Static", "Broadcast", "Cable", "Scan", "Raster", "Ram", "Reel" },
            new[] { "Hug", "Leap", "Stomp", "Stitch", "Button", "Yarn", "Carousel" }
        };
        // Seconds in the actual active state, not synthetic animation/clock seeking.
        private static readonly float[][] CaptureAt =
        {
            new[] { .30f, .22f, .32f, .26f, .36f, .34f, .66f, .48f },
            new[] { .26f, .34f, .37f, .29f, .61f, .31f, .70f },
            new[] { .32f, .57f, .36f, .52f, .40f, .52f, .52f }
        };
        private static readonly string[] Names = { "BigMouth", "NoSignal", "MrCuddles" };
        private static readonly string[] BossFields = { "mouth", "signal", "bear" };
        private Component lab;
        private float originalTimeScale;
        private bool originalAudioPause;
        private string captureDirectory;
        private int flightFrames;

        [SetUp]
        public void PreserveClock()
        {
            originalTimeScale = Time.timeScale;
            originalAudioPause = AudioListener.pause;
            captureDirectory = System.Environment.GetEnvironmentVariable("FP_FINAL_BOSS_CAPTURE_DIR");
        }

        [UnityTearDown]
        public IEnumerator RestoreClockAndScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Time.timeScale = originalTimeScale;
            AudioListener.pause = originalAudioPause;
        }

        private static Type TypeOf(string name) =>
            Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Read(object obj, string name) =>
            obj.GetType().GetProperty(name, Flags).GetValue(obj);
        private static object Field(object obj, string name) =>
            obj.GetType().GetField(name, Flags).GetValue(obj);
        private static void Set(object obj, string name, object value) =>
            obj.GetType().GetField(name, Flags).SetValue(obj, value);
        private static object Call(object obj, string name, params object[] args) =>
            obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
        private bool Ready => (bool)Read(lab, "Ready");
        private Component Target => (Component)Field(lab, "target");
        private float Life => (float)Read(Target, "Current");
        private Component Boss(int kind) => (Component)Field(lab, BossFields[kind]);
        private static string State(Component boss, int kind) =>
            (kind == 0 ? Read(boss, "CurrentState") : Field(boss, "state")).ToString();

        private static IEnumerator Until(Func<bool> done, string reason, float seconds = 15f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(done(), Is.True, reason);
        }

        private IEnumerator LoadLab()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            lab = (Component)Object.FindFirstObjectByType(TypeOf("Childhood.BossAttackLab"));
            Assert.That(lab, Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType(TypeOf("Childhood.Stage02Run")), Is.Null,
                "The developer lab must not make or modify a regular player run");
        }

        private IEnumerator Select(int kind, bool hard)
        {
            // Same flag and SelectBoss method used by the lab's own difficulty control.
            Set(lab, "hard", hard);
            Call(lab, "SelectBoss", kind, 3);
            Time.timeScale = 3f;
            yield return Until(() => Ready, Names[kind] + " reaches real phase III");
            Assert.That(Read(lab, "CurrentPhase"), Is.EqualTo(3));
            Assert.That((bool)Field(lab, "hard"), Is.EqualTo(hard));
            Assert.That((bool)Read(Boss(kind), "HardPatterns"), Is.EqualTo(hard), "Actual boss receives the lab difficulty");
        }

        private void ObserveProjectileMeshes()
        {
            var pool = (Component)Field(lab, "pool");
            Type type = TypeOf("Combat.CombatProjectile");
            foreach (var projectile in pool.GetComponentsInChildren(type, false).Cast<Component>())
            {
                if (!(bool)Read(projectile, "IsHostileFlight")) continue;
                flightFrames++;
                Assert.That(projectile.GetComponentsInChildren<SpriteRenderer>(true)
                    .Any(r => r.enabled && r.gameObject.activeInHierarchy), Is.False,
                    "Damaging projectiles must not use a visible sprite billboard");
                Assert.That(projectile.GetComponentsInChildren<MeshFilter>(true).Any(filter =>
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    return renderer && renderer.enabled && renderer.gameObject.activeInHierarchy &&
                        filter.sharedMesh && filter.sharedMesh.vertexCount > 0;
                }), Is.True, "Hostile projectile has an actual visible mesh");
            }
        }

        private void CheckBearNoOldMarker(Component boss)
        {
            var oldCue = boss.GetComponentInChildren(TypeOf("Enemies.MrCuddlesCue"), true);
            if (oldCue != null)
            {
                var oldRenderer = oldCue.GetComponent<MeshRenderer>();
                Assert.That(!oldRenderer || !oldRenderer.enabled, Is.True,
                    "Physical bear attack should never turn on the obsolete flat targeting cue");
            }
        }

        private void Capture(string name)
        {
            if (string.IsNullOrEmpty(captureDirectory)) return;
            Directory.CreateDirectory(captureDirectory);
            var view = (Camera)Field(lab, "labCamera");
            Assert.That(view, Is.Not.Null, "The native boss laboratory camera must be present");
            var target = new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(1280,720,TextureFormat.RGB24,false);
            var old = RenderTexture.active;
            try
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,
                    new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination=target });
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(captureDirectory,name+".png"),pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                Object.DestroyImmediate(pixels);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        [UnityTest, Timeout(420000)]
        public IEnumerator AllFirstFloorMovesCompleteInNormalAndHardWithoutSpriteProjectiles()
        {
            yield return LoadLab();
            int completed = 0;
            foreach (bool hard in new[] { false, true })
            for (int kind = 0; kind < 3; kind++)
            {
                yield return Select(kind, hard);
                Assert.That((int)lab.GetType().GetMethod("AttackCount", Flags).Invoke(null,new object[]{kind}),
                    Is.EqualTo(Moves[kind].Length));
                for (int move = 0; move < Moves[kind].Length; move++)
                {
                    yield return Until(() => Ready, Names[kind] + " ready before next move");
                    Call(lab, "ResetTarget");
                    Component boss = Boss(kind);
                    string label = (hard ? "Hard" : "Normal") + "-" + Names[kind] + "-" + Moves[kind][move];
                    Assert.That(Life, Is.EqualTo(100f));
                    Assert.That((bool)Call(lab, "PlayAttack", move), Is.True, label);
                    Assert.That(Ready, Is.False, label + " entered a real wind-up");
                    if (!(kind == 1 && move == 4))
                    {
                        object selected = kind == 0 ? Read(boss,"CurrentAttack") :
                            Field(boss, kind == 1 ? "mode" : "move");
                        Assert.That(selected.ToString(),Is.EqualTo(Moves[kind][move]),label);
                    }
                    bool seenActive = false;
                    bool warningPicture = false, activePicture = false;
                    float firstActive = 0f, deadline = Time.realtimeSinceStartup + 15f;
                    int beforeFlights = flightFrames;
                    bool picture = !hard || kind == 1 && move >= 4 || kind == 0 && move >= 5 ||
                        kind == 2 && move >= 4;
                    while (!Ready && Time.realtimeSinceStartup < deadline)
                    {
                        string state = State(boss,kind);
                        bool active = state is "Attack" or "RasterPass";
                        if (!seenActive && !active)
                            Assert.That(Life, Is.EqualTo(100f), label + " warning is not damaging");
                        if (!active && !seenActive && picture && !warningPicture &&
                            (state is "Telegraph" or "Warn" or "RasterWarn"))
                        {
                            // Capture only when a real rendered warning has advanced at least a frame.
                            warningPicture = true;
                            if ((!hard && (kind==0 && move>=5 || kind==1 && move>=4)) ||
                                hard && kind==1 && move>=5)
                                Capture(label+"-warning");
                        }
                        if (active && !seenActive)
                        {
                            seenActive = true;
                            firstActive = Time.time;
                        }
                        if (active && picture && !activePicture && Time.time-firstActive >= CaptureAt[kind][move])
                        {
                            Capture(label+"-active");
                            activePicture = true;
                        }
                        if (kind == 2) CheckBearNoOldMarker(boss);
                        // Let the first projectile update its visual mesh before inspecting it.
                        if (seenActive && Time.time-firstActive > .05f) ObserveProjectileMeshes();
                        yield return null;
                    }
                    Assert.That(seenActive, Is.True, label + " reached genuine active attack");
                    Assert.That(Ready, Is.True, label + " returns control to the laboratory");
                    Assert.That(Read(lab,"CurrentPhase"), Is.EqualTo(3), label);
                    if (kind==0 && (move==1 || move==3 || move==4) || kind==1 && move==1)
                        Assert.That(flightFrames, Is.GreaterThan(beforeFlights), label + " created visible native projectiles");
                    completed++;
                    TestContext.WriteLine(label + ": completed; dummy HP " + Life.ToString("F1"));
                }
            }
            Assert.That(completed, Is.EqualTo(44));
        }

        private void PlaceTarget(Vector3 point)
        {
            point.y = Target.transform.position.y;
            Target.transform.position = point;
            Physics.SyncTransforms();
        }

        private bool Inside(Vector3 point, float margin)
        {
            var bounds = (Bounds)Field(lab,"arena");
            return point.x >= bounds.min.x+margin && point.x <= bounds.max.x-margin &&
                point.z >= bounds.min.z+margin && point.z <= bounds.max.z-margin;
        }

        private Vector3 RamPoint(Component signal, bool dodge)
        {
            var origin = (Vector3)Field(signal,"attackOrigin");
            var facing = (Vector3)Field(signal,"facing");
            facing.y = 0f;
            facing.Normalize();
            float reach = (float)Field(signal,"ramLength");
            Assert.That(reach, Is.GreaterThan(.6f),"Real arena leaves the locked cabinet travel");
            if (!dodge)
            {
                Vector3 contact = origin + facing * (Mathf.Min(reach*.50f,2.1f)+.59f);
                Assert.That(Inside(contact,.35f), Is.True,"Actual RAM contact point is in the arena");
                return contact;
            }
            var side = Vector3.Cross(Vector3.up,facing);
            Vector3 safe = origin + facing*.45f + side*2.65f;
            if (!Inside(safe,.35f)) safe = origin + facing*.45f - side*2.65f;
            Assert.That(Inside(safe,.35f), Is.True,"There is a real lateral dodge position");
            Assert.That(Mathf.Abs(Vector3.Dot(safe-origin,side)),Is.GreaterThan(2f));
            return safe;
        }

        private Vector3 ReelPoint(Component signal, bool dodge)
        {
            var origin = (Vector3)Field(signal,"attackOrigin");
            if (dodge)
            {
                Vector3 safe = origin + Vector3.right*1.10f;
                if (!Inside(safe,.35f)) safe = origin - Vector3.right*1.10f;
                Assert.That(Inside(safe,.35f),Is.True,"The inner safe area fits within the real arena");
                return safe;
            }
            // Read the same analytic, locked cable span the physical mesh uses.
            // No state, attack time, damage or collision is simulated by the test.
            var span = signal.GetType().GetMethod("ReelSpan",Flags);
            float best = 0f;
            Vector3 point = origin;
            for (int i=1;i<20;i++)
            {
                object[] args = { i/20f, Vector3.zero, Vector3.zero };
                span.Invoke(signal,args);
                Vector3 a=(Vector3)args[1], b=(Vector3)args[2];
                float length = Vector3.Distance(a,b);
                Vector3 candidate = (a+b)*.5f;
                if (length>best && Inside(candidate,.35f))
                {
                    best=length;
                    point=candidate;
                }
            }
            Assert.That(best,Is.GreaterThan(.55f),"Real rotating segment has an accessible contact");
            return point;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator NoSignalRamAndReelCanHitExactlyOnceAndHaveReachableSafePositions()
        {
            yield return LoadLab();
            foreach (int move in new[] {5,6})
            foreach (bool dodge in new[] {false,true})
            {
                yield return Select(1,false);
                Call(lab,"ResetTarget");
                var signal=Boss(1);
                string label=Moves[1][move]+(dodge?"-dodge":"-contact");
                Assert.That((bool)Call(lab,"PlayAttack",move),Is.True,label);
                Assert.That(State(signal,1),Is.EqualTo("Warn"),label);
                PlaceTarget(move==5?RamPoint(signal,dodge):ReelPoint(signal,dodge));
                Assert.That(Life,Is.EqualTo(100f),label+" before live contact");
                yield return Until(()=>State(signal,1)=="Attack",label+" launches");
                yield return Until(()=>Ready,label+" recovers");
                Assert.That(Life,Is.EqualTo(dodge?100f:99f),label);
                TestContext.WriteLine(label+": dummy HP "+Life);
            }
        }
    }
}
#endif
