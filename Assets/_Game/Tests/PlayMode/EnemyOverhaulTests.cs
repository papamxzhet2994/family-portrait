#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class EnemyOverhaulTests
    {
        private static readonly string[] Names = { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum" };
        private const string Prefabs = "Assets/_Game/Prefabs/Characters/Stage02/";
        private const string Config = "Assets/_Game/Settings/Childhood I Floor.asset";
        private readonly List<GameObject> fixtures = new();

        [UnityTearDown]
        public IEnumerator RemoveFixtures()
        {
            foreach (GameObject fixture in fixtures)
                if (fixture != null)
                    Object.Destroy(fixture);
            fixtures.Clear();
            yield return null;
        }

        [Test]
        public void SeededEncountersUseAllRolesWithinTheirRoomBudget()
        {
            Type enemyType = GameType("Enemies.Stage02Enemy");
            Type encounter = GameType("Floors.EnemyEncounter");
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo selection = encounter.GetMethod("PlanFloor", BindingFlags.Static | BindingFlags.NonPublic);
            var roster = Array.CreateInstance(enemyType, Names.Length);
            for (int i = 0; i < Names.Length; i++)
                roster.SetValue(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + Names[i] + ".prefab")
                    .GetComponent(enemyType), i);
            var seen = new HashSet<string>();
            var pairings = new HashSet<string>();
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(Config);
            for (int seed = 1; seed <= 128; seed++)
            {
                var layout = FloorGenerator.Generate(config, seed);
                var plan = (Array)selection.Invoke(null, new object[] { layout, roster, config.Encounters });
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var picked = plan.GetValue(room.Id);
                    var roles = ((Array)picked.GetType().GetField("Roster", fields).GetValue(picked))
                        .Cast<object>().ToArray();
                    string[] kinds = roles.Select(role => role.ToString()).ToArray();
                    Assert.That(kinds.Length, Is.InRange(1, room.Depth <= 2 ? 1 : 3));
                    Assert.That(kinds, Is.Unique);
                    if (room.Depth == 1)
                        CollectionAssert.AreEqual(new[] { "Whisper" }, kinds);
                    int budget = (int)picked.GetType().GetField("Budget", fields).GetValue(picked);
                    Assert.That(roles.Sum(role => config.Encounters.Cost(Convert.ToInt32(role))),
                        Is.LessThanOrEqualTo(budget));
                    Assert.That(kinds.Count(kind => kind is "Watcher" or "Mockery"), Is.LessThanOrEqualTo(1));
                    seen.UnionWith(kinds);
                    if (kinds.Length == 2)
                        pairings.Add(string.Join(" + ", kinds));
                }
            }
            CollectionAssert.AreEquivalent(Names, seen);
            Assert.That(pairings.Count, Is.GreaterThanOrEqualTo(8));
        }

        private (GameObject, GameObject, Component, Component) CreatureArena()
        {
            Vector3 origin = new(420f, 0f, 420f);
            var area = new GameObject("Creature test area");
            fixtures.Add(area);
            area.transform.position = origin;
            var ground = new GameObject("Ground", typeof(BoxCollider));
            ground.transform.SetParent(area.transform, false);
            ground.transform.localPosition = Vector3.down * .3f;
            ground.GetComponent<BoxCollider>().size = new Vector3(30f, .6f, 30f);
            Type poolType = GameType("Combat.ProjectilePool");
            var poolObject = new GameObject("Creature test shots");
            poolObject.transform.SetParent(area.transform, false);
            Component pool = poolObject.AddComponent(poolType);
            var target = new GameObject("Test target", typeof(CharacterController));
            target.transform.SetParent(area.transform, false);
            var capsule = target.GetComponent<CharacterController>();
            capsule.center = new Vector3(0f, .825f, 0f);
            capsule.height = 1.65f;
            capsule.radius = .28f;
            Component targetHealth = target.AddComponent(GameType("Combat.Health"));
            Call(targetHealth, "Configure", 100f, 0f);
            return (area, target, targetHealth, pool);
        }

        [UnityTest]
        public IEnumerator SchoolPilotKeepsLegacyCombatAndDrawsPhysicalAttacksWithoutMarkers()
        {
            var (area, target, _, pool) = CreatureArena();
            var roomType = GameType("Childhood.Stage02Room");
            var shotType = GameType("Combat.CombatProjectile");
            foreach (string kind in new[] { "Mockery", "Watcher", "Whisper" })
            {
                var prefab = kind == "Mockery" ? Resources.Load<GameObject>("SchoolI/Enemies/Mockery")
                    : AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + kind + ".prefab");
                target.transform.localPosition = Vector3.forward * (kind == "Whisper" ? 1.53f : 4.1f);
                object baseline = null;
                foreach (string id in new[] { "school1-chemistry", "school1-computer-lab" })
                {
                    var root = new GameObject(id);
                    root.transform.SetParent(area.transform, false);
                    root.SetActive(false);
                    var room = root.AddComponent(roomType);
                    var roster = Array.CreateInstance(GameType("Enemies.Stage02Enemy"), 0);
                    Call(room, "ConfigureFloorRoom", id, new Vector2(16, 12), null, roster, null, pool, 0);
                    Call(room, "ConfigureReadingRoomEnemyLight", id);
                    root.SetActive(true);
                    var actor = Object.Instantiate(prefab, root.transform);
                    actor.transform.localPosition = Vector3.up * .03f;
                    var enemy = actor.GetComponent(GameType("Enemies.Stage02Enemy"));
                    Call(enemy, "SetProjectilePool", pool);
                    Physics.SyncTransforms();
                    Call(room, "ActivateRoomEnemy", enemy, target.transform);
                    if (baseline == null)
                    {
                        baseline = Field<object>(enemy, "profile");
                        Assert.That(Property(enemy, "SolidStrikes"), Is.False);
                        Object.Destroy(root);
                        yield return null;
                        continue;
                    }
                    Assert.That(Field<object>(enemy, "profile"), Is.EqualTo(baseline), kind);
                    Assert.That(Property(enemy, "SolidStrikes"), Is.True, kind);
                    var cue = actor.transform.Find("Attack cue").GetComponent<MeshRenderer>();
                    yield return WaitFor(() =>
                    {
                        Assert.That(cue.enabled, Is.False, kind);
                        var strike = actor.transform.Find("Physical strike");
                        return strike && strike.GetComponent<MeshRenderer>().enabled;
                    }, kind);
                    if (kind != "Whisper")
                    {
                        var shots = pool.GetComponentsInChildren(shotType)
                            .Where(s => (bool)Property(s, "IsHostileFlight")).ToArray();
                        Assert.That(shots, Is.Not.Empty);
                        foreach (var shot in shots)
                        {
                            Assert.That(Field<bool>(shot, "schoolPilotShot"), Is.True);
                            var model = shot.transform.Find("Mouthful");
                            Assert.That(model.GetComponent<Renderer>().enabled, Is.True);
                            Assert.That(shot.GetComponentsInChildren<Collider>(true), Is.Empty);
                            float radius = Field<float>(shot, "size");
                            Assert.That(radius, Is.EqualTo(kind == "Mockery" ? .17f : .18f).Within(.0001f));
                            Assert.That(Vector3.Distance(model.position, Field<Vector3>(shot, "castPosition")),
                                Is.LessThan(.0001f));
                            Assert.That(Vector3.Distance(model.lossyScale, Vector3.one * radius), Is.LessThan(.0001f));
                            var pose = new MaterialPropertyBlock();
                            model.GetComponent<Renderer>().GetPropertyBlock(pose);
                            Assert.That(pose.GetFloat("_SchoolShot"), Is.EqualTo(1f));
                            var mesh = model.GetComponent<MeshFilter>().sharedMesh;
                            Assert.That(mesh.name, Is.EqualTo(kind == "Mockery" ? "SchoolSmile" : "SchoolEye"));
                            Assert.That(mesh.bounds.size.y, Is.GreaterThan(.1f));
                        }
                    }
                    Call(pool, "Clear", true);
                    Object.Destroy(root);
                    yield return null;
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ChildhoodAttacksUseSolidMeshesWithoutFloorWarnings()
        {
            var (area, target, _, pool) = CreatureArena();
            Type enemyType = GameType("Enemies.Stage02Enemy");
            string[] minors = { "Mite", "Fly", "Dustling", "WindUp", "Tick", "Spitter", "Popper", "Splitter", "SplitterWhelp" };
            foreach (string name in Names.Concat(minors))
            {
                bool classic = Names.Contains(name);
                string path = classic ? "ChildhoodIClassic/" : "ChildhoodIMinor/Actors/";
                var actor = Object.Instantiate(Resources.Load<GameObject>(path + name), area.transform);
                actor.transform.localPosition = Vector3.up * .03f;
                target.transform.localPosition = Vector3.forward * (name switch
                {
                    "Watcher" or "Mockery" or "Spitter" => 4.1f,
                    "WindUp" or "Tick" or "Toy" => 2.45f,
                    "Dustling" => .69f,
                    "Mite" or "SplitterWhelp" or "Splitter" => .96f,
                    _ => 1.53f
                });
                var enemy = actor.GetComponent(enemyType);
                if (classic) Call(enemy, "EnableLegacyRefresh");
                Physics.SyncTransforms();
                Call(enemy, "EnableFirstFloorPressure");
                Call(enemy, "EnableFirstFloorBalance");
                Call(enemy, "SetProjectilePool", pool);
                Call(enemy, "ActivateInRoom", target.transform);
                var cue = actor.transform.Find(classic ? "Attack cue" : "Minor enemy - committed tell");
                Assert.That(cue.GetComponent<MeshRenderer>().enabled, Is.False, name);
                if (classic)
                {
                    if (name == "Tantrum")
                    {
                        var joints = actor.GetComponentsInChildren<Transform>().Select(bone => bone.name);
                        CollectionAssert.IsSubsetOf(new[] { "FistL", "FistR" }, joints);
                    }
                    var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
                    Assert.That(skin.shader.isSupported, Is.True, name);
                    Assert.That(ShaderUtil.ShaderHasError(skin.shader), Is.False, name);
                }
                Transform Strike() => actor.transform.Find("Physical strike");
                yield return WaitFor(() =>
                {
                    Assert.That(Phase(enemy), Is.Not.EqualTo("Telegraph"), name);
                    Assert.That(cue.GetComponent<MeshRenderer>().enabled, Is.False, name);
                    return Strike() && Strike().GetComponent<MeshRenderer>().enabled;
                }, name + " contact");
                yield return new WaitForSeconds(.075f);
                Assert.That(Strike().GetComponent<MeshRenderer>().enabled, Is.True, name + " follow-through");
                var mesh = Strike().GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.name, Is.EqualTo(name));
                Assert.That(mesh.bounds.size.y, Is.GreaterThan(.04f), name);
                Assert.That(Strike().GetComponent<Collider>(), Is.Null, name);
                Assert.That(Strike().GetComponent<MeshRenderer>().sharedMaterial.shader.isSupported, Is.True, name);
                Assert.That(cue.GetComponent<MeshRenderer>().enabled, Is.False, name);
                yield return WaitFor(() => !actor || !actor.activeSelf || !Strike().GetComponent<MeshRenderer>().enabled,
                    name + " completion");
                if (actor) Object.Destroy(actor);
                Call(pool, "Clear", true);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EachCreatureTelegraphsRecoversAndDisappearsAfterDeath()
        {
            var (area, target, targetHealth, pool) = CreatureArena();
            GameObject poolObject = pool.gameObject;
            var attackEffects = poolObject.transform.Find("Enemy attack effects").GetComponent<MeshRenderer>();
            Type enemyType = GameType("Enemies.Stage02Enemy");
            Type shotType = GameType("Combat.CombatProjectile");

            foreach (string name in Names)
            {
                bool shooter = name is "Watcher" or "Mockery";
                target.transform.localPosition = Vector3.forward * (shooter ? 4.1f : name == "Crawler" ? 1.67f : 1.81f);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
                Assert.That(asset, Is.Not.Null, name);
                GameObject actor = Object.Instantiate(asset, area.transform);
                actor.transform.localPosition = Vector3.up * .03f;
                var legacy = actor.GetComponentInChildren<Animation>(true);
                Assert.That(legacy, Is.Not.Null, name);
                foreach (string clip in new[] { "Spawn", "Idle", "Chase", "Reposition", "Telegraph", "Attack", "Recovery", "Hurt", "Death" })
                    Assert.That(legacy.GetClip(clip), Is.Not.Null, name + " " + clip);
                if (name == "Tantrum")
                    Assert.That(legacy.GetClip("Frenzy"), Is.Not.Null, name);
                Component enemy = actor.GetComponent(enemyType);
                Physics.SyncTransforms();
                float targetBefore = (float)Property(targetHealth, "Current");
                Call(enemy, "ConfigurePreview", target.transform, pool);
                Assert.That(Phase(enemy), Is.EqualTo("Spawn"), name);
                yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " warning");
                Assert.That(actor.transform.Find("Attack cue").GetComponent<MeshRenderer>().enabled, Is.True, name);
                float warningBegan = Time.time;
                Vector3 warningStart = actor.transform.position;
                Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.Zero, name);
                Vector3 firstAim = Vector3.zero;
                if (name is "Toy" or "Watcher")
                {
                    yield return WaitFor(() => Field<bool>(enemy, "aimLocked"), name + " commitment");
                    firstAim = Field<Vector3>(enemy, "lockedAim");
                    float tangent = Mathf.Abs(Vector3.Dot(actor.transform.position - warningStart,
                        Vector3.Cross(Vector3.up, firstAim)));
                    Assert.That(tangent, Is.GreaterThan(name == "Toy" ? .26f : .16f), name + " windup sidestep");
                    if (name == "Watcher")
                    {
                        target.transform.position += Vector3.right * 1.3f;
                        yield return new WaitForSeconds(.14f);
                        Assert.That(Phase(enemy), Is.EqualTo("Telegraph"));
                        Assert.That(Vector3.Angle(firstAim, Field<Vector3>(enemy, "lockedAim")), Is.LessThan(.05f));
                    }
                }
                yield return WaitFor(() => Phase(enemy) == "Attack", name + " attack");
                Assert.That(Time.time - warningBegan, Is.GreaterThan(.54f), name);
                if (shooter)
                    Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.EqualTo(name == "Watcher" ? 1 : 5), name);
                yield return WaitFor(() => Phase(enemy) == "Recovery", name + " recovery");
                if (!shooter)
                    Assert.That((float)Property(targetHealth, "Current"), Is.EqualTo(targetBefore - 1f), name + " melee damage");
                if (name == "Toy")
                    yield return WaitFor(() => attackEffects.enabled, name + " landing burst");

                if (name == "Watcher")
                {
                    Vector3 releasePoint = actor.transform.position;
                    yield return WaitFor(() => Phase(enemy) == "Reposition", name + " retreat");
                    yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " re-aim");
                    Assert.That(Vector3.Distance(releasePoint, actor.transform.position), Is.GreaterThan(.85f));
                    Vector3 secondPosition = actor.transform.position +
                        Quaternion.AngleAxis(34f, Vector3.up) * firstAim * 4.4f;
                    secondPosition.y = target.transform.position.y;
                    target.transform.position = secondPosition;
                    yield return WaitFor(() => Field<bool>(enemy, "aimLocked"), name + " second commitment");
                    Assert.That(Vector3.Angle(firstAim, Field<Vector3>(enemy, "lockedAim")), Is.GreaterThan(16f));
                }
                else if (name == "Mockery")
                {
                    Call(pool, "Clear", true);
                    yield return WaitFor(() => Phase(enemy) == "Telegraph", name + " warning for staggered volley");
                    yield return WaitFor(() => Phase(enemy) == "Attack", name + " second attack");
                    float firstBeat = Time.time;
                    Assert.That(poolObject.GetComponentsInChildren(shotType).Length, Is.EqualTo(3));
                    yield return WaitFor(() => poolObject.GetComponentsInChildren(shotType).Length == 5,
                        name + " followup volley");
                    Assert.That(Time.time - firstBeat, Is.InRange(.20f, .43f));
                }

                Component health = (Component)Property(enemy, "EnemyHealth");
                if (name == "Tantrum")
                {
                    Call(health, "ApplyDamage", 8f, Vector3.zero, target);
                    yield return WaitFor(() => Phase(enemy) == "Frenzy", name + " phase change");
                    Assert.That(Phase(enemy), Is.EqualTo("Frenzy"));
                    yield return new WaitForSeconds(.10f);
                }
                Call(health, "ApplyDamage", 1000f, Vector3.forward, target);
                Assert.That(Phase(enemy), Is.EqualTo("Death"), name);
                Assert.That(actor.activeSelf, Is.True, name + " death animation");
                Assert.That(actor.GetComponent<CharacterController>().enabled, Is.False, name);
                yield return WaitFor(() => !actor.activeSelf, name + " disappearance");
                Call(pool, "Clear", true);
                Object.Destroy(actor);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FirstFloorWatcherShootsOnTheMoveWithoutAiming()
            => CheckFirstFloorWatcher(true);

        [UnityTest]
        public IEnumerator OlderFirstFloorWatcherRetainsTheMovingShotWithoutATell()
            => CheckFirstFloorWatcher(false);

        private IEnumerator CheckFirstFloorWatcher(bool refreshed)
        {
            var area = new GameObject("First floor pressure test");
            fixtures.Add(area);
            area.transform.position = new Vector3(425f, 0f, 425f);
            var ground = new GameObject("Ground", typeof(BoxCollider));
            ground.transform.SetParent(area.transform, false);
            ground.transform.localPosition = Vector3.down * .3f;
            ground.GetComponent<BoxCollider>().size = new Vector3(25f, .6f, 25f);
            var pool = area.AddComponent(GameType("Combat.ProjectilePool"));
            var target = new GameObject("Target", typeof(CharacterController));
            target.transform.SetParent(area.transform, false);
            target.transform.localPosition = Vector3.forward * 4.5f;
            var health = target.AddComponent(GameType("Combat.Health"));
            Call(health, "Configure", 100f, 0f);
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Watcher.prefab");
            var actor = Object.Instantiate(template, area.transform);
            actor.transform.localPosition = Vector3.up * .03f;
            var enemy = actor.GetComponentInChildren(GameType("Enemies.Stage02Enemy"), true);
            Assert.That(enemy, Is.Not.Null, "The Watcher prefab must contain its gameplay actor.");
            Assert.That(Property(enemy, "UsesFirstFloorPressure"), Is.False, "Default preview and tutorial keep their original pace.");
            Call(enemy, "EnableFirstFloorPressure");
            if (refreshed)
                Call(enemy, "EnableLegacyRefresh");
            Physics.SyncTransforms();
            Call(enemy, "SetProjectilePool", pool);
            Call(enemy, "ActivateInRoom", target.transform);
            float timeout = Time.realtimeSinceStartup + 6f;
            while (Phase(enemy) != "Attack")
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(timeout), "Watcher did not fire.");
                Assert.That(Phase(enemy), Is.Not.EqualTo("Telegraph"));
                yield return null;
            }
            var shot = area.GetComponentsInChildren(GameType("Combat.CombatProjectile"))
                .Single(c => (bool)Property(c, "IsHostileFlight"));
            Vector3 atRelease = enemy.transform.position;
            Vector3 direction = Field<Vector3>(shot, "forward");
            target.transform.localPosition += Vector3.right * 2f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.24f);
            Assert.That(Vector3.Distance(atRelease, enemy.transform.position), Is.GreaterThan(.03f));
            Assert.That(Property(shot, "IsHostileFlight"), Is.True);
            Assert.That(Vector3.Angle(direction, Field<Vector3>(shot, "forward")), Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator AttackEffectPoolKeepsOtherOwnersAndRespectsReducedEffects()
        {
            var flash = GameType("AccessibilitySettings").GetProperty("FlashIntensity");
            var density = GameType("AccessibilitySettings").GetProperty("EffectsIntensity");
            float priorFlash = (float)flash.GetValue(null);
            float priorDensity = (float)density.GetValue(null);
            var area = new GameObject("Attack effects test");
            fixtures.Add(area);
            var pool = area.AddComponent(GameType("Combat.ProjectilePool"));
            var renderer = area.transform.Find("Enemy attack effects").GetComponent<MeshRenderer>();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var effects = renderer.GetComponent(GameType("Combat.EnemyAttackEffects"));
            var play = effects.GetType().GetMethod("Play", BindingFlags.Instance | BindingFlags.NonPublic);
            object slam = Enum.Parse(GameType("Combat.EnemyAttackFx"), "BossSlam");
            var first = new GameObject("First attack owner");
            first.transform.SetParent(area.transform, false);
            var second = new GameObject("Second attack owner");
            second.transform.SetParent(area.transform, false);
            try
            {
                flash.SetValue(null, 1f);
                density.SetValue(null, 1f);
                play.Invoke(effects, new object[] { slam, first, Vector3.zero, Vector3.forward, 1f });
                yield return WaitFor(() => renderer.enabled, "First impact mesh");
                int fullVertices = mesh.vertexCount;
                float fullInk = mesh.colors.Max(color => color.a);

                flash.SetValue(null, 0f);
                density.SetValue(null, 0f);
                play.Invoke(effects, new object[] { slam, second, Vector3.right * 5f, Vector3.forward, 1f });
                Call(pool, "ClearHostile", first);
                yield return WaitFor(() => renderer.enabled, "Other source survives the clear");
                Assert.That(mesh.bounds.min.x, Is.GreaterThan(3f));
                Assert.That(mesh.vertexCount, Is.LessThan(fullVertices));
                Assert.That(mesh.colors.Max(color => color.a), Is.LessThan(fullInk * .83f));

                Call(pool, "Clear", true);
                Assert.That(renderer.enabled, Is.False, "Leaving the room clears the visual tails immediately.");
            }
            finally
            {
                flash.SetValue(null, priorFlash);
                density.SetValue(null, priorDensity);
            }
        }

        [UnityTest]
        public IEnumerator LiveHostileCueKeepsCoreAndCanGainAContrastOutlineWhilePaused()
        {
            Type settings = GameType("AccessibilitySettings");
            var contrast = settings.GetProperty("ProjectileContrast");
            var density = settings.GetProperty("EffectsIntensity");
            var flash = settings.GetProperty("FlashIntensity");
            var palette = settings.GetProperty("ColorMode");
            object priorPalette = palette.GetValue(null);
            float priorDensity = (float)density.GetValue(null), priorFlash = (float)flash.GetValue(null),
                priorContrast = (float)contrast.GetValue(null), priorTimeScale = Time.timeScale;
            var area = new GameObject("Minimum effects projectile");
            fixtures.Add(area);
            area.transform.position = new Vector3(550f, 0f, 550f);
            var pool = area.AddComponent(GameType("Combat.ProjectilePool"));
            try
            {
                Time.timeScale = 0f;
                density.SetValue(null, 0f);
                flash.SetValue(null, 0f);
                contrast.SetValue(null, 0f);
                palette.SetValue(null, Enum.Parse(palette.PropertyType, "Standard"));
                var style = Enum.Parse(GameType("Combat.HostileShot"), "Broadcast");
                Call(pool, "SpawnEnemy", area.transform.position, Vector3.forward, area, 2f, 6f, 9f, 2f, style, .18f, 0f);
                var shot = area.GetComponentsInChildren(GameType("Combat.CombatProjectile")).Single();
                var mesh = shot.GetComponent<MeshFilter>().sharedMesh;
                int bareVertices = mesh.vertexCount;
                Assert.That(bareVertices, Is.Positive, "A loaded shot remains visible with decoration and flashes off.");
                Assert.That(mesh.colors.Max(c => c.a), Is.GreaterThan(.5f));
                var before = shot.transform.position;

                contrast.SetValue(null, 1f);
                palette.SetValue(null, Enum.Parse(palette.PropertyType, "Tritanopia"));
                yield return null;
                yield return null;
                Assert.That(mesh.vertexCount, Is.GreaterThan(bareVertices));
                Assert.That(shot.transform.position, Is.EqualTo(before), "Only presentation may change while paused.");
                Assert.That(Field<float>(shot, "power"), Is.EqualTo(2f));
                Assert.That(Field<float>(shot, "size"), Is.EqualTo(.18f));
            }
            finally
            {
                Time.timeScale = priorTimeScale;
                density.SetValue(null, priorDensity);
                flash.SetValue(null, priorFlash);
                contrast.SetValue(null, priorContrast);
                palette.SetValue(null, priorPalette);
            }
        }

        [Test]
        public void CrawlerLeadIsBoundedAndFrenziedTantrumAlternatesPace()
        {
            Type enemy = GameType("Enemies.Stage02Enemy");
            Type tactics = GameType("Enemies.EnemyTactics");
            Type kind = enemy.GetNestedType("Archetype");
            object crawler = System.Enum.Parse(kind, "Crawler");
            object tantrum = System.Enum.Parse(kind, "Tantrum");
            var aim = tactics.GetMethod("Aim", BindingFlags.Static | BindingFlags.NonPublic);
            Vector3 direct = (Vector3)aim.Invoke(null, new[] { crawler, Vector3.forward * 2f, Vector3.zero, Vector3.forward });
            Vector3 lead = (Vector3)aim.Invoke(null, new[] { crawler, Vector3.forward * 2f, Vector3.right * 4f, Vector3.forward });
            Assert.That(direct, Is.EqualTo(Vector3.forward));
            Assert.That(Vector3.Angle(direct, lead), Is.InRange(12f, 20f));
            Assert.That(lead.x, Is.Positive);

            var pace = tactics.GetMethod("Pace", BindingFlags.Static | BindingFlags.NonPublic);
            float slow = (float)pace.Invoke(null, new[] { tantrum, 0f, false, true });
            float leap = (float)pace.Invoke(null, new[] { tantrum, .19f, false, true });
            Assert.That(slow, Is.LessThan(.5f));
            Assert.That(leap, Is.GreaterThan(1.3f));
            Assert.That(pace.Invoke(null, new[] { tantrum, .19f, false, false }), Is.EqualTo(1f));
        }

        private static IEnumerator WaitFor(Func<bool> ready, string step)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(ready(), Is.True, step);
        }

        private static string Phase(Component actor) => Property(actor, "CurrentState").ToString();
        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Property(Component target, string name) => target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);
        private static T Field<T>(Component target, string name) =>
            (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static object Call(Component target, string name, params object[] args) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
    }
}
#endif
