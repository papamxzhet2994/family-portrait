#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class BigMouthDentitionTests
    {
        private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;

        private static Type Enemy(string name) => Type.GetType("FamilyPortrait.Enemies." + name + ", Assembly-CSharp", true);
        private static object Call(Component obj, string name, params object[] args) =>
            obj.GetType().GetMethod(name, Methods).Invoke(obj, args);
        private static string State(Component boss) =>
            boss.GetType().GetProperty("CurrentState").GetValue(boss).ToString();

        [Test]
        public void GapAndExpiredImpactsAreSafeEvenWhenAFrameSpansTheCrest()
        {
            MethodInfo ring = Enemy("BigMouthCue").GetMethod("InCrest", Methods);
            bool Hit(float angle, float from, float to) =>
                (bool)ring.Invoke(null, new object[] { 4f, angle, -48f, 34f, from, to });
            Assert.That(Hit(0, .28f, .68f), Is.True);
            Assert.That(Hit(312, .28f, .68f), Is.False);
            Assert.That(Hit(-14, .28f, .68f), Is.False);
            Assert.That(Hit(0, .68f, .85f), Is.False);
            MethodInfo teeth = Enemy("BigMouthCue").GetMethod("InJaw", Methods);
            bool Jaw(float distance, float from, float to) =>
                (bool)teeth.Invoke(null, new object[] { distance, from, to, 0 });
            Assert.That(Jaw(1, 0, .12f), Is.False);
            Assert.That(Jaw(1, .12f, .32f), Is.True);
            Assert.That(Jaw(1.3f, .12f, .32f), Is.False);
            Assert.That(Jaw(1, .32f, .46f), Is.False);
        }

        [Test]
        public void NormalSelectionUnlocksBothAttacksInTheSecondPhase()
        {
            var selector = Activator.CreateInstance(Enemy("BigMouthAttackChoice"), true);
            var choose = selector.GetType().GetMethod("Select", Methods);
            var rng = new System.Random(14);
            for (int phase = 1; phase <= 3; phase++)
            {
                bool milk = false, bell = false;
                for (int i = 0; i < 120; i++)
                {
                    string attack = choose.Invoke(selector, new object[] { rng, phase, 4f, 4.5f }).ToString();
                    milk |= attack == "MilkTeeth";
                    bell |= attack == "Knell";
                }
                Assert.That(milk, Is.EqualTo(phase >= 2));
                Assert.That(bell, Is.EqualTo(phase >= 2));
            }
        }

        [UnityTest]
        public IEnumerator LegacyVolleysUseSolidModelsAndReleaseThemForOtherOwners()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/BigMouth.prefab");
            var boss = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            var poolHost = new GameObject("Boss projectile pool");
            var listener = new GameObject("Test listener");
            float scale = Time.timeScale;
            try
            {
                var pool = poolHost.AddComponent(Type.GetType("FamilyPortrait.Combat.ProjectilePool, Assembly-CSharp", true));
                var actor = boss.GetComponent(Enemy("BigMouth"));
                listener.AddComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp", true));
                listener.transform.position = Vector3.forward * 4f;
                Call(actor, "BeginIntro", listener.transform, pool, new Bounds(Vector3.zero, new Vector3(16, 5, 12)), 61);
                Call(actor, "Activate");
                var shotType = Type.GetType("FamilyPortrait.Combat.CombatProjectile, Assembly-CSharp", true);
                foreach ((string pattern, string asset) in new[] {
                    ("Spit", "BloodEye"), ("Laughter", "Grin"), ("Outburst", "Rupture") })
                {
                    Assert.That(Call(actor, "PreviewAttack", Enum.Parse(Enemy("BigMouthAttack"), pattern)), Is.True);
                    float deadline = Time.realtimeSinceStartup + 10;
                    while (State(actor) != "Recovery" && Time.realtimeSinceStartup < deadline) yield return null;
                    var shots = poolHost.GetComponentsInChildren(shotType);
                    Assert.That(shots.Length, Is.EqualTo(pattern == "Spit" ? 3 : pattern == "Laughter" ? 5 : 16));
                    foreach (var projectile in shots)
                    {
                        var body = projectile.transform.Find("Mouthful");
                        Mesh model = body.GetComponent<MeshFilter>().sharedMesh;
                        Assert.That(model.name, Is.EqualTo("BigMouth_" + asset));
                        Assert.That(model.bounds.size.y, Is.GreaterThan(.75f));
                        var surface = body.GetComponent<MeshRenderer>();
                        Assert.That(surface.enabled, Is.True);
                        Assert.That(ShaderUtil.ShaderHasError(surface.sharedMaterial.shader), Is.False);
                    }
                    var shot = shots[0];
                    var view = shot.transform.Find("Mouthful").GetComponent<MeshRenderer>();
                    Time.timeScale = 0f;
                    Vector3 pausedAt = shot.transform.position;
                    Quaternion pose = view.transform.localRotation;
                    yield return null;
                    yield return null;
                    Assert.That(shot.transform.position, Is.EqualTo(pausedAt));
                    Assert.That(view.transform.localRotation, Is.EqualTo(pose));
                    Time.timeScale = scale;
                    Assert.That(Call(shot, "TryFreezeDeadPixels", .5f), Is.True);
                    Assert.That(view.enabled, Is.False);
                    Call(pool, "ClearHostile", boss);
                    Assert.That(poolHost.GetComponentsInChildren(shotType), Is.Empty);
                    var style = Enum.Parse(Type.GetType("FamilyPortrait.Combat.HostileShot, Assembly-CSharp", true), "Spit");
                    // Reuse the very same slot immediately for an ordinary enemy.
                    Call(shot, "Launch", Vector3.up, Vector3.forward, listener, 1f, 4f, 9f, .18f, 2f, true, false,
                        0, style, 0f, 0, false, false, false, false, false, false);
                    Assert.That(view.enabled, Is.False);
                    Assert.That(shot.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.Positive);
                    Call(pool, "ClearHostile", listener);
                }
            }
            finally
            {
                Time.timeScale = scale;
                Object.Destroy(boss);
                Object.Destroy(poolHost);
                Object.Destroy(listener);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThirdPhaseAllowsDodgingBothAttacksAndStillAwardsTheRoom()
        {
            var room = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/dinner-arena.prefab"));
            var player = new GameObject("Test listener");
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 2f;
                var hp = player.AddComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp", true));
                Call(hp, "Configure", 20f, 0f);
                var encounter = room.GetComponentInChildren(Type.GetType(
                    "FamilyPortrait.Childhood.BigMouthEncounter, Assembly-CSharp", true), true);
                var boss = room.GetComponentInChildren(Enemy("BigMouth"), true);
                var cue = boss.GetComponentInChildren(Enemy("BigMouthCue"), true);
                player.transform.position = Vector3.back * 2f;
                Call(encounter, "Begin", player.transform, null, new Bounds(Vector3.up, new Vector3(16, 5, 12)), 26);
                Assert.That(Call(encounter, "FinishIntro"), Is.False);
                yield return new WaitForSeconds(2.9f);
                Assert.That(Call(encounter, "FinishIntro"), Is.True);
                Assert.That(Call(boss, "PreviewPhase", 3), Is.True);
                float deadline = Time.realtimeSinceStartup + 15;
                while (((int)boss.GetType().GetProperty("Phase").GetValue(boss) < 3 || State(boss) != "Move")
                    && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(State(boss), Is.EqualTo("Move"));
                Assert.That((int)boss.GetType().GetProperty("Phase").GetValue(boss), Is.EqualTo(3));
                foreach (string pattern in new[] { "MilkTeeth", "Knell" })
                {
                    player.transform.position = boss.transform.position + Vector3.back * 3.6f;
                    Assert.That(Call(boss, "PreviewAttack", Enum.Parse(Enemy("BigMouthAttack"), pattern)), Is.True);
                    if (pattern == "MilkTeeth")
                    {
                        Assert.That(cue.GetType().GetProperty("SocketCount", Methods).GetValue(cue), Is.EqualTo(3));
                        player.transform.position += Vector3.forward * 1.65f;
                    }
                    else
                    {
                        float opening = (float)cue.GetType().GetField("opening", Methods).GetValue(cue);
                        Assert.That(Mathf.Abs(opening), Is.EqualTo(48f));
                        var gap = Quaternion.AngleAxis(opening, Vector3.up) * cue.transform.forward;
                        player.transform.position = boss.transform.position + gap * 3.6f;
                    }
                    deadline = Time.realtimeSinceStartup + 10;
                    while (State(boss) != "Recovery" && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.That(State(boss), Is.EqualTo("Recovery"));
                    Assert.That(hp.GetType().GetProperty("Current").GetValue(hp), Is.EqualTo(20f), pattern);
                }
                var reward = (Component)encounter.GetType().GetProperty("Reward").GetValue(encounter);
                Assert.That(reward.gameObject.activeSelf, Is.False);
                Assert.That(Call(boss.GetComponent(hp.GetType()), "ApplyDamage", 1000f, Vector3.zero, player), Is.True);
                yield return new WaitForSeconds(1.15f);
                var remains = boss.GetComponentsInChildren(Enemy("BigMouthBurst"), true);
                Assert.That(remains, Has.Length.EqualTo(1));
                var mesh = remains[0].GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount, Is.Positive);
                Assert.That(remains[0].GetComponentInChildren<Collider>(), Is.Null);
                Assert.That(boss.GetComponentInChildren<Animator>().enabled, Is.False);
                foreach (var skin in boss.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    Assert.That(skin.enabled, Is.False);
                Assert.That(reward.gameObject.activeSelf, Is.False);
                Time.timeScale = 0f;
                Bounds paused = mesh.bounds;
                yield return null;
                yield return null;
                Assert.That(mesh.bounds, Is.EqualTo(paused));
                Time.timeScale = 2f;
                yield return new WaitForSeconds(1.25f);
                Assert.That(mesh.bounds.size.y, Is.LessThan(1.4f));
                Assert.That(mesh.vertexCount, Is.Positive);
                Assert.That(boss.GetComponentsInChildren(Enemy("BigMouthBurst"), true), Has.Length.EqualTo(1));
                Assert.That(reward.gameObject.activeSelf, Is.True);
                Assert.That(encounter.GetType().GetProperty("Cleared").GetValue(encounter), Is.True);
            }
            finally
            {
                Time.timeScale = scale;
                Object.Destroy(room);
                Object.Destroy(player);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothVolleysUseRealMeshesPauseAndDealAtMostOneHit()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/BigMouth.prefab");
            var root = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            var boss = root.GetComponent(Enemy("BigMouth"));
            var player = new GameObject("Test listener");
            float scale = Time.timeScale;
            try
            {
                var hp = player.AddComponent(Type.GetType("FamilyPortrait.Combat.Health, Assembly-CSharp", true));
                Call(hp, "Configure", 20f, 0f);
                float Life() => (float)hp.GetType().GetProperty("Current").GetValue(hp);
                player.transform.position = Vector3.forward * 4f;
                Call(boss, "BeginIntro", player.transform, null, new Bounds(Vector3.zero, new Vector3(16, 5, 12)), 41);
                Call(boss, "Activate");
                var fangs = root.transform.Find("Attack marks/Enamel and roots").GetComponent<MeshFilter>();
                var renderer = fangs.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("FamilyPortrait/Big Mouth Enamel"));
                Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
                var controller = root.GetComponentInChildren<Animator>();
                Assert.That(controller.runtimeAnimatorController.animationClips.Length, Is.EqualTo(21));
                foreach (string clip in new[] { "TelegraphMilkTeeth", "MilkTeeth", "TelegraphKnell", "Knell" })
                {
                    Assert.That(controller.HasState(0, Animator.StringToHash("Base Layer." + clip)), Is.True, clip);
                    Assert.That(Array.Exists(controller.runtimeAnimatorController.animationClips,
                        take => take && take.name == clip && take.length > 1f), Is.True, clip);
                }
                foreach (string pattern in new[] { "MilkTeeth", "Knell" })
                {
                    float hpBefore = Life();
                    var attack = Enum.Parse(Enemy("BigMouthAttack"), pattern);
                    Assert.That(Call(boss, "PreviewAttack", attack), Is.True);
                    Assert.That(State(boss), Is.EqualTo("Telegraph"));
                    bool seen = false, warningSeen = false, eruptionSeen = false;
                    var cue = fangs.transform.parent.GetComponent(Enemy("BigMouthCue"));
                    float timeout = Time.realtimeSinceStartup + 15;
                    while (State(boss) != "Recovery" && Time.realtimeSinceStartup < timeout)
                    {
                        if (State(boss) == "Telegraph")
                        {
                            Assert.That(Life(), Is.EqualTo(hpBefore));
                            if (renderer.enabled)
                            {
                                warningSeen = true;
                                var vertices = fangs.sharedMesh.vertices;
                                Assert.That(vertices.Length, Is.GreaterThan(40), pattern + " actual teeth before contact");
                                Assert.That(fangs.sharedMesh.bounds.size.y, Is.LessThan(.35f), "Low tips, not a fully risen damaging jaw");
                                if (pattern == "MilkTeeth")
                                {
                                    var sockets = (Vector3[])cue.GetType().GetField("sockets", Methods).GetValue(cue);
                                    int count = (int)cue.GetType().GetProperty("SocketCount", Methods).GetValue(cue);
                                    Assert.That(vertices.All(v => sockets.Take(count).Any(p =>
                                        Vector2.Distance(new Vector2(v.x,v.z), new Vector2(p.x,p.z)) <= 1.211f)),
                                        Is.True, "No warning tooth outside actual bite footprint");
                                }
                                else
                                {
                                    float gap = (float)cue.GetType().GetField("opening", Methods).GetValue(cue);
                                    float margin = (float)cue.GetType().GetField("halfGap", Methods).GetValue(cue);
                                    Assert.That(vertices.All(v => Mathf.Abs(Mathf.DeltaAngle(
                                        Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,gap)) > margin - .01f),
                                        Is.True, "Warning enamel stays outside actual safe sector");
                                }
                            }
                        }
                        if (State(boss) == "Attack" && renderer.enabled && fangs.sharedMesh.bounds.size.y > .45f)
                            eruptionSeen = true;
                        if (renderer.enabled && !seen)
                        {
                            seen = true;
                            Assert.That(fangs.sharedMesh.vertexCount, Is.GreaterThan(40));
                            var bounds = fangs.sharedMesh.bounds;
                            Assert.That(bounds.size.y, Is.GreaterThan(0f));
                            Time.timeScale = 0;
                            yield return null;
                            yield return null;
                            Assert.That(fangs.sharedMesh.bounds, Is.EqualTo(bounds));
                            Time.timeScale = scale;
                        }
                        yield return null;
                    }
                    Assert.That(seen && warningSeen, Is.True, pattern + " physical warning");
                    Assert.That(eruptionSeen, Is.True, pattern + " full active attack");
                    Assert.That(State(boss), Is.EqualTo("Recovery"));
                    Assert.That(renderer.enabled, Is.False);
                    Assert.That(Life(), Is.EqualTo(hpBefore - 1), pattern);
                }
                var wave = Enum.Parse(Enemy("BigMouthAttack"), "Knell");
                Assert.That(Call(boss, "PreviewAttack", wave), Is.True);
                float deadline = Time.realtimeSinceStartup + 8;
                while ((State(boss) != "Attack" || !renderer.enabled || fangs.sharedMesh.bounds.size.y <= .45f) &&
                    Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(State(boss), Is.EqualTo("Attack"));
                Assert.That(renderer.enabled, Is.True);
                var bossHp = root.GetComponent(hp.GetType());
                Assert.That(Call(bossHp, "ApplyDamage", 1000f, Vector3.zero, player), Is.True);
                Assert.That(State(boss), Is.EqualTo("Death"));
                Assert.That(renderer.enabled, Is.False);
                Assert.That(fangs.transform.parent.GetComponent<MeshRenderer>().enabled, Is.False);
                yield return new WaitForSeconds(1.25f);
                Assert.That(Life(), Is.EqualTo(18f));
            }
            finally
            {
                Time.timeScale = scale;
                Object.Destroy(root);
                Object.Destroy(player);
            }
            yield return null;
        }
    }
}
#endif
