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
        public void AllApprovedBossFoleyClipsResolveToNativeAssetsAndKeepOriginalLengths()
        {
            Type bank = Game("Childhood.Stage04BossAudio");
            var resolve = bank.GetMethod("ResolveClip", Members);
            string[] names = { "PuppetMaster", "OtherMe", "Uninvited" };
            string[] events = { "Entrance", "Tell", "Release", "Phase", "Hurt", "Defeat" };
            float[] lengths = { .79f, .43f, .38f, .70f, .135f, .91f };
            var unique = new HashSet<AudioClip>();
            for (int boss = 0; boss < names.Length; ++boss)
            {
                bank.GetMethod("Prepare", Members).Invoke(null, new object[] { boss });
                for (int cue = 0; cue < events.Length; cue++)
                {
                    int count = cue is 1 or 2 ? boss == 0 ? 0 : boss == 1 ? 6 : 7 : 1;
                    for (int attack = 0; attack < count; attack++)
                    {
                        string path = "ChildhoodIIBossFoley/" + names[boss] + "-" + events[cue] +
                            (cue is 1 or 2 ? "-" + attack : "");
                        var clip = Resources.Load<AudioClip>(path);
                        Assert.That(clip, Is.Not.Null, path);
                        Assert.That(clip.frequency, Is.EqualTo(32000), path);
                        Assert.That(clip.channels, Is.EqualTo(1), path);
                        Assert.That(clip.samples, Is.EqualTo(Mathf.RoundToInt(lengths[cue]*32000)), path);
                        Assert.That(resolve.Invoke(null, new object[] { boss, cue, attack }), Is.SameAs(clip),
                            path + " must not fall through to synthesis");
                        Assert.That(unique.Add(clip), Is.True, path);
                    }
                }
            }
            Assert.That(unique.Count, Is.EqualTo(38));
            var original = Game("Childhood.PuppetFoley");
            original.GetMethod("Prepare", Members).Invoke(null, null);
            var clips = (AudioClip[])original.GetField("Clips", Members).GetValue(null);
            var cueType = original.GetNestedType("Cue", BindingFlags.NonPublic);
            Assert.That(clips, Has.Length.EqualTo(16));
            for (int i = 0; i < clips.Length; i++)
            {
                string name = Enum.ToObject(cueType,i).ToString();
                var clip = Resources.Load<AudioClip>("PuppetFoley/" + name);
                Assert.That(clip, Is.Not.Null);
                Assert.That(clips[i], Is.SameAs(clip), "Keep original PuppetMaster: " + name);
            }
            var breakup = Game("Enemies.BossBreakSound").GetMethod("Get", Members);
            Type kind = Game("Enemies.Breakup");
            for (int boss = 0; boss < 3; boss++)
            {
                var clip = Resources.Load<AudioClip>("ChildhoodIIBossFoley/" + names[boss] + "-Breakup");
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.frequency, Is.EqualTo(32000));
                Assert.That(clip.channels, Is.EqualTo(1));
                Assert.That(clip.samples, Is.EqualTo(boss == 1 ? 32000 : 38400));
                Assert.That(breakup.Invoke(null, new[] { Enum.Parse(kind, new[] { "Puppet", "Mirror", "Guest" }[boss]) }),
                    Is.SameAs(clip));
            }
            foreach (string legacy in new[] { "Plush", "Receiver" })
            {
                var unchanged = (AudioClip)breakup.Invoke(null, new[] { Enum.Parse(kind, legacy) });
                Assert.That(unchanged.name, Is.EqualTo("Rupture / " + legacy));
                Assert.That(unchanged.frequency, Is.EqualTo(24000));
            }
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
                    // Puppet Master and Uninvited both have the authored five-/seven-move late wheels.
                    int size = kind is 0 or 2 ? (phase==0 ? 4 : phase==1 ? 5 : 7) : phase==2 ? 5 : 4;
                    int[] moves = Enumerable.Range(0, size).Select(i => Attack(kind, phase, i)).ToArray();
                    var expected = (kind is 0 or 2) && phase==1 ? new[] {0,1,2,3,5} : Enumerable.Range(0,size).ToArray();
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
                    Time.timeScale = 1f; // Observe the actual early hook pose without skipping frames.
                    float health = Read<float>(fixture.Player, "Current");
                    yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "locked physical attack begins");
                    Assert.That(Read<int>(boss, "CurrentAttack"), Is.Zero, "A seeded basic fan strike.");
                    // Physical wooden hooks unfold from the wrists; on the exact
                    // lock frame their open amount is zero. Sample real anticipation
                    // rather than requiring a full projected warning at t=0.
                    Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(health));
                    yield return Until(() => Read<float>(boss, "ActionProgress") >= .20f &&
                        !BossField<bool>(boss, "impact"), "Physical hooks are visible before impact");
                    var ink = boss.GetComponentsInChildren<MeshRenderer>().Single(x =>
                        x.name == "Boss tells / no hit geometry");
                    var volume = ink.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(ink.enabled, Is.True, "Minimum flashes must not hide the physical tell.");
                    Assert.That(volume.subMeshCount, Is.EqualTo(2));
                    Assert.That(volume.GetIndexCount(0), Is.Zero, "No flat projected lane guide.");
                    Assert.That(volume.GetIndexCount(1), Is.GreaterThan(0u));
                    Assert.That(volume.bounds.size.y, Is.GreaterThan(.035f), "Real wooden hook volume.");
                    Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(health),
                        "The physical anticipation is non-damaging.");

                    if (attempt == 1)
                        fixture.Player.transform.position = fixture.Center + new Vector3(-5.4f, .03f, -.3f);
                    yield return Until(() => Read<int>(boss, "CurrentAttack") < 0, "first strike resolves");
                    Assert.That(Read<float>(fixture.Player, "Current"), Is.EqualTo(health - (attempt == 0 ? 1f : 0f)),
                        "The same locked strike hits a stationary player once, but not a player who left the lanes.");
                    Time.timeScale = 4f;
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
        public IEnumerator OtherMeNativeShadowUsesExactRigAndColdCopiesInLiveAttacks()
        {
            var native = Resources.Load<Mesh>("OtherMeEmptyShadow/NativeSkin");
            Assert.That(native, Is.Not.Null, "Native skin must have been baked, not the procedural fallback.");
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(native), Is.EqualTo("Assets/_Game/Floors/ChildhoodII/Resources/OtherMeEmptyShadow/NativeSkin.asset"));
            var slots = new[] { "00Cloth", "01Void", "02Collar", "03Patch", "04Thread", "05Sleeve", "06Fracture", "07Headphones", "08Metal" };
            Assert.That(native.subMeshCount, Is.EqualTo(slots.Length));
            foreach (int phase in new[] { 0, 2 })
            {
                var f = Create(1);
                Component boss = f.Encounter, hp = Read<Component>(boss, "Health");
                var real = hp.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
                AssertSkin(real, false);
                var hurt = hp.GetComponent<CapsuleCollider>();
                Assert.That(hurt.radius, Is.EqualTo(.57f).Within(.0001f));
                Assert.That(hurt.height, Is.EqualTo(2.12f).Within(.0001f));
                Assert.That(hurt.center, Is.EqualTo(Vector3.up * 1.02f));
                Assert.That(hurt.isTrigger, Is.True);
                int length = phase == 2 ? 5 : 4, move = phase == 2 ? 4 : 2;
                int index = Enumerable.Range(0,length).Single(i => (int)boss.GetType().GetMethod("AttackFor", Members)
                    .Invoke(null, new object[] { 1, phase, i }) == move);
                f.Player.transform.position = f.Center + new Vector3(.3f,.03f,4.1f);
                Start(f, SeedForOtherMeOpener(length,index));
                yield return Until(() => (bool)Call(boss,"FinishIntro"), "real Other Me intro");
                if (phase == 2)
                    Assert.That((bool)Call(hp,"ApplyDamage",Read<float>(hp,"Max")*.71f,Vector3.zero,f.Player.gameObject), Is.True);
                yield return Until(() => Read<int>(boss,"CurrentAttack") >= 0, "seeded mirror attack");
                Assert.That(Read<int>(boss,"CurrentAttack"), Is.EqualTo(move));
                yield return Until(() => boss.GetComponentsInChildren<Transform>().Count(t => t.name=="Cold decoy / no collider")>=2,
                    "actual two cold reflection bodies");
                foreach (var echo in boss.GetComponentsInChildren<Transform>().Where(t=>t.name=="Cold decoy / no collider"))
                {
                    var copy=echo.GetComponentInChildren<SkinnedMeshRenderer>(); Assert.That(copy,Is.Not.Null); AssertSkin(copy,true);
                    Assert.That(echo.GetComponentsInChildren<Collider>(), Is.Empty); Assert.That(echo.GetComponentsInChildren<Light>(),Is.Empty); Assert.That(echo.GetComponentsInChildren<Transform>().All(t=>!t.gameObject.isStatic),Is.True,"Cold reflections are dynamic and cannot contribute to baked lighting.");
                    Assert.That(copy.bones.Single(t=>t.name=="Headband").localScale.sqrMagnitude,Is.LessThan(.001f));
                }
                Assert.That(real.bones.Single(t=>t.name=="Headband").localScale.sqrMagnitude,Is.GreaterThan(.5f));
                // The original splitter bones still drive actual visible weighted fracture geometry.
                if (phase==2) Assert.That(real.bones.Single(t=>t.name=="RibFan").localScale.sqrMagnitude,Is.GreaterThan(.01f));
                var posed = new Mesh();
                try { real.BakeMesh(posed); Assert.That(posed.vertexCount,Is.EqualTo(native.vertexCount)); Assert.That(posed.bounds.size.y,Is.GreaterThan(.2f)); }
                finally { UnityEngine.Object.Destroy(posed); }
                UnityEngine.Object.Destroy(court);court=null;yield return null;
            }
            void AssertSkin(SkinnedMeshRenderer skin,bool echo)
            {
                Assert.That(skin.sharedMesh,Is.SameAs(native));
                Assert.That(skin.bones,Has.Length.EqualTo(37));
                Assert.That(skin.rootBone.name,Is.EqualTo("Pelvis"));
                Assert.That(skin.sharedMaterials,Has.Length.EqualTo(slots.Length));
                Assert.That(skin.sharedMaterials.Distinct().Count(),Is.EqualTo(slots.Length));
                for(int i=0;i<slots.Length;i++)
                {
                    var mat=Resources.Load<Material>("OtherMeEmptyShadow/"+(echo?"Echo_":"Real_")+slots[i]);
                    Assert.That(mat,Is.Not.Null);Assert.That(skin.sharedMaterials[i],Is.SameAs(mat));
                    Assert.That(mat.shader.isSupported,Is.True,mat.name);
                    Assert.That(mat.renderQueue,Is.EqualTo(echo?3000:2000));
                }
                Assert.That(skin.sharedMaterials[1].shader.name,Is.EqualTo("FamilyPortrait/OtherMeVoid"));
                Assert.That(skin.sharedMaterials[1].GetFloat("_Opacity"),Is.EqualTo(echo?.55f:1f).Within(.0001f));
                Assert.That(skin.shadowCastingMode,Is.EqualTo(echo?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On));
            }
        }

        [UnityTest]
        public IEnumerator OtherMeSeededLiveOpenersAndLateReturnNeverDrawPlanarGuides()
        {
            var settings = Game("AccessibilitySettings");
            var flashes = settings.GetProperty("FlashIntensity", Members);
            var effects = settings.GetProperty("EffectsIntensity", Members);
            float oldFlash = (float)flashes.GetValue(null), oldEffects = (float)effects.GetValue(null);
            try
            {
                flashes.SetValue(null, 0f);
                effects.SetValue(null, 1f);
                // All seeded initial moves plus the actual phase-II echo return, not PreviewLabAttack.
                foreach (var sample in new[] { (phase:0,index:0), (phase:0,index:1),
                    (phase:0,index:2), (phase:0,index:3), (phase:2,index:0) })
                {
                    Time.timeScale = 4f;
                    Fixture f = Create(1);
                    Component boss = f.Encounter;
                    f.Player.transform.position = f.Center + new Vector3(.3f, .03f, 4.1f);
                    Start(f, SeedForOtherMeOpener(sample.phase == 2 ? 5 : 4, sample.index));
                    yield return Until(() => (bool)Call(boss, "FinishIntro"), "Other Me normal intro");
                    if (sample.phase == 2)
                    {
                        Component health = Read<Component>(boss, "Health");
                        Assert.That((bool)Call(health, "ApplyDamage", Read<float>(health, "Max") * .71f,
                            Vector3.zero, f.Player.gameObject), Is.True);
                    }
                    Time.timeScale = 2f;
                    int expected = (int)boss.GetType().GetMethod("AttackFor", Members)
                        .Invoke(null, new object[] { 1, sample.phase, sample.index });
                    yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "seeded Other Me attack begins");
                    Assert.That(Read<int>(boss, "CurrentAttack"), Is.EqualTo(expected));
                    float before = Read<float>(f.Player, "Current");
                    bool pre = false, impact = false, solid = false, copies = false, follow = false;
                    float deadline = Time.realtimeSinceStartup + 9f;
                    while (Read<int>(boss, "CurrentAttack") >= 0 && Time.realtimeSinceStartup < deadline)
                    {
                        solid |= AssertOtherMeVolumeOnly(boss);
                        bool released = BossField<bool>(boss, "impact");
                        if (!released)
                        {
                            pre = true;
                            Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(before), "Windup cannot hit.");
                            Assert.That(ActiveShots(f.Pool), Is.Zero, "A planned lane is not a projectile.");
                        }
                        else impact = true;
                        follow |= BossField<bool>(boss, "followReleased");
                        foreach (Transform echo in boss.GetComponentsInChildren<Transform>().Where(x => x.name == "Cold decoy / no collider"))
                        {
                            copies = true;
                            Assert.That(echo.GetComponentsInChildren<Collider>().Length, Is.Zero);
                            var band = echo.GetComponentsInChildren<Transform>().Single(x => x.name == "Headband");
                            Assert.That(band.localScale.sqrMagnitude, Is.LessThan(.001f));
                        }
                        yield return null;
                    }
                    Assert.That(Read<int>(boss, "CurrentAttack"), Is.LessThan(0), "Live move recovers.");
                    Assert.That(pre && impact && solid, Is.True, "Observed actual windup, release and volumetric art.");
                    if (expected is 2 or 4) Assert.That(copies, Is.True, "Real decoy silhouettes remain visible.");
                    if (expected == 4) Assert.That(follow, Is.True, "Actual late return still fires its second beat.");
                    var realBand = Read<Component>(boss, "Health").GetComponentsInChildren<Transform>()
                        .Single(x => x.name == "Headband");
                    Assert.That(realBand.localScale.sqrMagnitude, Is.GreaterThan(.5f), "Real raised headset identity stays intact.");
                    AssertOtherMeVolumeOnly(boss);
                    UnityEngine.Object.Destroy(court);
                    court = null;
                    yield return null;
                }
            }
            finally
            {
                flashes.SetValue(null, oldFlash);
                effects.SetValue(null, oldEffects);
            }
        }

        [UnityTest]
        public IEnumerator OtherMeLockedSweepAndRushStillHitOnlyOnTheirOriginalContact()
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                Time.timeScale = 4f;
                Fixture f = Create(1);
                Component boss = f.Encounter;
                f.Player.transform.position = f.Center + Vector3.forward * 3.8f;
                Start(f, SeedForOtherMeOpener(4, 2)); // Phase zero wheel index two is move three (rush/sweep).
                yield return Until(() => (bool)Call(boss, "FinishIntro"), "intro");
                Time.timeScale = 1f;
                float before = Read<float>(f.Player, "Current");
                yield return Until(() => Read<int>(boss, "CurrentAttack") >= 0, "locked rush/sweep");
                Assert.That(Read<int>(boss, "CurrentAttack"), Is.EqualTo(3));
                var lanes = BossField<Array>(boss, "lanes");
                int count = BossField<int>(boss, "laneCount");
                object Planned(string kind) => Enumerable.Range(0, count).Select(i => lanes.GetValue(i))
                    .Single(l => BossField<object>(l, "Kind").ToString() == kind);
                object sweep = Planned("Strike"), rush = Planned("Rush");
                Vector3 from = BossField<Vector3>(sweep, "From"), to = BossField<Vector3>(sweep, "To");
                Vector3 rushFrom = BossField<Vector3>(rush, "From"), rushTo = BossField<Vector3>(rush, "To");
                Assert.That(BossField<float>(sweep, "Width"), Is.EqualTo(.58f).Within(.00001f));
                Assert.That(BossField<float>(rush, "Width"), Is.EqualTo(.72f).Within(.00001f));
                Vector3 heading = Vector3.ProjectOnPlane(rushTo - rushFrom, Vector3.up).normalized;
                Vector3 target = attempt == 0 ? Vector3.Lerp(from, to, .78f) :
                    attempt == 1 ? rushFrom - heading * 2.5f : rushTo;
                f.Player.transform.position = new Vector3(target.x, f.Center.y + .03f, target.z);
                AssertOtherMeVolumeOnly(boss);
                Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(before));
                yield return Until(() => BossField<bool>(boss, "impact"), "exact locked strike release");
                Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(before - (attempt == 0 ? 1f : 0f)),
                    "Stationary strike contact hits once; a dodge or the distant rush end does not hit at release.");
                yield return Until(() => !BossField<bool>(boss, "rushing"), "actual rush sweep completes");
                Assert.That(Read<float>(f.Player, "Current"), Is.EqualTo(before - (attempt == 1 ? 0f : 1f)),
                    "The running body reaches the far end, without an extra strike or warning-area hit.");
                AssertOtherMeVolumeOnly(boss);
                UnityEngine.Object.Destroy(court);
                court = null;
                yield return null;
            }
        }

        private static bool AssertOtherMeVolumeOnly(Component boss)
        {
            Assert.That(boss.GetComponentsInChildren<Transform>(true).Any(x => x.name == "Boss tells / no hit geometry"),
                Is.False, "Other Me must not allocate the old projected warning mesh.");
            var surface = boss.GetComponentsInChildren<MeshRenderer>(true).SingleOrDefault(x => x.name == "Boss impact effects");
            if (surface == null || !surface.enabled) return false;
            Mesh mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || mesh.vertexCount == 0) return false;
            Assert.That(mesh.subMeshCount, Is.EqualTo(2), "Actual physical solids have their own submesh.");
            Assert.That(mesh.GetIndexCount(0), Is.Zero, "No flat lines, arcs, or floor reticle triangles during combat.");
            Assert.That(mesh.GetIndexCount(1), Is.GreaterThan(0u));
            Assert.That(mesh.bounds.size.y, Is.GreaterThan(.0001f), "Live effect retains geometric depth while fading.");
            return mesh.bounds.size.y > .035f;
        }

        private static T BossField<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Members).GetValue(target);

        private static int SeedForOtherMeOpener(int wheelLength, int wheelIndex)
        {
            for (int i = 0; i < 128; i++)
            {
                uint value = unchecked((uint)i ^ (0xDA9554BFu + 0x9E3779B9u));
                value ^= value >> 16;
                value = unchecked(value * 0x7FEB352Du);
                if (value % 20u % (uint)wheelLength == (uint)wheelIndex) return i;
            }
            throw new InvalidOperationException("No seed starts that Other Me move.");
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
                // Puppet's Flying Dolls are real articulated props with cords;
                // they need not allocate the lazy generic impact mesh at all.
                // The guest instead renders its own sleeve/hand and crawler cues.
                var effects = boss.GetComponentsInChildren<MeshRenderer>(true);
                var physical = effects.Single(model => model.name ==
                    (kind == 0 ? "Boss tells / no hit geometry" : "Uninvited / hands and latch"));
                Assert.That(physical.enabled, Is.False, "Actual summon geometry is cleared after the death pose.");
                Assert.That(effects.Where(model => model.name == "Boss impact effects")
                    .All(model => !model.enabled), Is.True, "Any allocated generic accents are cleared too.");
                Assert.That(models.All(model => !model.gameObject.activeSelf), Is.True,
                    "No articulated summon can reappear during the death pose.");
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
