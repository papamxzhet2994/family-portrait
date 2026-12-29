#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIEnemyPlayModeTests
    {
        private static readonly string[] Names = { "Puppet", "Hollow", "Twins", "Grudge", "Reflection", "BrokenDoll" };
        private const string RosterPath = "ChildhoodII/ChildhoodIIEnemies";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Vector3 ArenaOrigin = new(420f, 0f, 420f);

        private GameObject arena, target;
        private Component targetHealth, pool;
        private float originalTimeScale, originalCaptureDelta;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            originalCaptureDelta = Time.captureDeltaTime;
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator RemoveFixture()
        {
            if (arena != null)
                Object.Destroy(arena);
            Time.timeScale = originalTimeScale;
            Time.captureDeltaTime = originalCaptureDelta;
            yield return null;
        }

        [Test]
        public void ActiveRosterContainsSixDistinctAuthoredEnemies()
        {
            var roster = Roster();
            CollectionAssert.AreEquivalent(Names, roster.Select(Kind).ToArray());
            Assert.That(roster.Select(enemy => enemy.gameObject).Distinct().Count(), Is.EqualTo(Names.Length));
            Assert.That(roster.Select(enemy => Prop<string>(enemy, "BaseBestiaryId")).Distinct().Count(), Is.EqualTo(Names.Length));
            foreach (var enemy in roster)
            {
                string kind = Kind(enemy);
                Assert.That(Prop<string>(enemy, "BaseBestiaryId"), Is.Not.Empty, kind);
                Assert.That(enemy.GetComponent<CharacterController>(), Is.Not.Null, kind);
                Assert.That(enemy.GetComponentsInChildren<Renderer>(true).Any(r =>
                    r.sharedMaterials.Any(material => material != null && material.shader != null &&
                        material.shader.name != "Hidden/InternalErrorShader")), Is.True, kind + " authored visual");
                Assert.That(enemy.GetComponentInChildren<Animation>(true) != null ||
                    enemy.GetComponentInChildren<Animator>(true) != null, Is.True, kind + " authored animation");
            }
        }

        [UnityTest]
        public IEnumerator SecondFloorOpeningEnemyFlanksInsteadOfAttackingInsideTheThreshold()
        {
            Time.captureDeltaTime = 1f / 60f;
            CreateArena();
            PlaceTarget(Vector3.forward * 2.6f);
            var actor = CreateEnemy("Puppet", Vector3.up * .03f);
            Vector3 start = actor.transform.position;
            float health = Prop<float>(targetHealth, "Current");
            Call(actor, "StageEntryApproach", target.transform.position, 0);
            Physics.SyncTransforms();
            Call(actor, "ConfigurePreview", target.transform, pool);
            float limit = Time.time + 1.08f;
            while (Time.time < limit)
            {
                Assert.That(Phase(actor), Is.Not.EqualTo("Telegraph").And.Not.EqualTo("Attack"));
                Assert.That(Prop<float>(targetHealth, "Current"), Is.EqualTo(health));
                yield return null;
            }
            Assert.That(Mathf.Abs(actor.transform.position.x - start.x), Is.GreaterThan(.16f));
            Assert.That(Vector3.Distance(actor.transform.position, target.transform.position), Is.GreaterThan(2.42f));
            yield return Until(() => Phase(actor) is "Telegraph" or "Attack" or "Recovery", "normal attack after entry");
        }

        [UnityTest]
        public IEnumerator EachArchetypeUsesItsNewAttackRhythmAndCompletesItsDeath()
        {
            // Avoid sub-millisecond batch frames below the controller's minimum step.
            Time.captureDeltaTime = 1f / 60f;
            CreateArena();
            foreach (string kind in Names)
            {
                // Starting near a playable reach ensures both close and ranged roles can commit on a clear floor.
                PlaceTarget(Vector3.forward * (kind is "Hollow" or "Reflection" ? 4.0f : 2.0f));
                Component enemy = CreateEnemy(kind, Vector3.up * .03f);
                GameObject actor = enemy.gameObject;
                Component health = EnemyHealth(enemy);
                float initial = Prop<float>(targetHealth, "Current");
                Physics.SyncTransforms();
                Call(enemy, "SetProjectilePool", pool);
                Call(enemy, "ActivateInRoom", target.transform);
                Assert.That(Phase(enemy), Is.EqualTo("Spawn"), kind);
                float testStart = Time.realtimeSinceStartup;
                while (Phase(enemy) != "Attack")
                {
                    Assert.That(Phase(enemy), Is.Not.EqualTo("Telegraph"), kind);
                    Assert.That(VisibleCue(enemy), Is.False, kind);
                    Assert.That(Prop<float>(targetHealth, "Current"), Is.EqualTo(initial), kind);
                    Assert.That(Time.realtimeSinceStartup - testStart, Is.LessThan(6f), kind + " did not attack");
                    yield return null;
                }
                if (kind is "Hollow" or "Reflection")
                {
                    var origin = actor.transform.position;
                    yield return Until(() => OwnedShots(actor) > 0, kind + " quick projectile release");
                    for (int frame = 0; frame < 5 && Phase(enemy) == "Attack" &&
                        Vector3.Distance(origin, actor.transform.position) <= .015f; frame++)
                        yield return null;
                    Assert.That(Vector3.Distance(origin, actor.transform.position), Is.GreaterThan(.015f),
                        kind + " keeps moving while firing");
                }
                string fx = kind switch
                {
                    "Puppet" => "IIPuppetCut", "Hollow" => "IIHollowPulse", "Twins" => "IITwinStriker",
                    "Grudge" => "IIGrudgeWake", "Reflection" => "IIReflectionBreak", _ => "IIDollSpring"
                };
                yield return Until(() => HasOwnedBurst(actor, fx), kind + " triggers its actual volumetric effect");
                yield return Until(() => Phase(enemy) == "Recovery", kind + " attack recovers");
                Assert.That(Call(health, "ApplyDamage", 10000f, Vector3.zero, target), Is.True, kind);
                Assert.That(Phase(enemy), Is.EqualTo("Death"), kind);
                Assert.That(actor.GetComponent<CharacterController>().enabled, Is.False, kind);
                yield return Until(() => !actor.activeSelf, kind + " death finishes");
                Call(pool, "Clear", true);
                Object.Destroy(actor);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ViewfinderLensRecoilsAndSettlesDuringMovingShots()
        {
            Time.captureDeltaTime = 1f / 60f;
            CreateArena();
            PlaceTarget(Vector3.forward * 4.5f);
            var obj = Object.Instantiate(Resources.Load<GameObject>("ChildhoodIIMinors/Actors/Viewfinder"),
                arena.transform);
            obj.transform.localPosition = Vector3.up * .03f;
            var actor = obj.GetComponent(GameType("Enemies.Stage02Enemy"));
            Call(actor, "SetProjectilePool", pool);
            Call(actor, "ActivateInRoom", target.transform);
            var lens = obj.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.sharedMesh.name == "Optics");
            int Channel(string name) => Enumerable.Range(0, lens.sharedMesh.blendShapeCount)
                .Single(c => lens.sharedMesh.GetBlendShapeName(c).Split('.').Last() == name);
            int focus = Channel("Focus"), recoil = Channel("Recoil");
            yield return Until(() =>
            {
                Assert.That(Phase(actor), Is.Not.EqualTo("Telegraph"));
                return Phase(actor) == "Attack";
            }, "Lens fires");
            Assert.That(OwnedShots(obj), Is.Positive);
            Assert.That(lens.GetBlendShapeWeight(recoil), Is.LessThan(10f));
            var origin = obj.transform.position;
            yield return Until(() => lens.GetBlendShapeWeight(recoil) > 85f, "Lens retracts after firing");
            yield return Until(() => lens.GetBlendShapeWeight(focus) > 20f, "Lens rebounds during recovery");
            Assert.That(lens.GetBlendShapeWeight(recoil), Is.LessThan(1f));
            Assert.That(Vector3.Distance(origin, obj.transform.position), Is.GreaterThan(.1f));
        }

        [UnityTest]
        public IEnumerator PullCordBoostsAChasingAllyWithoutStoppingToAim()
        {
            Time.captureDeltaTime = 1f / 60f;
            CreateArena();
            PlaceTarget(Vector3.forward * 3.65f);
            var type = GameType("Enemies.Stage02Enemy");
            Component Minor(string name, float x)
            {
                var obj = Object.Instantiate(Resources.Load<GameObject>("ChildhoodIIMinors/Actors/" + name),
                    arena.transform);
                obj.transform.localPosition = new Vector3(x, .03f, 0f);
                return obj.GetComponent(type);
            }
            var ally = Minor("ButtonEye", -.58f);
            var support = Minor("PullCord", .58f);
            var pack = Array.CreateInstance(type, 2);
            pack.SetValue(ally, 0);
            pack.SetValue(support, 1);
            Physics.SyncTransforms();
            Call(support, "SetCrowdContext", pack, 1, 21, null, null);
            Call(ally, "ActivateInRoom", target.transform);
            Call(support, "ActivateInRoom", target.transform);
            yield return Until(() =>
            {
                Assert.That(Phase(support), Is.Not.EqualTo("Telegraph"));
                return Phase(support) == "Attack";
            }, "PullCord uses its support action");
            Assert.That(type.GetField("pullTarget", Members).GetValue(support), Is.SameAs(ally));
            Assert.That((float)type.GetField("cordBoostUntil", Members).GetValue(ally), Is.GreaterThan(Time.time));
        }

        [UnityTest]
        public IEnumerator FloorTwoAllowsMixedPressureWithoutAnAttackOnTheSameBeat()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 3f);
            var room = ActiveFixtureRoom();
            var front = CreateEnemy("Puppet", Vector3.zero);
            var secondFront = CreateEnemy("Grudge", Vector3.left * 2f);
            var shooter = CreateEnemy("Hollow", Vector3.right * 2f);
            var secondShooter = CreateEnemy("Reflection", Vector3.right * 3f);
            var state = front.GetType().GetNestedType("State", Members);
            object attack = Enum.Parse(state, "Attack");

            Assert.That(Call(room, "TryCommitAttack", front), Is.True);
            Call(front, "ChangeState", attack, 1f);
            Assert.That(Call(room, "TryCommitAttack", shooter), Is.False, "No simultaneous starts.");
            yield return new WaitForSeconds(.21f);
            Assert.That(Call(room, "TryCommitAttack", secondFront), Is.False, "Only one committed melee enemy.");
            Assert.That(Call(room, "TryCommitAttack", shooter), Is.True, "A volley can overlap a melee attack.");
            Call(shooter, "ChangeState", attack, 1f);
            yield return new WaitForSeconds(.21f);
            Assert.That(Call(room, "TryCommitAttack", secondShooter), Is.False, "Only one active volley.");
            Call(front, "ChangeState", Enum.Parse(state, "Recovery"), .5f);
            yield return new WaitForSeconds(.30f);
            Assert.That(Call(room, "TryCommitAttack", secondFront), Is.True,
                "A free melee lane must not start a new cooldown when someone finally requests it.");
        }

        [UnityTest]
        public IEnumerator SecondMeleeChoosesADifferentApproachWithoutGivingUpPursuit()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 6f);
            var first = CreateEnemy("Grudge", Vector3.left * .35f);
            var second = CreateEnemy("Puppet", Vector3.right * .35f);
            var shooter = CreateEnemy("Hollow", Vector3.right * 4f);
            var peers = Array.CreateInstance(first.GetType(), 3);
            peers.SetValue(first, 0);
            peers.SetValue(shooter, 1);
            peers.SetValue(second, 2);
            Physics.SyncTransforms();
            Call(first, "ConfigurePreview", target.transform, pool);
            Call(second, "ConfigurePreview", target.transform, pool);
            Call(first, "ConfigureSecondFloorGroup", peers, 0);
            Call(second, "ConfigureSecondFloorGroup", peers, 2);

            Vector3 toward = (target.transform.position - second.transform.position).normalized;
            var flank = (Vector3)Call(second, "SecondIntent", toward, 6f);
            Vector3 lateral = Vector3.Cross(Vector3.up, toward);
            Assert.That(Vector3.Dot(flank, lateral), Is.GreaterThan(.35f), "Step away from the adjacent ally.");
            Assert.That(Vector3.Dot(flank, toward), Is.GreaterThan(.6f), "Do not orbit without closing distance.");
            Assert.That((Vector3)Call(first, "SecondIntent", Vector3.forward, 6f), Is.EqualTo(Vector3.forward));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BacklineRetreatsInTheOpenButKeepsItsAttackWhenCornered()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 1.8f);
            var shooter = CreateEnemy("Hollow", Vector3.zero);
            Call(shooter, "ConfigurePreview", target.transform, pool);
            Physics.SyncTransforms();

            object[] peel = { Vector3.forward, 1.8f, Vector3.zero };
            Assert.That(shooter.GetType().GetMethod("TryBacklinePeel", Members).Invoke(shooter, peel), Is.True);
            Assert.That(Vector3.Dot((Vector3)peel[2], Vector3.back), Is.GreaterThan(.7f));

            var wall = new GameObject("Solid retreat test");
            wall.layer = LayerMask.NameToLayer("EnvironmentSolid");
            wall.transform.SetParent(arena.transform, false);
            wall.transform.localPosition = new Vector3(0f, .8f, -.66f);
            wall.AddComponent<BoxCollider>().size = new Vector3(4f, 1.6f, .16f);
            Physics.SyncTransforms();
            Assert.That(shooter.GetType().GetMethod("TryBacklinePeel", Members).Invoke(shooter, peel), Is.False);
            shooter.GetType().GetField("attackDelay", Members).SetValue(shooter, 0f);
            Call(shooter, "ChangeState", Enum.Parse(shooter.GetType().GetNestedType("State", Members), "Chase"), 0f);
            Call(shooter, "UpdateSecondFloorCombat", .02f, Vector3.forward, 1.8f);
            Assert.That(Phase(shooter), Is.EqualTo("Attack"), "A blocked retreat must not stall a shooter.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ABlockedSightlineUsesAnOpenSideInsteadOfChargingTheFurniture()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 5.2f);
            var shooter = CreateEnemy("Hollow", Vector3.zero);
            Call(shooter, "ConfigurePreview", target.transform, pool);

            var cabinet = new GameObject("Solid furniture");
            cabinet.layer = LayerMask.NameToLayer("EnvironmentSolid");
            cabinet.transform.SetParent(arena.transform, false);
            cabinet.transform.localPosition = new Vector3(0f, .8f, 2.15f);
            cabinet.AddComponent<BoxCollider>().size = new Vector3(1f, 1.6f, .6f);
            Physics.SyncTransforms();

            Vector3 step = (Vector3)Call(shooter, "BacklineWithCover", Vector3.forward, 5.2f, Vector3.forward);
            Assert.That(Mathf.Abs(step.x), Is.GreaterThan(.85f));
            Assert.That(step.z, Is.InRange(.1f, .4f));
            yield return null;
        }

        [Test]
        public void DollLeadsSidewaysWithoutExtendingItsLeapOrRetargetingTheWarning()
        {
            var enemy = GameType("Enemies.Stage02Enemy");
            var cut = enemy.GetMethod("DollCutoffDirection", Members);
            Vector3 Pick(Vector3 motion, float range) =>
                (Vector3)cut.Invoke(null, new object[] { Vector3.forward, motion, range });

            Assert.That(Pick(Vector3.forward * 4f, 3f), Is.EqualTo(Vector3.forward));
            Assert.That(Pick(Vector3.right * 4f, 1.6f), Is.EqualTo(Vector3.forward));
            Vector3 right = Pick(Vector3.right * 4f, 3f);
            Vector3 left = Pick(Vector3.left * 4f, 3f);
            Assert.That(right.x, Is.GreaterThan(.25f));
            Assert.That(left.x, Is.EqualTo(-right.x).Within(.0001f));
            Assert.That(right.magnitude * 3f, Is.EqualTo(3f).Within(.0001f));
            var matches = enemy.GetMethod("MatchesDollLanding", Members);
            Assert.That(matches.Invoke(null, new object[] { Vector3.forward * 3f, Vector3.forward * 2.85f }), Is.True);
            Assert.That(matches.Invoke(null, new object[] { Vector3.forward * 3f, Vector3.forward * 1.5f }), Is.False);
        }

        [UnityTest]
        public IEnumerator TwinsStayLinkedAndGrudgeOnlyEscalatesWhenActuallyHit()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 3f);
            var first = CreateEnemy("Twins", Vector3.left * .9f);
            var second = CreateEnemy("Twins", Vector3.right * .9f);
            var grudge = CreateEnemy("Grudge", Vector3.left * 10f);
            Call(first, "LinkTwin", second, false);
            Call(second, "LinkTwin", first, true);
            foreach (var actor in new[] { first, second, grudge })
                Call(actor, "ConfigurePreview", target.transform, pool);
            Assert.That(Prop<bool>(second, "TwinEnraged"), Is.False);
            float initial = Prop<float>(grudge, "Aggression");
            Assert.That(Call(EnemyHealth(grudge), "ApplyDamage", 0f, Vector3.zero, target), Is.False);
            Assert.That(Prop<float>(grudge, "Aggression"), Is.EqualTo(initial));
            Assert.That(Call(EnemyHealth(grudge), "ApplyDamage", 2f, Vector3.zero, target), Is.True);
            Assert.That(Prop<float>(grudge, "Aggression"), Is.GreaterThan(initial).And.LessThanOrEqualTo(1f));
            Assert.That(Prop<bool>(grudge, "IsDefeated"), Is.False);
            Assert.That(Call(EnemyHealth(first), "ApplyDamage", 10000f, Vector3.zero, target), Is.True);
            yield return Until(() => Prop<bool>(second, "TwinEnraged"), "survivor notices genuine twin death");
            Assert.That(Prop<bool>(second, "IsDefeated"), Is.False, "Pair shares state, not the same health pool.");
        }

        [UnityTest]
        public IEnumerator ScissorsResolveOnTwoSeparateBeatsAndSpendOnlyOneHit()
        {
            Time.captureDeltaTime = 1f/60f;
            CreateArena();
            PlaceTarget(Vector3.forward*1.35f);
            var puppet = CreateEnemy("Puppet",Vector3.up*.03f);
            var type = puppet.GetType();
            type.GetField("attackCount",Members).SetValue(puppet,1);
            bool Flag(string key) => (bool)type.GetField(key,Members).GetValue(puppet);
            Call(puppet,"SetProjectilePool",pool);
            Physics.SyncTransforms();
            float initial = Prop<float>(targetHealth,"Current");
            Call(puppet,"ActivateInRoom",target.transform);
            yield return Until(()=> Flag("secondResolved"),"first blade");
            Assert.That(Flag("secondEchoSpent"),Is.False);
            float first = Time.time;
            float after = Prop<float>(targetHealth,"Current");
            Assert.That(after,Is.LessThan(initial));
            yield return Until(()=>Flag("secondEchoSpent"),"return blade");
            Assert.That(Time.time-first,Is.GreaterThan(.1f));
            Assert.That(Prop<float>(targetHealth,"Current"),Is.EqualTo(after));
        }

        [UnityTest]
        public IEnumerator RepeatedShotHasASecondReleaseAndKeepsTheOriginalAxis()
        {
            Time.captureDeltaTime = 1f/60f;
            CreateArena();
            PlaceTarget(Vector3.forward*4f);
            var mirror = CreateEnemy("Reflection",Vector3.up*.03f);
            var type = mirror.GetType();
            type.GetField("rememberedShot",Members).SetValue(mirror,Vector3.right);
            type.GetField("observedAt",Members).SetValue(mirror,Time.time);
            type.GetField("attackCount",Members).SetValue(mirror,1);
            Call(mirror,"SetProjectilePool",pool);
            Physics.SyncTransforms();
            Call(mirror,"ActivateInRoom",target.transform);
            yield return Until(()=>OwnedShots(mirror.gameObject)==1,"first return shot");
            float first = Time.time;
            PlaceTarget(Vector3.left*3f);
            yield return Until(()=>OwnedShots(mirror.gameObject)==2,"second return shot");
            Assert.That(Time.time-first,Is.GreaterThan(.3f));
            Assert.That((Vector3)type.GetField("lockedAim",Members).GetValue(mirror),Is.EqualTo(Vector3.right));
        }

        [UnityTest]
        public IEnumerator CommittingPuppetDoesNotCrossAFurnitureColliderOrHurtThroughIt()
        {
            CreateArena();
            PlaceTarget(Vector3.forward * 2.3f);
            var puppet = CreateEnemy("Puppet", Vector3.up * .03f);
            float initial = Prop<float>(targetHealth, "Current");
            Physics.SyncTransforms();
            Call(puppet, "SetProjectilePool", pool);
            Call(puppet, "ActivateInRoom", target.transform);
            yield return Until(() => Phase(puppet) == "Attack", "Puppet commits in a clear lane");
            var capsule = puppet.GetComponent<CharacterController>();
            float enemyEdge = capsule.bounds.max.z;
            float targetEdge = target.GetComponent<CharacterController>().bounds.min.z;
            Assert.That(targetEdge - enemyEdge, Is.GreaterThan(.16f), "Puppet must start outside the target capsule.");
            float center = (targetEdge + enemyEdge) * .5f - ArenaOrigin.z;
            var cover = Box("Solid dresser in lunge path", new Vector3(0f, .9f, center), new Vector3(8f, 1.8f, .14f));
            Physics.SyncTransforms();
            float deadline = Time.realtimeSinceStartup + 4f;
            while (Phase(puppet) is "Telegraph" or "Attack")
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "A blocked telegraph or attack must resolve.");
                Assert.That(capsule.bounds.max.z, Is.LessThanOrEqualTo(cover.GetComponent<BoxCollider>().bounds.min.z + .08f),
                    "A charging enemy must not cross solid furniture.");
                Assert.That(Prop<float>(targetHealth, "Current"), Is.EqualTo(initial), "Attack passed through blocking furniture.");
                yield return null;
            }
            Assert.That(Prop<float>(targetHealth, "Current"), Is.EqualTo(initial));
        }

        [UnityTest]
        public IEnumerator FurnitureStopsScreamAndDoesNotBlockResonanceWhenRemoved()
        {
            CreateArena();
            PlaceTarget(Vector3.zero);
            var first = CreateEnemy("Hollow", Vector3.forward * 3.2f);
            var nearby = CreateEnemy("Grudge", new Vector3(1.05f, 0f, 3.28f));
            var cover = Box("Solid dresser", new Vector3(0f, .8f, 1.65f), new Vector3(2.5f, 1.6f, .42f));
            Physics.SyncTransforms();
            float firstBefore = Prop<float>(EnemyHealth(first), "Current");
            float nearbyBefore = Prop<float>(EnemyHealth(nearby), "Current");
            FireResonantScream();
            yield return new WaitForSeconds(.65f);
            Assert.That(Prop<float>(EnemyHealth(first), "Current"), Is.EqualTo(firstBefore), "Scream cannot travel through furniture.");
            Assert.That(Prop<float>(EnemyHealth(nearby), "Current"), Is.EqualTo(nearbyBefore), "No damage or resonance through cover.");
            cover.SetActive(false);
            Physics.SyncTransforms();
            FireResonantScream();
            yield return Until(() => Prop<float>(EnemyHealth(first), "Current") < firstBefore, "the same pooled scream reaches Hollow");
            yield return Until(() => Prop<float>(EnemyHealth(nearby), "Current") < nearbyBefore,
                "existing Resonance carries damage to another second-floor enemy");
        }


        [UnityTest]
        public IEnumerator ExistingCompanionPulseCanDamageSecondFloorEnemy()
        {
            CreateArena();
            PlaceTarget(Vector3.zero);
            var hero = target.AddComponent(GameType("Combat.PlayerCombat"));
            ((Behaviour)target.GetComponent(GameType("Characters.GameplayHeroMotor"))).enabled = false;
            Call(hero, "SetControlEnabled", true);
            Assert.That(Prop<bool>(hero, "CanControl"), Is.True);
            Component room = ActiveFixtureRoom();
            var hollow = CreateEnemy("Hollow", Vector3.forward * 3.8f);
            hollow.transform.SetParent(room.transform, true);
            Physics.SyncTransforms();
            Call(hollow, "ConfigurePreview", target.transform, pool);
            var followers = arena.AddComponent(GameType("Challenges.ChallengeCompanions"));
            Call(followers, "Configure", hero, pool, 1, 4.4f, .35f);
            yield return Until(() => Phase(hollow) != "Spawn", "Hollow is out of its protected spawn");
            var health = EnemyHealth(hollow);
            float before = Prop<float>(health, "Current");
            float deadline = Time.realtimeSinceStartup + 4f;
            while (Prop<float>(health, "Current") == before && Time.realtimeSinceStartup < deadline)
            {
                Call(followers, "Tick", room);
                yield return null;
            }
            Assert.That(Prop<float>(health, "Current"), Is.LessThan(before),
                "A real companion's standard pooled projectile can target and hurt Hollow.");
        }

        [UnityTest]
        public IEnumerator ExistingDeadSilenceSlowsASecondFloorEnemy()
        {
            CreateArena();
            PlaceTarget(Vector3.zero);
            Component hero = target.AddComponent(GameType("Combat.PlayerCombat"));
            ((Behaviour)target.GetComponent(GameType("Characters.GameplayHeroMotor"))).enabled = false;
            Call(hero, "SetControlEnabled", true);
            Call(hero, "ConfigureStage", pool, null);
            Component room = ActiveFixtureRoom();
            Component hollow = CreateEnemy("Hollow", Vector3.forward * 3.8f);
            Physics.SyncTransforms();
            Call(hollow, "ConfigurePreview", target.transform, pool);
            yield return Until(() => Phase(hollow) == "Attack", "Hollow begins moving shot");
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", GameType("Childhood.ItemRewardCatalog"));
            object item = ((IEnumerable)Prop<object>(catalog, "ActiveItems")).Cast<object>()
                .Single(x => Prop<string>(x, "Id") == "dead-silence");
            Assert.That(Call(hero, "TryActivateItemEffect", item, room), Is.True);
            float scale = Prop<float>(targetHealth, "HostileClockScale");
            Assert.That(scale, Is.InRange(.2f, .95f));
            Assert.That(Prop<float>(pool, "ActiveItemHostileClock"), Is.EqualTo(scale));
            var winding = hollow.GetType().GetField("stateAge", Members);
            float at = (float)winding.GetValue(hollow);
            float started = Time.time;
            yield return new WaitForSeconds(.23f);
            Assert.That(Phase(hollow), Is.EqualTo("Attack"));
            Assert.That(((float)winding.GetValue(hollow) - at) / (Time.time - started),
                Is.EqualTo(scale).Within(.12f));
            Call(hero, "ResetActiveItemEffects");
            Assert.That(Prop<float>(targetHealth, "HostileClockScale"), Is.EqualTo(1f));
        }

        private Component ActiveFixtureRoom()
        {
            // Configure before Awake, like FloorSession. Do not write to the active bestiary.
            var node = new GameObject("Configured fixture room");
            node.transform.SetParent(arena.transform, false);
            node.SetActive(false);
            Component room = node.AddComponent(GameType("Childhood.Stage02Room"));
            var type = room.GetType();
            foreach (string fieldName in new[] { "enemies", "doors" })
            {
                var field = type.GetField(fieldName, Members);
                field.SetValue(room, Array.CreateInstance(field.FieldType.GetElementType(), 0));
            }
            node.SetActive(true);
            var state = type.GetProperty("State", Members);
            state.SetValue(room, Enum.Parse(state.PropertyType, "Active"));
            return room;
        }

        private static void AssertClosedMesh(Mesh mesh,int submesh,string name)
        {
            int[] triangles = mesh.GetTriangles(submesh);
            Assert.That(triangles.Length,Is.GreaterThan(12),name);
            var edges = new Dictionary<(int,int),int>();
            for (int i=0; i<triangles.Length; i+=3)
                for (int j=0; j<3; j++)
                {
                    int a = triangles[i+j], b = triangles[i+(j+1)%3];
                    var edge = (Math.Min(a,b),Math.Max(a,b));
                    edges.TryGetValue(edge,out int count);
                    edges[edge] = count+1;
                }
            Assert.That(edges.Values.All(count=>count==2),Is.True,name+" has open edges");
        }

        [Test]
        public void FamilyProjectilesKeepTheirVolumeAndReleaseTheirMaterialOnReuse()
        {
            CreateArena();
            var type = GameType("Combat.CombatProjectile");
            var style = GameType("Combat.HostileShot");
            var shot = pool.GetComponentsInChildren(type,true)[0];
            var mesh = shot.GetComponent<MeshFilter>().sharedMesh;
            var view = shot.GetComponent<MeshRenderer>();
            void Launch(GameObject source,string shape) =>
                Call(shot,"Launch",ArenaOrigin+Vector3.up,Vector3.forward,source,
                    1f,4f,9f,.18f,2f,true,false,0,Enum.Parse(style,shape),0f,0,
                    false,false,false,false,false,false);
            foreach (var kind in new[] {"Hollow","Twins","Reflection","Viewfinder"})
            {
                var enemy = kind == "Viewfinder"
                    ? Object.Instantiate(Resources.Load<GameObject>("ChildhoodIIMinors/Actors/Viewfinder"),arena.transform)
                        .GetComponent(GameType("Enemies.Stage02Enemy"))
                    : CreateEnemy(kind,Vector3.zero);
                Launch(enemy.gameObject,kind=="Reflection" ? "Shockwave" : "Shard");
                Assert.That(view.sharedMaterial.name,Is.EqualTo("FamilyAttack"));
                AssertClosedMesh(mesh,0,kind);
                Assert.That(mesh.bounds.size.y,Is.GreaterThan(.12f));
                Assert.That(Call(shot,"TryFreezeDeadPixels",.6f),Is.True);
                Assert.That(view.sharedMaterial.name,Is.Not.EqualTo("FamilyAttack"));
                Launch(arena,"Shard");
                Assert.That(view.sharedMaterial.name,Is.Not.EqualTo("FamilyAttack"));
            }
        }

        [UnityTest]
        public IEnumerator ChildhoodIIVolumesRenderAndRespectTheEffectsSlider()
        {
            CreateArena();
            var settings = GameType("AccessibilitySettings");
            var density = settings.GetProperty("EffectsIntensity", Members);
            var flashes = settings.GetProperty("FlashIntensity", Members);
            object originalDensity = density.GetValue(null), originalFlash = flashes.GetValue(null);
            var volumes = Prop<Component>(pool, "Effects");
            var surface = volumes.GetComponent<MeshRenderer>();
            var filter = volumes.GetComponent<MeshFilter>();
            string[] performers = { "Puppet","Hollow","Twins","Twins","Grudge","Reflection","BrokenDoll","BrokenDoll" };
            string[] names = { "Strings","Ceramic","Striker","Receiver","Rubble","Mirror","Spring","Mark" };
            string output = System.Environment.GetEnvironmentVariable("FP_CHILDHOOD_II_FX_REVIEW_DIR");
            try
            {
                density.SetValue(null,1f);
                flashes.SetValue(null,1f);
                for (int i=0;i<performers.Length;i++)
                {
                    var subject = string.IsNullOrEmpty(output) ? null : CreateEnemy(performers[i], Vector3.back * .49f);
                    if (i==3 && subject!=null)
                    {
                        var root = subject.transform.Find("Visual/Acting root");
                        root.Find("TwinLeft").gameObject.SetActive(false);
                        root.Find("TwinRight").gameObject.SetActive(true);
                    }
                    Call(pool,"Clear",true);
                    Call(pool,"PreviewCombatFx",ArenaOrigin,Vector3.forward,i+13,2.4f);
                    yield return Until(() => surface.enabled && filter.sharedMesh.vertexCount>17,
                        "Three-dimensional mesh for "+names[i]);
                    Assert.That(filter.sharedMesh.bounds.size.y,Is.GreaterThan(.09f),names[i]+" is not a flat stamp");
                    Assert.That(filter.sharedMesh.bounds.size.z,Is.GreaterThan(.10f),names[i]);
                    Assert.That(filter.sharedMesh.subMeshCount,Is.EqualTo(2));
                    Assert.That(filter.sharedMesh.GetIndexCount(0),Is.Zero,names[i]+" has flat overlays");
                    AssertClosedMesh(filter.sharedMesh,1,names[i]);
                    if (subject!=null)
                    {
                        yield return new WaitForSeconds(.10f);
                        CaptureFxThumbnail(output,names[i]);
                        Object.Destroy(subject.gameObject);
                        yield return null;
                    }
                }

                flashes.SetValue(null,0f);
                Call(pool,"Clear",true);
                Call(pool,"PreviewCombatFx",ArenaOrigin,Vector3.forward,13,2.4f);
                yield return Until(() => surface.enabled,"quiet FX with flashes disabled");
                Assert.That(filter.sharedMesh.colors.Max(color=>color.a),Is.LessThan(.48f));
                density.SetValue(null,0f);
                yield return Until(() => !surface.enabled,"decorative volumes disabled");

                PlaceTarget(Vector3.forward*2f);
                var grudge=CreateEnemy("Grudge",Vector3.zero);
                Physics.SyncTransforms();
                Call(grudge,"ConfigurePreview",target.transform,pool);
                yield return Until(() => Phase(grudge)=="Telegraph",
                    "Standalone preview retains the actor's committed body anticipation.");
                Assert.That(VisibleCue(grudge),Is.False,"No target/ground warning is drawn even in preview.");
                Assert.That(surface.enabled,Is.False);
                var doll=CreateEnemy("BrokenDoll",Vector3.left*2f);
                Physics.SyncTransforms();
                Call(doll,"PlantDollMark",doll.transform.position + Vector3.up*.03f);
                var physical = doll.GetComponentsInChildren(GameType("Enemies.EnemyVariantCue"),true)
                    .Single(c=>c.GetComponent<MeshRenderer>().enabled);
                var mark=physical.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mark.subMeshCount,Is.EqualTo(2));
                Assert.That(mark.GetIndexCount(0),Is.Zero,"Hazard must have no planar warning submesh.");
                Assert.That(mark.bounds.size.y,Is.GreaterThan(.06f),"A physical hazard stays visible with effects disabled.");
                AssertClosedMesh(mark,1,"Doll debris at minimum effects");
                Call(doll,"EndSecondFloorCombat");
                Assert.That(physical.GetComponent<MeshRenderer>().enabled,Is.False,"Marks clear with the enemy.");
            }
            finally
            {
                density.SetValue(null,originalDensity);
                flashes.SetValue(null,originalFlash);
            }
        }

        [UnityTest]
        public IEnumerator ChildhoodIIMinorAttacksRenderSolidMeshesWithoutWarningSubmesh()
        {
            CreateArena();
            var volume=Prop<Component>(pool,"Effects");
            var effectType=GameType("Combat.EnemyAttackFx");
            var filter=volume.GetComponent<MeshFilter>();
            var surface=volume.GetComponent<MeshRenderer>();
            foreach(string kind in new[]{"IIButtonBite","IIJackLanding","IITinSkateWake",
                "IIViewfinderSnap","IISeamTear","IICordSnap","IICordSignal","IICordResponse"})
            {
                Call(pool,"Clear",true);
                Call(volume,"PlayChildhoodII",Enum.Parse(effectType,kind),arena,
                    ArenaOrigin+Vector3.up*.12f,Vector3.forward,.58f,1.3f,null);
                yield return Until(()=>surface.enabled && filter.sharedMesh.vertexCount>17,kind+" physical attack");
                var mesh=filter.sharedMesh;
                Assert.That(mesh.subMeshCount,Is.EqualTo(2),kind);
                Assert.That(mesh.GetIndexCount(0),Is.Zero,kind+" contains a flat overlay");
                Assert.That(mesh.bounds.size.y,Is.GreaterThan(.065f),kind);
                AssertClosedMesh(mesh,1,kind);
            }
        }

        private bool HasOwnedBurst(GameObject owner,string kind)
        {
            var volume=Prop<Component>(pool,"Effects");
            var slots=(Array)volume.GetType().GetField("bursts",Members).GetValue(volume);
            foreach(object slot in slots)
            {
                var fields=slot.GetType();
                if (Equals(fields.GetField("Owner",Members).GetValue(slot), owner) &&
                    fields.GetField("Kind",Members).GetValue(slot).ToString()==kind)
                    return true;
            }
            return false;
        }

        private static void CaptureFxThumbnail(string output,string name)
        {
            Directory.CreateDirectory(output);
            var cameraObject=new GameObject("VFX review camera");
            var camera=cameraObject.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            camera.orthographicSize=1.86f;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.074f,.089f,.11f);
            Vector3 focus=ArenaOrigin+new Vector3(0f,.59f,.84f);
            camera.transform.position=focus+new Vector3(.9f,5.75f,3.32f);
            camera.transform.LookAt(focus);
            var tex=new RenderTexture(620,620,24);
            var pixels=new Texture2D(620,620,TextureFormat.RGB24,false);
            var lighting=new GameObject("VFX review key").AddComponent<Light>();
            lighting.type=LightType.Directional;
            lighting.intensity=2.1f;
            lighting.transform.rotation=Quaternion.Euler(49f,-43f,0f);
            var before=RenderTexture.active;
            try
            {
                Assert.That(tex.Create(),Is.True,"VFX contact sheet requires a graphics device.");
                camera.targetTexture=tex;
                camera.Render();
                RenderTexture.active=tex;
                pixels.ReadPixels(new Rect(0,0,620,620),0,0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=null;
                RenderTexture.active=before;
                tex.Release();
                Object.Destroy(tex);
                Object.Destroy(pixels);
                Object.Destroy(cameraObject);
                Object.Destroy(lighting.gameObject);
            }
        }

        private void CreateArena()
        {
            arena = new GameObject("Childhood II test arena");
            arena.transform.position = ArenaOrigin;
            Box("Floor", new Vector3(0f, -.3f, 0f), new Vector3(34f, .6f, 34f));
            var projectiles = new GameObject("Pooled projectiles");
            projectiles.transform.SetParent(arena.transform, false);
            pool = projectiles.AddComponent(GameType("Combat.ProjectilePool"));
            target = new GameObject("Target", typeof(CharacterController));
            target.transform.SetParent(arena.transform, false);
            var capsule = target.GetComponent<CharacterController>();
            capsule.center = new Vector3(0f, .825f, 0f);
            capsule.height = 1.65f;
            capsule.radius = .28f;
            targetHealth = target.AddComponent(GameType("Combat.Health"));
            Call(targetHealth, "Configure", 100f, 0f);
        }

        private GameObject Box(string name, Vector3 center, Vector3 size)
        {
            var box = new GameObject(name, typeof(BoxCollider));
            box.transform.SetParent(arena.transform, false);
            box.transform.localPosition = center;
            box.GetComponent<BoxCollider>().size = size;
            return box;
        }

        private void PlaceTarget(Vector3 position)
        {
            var capsule = target.GetComponent<CharacterController>();
            capsule.enabled = false;
            target.transform.localPosition = position + Vector3.up * .03f;
            capsule.enabled = true;
        }

        private Component CreateEnemy(string kind, Vector3 local)
        {
            var template = Roster().Single(enemy => Kind(enemy) == kind);
            var clone = Object.Instantiate(template.gameObject, arena.transform, false);
            clone.transform.localPosition = local;
            clone.SetActive(true);
            return clone.GetComponent(template.GetType());
        }

        private void FireResonantScream()
        {
            object stats = GameType("Combat.PlayerStatValues").GetProperty("Defaults", Members).GetValue(null);
            Call(pool, "SpawnPlayer", target.transform.position + Vector3.up * .95f, Vector3.forward, target,
                stats, false, (LayerMask)(~0), 0, false, false, true, false, false, false);
        }

        private int OwnedShots(GameObject owner) =>
            arena.GetComponentsInChildren(GameType("Combat.CombatProjectile"))
                .Count(shot => (bool)Call(shot, "BelongsToHostile", owner));

        private static bool VisibleCue(Component enemy)
        {
            foreach (Component cue in enemy.GetComponentsInChildren(GameType("Enemies.EnemyVariantCue"), true))
                if (cue.GetComponent<MeshRenderer>().enabled && cue.gameObject.activeInHierarchy)
                    return true;
            return enemy.transform.Find("Attack cue")?.GetComponent<MeshRenderer>().enabled == true;
        }

        private static Component[] Roster()
        {
            var roster = Resources.Load(RosterPath, GameType("Enemies.ChildhoodIIEnemyRoster"));
            Assert.That(roster, Is.Not.Null, "Missing active second-floor roster.");
            var content = roster.GetType().GetProperty("Prefabs", Members)?.GetValue(roster) ??
                roster.GetType().GetField("prefabs", Members)?.GetValue(roster) ??
                roster.GetType().GetField("Prefabs", Members)?.GetValue(roster);
            Assert.That(content, Is.InstanceOf<IEnumerable>(), "Roster should expose its prefab collection.");
            return ((IEnumerable)content).Cast<object>().Select(item =>
                item is GameObject actor ? actor.GetComponent(GameType("Enemies.Stage02Enemy")) :
                item as Component).ToArray();
        }

        private static IEnumerator Until(Func<bool> done, string detail)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!done() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(done(), Is.True, detail);
        }

        private static Type GameType(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static object Call(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, Members).Invoke(owner, args);
        private static T Prop<T>(object owner, string name) =>
            (T)owner.GetType().GetProperty(name, Members).GetValue(owner);
        private static Component EnemyHealth(Component enemy) => Prop<Component>(enemy, "EnemyHealth");
        private static string Kind(Component enemy) => Prop<object>(enemy, "EnemyType").ToString();
        private static string Phase(Component enemy) => Prop<object>(enemy, "CurrentState").ToString();
    }
}
#endif
