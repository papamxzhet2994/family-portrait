#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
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
    public sealed class ChildhoodIIBossPlayModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] Ids = { "puppet_master", "other_me", "uninvited" };
        private GameObject court;
        private float timeScale;

        [SetUp]
        public void SetUp()
        {
            timeScale = Time.timeScale;
            Time.timeScale = 4f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (court != null)
                UnityEngine.Object.Destroy(court);
            Time.timeScale = timeScale;
            yield return null;
        }

        [Test]
        public void AlbumExposesExactlyOneDefeatTrophyAndBestiaryEntryPerNewBoss()
        {
            var album = Game("Progression.ProfileAlbumEntries");
            object[] items = ((IEnumerable)album.GetMethod("Items", Members).Invoke(null, null)).Cast<object>().ToArray();
            object[] bestiary = ((IEnumerable)album.GetField("Enemies", Members).GetValue(null)).Cast<object>().ToArray();
            object[] achievements = ((IEnumerable)album.GetField("Achievements", Members).GetValue(null)).Cast<object>().ToArray();
            string Field(object item, string key) => (string)item.GetType().GetField(key, Members).GetValue(item);
            foreach (string id in Ids)
            {
                object trophy = items.Single(entry => Field(entry, "Id") == id);
                Assert.That(Field(trophy, "Discovery"), Is.EqualTo("defeated"));
                Assert.That(Field(trophy, "Title"), Is.Not.Empty);
                Assert.That(bestiary.Count(entry => Field(entry, "Id") == id), Is.EqualTo(1));
                Assert.That(achievements.Count(entry => Field(entry, "Id") == id), Is.EqualTo(1));
            }
            Assert.That(achievements.Any(entry => Field(entry, "Id") == "childhood_ii_all_bosses"), Is.True);
        }

        [Test]
        public void FightWheelsRotateThreeDistinctOpenersAndAddAUniqueLateMove()
        {
            var encounter = Game("Childhood.Stage04BossEncounter");
            var wheels = encounter.GetMethod("AttackFor", Members);
            int Attack(int boss, int phase, int serial) =>
                (int)wheels.Invoke(null, new object[] { boss, phase, serial });
            var openingOrders = new HashSet<string>();
            for (int kind = 0; kind < Ids.Length; kind++)
            {
                for (int phase = 0; phase <= 2; phase++)
                {
                    int size = kind==2 ? (phase==0 ? 4 : phase==1 ? 5 : 7) : phase==2 ? 5 : 4;
                    int[] moves = Enumerable.Range(0, size).Select(i => Attack(kind, phase, i)).ToArray();
                    var expected = kind==2 && phase==1 ? new[] {0,1,2,3,5} : Enumerable.Range(0,size).ToArray();
                    Assert.That(moves, Is.EquivalentTo(expected), Ids[kind] + " phase " + phase);
                    Assert.That(moves, Is.EqualTo(Enumerable.Range(size, size).Select(i => Attack(kind, phase, i))),
                        "The wheel cycles predictably without missing a move.");
                    if (phase == 0) openingOrders.Add(string.Join(", ", moves));
                }
            }
            Assert.That(openingOrders.Count, Is.EqualTo(3));

            var phaseFor = encounter.GetMethod("PhaseFor", Members);
            foreach (var sample in new[] { (64.01f, 0), (64f, 1), (30.01f, 1), (30f, 2) })
                Assert.That(phaseFor.Invoke(null, new object[] { sample.Item1, 100f }), Is.EqualTo(sample.Item2));
        }

        [UnityTest]
        public IEnumerator EveryNewBossHasAnIntroAVisibleRigAndMultipleHealthPhases()
        {
            var silhouettes = new HashSet<string>();
            for (int kind = 0; kind < Ids.Length; kind++)
            {
                var fixture = Create(kind);
                var boss = fixture.Encounter;
                var hp = Read<Component>(boss, "Health");
                Vector3 playerBefore = fixture.Player.transform.position;
                float initial = Read<float>(fixture.Player, "Current");
                Start(fixture, 92301 + kind);
                Assert.That(Read<string>(boss, "EncounterId"), Is.EqualTo(Ids[kind]));
                Assert.That(Read<bool>(boss, "IntroActive"), Is.True, Ids[kind]);
                Assert.That((bool)Call(hp, "ApplyDamage", 1f, Vector3.zero, fixture.Player.gameObject),
                    Is.False, "Intro must not allow damaging an unengaged boss.");
                var meshes = boss.GetComponentsInChildren<MeshFilter>(true).Select(part => part.sharedMesh)
                    .Concat(boss.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(part => part.sharedMesh))
                    .Where(mesh => mesh != null && mesh.vertexCount > 0).ToArray();
                Assert.That(meshes, Is.Not.Empty, Ids[kind] + " is not a blank controller");
                Assert.That(boss.GetComponentsInChildren<Transform>(true).Length,
                    Is.GreaterThanOrEqualTo(6), Ids[kind] + " needs multiple pose pivots");
                Assert.That(silhouettes.Add(string.Join("|", meshes.Select(mesh => mesh.name))), Is.True, Ids[kind]);

                yield return Until(() => (bool)Call(boss, "FinishIntro"), Ids[kind] + " intro ends");
                Assert.That(Read<bool>(boss, "IntroActive"), Is.False);
                Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(initial),
                    "A stationary Adam is unharmed before active battle starts.");
                Assert.That(fixture.Player.transform.position, Is.EqualTo(playerBefore));
                int early = Read<int>(boss, "MusicPhase");
                float max = Read<float>(hp, "Max");
                Assert.That((bool)Call(hp, "ApplyDamage", max * .49f, Vector3.zero, fixture.Player.gameObject),
                    Is.True);
                yield return Until(() => Read<int>(boss, "MusicPhase") > early, Ids[kind] + " mid-fight phase");
                int middle = Read<int>(boss, "MusicPhase");
                yield return new WaitForSeconds(.65f);
                Assert.That((bool)Call(hp, "ApplyDamage", max * .39f, Vector3.zero, fixture.Player.gameObject),
                    Is.True);
                yield return Until(() => Read<int>(boss, "MusicPhase") > middle, Ids[kind] + " final phase");
                Assert.That(Read<bool>(boss, "Cleared"), Is.False);
                Assert.That(fixture.Reward.gameObject.activeSelf, Is.False);
                UnityEngine.Object.Destroy(court);
                court = null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PuppetMasterKeepsItsLockedStrikeReadableWithoutFlashesAndCanBeDodged()
        {
            var settings = Game("AccessibilitySettings");
            var flash = settings.GetProperty("FlashIntensity", Members);
            float oldFlash = (float)flash.GetValue(null);
            try
            {
                flash.SetValue(null, 0f);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    Fixture fixture = Create(0);
                    var boss = fixture.Encounter;
                    fixture.Player.transform.position = fixture.Center + new Vector3(0f, .03f, 2.2f);
                    Start(fixture, SeedForFirstPuppetStrike());
                    yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
                    float health = Read<float>(fixture.Player, "Current");
                    yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "locked warning begins");
                    Assert.That(Read<int>(boss, "CurrentAttack"), Is.Zero, "A seeded basic fan strike.");
                    var ink = boss.GetComponentsInChildren<MeshRenderer>().First(x =>
                        x.name == "Boss tells / no hit geometry");
                    Assert.That(ink.enabled && ink.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0,
                        Is.True, "Minimum flashes must not hide the warning.");
                    Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(health),
                        "The warning is non-damaging.");

                    if (attempt == 1)
                        fixture.Player.transform.position = fixture.Center + new Vector3(-5.4f, .03f, -.3f);
                    yield return Until(() => Read<int>(boss, "CurrentAttack") < 0, "first strike resolves");
                    Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(health - (attempt == 0 ? 1f : 0f)),
                        "The same locked strike hits a stationary player once, but not a player who left the lanes.");
                    UnityEngine.Object.Destroy(court);
                    court = null;
                    yield return null;
                }
            }
            finally
            {
                flash.SetValue(null, oldFlash);
            }
        }

        [UnityTest]
        public IEnumerator FatalHitFallsFromLivePoseWithoutMovingTheHurtboxOrChangingRewardOrder()
        {
            for (int kind = 0; kind < Ids.Length; kind++)
            {
                Fixture f = Create(kind);
                Component boss = f.Encounter;
                f.Player.transform.position = f.Center + Vector3.forward * 3.8f;
                Start(f, 3955 + kind);
                yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
                yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "active tell");
                Time.timeScale = 1f;
                Component hp = Read<Component>(boss, "Health");
                Transform body = hp.transform;
                Vector3 root = body.position;
                var children = body.GetComponentsInChildren<Transform>(true).Skip(1).ToArray();
                var position = children.Select(j => j.localPosition).ToArray();
                var rotation = children.Select(j => j.localRotation).ToArray();
                Assert.That((bool)Call(hp, "ApplyDamage", Read<float>(hp, "Max") + 1f,
                    Vector3.zero, f.Player.gameObject), Is.True);
                Assert.That(body.GetComponent<CapsuleCollider>().enabled, Is.False);
                Assert.That(f.Reward.gameObject.activeSelf, Is.False);
                var deathAt = boss.GetType().GetField("deathAt", Members);
                // Evaluate the entry and the developed collapse deterministically in the same frame.
                deathAt.SetValue(boss, Time.time);
                Call(boss, "Update");
                for (int i = 0; i < children.Length; i++)
                {
                    Assert.That(Vector3.Distance(children[i].localPosition, position[i]), Is.LessThan(.0001f));
                    Assert.That(Quaternion.Angle(children[i].localRotation, rotation[i]), Is.LessThan(.1f));
                }
                deathAt.SetValue(boss, Time.time - .47f);
                Call(boss, "Update");
                Assert.That(Vector3.Distance(body.position, root), Is.LessThan(.0001f));
                Assert.That(children.Where((j, i) => Vector3.Distance(j.localPosition, position[i]) > .05f ||
                    Quaternion.Angle(j.localRotation, rotation[i]) > 12f), Is.Not.Empty);
                Assert.That(f.Reward.gameObject.activeSelf, Is.False);
                yield return Until(() => Read<bool>(boss, "Cleared"), "fall completes");
                Assert.That(f.Reward.gameObject.activeSelf, Is.True);
                UnityEngine.Object.Destroy(court);
                court = null;
                Time.timeScale = 4f;
                yield return null;
            }
        }

        [Test]
        public void ReflectedScreamReturnsOnTheRememberedHorizontalAxis()
        {
            var method = Game("Childhood.Stage04BossEncounter").GetMethod("ReturnHeading", Members);
            Vector3 saved = new Vector3(3f, .8f, 4f);
            Vector3 fallback = Vector3.left;
            var returned = (Vector3)method.Invoke(null, new object[] { saved, fallback });
            Assert.That((returned - new Vector3(-.6f, 0f, -.8f)).magnitude, Is.LessThan(.0001f));
            Assert.That(method.Invoke(null, new object[] { Vector3.up, fallback }), Is.EqualTo(fallback));
        }

        [UnityTest]
        public IEnumerator UninvitedRushHurtsAtContactNotWhenTheFarEndFirstLightsUp()
        {
            Fixture fixture = Create(2);
            Component boss = fixture.Encounter;
            fixture.Player.transform.position = fixture.Center + Vector3.forward * 3.65f;
            Start(fixture, SeedForFirstStrike(2));
            yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
            yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "rush warning");
            Assert.That(Read<int>(boss, "CurrentAttack"), Is.Zero);

            // Keep at the far end of the locked corridor: start-up cannot hit until the boss moves there.
            float hp = Read<float>(fixture.Player, "Current");
            var type = boss.GetType();
            Time.timeScale = 1f;
            yield return Until(() => (bool)type.GetField("rushing", Members).GetValue(boss), "rush release");
            var end = (Vector3)type.GetField("rushTo", Members).GetValue(boss);
            fixture.Player.transform.position = end - Vector3.up * end.y + Vector3.up * .03f;
            Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(hp), "No damage at initial release.");
            yield return Until(() => !(bool)type.GetField("rushing", Members).GetValue(boss), "rush motion");
            Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(hp - 1f), "One hit when the moving body reaches Adam.");
        }

        [Test]
        public void ShockwaveRingHasOneAimedWaveAndALargeMirroredSafeArc()
        {
            var wave = Game("Childhood.Stage04BossEncounter").GetMethod("WaveHeading", Members);
            float[] left = Enumerable.Range(0, 7).Select(i => (float)wave.Invoke(null, new object[] { i, -1 })).ToArray();
            float[] right = Enumerable.Range(0, 7).Select(i => (float)wave.Invoke(null, new object[] { i, 1 })).ToArray();
            Assert.That(left, Is.EqualTo(right.Select(angle => -angle)));
            foreach (var sample in new[] { left, right })
            {
                Assert.That(sample.Distinct().Count(), Is.EqualTo(7));
                Assert.That(sample.Count(angle => Mathf.Abs(angle) < .001f), Is.EqualTo(1));
                var sorted = sample.OrderBy(x => x).ToArray();
                var gaps = sorted.Skip(1).Select((x, i) => x - sorted[i]).Append(360f - sorted[6] + sorted[0]);
                Assert.That(gaps.Count(x => x >= 90f), Is.EqualTo(1));
            }
        }

        [UnityTest]
        public IEnumerator SecondThreadUsesTheOriginalTellAndHasItsOwnWindowToDodge()
        {
            Fixture f = Create(0);
            Component boss = f.Encounter;
            f.Player.transform.position = f.Center + Vector3.forward * 3f;
            Start(f, SeedForFirstStrike(0, 1));
            yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
            yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "thread tell");
            Assert.That(Read<int>(boss, "CurrentAttack"), Is.EqualTo(1));
            var type = boss.GetType();
            var lanes = (Array)type.GetField("lanes", Members).GetValue(boss);
            var held = lanes.GetValue(1);
            var lt = held.GetType();
            Assert.That(lt.GetField("Follow", Members).GetValue(held), Is.True);
            Vector3 a = (Vector3)lt.GetField("From", Members).GetValue(held);
            Vector3 b = (Vector3)lt.GetField("To", Members).GetValue(held);
            // Dodge the first, then move into the old lane before the independently telegraphed return.
            f.Player.transform.position = f.Center - Vector3.forward * 4f;
            float hp = Read<float>(f.Player, "Current");
            Time.timeScale = 1f;
            yield return Until(() => (bool)type.GetField("impact", Members).GetValue(boss), "first cut");
            Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(hp));
            Assert.That((bool)type.GetField("followReleased", Members).GetValue(boss), Is.False);
            float left = (float)type.GetField("followAt", Members).GetValue(boss) -
                (float)type.GetField("clock", Members).GetValue(boss);
            Assert.That(left, Is.GreaterThan(.37f));
            yield return Until(() => !(bool)type.GetField("threadLive", Members).GetValue(boss),
                "first cut finishes traveling");
            Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(hp),
                "Stay off both lanes until the first cut has passed.");
            Assert.That((bool)type.GetField("followReleased", Members).GetValue(boss), Is.False);
            f.Player.transform.position = Vector3.Lerp(a, b, .63f) + Vector3.up * .03f;
            float returnAt = (float)type.GetField("followAt", Members).GetValue(boss);
            type.GetField("clock", Members).SetValue(boss, returnAt);
            Call(boss, "TickFight", 0f);
            Assert.That((bool)type.GetField("followReleased", Members).GetValue(boss), Is.True);
            Assert.That((bool)type.GetField("threadLive", Members).GetValue(boss), Is.True);
            Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(hp), "The distant end cannot hit instantly.");
            yield return Until(() => !(bool)type.GetField("threadLive", Members).GetValue(boss), "traveling cut resolves");
            Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(hp - 1f));
            Assert.That(lt.GetField("To", Members).GetValue(lanes.GetValue(1)), Is.EqualTo(b), "No re-aim between beats.");
        }

        [UnityTest]
        public IEnumerator PuppetThreadMeshDoesNotLeadTheLiveSweptHit()
        {
            Fixture f = Create(0);
            Component boss = f.Encounter;
            f.Player.transform.position = f.Center + Vector3.forward * 3f;
            Start(f, SeedForFirstStrike(0, 1));
            yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
            yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "locked thread");
            f.Player.transform.position = f.Center - Vector3.forward * 4f;
            Time.timeScale = 1f;
            var type = boss.GetType();
            yield return Until(() => (bool)type.GetField("threadLive", Members).GetValue(boss) &&
                (float)type.GetField("threadProgress", Members).GetValue(boss) > .12f, "visible traveling thread");
            object lane = type.GetField("threadLane", Members).GetValue(boss);
            var lt = lane.GetType();
            Vector3 from = (Vector3)lt.GetField("From", Members).GetValue(lane);
            Vector3 to = (Vector3)lt.GetField("To", Members).GetValue(lane);
            Vector3 axis = Vector3.ProjectOnPlane(to - from, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            float half = (float)lt.GetField("Width", Members).GetValue(lane) * .5f;
            float traveled = Vector3.ProjectOnPlane(to - from, Vector3.up).magnitude *
                (float)type.GetField("threadProgress", Members).GetValue(boss);
            Call(boss, "ClearBossArt"); // isolate the thread's geometry from the original impact accents.
            Call(boss, "DrawBossArt");
            var effect = boss.GetComponentsInChildren<MeshFilter>(true)
                .Single(x => x.name == "Boss impact effects");
            var points = effect.sharedMesh.vertices.Select(effect.transform.TransformPoint).ToArray();
            Assert.That(points, Is.Not.Empty);
            Assert.That(points.All(v => Vector3.Dot(v - from, axis) >= -.01f &&
                Vector3.Dot(v - from, axis) <= traveled + .01f &&
                Mathf.Abs(Vector3.Dot(v - from, side)) <= half + .01f), Is.True,
                "The visual thread must stay inside the locked lane and behind the current hit.");
        }

        [UnityTest]
        public IEnumerator OtherMeUsesBossMirrorProjectileWithoutChangingCollisionStats()
        {
            Fixture f = Create(1);
            Component boss = f.Encounter;
            Start(f, 9413);
            yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
            Call(boss, "Fire", f.Center, f.Center + Vector3.forward * 5f, 7.35f);
            var shot = f.Pool.GetComponentsInChildren(Game("Combat.CombatProjectile"), false).Single();
            var type = shot.GetType();
            Assert.That((bool)type.GetField("bossMirrorShot", Members).GetValue(shot), Is.True);
            Assert.That(type.GetField("hostileStyle", Members).GetValue(shot).ToString(), Is.EqualTo("Broadcast"));
            Assert.That((float)type.GetField("size", Members).GetValue(shot), Is.EqualTo(.16f).Within(.0001f));
            Assert.That((float)type.GetField("power", Members).GetValue(shot), Is.EqualTo(1f).Within(.0001f));
            Assert.That(shot.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator SummonUsesTwoArticulatedModelsAndDefeatClearsThem()
        {
            for (int kind = 0; kind <= 2; kind += 2)
            {
                Fixture f = Create(kind);
                Component boss = f.Encounter;
                Start(f, SeedForFirstStrike(kind, 3));
                yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
                yield return Until(() => boss.GetComponentsInChildren(Game("Childhood.Stage04BossMinionArt"), false)
                    .Length == 2, "both deployed attacks are visible");
                var models = boss.GetComponentsInChildren(Game("Childhood.Stage04BossMinionArt"), false);
                foreach (Component model in models)
                {
                    Assert.That(model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(5));
                    Assert.That(model.GetComponentsInChildren<Collider>().Length, Is.Zero);
                    Assert.That(model.GetComponentsInChildren(Game("Combat.Health")).Length, Is.Zero);
                }
                Component hp = Read<Component>(boss, "Health");
                Assert.That((bool)Call(hp, "ApplyDamage", Read<float>(hp, "Max") + 10f, Vector3.zero,
                    f.Player.gameObject), Is.True);
                Assert.That(models.All(model => !model.gameObject.activeSelf), Is.True,
                    "On defeat the models can no longer show an attack.");
                yield return Until(() => Read<bool>(boss, "Cleared"), "victory");
                var effect = boss.GetComponentsInChildren<MeshRenderer>(true)
                    .Single(model => model.name == "Boss impact effects");
                Assert.That(effect.enabled, Is.False, "Cosmetic mesh is cleared after the death pose.");
                UnityEngine.Object.Destroy(court);
                court = null;
                yield return null;
            }
        }

        private static int SeedForFirstPuppetStrike() => SeedForFirstStrike(0);

        private static int SeedForFirstStrike(int variant, int wheelIndex = 0)
        {
            for (int i = 0; i < 128; i++)
            {
                uint entropy = unchecked((uint)i ^ (0xDA9554BFu + (uint)variant * 0x9E3779B9u));
                entropy ^= entropy >> 16;
                entropy = unchecked(entropy * 0x7FEB352Du);
                if (entropy % 20u % 4u == (uint)wheelIndex)
                    return i;
            }
            throw new InvalidOperationException("No seed starts with the first pattern.");
        }

        [UnityTest]
        public IEnumerator DefeatClearsHostileEffectsAndRestorationNeverAwardsAgain()
        {
            for (int kind = 0; kind < Ids.Length; kind++)
            {
                var fixture = Create(kind);
                Component hp = Read<Component>(fixture.Encounter, "Health");
                int completed = 0;
                Listen(fixture.Encounter, () => completed++);
                Start(fixture, -17491 - kind);
                yield return Until(() => (bool)Call(fixture.Encounter, "FinishIntro"), "intro");
                var shard = Enum.Parse(Game("Combat.HostileShot"), "Shard");
                Call(fixture.Pool, "SpawnEnemy", fixture.Center + Vector3.up + Vector3.right,
                    Vector3.forward, fixture.Encounter.gameObject, 1f, 4f, 20f, 1f, shard, .18f, 0f);
                Assert.That(ActiveShots(fixture.Pool), Is.Positive, "The attack pool is live before victory.");
                Assert.That((bool)Call(hp, "ApplyDamage", Read<float>(hp, "Max") + 10f, Vector3.zero,
                    fixture.Player.gameObject), Is.True);
                yield return Until(() => Read<bool>(fixture.Encounter, "Cleared"), "victory commits");
                Assert.That(completed, Is.EqualTo(1));
                Assert.That(fixture.Reward.gameObject.activeSelf, Is.True);
                Assert.That(fixture.Exit.activeSelf, Is.True);
                Assert.That(Read<bool>(fixture.Encounter, "IntroActive"), Is.False);
                Assert.That(ActiveShots(fixture.Pool), Is.Zero, "Hostile projectiles don't survive the room clear.");

                var clone = CreateInCourt(kind, Vector3.right * 30f);
                int restoredCompletions = 0;
                Listen(clone.Encounter, () => restoredCompletions++);
                Call(clone.Encounter, "RestoreCheckpoint", clone.Player.transform, false);
                Assert.That(Read<bool>(clone.Encounter, "Cleared"), Is.True);
                Assert.That(Read<bool>(clone.Encounter, "IntroActive"), Is.False);
                Assert.That(clone.Reward.gameObject.activeSelf, Is.True);
                Assert.That(clone.Exit.activeSelf, Is.True);
                Call(clone.Encounter, "RestoreCheckpoint", clone.Player.transform, true);
                Assert.That(clone.Reward.gameObject.activeSelf, Is.False);
                Assert.That(restoredCompletions, Is.Zero, "A loaded victory must never report a second win.");

                UnityEngine.Object.Destroy(court);
                court = null;
                yield return null;
            }
        }

        private sealed class Fixture
        {
            internal Component Encounter, Reward, Player, Pool;
            internal GameObject Exit;
            internal Vector3 Center;
        }

        private Fixture Create(int kind)
        {
            court = new GameObject("Standalone second-floor boss test");
            court.transform.position = new Vector3(700f, 0f, 700f);
            return CreateInCourt(kind, Vector3.zero);
        }

        private Fixture CreateInCourt(int kind, Vector3 local)
        {
            var center = New("Boss court", court.transform, local);
            var boss = New("Boss root", center.transform, Vector3.zero);
            boss.SetActive(false);
            var choice = new Fixture
            {
                Encounter = boss.AddComponent(Game("Childhood.Stage04BossEncounter")),
                Player = New("Adam", center.transform, new Vector3(4.5f, .03f, -3.4f)).AddComponent(Game("Combat.Health")),
                Pool = New("Projectile pool", center.transform, Vector3.zero).AddComponent(Game("Combat.ProjectilePool")),
                Reward = New("Reward", center.transform, Vector3.right * .7f).AddComponent(Game("Childhood.SilencedPickup")),
                Exit = New("Hatch", center.transform, Vector3.forward * 3f),
                Center = center.transform.position
            };
            choice.Reward.gameObject.SetActive(false);
            choice.Exit.SetActive(false);
            Call(choice.Player, "Configure", 250f, .30f);
            Call(choice.Encounter, "Configure", kind, choice.Reward, choice.Exit);
            boss.SetActive(true);
            return choice;
        }

        private static void Start(Fixture fixture, int seed) => Call(fixture.Encounter, "Begin",
            fixture.Player.transform, fixture.Pool, new Bounds(fixture.Center + Vector3.up,
                new Vector3(13f, 4f, 10f)), seed);

        private static GameObject New(string name, Transform parent, Vector3 local)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = local;
            return node;
        }

        private static IEnumerator Until(Func<bool> done, string diagnostic)
        {
            float until = Time.realtimeSinceStartup + 9f;
            bool met = done();
            while (!met && Time.realtimeSinceStartup < until)
            {
                yield return null;
                met = done();
            }
            Assert.That(met, Is.True, diagnostic);
        }

        private static int ActiveShots(Component pool) =>
            pool.GetComponentsInChildren(Game("Combat.CombatProjectile"), includeInactive: false).Length;

        private static void Listen(Component boss, Action completed) =>
            boss.GetType().GetEvent("Completed", Members).GetAddMethod(true).Invoke(boss, new object[] { completed });

        private static Type Game(string name) => Type.GetType("FamilyPortrait." + name + ", Assembly-CSharp", true);
        private static T Read<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);
    }
}
#endif
