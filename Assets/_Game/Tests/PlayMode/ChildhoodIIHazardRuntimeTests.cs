#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIHazardRuntimeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject arena;
        private float originalTimeScale;
        private Array enemyRoster;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            arena = new GameObject("Childhood II environmental test court");
            arena.transform.position = new Vector3(730f, 0f, 730f);
            enemyRoster = Array.CreateInstance(GameType("Enemies.Stage02Enemy"), 0);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (arena != null)
                UnityEngine.Object.Destroy(arena);
            Time.timeScale = originalTimeScale;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompanionScreamBreaksTheMirrorThroughTheExistingProjectilePool()
        {
            var player = Node("Adam", Vector3.back * 5f);
            Component hero = player.AddComponent(GameType("Combat.PlayerCombat"));
            ((Behaviour)player.GetComponent(GameType("Characters.GameplayHeroMotor"))).enabled = false;
            Call(hero, "SetControlEnabled", false);
            var pool = Node("Projectile pool", Vector3.zero).AddComponent(GameType("Combat.ProjectilePool"));
            var companions = arena.AddComponent(GameType("Challenges.ChallengeCompanions"));
            Call(companions, "Configure", hero, pool, 1, 4.4f, .72f);
            var companion = arena.transform.Find("Друг · Кролик").gameObject;

            int activations = 0;
            Component mirror = Mechanism("Mirror", Vector3.zero, () => activations++);
            Component playerHealth = player.GetComponent(GameType("Combat.Health"));
            Combat(mirror, playerHealth, true);
            Physics.SyncTransforms();

            object stats = GameType("Combat.PlayerStatValues").GetProperty("Defaults", Members).GetValue(null);
            stats.GetType().GetField("Damage", Members).SetValue(stats, 4.4f);
            stats.GetType().GetField("ProjectileSpeed", Members).SetValue(stats, 14f);
            companion.transform.localPosition = Vector3.back * 2.4f;
            Call(pool, "SpawnPlayer", companion.transform.position + Vector3.up * .54f, Vector3.forward,
                companion, stats, false, (LayerMask)~0, 0, false, true, false, false, false, false);
            yield return Until(() => Read<bool>(mirror, "Spent"), "companion projectile impacts the mirror collider");

            Assert.That(activations, Is.EqualTo(1));
            Assert.That(Read<bool>(mirror, "IsBusy"), Is.True, "Breakage must leave a dodgeable warning before release.");
            var breakable = mirror.GetComponent(GameType("Combat.BreakableTarget"));
            Assert.That(Read<bool>(breakable, "CheckpointBroken"), Is.True);
            Assert.That(mirror.GetComponent<BoxCollider>().enabled, Is.False);

            Combat(mirror, playerHealth, false);
            Assert.That(Read<bool>(mirror, "IsBusy"), Is.False);
            float before = Read<float>(playerHealth, "Current");
            var restored = Mechanism("Mirror", Vector3.right * 4f, () => activations++);
            Call(restored, "RestoreState", true, 0f);
            Assert.That(Read<bool>(restored, "Spent"), Is.True);
            Assert.That(Read<bool>(restored, "IsBusy"), Is.False);
            Assert.That(Read<float>(restored, "RemainingHealth"), Is.Zero);
            Assert.That(restored.GetComponent<BoxCollider>().enabled, Is.False);
            Assert.That(activations, Is.EqualTo(1), "Restoring spent state must not release a second attack.");
            Assert.That(Read<float>(playerHealth, "Current"), Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator FallingFurnitureUsesNormalPlayerItemMitigationAndHurtsTheEnemy()
        {
            var player = Node("Adam", new Vector3(-.25f, .03f, 1.1f));
            var hero = player.AddComponent(GameType("Combat.PlayerCombat"));
            ((Behaviour)player.GetComponent(GameType("Characters.GameplayHeroMotor"))).enabled = false;
            Call(hero, "SetControlEnabled", false);
            Assert.That((bool)Call(hero, "EquipItem", "mothers_sweater"), Is.True);
            Component health = player.GetComponent(GameType("Combat.Health"));

            var enemy = Node("Enemy", new Vector3(.32f, .03f, 1.25f)).AddComponent(GameType("Enemies.Stage02Enemy"));
            Component enemyHealth = Read<Component>(enemy, "EnemyHealth");
            enemyRoster = Array.CreateInstance(enemy.GetType(), 1);
            enemyRoster.SetValue(enemy, 0);
            float enemyBefore = Read<float>(enemyHealth, "Current");
            var companionHealth = Node("Bystander not on combat roster", new Vector3(.1f, .03f, 1.55f))
                .AddComponent(GameType("Combat.Health"));

            Component furniture = Mechanism("Furniture", Vector3.zero);
            Combat(furniture, health, true);
            Call(furniture, "RestoreState", false, 2.25f);
            Assert.That(Read<float>(furniture, "RemainingHealth"), Is.EqualTo(2.25f));
            Component durability = furniture.GetComponent(GameType("Combat.Health"));
            float playerBefore = Read<float>(health, "Current");
            float bystanderBefore = Read<float>(companionHealth, "Current");
            Assert.That((bool)Call(durability, "ApplyDamage", 3f, Vector3.zero, player), Is.True);
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(playerBefore), "No damage before the fall.");
            yield return Until(() => Read<float>(health, "Current") < playerBefore, "the warned fall resolves");
            yield return Until(() => !Read<bool>(furniture, "IsBusy"), "fall completes");
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(playerBefore - .78f).Within(.0001f));
            Assert.That(Read<float>(enemyHealth, "Current"), Is.EqualTo(enemyBefore - 5.5f).Within(.0001f));
            Assert.That(Read<float>(companionHealth, "Current"), Is.EqualTo(bystanderBefore));
        }

        [UnityTest]
        public IEnumerator ToyWarnsOnProximityAndLeavingItsAreaAvoidsDamage()
        {
            var player = Node("Adam", Vector3.forward * 3f);
            Component health = player.AddComponent(GameType("Combat.Health"));
            Call(health, "Configure", 6f, 0f);
            int activations = 0;
            Component toy = Mechanism("Toy", Vector3.zero, () => activations++);
            Combat(toy, health, true);
            yield return new WaitForSeconds(1.7f);
            Assert.That(Read<bool>(toy, "Spent"), Is.False, "Arming timer alone is not a proximity trigger.");
            player.transform.localPosition = Vector3.forward * .9f;
            yield return Until(() => Read<bool>(toy, "IsBusy"), "toy winds up on approach");
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f), "Warning does not hit.");
            player.transform.localPosition = Vector3.forward * 2.2f;
            yield return Until(() => !Read<bool>(toy, "IsBusy"), "spring releases");
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f));
            Assert.That(activations, Is.EqualTo(1));
            Combat(toy, health, false);
            Assert.That(Read<bool>(toy, "Spent"), Is.True, "Leaving combat doesn't make a spent prop reusable.");
        }

        [UnityTest]
        public IEnumerator MovingObstacleStopsBeforeAnOccupiedRouteAndDisablesOnClear()
        {
            var player = Node("Adam in the way", Vector3.forward * 1.65f);
            Component health = player.AddComponent(GameType("Combat.Health"));
            Call(health, "Configure", 6f, 0f);
            Component mover = Mechanism("MovingObstacle", Vector3.zero);
            var blocker = mover.GetComponentInChildren<BoxCollider>(true);
            Combat(mover, health, true);
            Physics.SyncTransforms();
            float start = blocker.transform.position.z;
            float actorPosition = player.transform.position.z;

            yield return Until(() => Read<bool>(mover, "IsBusy"), "moving prop warns");
            Assert.That(blocker.transform.position.z, Is.EqualTo(start).Within(.0001f));
            yield return Until(() => !Read<bool>(mover, "IsBusy"), "blocked attempt finishes");
            float travelled = blocker.transform.position.z - start;
            Assert.That(travelled, Is.InRange(0f, .97f));
            Assert.That(player.transform.position.z, Is.EqualTo(actorPosition));
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f));

            Combat(mover, health, false);
            Assert.That(blocker.enabled, Is.False, "The cleared route has no lingering blocker.");
            Assert.That(Read<bool>(mover, "IsBusy"), Is.False);
        }

        [UnityTest]
        public IEnumerator TelevisionHitsOnceAlongItsPulseAndDoesNotHitBesideIt()
        {
            var player = Node("Adam in the lane", Vector3.forward * 2.15f);
            Component health = player.AddComponent(GameType("Combat.Health"));
            Call(health, "Configure", 6f, 0f); // Detect duplicate hits even without immunity.
            Component side = Node("Enemy beside the lane", new Vector3(.94f, .03f, 2.15f))
                .AddComponent(GameType("Enemies.Stage02Enemy"));
            Component sideHealth = Read<Component>(side, "EnemyHealth");
            enemyRoster = Array.CreateInstance(side.GetType(), 1);
            enemyRoster.SetValue(side, 0);
            float sideBefore = Read<float>(sideHealth, "Current");
            Component tv = Mechanism("Television", Vector3.zero);
            Combat(tv, health, true);
            yield return Until(() => Read<bool>(tv, "IsBusy"), "television warns");
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f));
            yield return Until(() => !Read<bool>(tv, "IsBusy"), "pulse crosses the lane");
            Assert.That(Read<float>(health, "Current"), Is.EqualTo(5f));
            Assert.That(Read<float>(sideHealth, "Current"), Is.EqualTo(sideBefore));
        }

        [UnityTest]
        public IEnumerator TwoPeriodicMechanismsTakeTurnsWhileKeepingTheirOriginalTiming()
        {
            var player = Node("Adam clear of the mechanisms", Vector3.forward * 7f);
            var health = player.AddComponent(GameType("Combat.Health"));
            Component a = Mechanism("Wire", Vector3.left * 2f);
            Component b = Mechanism("Floor", Vector3.right * 2f);
            Array mechanisms = Array.CreateInstance(a.GetType(), 2);
            mechanisms.SetValue(a, 0);
            mechanisms.SetValue(b, 1);
            var gate = GameType("Floors.FloorSession").GetMethod("IsAmbientSlotFree", Members);
            var property = a.GetType().GetProperty("CanStartAmbient", Members);
            var subject = Expression.Parameter(a.GetType(), "candidate");
            var callback = Expression.Lambda(property.PropertyType,
                Expression.Call(gate, Expression.Constant(mechanisms, mechanisms.GetType()), subject), subject).Compile();
            property.SetValue(a, callback);
            property.SetValue(b, callback);
            Combat(a, health, true);
            Combat(b, health, true);
            var timer = a.GetType().GetField("timeLeft", Members);
            timer.SetValue(a, 0f);
            timer.SetValue(b, 0f);
            yield return Until(() => Read<bool>(a, "IsBusy") || Read<bool>(b, "IsBusy"), "first quiet slot opened");
            Component first = Read<bool>(a, "IsBusy") ? a : b;
            Component second = first == a ? b : a;
            Assert.That(Read<bool>(second, "IsBusy"), Is.False);
            float limit = Time.realtimeSinceStartup + 4f;
            while (!Read<bool>(second, "IsBusy") && Time.realtimeSinceStartup < limit)
            {
                Assert.That(Read<bool>(first, "IsBusy") && Read<bool>(second, "IsBusy"), Is.False);
                yield return null;
            }
            Assert.That(Read<bool>(second, "IsBusy"), Is.True, "The yielding mechanism is not lost.");
            Assert.That(Read<bool>(first, "IsBusy"), Is.False);
        }

        [UnityTest]
        public IEnumerator EveryAuthoredMechanismUsesVisibleSolidWindupAndLiveFootprintsEvenAtZeroEffects()
        {
            var settings = GameType("AccessibilitySettings");
            var effects = settings.GetProperty("EffectsIntensity", Members);
            var flashes = settings.GetProperty("FlashIntensity", Members);
            object oldEffects = effects.GetValue(null), oldFlash = flashes.GetValue(null);
            var player = Node("Adam", Vector3.forward * 7f);
            Component health = player.AddComponent(GameType("Combat.Health"));
            string[] kinds = { "Wire", "Television", "Furniture", "Mirror", "Floor", "Toy", "MovingObstacle", "Explosive" };
            float[] warning = { .78f, .81f, .92f, .79f, .78f, .77f, .69f, .91f };
            float[] active = { .46f, .46f, .52f, .46f, .72f, .46f, .86f, .57f };
            try
            {
                effects.SetValue(null, 0f);
                flashes.SetValue(null, 0f);
                for (int i = 0; i < kinds.Length; i++)
                {
                    string name = kinds[i];
                    player.transform.localPosition = Vector3.forward * 7f;
                    Call(health, "Configure", 6f, 0f);
                    Component hazard = AuthoredMechanism(name);
                    var model = hazard.transform.Find("Authored prop");
                    Quaternion bind = model ? model.localRotation : Quaternion.identity;
                    Vector3 home = model ? model.position : hazard.transform.position;
                    int colliderCount = hazard.GetComponentsInChildren<Collider>(true).Length;
                    Combat(hazard, health, true);
                    Physics.SyncTransforms();

                    float radius = StaticHazardValue(hazard, "RadiusFor");
                    float reach = StaticHazardValue(hazard, "ReachFor");
                    float width = StaticHazardValue(hazard, "HalfWidthFor");
                    float at = name is "Television" or "Furniture" ? reach * .64f : radius - .06f;
                    if (name == "MovingObstacle") at = 7f;
                    player.transform.localPosition = Vector3.forward * at;
                    Physics.SyncTransforms();

                    if (name is "Mirror" or "Furniture" or "Explosive")
                    {
                        Component durability = hazard.GetComponent(GameType("Combat.Health"));
                        Assert.That((bool)Call(durability, "ApplyDamage",
                            Read<float>(hazard, "MaxDurability") + .5f, Vector3.zero, player), Is.True, name);
                    }
                    else if (name == "Toy")
                        Assert.That((bool)Call(hazard, "Interact"), Is.True, name);
                    else
                        hazard.GetType().GetField("timeLeft", Members).SetValue(hazard, 0f);

                    yield return Until(() => Phase(hazard) == "Warning", name + " actual windup");
                    Assert.That(ReadField<float>(hazard, "phaseLength"), Is.EqualTo(warning[i]).Within(.0001f), name);
                    Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f), name + " warning never hits");
                    var mark = hazard.transform.Find("Room hazard · physical action");
                    Assert.That(mark, Is.Not.Null, name);
                    MeshFilter filter = mark.GetComponent<MeshFilter>();
                    MeshRenderer renderer = mark.GetComponent<MeshRenderer>();
                    var volumeNode=hazard.transform.Find("Room hazard · transient optical volume");
                    Assert.That(volumeNode,Is.Not.Null,name);
                    var optical=volumeNode.GetComponent<MeshFilter>();
                    var opticalRenderer=volumeNode.GetComponent<MeshRenderer>();
                    Assert.That(opticalRenderer.sharedMaterial,Is.Not.Null,name);
                    Assert.That(opticalRenderer.sharedMaterial.shader.name,Is.EqualTo("FamilyPortrait/Childhood II hazard atmosphere"));
                    Assert.That(opticalRenderer.sharedMaterial.shader.isSupported,Is.True);
                    Assert.That(opticalRenderer.sharedMaterial.renderQueue,Is.GreaterThanOrEqualTo(3000));
                    Assert.That(opticalRenderer.sharedMaterial.GetFloat("_DepthWrite"),Is.Zero);
                    Assert.That(renderer.sharedMaterials[1].shader.name,Is.EqualTo("FamilyPortrait/Childhood II hazard atmosphere"));

                    yield return Until(() => Read<float>(hazard, "PhaseProgress") >= .35f ||
                        Phase(hazard) != "Warning", name + " windup midpoint");
                    Assert.That(Phase(hazard), Is.EqualTo("Warning"), name);
                    AssertSolid(filter, renderer, name + " warning", colliderCount, hazard);
                    AssertOptical(name+" warning",optical,opticalRenderer,name!="Floor"&&name!="Toy");
                    Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f), name + " remains dodgeable");
                    if (model) Assert.That(Vector3.Distance(model.position, home), Is.LessThan(.0001f),
                        name + " does not translate early");
                    if (model && name != "Wire")
                    {
                        var surfaces = model.GetComponentsInChildren<MeshRenderer>(true);
                        Bounds body = surfaces[0].bounds;
                        foreach (var surface in surfaces) body.Encapsulate(surface.bounds);
                        body.Expand(.76f); // attached hardware / small sparks only, never a long projected lane.
                        foreach (Vector3 v in filter.sharedMesh.vertices)
                            Assert.That(body.Contains(mark.TransformPoint(v)), Is.True, name + " warning remains source-grounded");
                        if(opticalRenderer.enabled)
                            foreach(Vector3 v in optical.sharedMesh.vertices)
                                Assert.That(body.Contains(volumeNode.TransformPoint(v)),Is.True,name+" optical warning remains source-grounded");
                    }
                    if (name == "Furniture" || name == "MovingObstacle")
                        Assert.That(Quaternion.Angle(bind, model.localRotation), Is.GreaterThan(2f), name + " directs attention by actual motion");

                    yield return Until(() => Phase(hazard) == "Active", name + " release");
                    Assert.That(ReadField<float>(hazard, "phaseLength"), Is.EqualTo(active[i]).Within(.0001f), name);
                    AssertSolid(filter, renderer, name + " release", colliderCount, hazard);
                    AssertOptical(name+" release",optical,opticalRenderer,true);
                    // Instant radial harms resolve on the first active frame,
                    // while TV and cabinet hits retain their authored live contact phase.
                    bool radial = name is "Mirror" or "Wire" or "Floor" or "Toy" or "Explosive";
                    if (radial)
                    {
                        Assert.That(Read<float>(health, "Current"), Is.EqualTo(5f), name + " damage and release are synchronous");
                        foreach (Vector3 v in filter.sharedMesh.vertices)
                            Assert.That(new Vector2(v.x, v.z).magnitude, Is.LessThanOrEqualTo(radius + .025f), name + " solid radial extent");
                        foreach(Vector3 v in optical.sharedMesh.vertices)
                            Assert.That(new Vector2(v.x,v.z).magnitude,Is.LessThanOrEqualTo(radius+.025f),name+" optical radial extent");
                    }
                    else Assert.That(Read<float>(health, "Current"), Is.EqualTo(6f), name + " cannot hit before actual contact");
                    if (name is "Mirror" or "Explosive")
                        Assert.That(model.gameObject.activeSelf, Is.False, name + " actual source is removed on rupture");

                    yield return Until(() => Read<float>(hazard, "PhaseProgress") >= .42f ||
                        Phase(hazard) != "Active", name + " live midpoint");
                    Assert.That(Phase(hazard), Is.EqualTo("Active"), name);
                    AssertSolid(filter, renderer, name + " live midpoint", colliderCount, hazard);
                    AssertOptical(name+" midpoint",optical,opticalRenderer,true);
                    if (name == "Television")
                    {
                        float front = reach * Read<float>(hazard, "PhaseProgress");
                        foreach (Vector3 v in filter.sharedMesh.vertices)
                        {
                            Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(width + .005f), "Live CRT width");
                            Assert.That(v.z, Is.InRange(Mathf.Max(0f, front - .30f) - .005f,
                                Mathf.Min(reach, front + .30f) + .005f), "Live CRT depth");
                        }
                    }
                    if(name=="Television")
                    {
                        float front=reach*Read<float>(hazard,"PhaseProgress");
                        foreach(Vector3 v in optical.sharedMesh.vertices)
                        {
                            Assert.That(Mathf.Abs(v.x),Is.LessThanOrEqualTo(width+.005f),"Optical CRT width");
                            Assert.That(v.z,Is.InRange(Mathf.Max(0f,front-.30f)-.005f,Mathf.Min(reach,front+.30f)+.005f),"Optical CRT depth");
                        }
                    }
                    if (name == "MovingObstacle")
                    {
                        float actualTravel = hazard.GetComponentInChildren<BoxCollider>(true).transform.position.z -
                            hazard.transform.position.z;
                        foreach (Vector3 v in filter.sharedMesh.vertices)
                            Assert.That(v.z, Is.InRange(-.08f, actualTravel + .08f), "No false forward trail");
                        foreach(Vector3 v in optical.sharedMesh.vertices)
                            Assert.That(v.z,Is.InRange(-.08f,actualTravel+.08f),"No false forward optical trail");
                    }

                    yield return Until(() => Phase(hazard) != "Active", name + " completes");
                    Assert.That(renderer.enabled, Is.False, name + " presentation stops at the original time");
                    Assert.That(opticalRenderer.enabled,Is.False,name+" optical volume stops at original time");
                    float expected = name == "MovingObstacle" ? 6f : 5f;
                    Assert.That(Read<float>(health, "Current"), Is.EqualTo(expected), name + " at most one hit per contact");
                    Combat(hazard, health, false);
                    Assert.That(renderer.enabled, Is.False, name + " presentation stops on room clear");
                    Assert.That(opticalRenderer.enabled,Is.False,name+" optical volume stops on room clear");
                    if (name == "Furniture")
                        Assert.That(Quaternion.Angle(bind, model.localRotation), Is.GreaterThan(80f), "Spent cabinet stays fallen");
                    else if (model && model.gameObject.activeSelf)
                        Assert.That(Quaternion.Angle(bind, model.localRotation), Is.LessThan(.01f), name + " restores bind pose");
                    if (name == "MovingObstacle")
                        Assert.That(Vector3.Distance(home, model.position), Is.LessThan(.0001f), "Moving art resets to its real home");
                    UnityEngine.Object.Destroy(hazard.gameObject);
                    yield return null;
                }
            }
            finally
            {
                effects.SetValue(null, oldEffects);
                flashes.SetValue(null, oldFlash);
            }
        }

        private Component AuthoredMechanism(string name)
        {
            var node = Node(name + " authored source", Vector3.zero);
            object kind = Enum.Parse(GameType("Environment.ChildhoodIIHazardKind"), name);
            string prefab = name switch
            {
                "Wire" => "Tableaux/Signal bundle",
                "Television" => "InteriorKitRooms/Rounded CRT with mute dial",
                "Furniture" => "InteriorKitRooms/Wonky armoire",
                "Mirror" => "InteriorKitRooms/Wall mirror splinter",
                "Toy" => "InteriorKitRooms/Toy wind-up snail",
                "MovingObstacle" => "InteriorKitRooms/Chair without back",
                "Explosive" => "InteriorKitRooms/Long tuning receiver",
                _ => null
            };
            Transform model = null;
            if (prefab != null)
            {
                var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Game/Floors/ChildhoodII/" + prefab + ".prefab");
                Assert.That(source, Is.Not.Null, prefab);
                model = (Transform)GameType("Floors.FloorSession").GetMethod("BuildHazardArt", Members)
                    .Invoke(null, new object[] { source.transform, node.transform, kind });
                Assert.That(model, Is.Not.Null, prefab);
                Assert.That(model.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThan(0), prefab);
            }
            Component hazard = node.AddComponent(GameType("Environment.ChildhoodIIHazard"));
            Call(hazard, "Initialize", kind, model, Vector3.forward, null, null);
            return hazard;
        }

        private static string Phase(Component hazard) =>
            hazard.GetType().GetField("phase", Members).GetValue(hazard).ToString();

        private static float StaticHazardValue(Component hazard, string name) =>
            (float)hazard.GetType().GetMethod(name, Members).Invoke(null,
                new object[] { hazard.GetType().GetProperty("Kind", Members).GetValue(hazard) });

        private static T ReadField<T>(Component target, string member) =>
            (T)target.GetType().GetField(member, Members).GetValue(target);

        private static void AssertOptical(string label,MeshFilter filter,MeshRenderer renderer,bool expected)
        {
            Assert.That(renderer.enabled,Is.EqualTo(expected),label+" optical visibility");
            Assert.That(renderer.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            Assert.That(renderer.receiveShadows,Is.False);
            if(!expected)return;
            Mesh mesh=filter.sharedMesh;
            Assert.That(mesh.subMeshCount,Is.EqualTo(1));
            Assert.That(mesh.GetIndexCount(0),Is.GreaterThan(0));
            Assert.That(mesh.bounds.size.y,Is.GreaterThan(.008f),label+" genuinely volumetric");
            Assert.That(mesh.normals.Length,Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.colors.Length,Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.vertexCount,Is.LessThan(12000),label+" bounded vertex budget");
            foreach(var v in mesh.vertices)
                Assert.That(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.y)||float.IsInfinity(v.z),Is.False);
        }

        private static void AssertSolid(MeshFilter filter, MeshRenderer renderer, string diagnostic,
            int colliderCount, Component hazard)
        {
            Assert.That(renderer.enabled, Is.True, diagnostic);
            Mesh mesh = filter.sharedMesh;
            Assert.That(mesh.subMeshCount, Is.EqualTo(2), diagnostic);
            Assert.That(mesh.GetIndexCount(0), Is.Zero, diagnostic + " no planar strokes/stamps/rings");
            Assert.That(mesh.GetIndexCount(1), Is.GreaterThan(0), diagnostic + " actual closed geometry");
            Assert.That(mesh.bounds.size.y, Is.GreaterThan(.018f), diagnostic + " physical height");
            Assert.That(hazard.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(colliderCount), diagnostic + " no new colliders");
            Assert.That(hazard.GetComponentsInChildren<Light>(true).Length, Is.Zero, diagnostic + " no new lights");
        }

        private GameObject Node(string name, Vector3 local)
        {
            var node = new GameObject(name);
            node.transform.SetParent(arena.transform, false);
            node.transform.localPosition = local;
            return node;
        }

        private Component Mechanism(string name, Vector3 local, Action triggered = null)
        {
            var node = Node(name, local);
            var model = new GameObject("Test mechanism visual").transform;
            model.SetParent(node.transform, false);
            Component hazard = node.AddComponent(GameType("Environment.ChildhoodIIHazard"));
            object kind = Enum.Parse(GameType("Environment.ChildhoodIIHazardKind"), name);
            Call(hazard, "Initialize", kind, model, Vector3.forward, triggered, null);
            return hazard;
        }

        private T Roster<T>() => (T)(object)enemyRoster;

        private void Combat(Component hazard, Component health, bool active)
        {
            MethodInfo callback = GetType().GetMethod("Roster", Members).MakeGenericMethod(enemyRoster.GetType());
            Type callbackType = typeof(Func<>).MakeGenericType(enemyRoster.GetType());
            Call(hazard, "SetCombat", health, Delegate.CreateDelegate(callbackType, this, callback), active);
        }

        private static IEnumerator Until(Func<bool> done, string diagnostic)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (!done() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(done(), Is.True, diagnostic);
        }

        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static T Read<T>(Component target, string member) =>
            (T)target.GetType().GetProperty(member, Members).GetValue(target);
        private static object Call(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
    }
}
#endif
