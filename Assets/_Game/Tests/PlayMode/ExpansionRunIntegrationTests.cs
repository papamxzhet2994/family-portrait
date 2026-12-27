#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionRunIntegrationTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] Passives = { "sound_collapse", "screaming_mirror", "broken_frequency",
            "nervous_system", "dead_channel", "inner_demons", "pressure_point", "damaged_eardrum",
            "aftershock", "uncontrolled_anger", "deep_breath" };
        private GameObject fixture;

        [TearDown]
        public void TearDown()
        {
            if (fixture != null)
                UnityEngine.Object.DestroyImmediate(fixture);
        }

        [Test]
        public void CampaignHandoffPayloadRetainsAllExpandedItemsAndExactActiveCharges()
        {
            var catalog = Resources.Load("ChildhoodRewards/ItemRewardCatalog", Game("Childhood.ItemRewardCatalog"));
            Assert.That(catalog, Is.Not.Null);
            foreach (string active in new[] { "dead_pixels", "memory_loss" })
            {
                var old = Player("Before the hatch", new Vector3(-3f, 0f, 0f));
                foreach (string id in Passives)
                {
                    Assert.That(Call(old, "EquipItem", id), Is.True, id);
                    Assert.That(Call(old, "EquipItem", id), Is.False, "Cannot stack the identical pickup.");
                }
                var definition = Call(catalog, "FindActive", active);
                Assert.That(definition, Is.Not.Null);
                int capacity = (int)Property(definition, "Capacity");
                int remaining = Mathf.Max(0, capacity - 1);
                Call(old, "EquipActiveItem", definition, remaining);
                object checkpoint = Call(old, "CaptureCheckpoint");

                var arrived = Player("After the hatch", new Vector3(3f, 0f, 0f));
                Assert.That(Call(arrived, "CanRestoreCheckpoint", checkpoint), Is.True);
                Call(arrived, "RestoreCheckpoint", checkpoint);
                foreach (var id in Passives)
                    Assert.That(Call(arrived, "OwnsItem", id), Is.True, id);
                Assert.That(Property(Property(arrived, "ActiveItem"), "Id"), Is.EqualTo(active));
                Assert.That(Property(arrived, "ActiveCharges"), Is.EqualTo(remaining));
            }
        }

        [UnityTest]
        public IEnumerator ExistingBuildAndBoundedExtraPulsesCannotFeedPressureHitStack()
        {
            var player = Player("Player", Vector3.zero);
            var target = Place("Enemy", Vector3.forward * 3.2f).AddComponent(Game("Enemies.Stage02Enemy"));
            var health = (Component)Property(target, "EnemyHealth");
            Call(health, "Configure", 75f, 0f);
            var pool = Place("Shared pulse pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            foreach (string id in new[] { "pressure_point", "damaged_eardrum", "feedback", "chorus",
                         "delay", "resonance", "broken_speaker", "loose_tooth" })
                Assert.That(Call(player, "EquipItem", id), Is.True, id);
            Call(player, "SetRoomBattle", true);
            Physics.SyncTransforms();

            object Stats() => Property(player, "Stats");
            Vector3 at = player.transform.position + Vector3.up * .86f;
            float start = (float)Property(health, "Current");
            var mask = (LayerMask)(~0);

            Assert.That(Call(pool, "SpawnExpansionPulse", at, Vector3.forward, player.gameObject, Stats(), mask), Is.True);
            yield return Until(() => (float)Property(health, "Current") < start);
            Assert.That(Field(player, "pressureStacks"), Is.EqualTo(0), "An extra hits but is never a primary proc source.");

            Call(pool, "SpawnExpansionPrimary", at, Vector3.forward, player.gameObject, Stats(), false, mask,
                2, false, true, true, true, false);
            yield return Until(() => (int)Field(player, "pressureStacks") == 1);
            Assert.That(Field(player, "pressureTarget"), Is.SameAs(health));
            Call(player, "SetRoomBattle", false);
            Assert.That(Field(player, "pressureStacks"), Is.EqualTo(0), "Room trackers cannot escape to the next floor.");
        }

        [TestCase(0f, 2.176f, 3.6f, .18f)]
        [TestCase(1f, 12.32f, 10.08f, .52f)]
        public void DeepBreathPiercesOncePerTargetAndRespectsWalls(float charge, float damage, float range, float duration)
        {
            var player = Player("Player", Vector3.zero);
            var pool = Place("Pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            Call(player, "EquipItem", "deep_breath");
            Call(player, "SetRoomBattle", true);
            Component Target(float z)
            {
                var body = Place("Enemy", Vector3.forward * z + Vector3.up * .63f);
                body.AddComponent<SphereCollider>().radius = .16f;
                body.AddComponent<BoxCollider>().size = Vector3.one * .23f;
                var hp = body.AddComponent(Game("Combat.Health"));
                Call(hp, "Configure", 50f, 0f);
                return hp;
            }

            var first = Target(1.3f);
            var second = Target(2.5f);
            var behind = Target(3.55f);
            var atLimit = Target(range - .15f);
            var outside = Target(range + 1.4f);
            var wall = Place("Wall", Vector3.forward * 3f);
            wall.AddComponent<BoxCollider>().size = new Vector3(3f, 4f, .12f);
            Physics.SyncTransforms();

            Call(player, "UpdateBreath", true, true);
            player.GetType().GetProperty("BreathCharge", Members).SetValue(player, charge);
            Call(player, "UpdateBreath", false, false);
            Call(player, "LateUpdate");
            Assert.That((float)Field(player, "breathDuration"), Is.EqualTo(duration).Within(.001f));
            var stream = Field(player, "breath");
            Assert.That((float)Field(Field(stream, "wave"), "Range"), Is.EqualTo(range).Within(.001f));
            void Flow() => Call(stream, "Flow", player.transform.position + Vector3.up, .5f, ~0);
            float Lost(Component victim) => 50f - (float)Property(victim, "Current");
            Flow();
            Flow();
            Assert.That(Lost(first), Is.EqualTo(damage).Within(.001f));
            Assert.That(Lost(second), Is.EqualTo(damage).Within(.001f));
            Assert.That(Lost(behind), Is.Zero, "A collider inside the end cap but behind cover must be safe.");
            wall.SetActive(false);
            Physics.SyncTransforms();
            Flow();
            Assert.That(Lost(atLimit), Is.EqualTo(damage).Within(.001f));
            Assert.That(Lost(outside), Is.Zero);
            Assert.That(Lost(first), Is.EqualTo(damage).Within(.001f));
            Assert.That(Active((Array)Field(pool, "projectiles")), Is.Zero, "No regular bullet on release.");
            Call(player, "SetRoomBattle", false);
            Assert.That(Property(player, "BreathActive"), Is.False);
        }

        [Test]
        public void ToothCountsSurvivingHitsInThisFightAndUsesDamageDealt()
        {
            var player = Player("Player", Vector3.zero);
            var target = Place("Target", Vector3.forward * 3f).AddComponent(Game("Combat.Health"));
            Call(target, "Configure", 50f, 0f);
            Call(player, "EquipItem", "loose_tooth");
            Call(player, "SetRoomBattle", true);
            void Hit() => Call(player, "TryQueueToothPulse", target, target.transform.position, 5f);
            Hit();
            Hit();
            Assert.That((float)Field(player, "toothAt"), Is.Negative);
            Call(player, "SetRoomBattle", false);
            Call(player, "SetRoomBattle", true);
            Hit();
            Hit();
            Assert.That((float)Field(player, "toothAt"), Is.Negative);
            Hit();
            Assert.That((float)Field(player, "toothAt"), Is.GreaterThan(Time.time));
            Assert.That(Field(player, "toothDamage"), Is.EqualTo(2f));
            Call(player, "SetRoomBattle", false);
            Assert.That((float)Field(player, "toothAt"), Is.Negative);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NervesTradeReachForCadenceInEitherEquipOrder(bool reversed)
        {
            var player = Player("Player", Vector3.zero);
            var pool = Place("Pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            Call(player, "EquipItem", reversed ? "broken_jaw" : "nervous_system");
            Call(player, "EquipItem", "broken_glasses");
            Call(player, "EquipItem", reversed ? "nervous_system" : "broken_jaw");
            Call(player, "SetRoomBattle", true);
            float Stat(string name) => (float)Field(Property(player, "Stats"), name);
            float rate = Stat("FireRate");
            Assert.That(Stat("Range"), Is.EqualTo(7f).Within(.001f));
            for (int i = 0; i < 10; i++)
                Call(player, "FireExpansionExtras", player.transform.position, Vector3.forward, Property(player, "Stats"));
            Assert.That(Stat("Range"), Is.EqualTo(4.9f).Within(.001f));
            Assert.That(Stat("FireRate"), Is.EqualTo(rate * 1.42f).Within(.001f));
            Call(player, "SetRoomBattle", false);
            Assert.That(Stat("FireRate"), Is.EqualTo(rate));
            Assert.That(Stat("Range"), Is.EqualTo(7f).Within(.001f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StoredScreamDischargesNoiseOnceAndOnlyClearsNearbyHostiles(bool timerReady)
        {
            var player = Player("Player", Vector3.zero);
            var health = Property(player, "Health");
            var pool = Place("Pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            Call(player, "EquipItem", "white_noise");
            Call(player, "EquipItem", "screaming_inside");
            Call(player, "SetRoomBattle", true);
            var foe = Place("Shooter", Vector3.forward * 5f);
            var shot = Enum.Parse(Game("Combat.HostileShot"), "Shard");
            foreach (float distance in new[] { 1f, 2f })
                Call(pool, "SpawnEnemy", player.transform.position + Vector3.forward * distance, Vector3.back,
                    foe, 1f, 4f, 8f, 1f, shot, .18f, 0f);
            void Fire()
            {
                object stats = Property(player, "Stats");
                Call(player, "TakeStoredScream", stats, Field(stats, "Damage"));
                Call(player, "ReleaseWhiteNoise", Vector3.forward, stats);
            }
            Assert.That(Call(health, "TrySpendHealth", 1f, 1f), Is.True);
            Fire();
            Assert.That(Property(player, "LastShotWhiteNoise"), Is.False);
            if (timerReady)
                Call(player, "TickWhiteNoise", 5f);
            Assert.That(Call(health, "ApplyDamage", 1f, Vector3.zero, foe), Is.True);
            Assert.That(Call(health, "ApplyDamage", 1f, Vector3.zero, foe), Is.False);
            Fire();
            Assert.That(Property(player, "LastShotStoredScream"), Is.EqualTo(.2f));
            Assert.That(Property(player, "WhiteNoiseCharge"), Is.EqualTo(0f));
            var slots = (Array)Field(pool, "projectiles");
            Assert.That(Active(slots), Is.EqualTo(7), "Six pulses plus the distant projectile.");
            Assert.That(Call(pool, "ClearHostileAt", player.transform.position, 1.65f), Is.EqualTo(0));
            Fire();
            Assert.That(Property(player, "LastShotWhiteNoise"), Is.False);
            Assert.That(Active(slots), Is.EqualTo(7));
        }

        [Test]
        public void WaveringLeadSplitsAtFirstWallWithoutSpendingAnExtraReflection()
        {
            var player = Player("Player", Vector3.zero);
            var pool = Place("Pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            foreach (float z in new[] { 2f, -1f })
                Place("Wall", Vector3.forward * z).AddComponent<BoxCollider>().size = new Vector3(8f, 3f, .2f);
            Physics.SyncTransforms();
            var stats = Property(player, "Stats");
            Call(pool, "SpawnExpansionPrimary", player.transform.position + Vector3.up, Vector3.forward,
                player.gameObject, stats, false, (LayerMask)(~0), 2, false, false, false, false, true);
            var shots = (Array)Field(pool, "projectiles");
            foreach (Component lead in shots)
            {
                if (!lead.gameObject.activeSelf)
                    continue;
                Assert.That(Call(lead, "AdvanceFlight", 3f), Is.True);
                Assert.That(Field(lead, "bouncesLeft"), Is.EqualTo(1));
                var extras = (Array)Field(pool, "expansionProjectiles");
                Assert.That(Active(extras), Is.EqualTo(2));
                foreach (Component pulse in extras)
                {
                    if (!pulse.gameObject.activeSelf)
                        continue;
                    Assert.That(Field(pulse, "expansionPrimary"), Is.False);
                    Assert.That((float)Field(pulse, "power"), Is.EqualTo(.45f * (float)Field(stats, "Damage")).Within(.001f));
                    Assert.That(Mathf.Abs(((Vector3)Field(pulse, "forward")).x), Is.GreaterThan(.99f));
                }
                Assert.That(Call(lead, "AdvanceFlight", 4f), Is.True);
                Assert.That(Field(lead, "bouncesLeft"), Is.EqualTo(0));
                Assert.That(Active(extras), Is.EqualTo(2));
                return;
            }
            Assert.Fail("No primary was fired.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChargedPedalClipIsBoundedAndReusedSlotsDoNotKeepVoice(bool wallAfterFirst)
        {
            var player = Player("Player", Vector3.zero);
            var pool = Place("Pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            Call(player, "ConfigureStage", pool, null);
            Call(player, "EquipItem", "overdrive");
            Call(player, "EquipItem", "distortion");
            var signal = Property(Property(player, "Board"), "Main");
            var voice = Activator.CreateInstance(Game("Combat.PedalVoice"), Members, null,
                new object[] { signal, false, true, 0 }, null);
            Assert.That(Field(voice, "StrongClip"), Is.True);

            Component Target(float z)
            {
                var enemy = Place("Target", Vector3.forward * z).AddComponent(Game("Enemies.Stage02Enemy"));
                ((Behaviour)enemy).enabled = false;
                var health = (Component)Property(enemy, "EnemyHealth");
                Call(health, "Configure", 50f, 0f);
                return health;
            }
            var first = Target(2f);
            var second = Target(4f);
            var third = Target(6f);
            if (wallAfterFirst)
                Place("Wall", Vector3.forward * 3f).AddComponent<BoxCollider>().size = new Vector3(8f, 3f, .16f);
            Physics.SyncTransforms();
            var at = player.transform.position + Vector3.up;
            var stats = Property(player, "Stats");
            float damage = (float)Field(stats, "Damage");
            var mask = (LayerMask)(~0);
            Call(pool, "SpawnPedalVoice", at, Vector3.forward, player.gameObject, stats, false, mask,
                voice, 0, false, true, false, false, false, false);
            var slots = (Array)Field(pool, "projectiles");
            Component lead = null;
            foreach (Component shot in slots)
                if (shot.gameObject.activeSelf) { lead = shot; break; }
            Assert.That(lead, Is.Not.Null);

            Assert.That(Call(lead, "AdvanceFlight", 3f), Is.True);
            Assert.That(Field(lead, "spentClip"), Is.True);
            Assert.That(Field(lead, "clippedEnemy"), Is.SameAs(first));
            Assert.That(Field(lead, "motion").ToString(), Is.EqualTo("Flight"));
            Assert.That(Property(first, "Current"), Is.EqualTo(50f - damage).Within(.001f));
            Assert.That(Call(lead, "AdvanceFlight", 5f), Is.True);
            Assert.That(Field(lead, "motion").ToString(), Is.EqualTo("Impact"));
            Assert.That(Property(first, "Current"), Is.EqualTo(50f - damage).Within(.001f));
            Assert.That(Property(second, "Current"), Is.EqualTo(wallAfterFirst ? 50f : 50f - damage * .60f).Within(.001f));
            Assert.That(Property(third, "Current"), Is.EqualTo(50f));

            // Reuse the exact object, not just another pool slot.
            lead.gameObject.SetActive(false);
            var hostileStyle = Enum.Parse(Game("Combat.HostileShot"), "Shard");
            Call(lead, "Launch", at, Vector3.forward, player.gameObject, damage, 10f, 8f, .2f, 0f,
                false, false, 0, hostileStyle, 0f, 0, false, false, false, false, false, false);
            Assert.That(Field(lead, "spentClip"), Is.False);
            Assert.That(Field(lead, "clippedEnemy"), Is.Null);
            Assert.That(Field(Field(lead, "voice"), "StrongClip"), Is.False);
        }

        [Test]
        public void CrowdedSecondaryPulsesCannotReserveExistingScreamOrEnemySlots()
        {
            var player = Player("Player", Vector3.zero);
            var foe = Place("Volley source", Vector3.forward * 10f);
            var pool = Place("Shared pulse pool", Vector3.zero).AddComponent(Game("Combat.ProjectilePool"));
            object stats = Property(player, "Stats");
            Vector3 at = player.transform.position + Vector3.up * .86f;
            var mask = (LayerMask)0;
            var ordinary = (Array)Field(pool, "projectiles");
            int extras = Mathf.Clamp(ordinary.Length / 5, 2, 12);
            Assert.That(Field(pool, "expansionProjectiles"), Is.Null, "Don't allocate additional shots for the base build.");
            for (int i = 0; i < extras; i++)
                Assert.That(Call(pool, "SpawnExpansionPulse", at, Vector3.forward, player.gameObject, stats, mask), Is.True);
            Assert.That(Call(pool, "SpawnExpansionPulse", at, Vector3.forward, player.gameObject, stats, mask), Is.False);
            var secondary = (Array)Field(pool, "expansionProjectiles");
            Assert.That(Active(secondary), Is.EqualTo(extras));
            Assert.That(Active(ordinary), Is.Zero);

            for (int i = 1; i < ordinary.Length; i++)
                Call(pool, "SpawnPlayer", at, Vector3.forward, player.gameObject, stats, false, mask,
                    0, false, false, false, false, false, false);
            var shot = Enum.Parse(Game("Combat.HostileShot"), "Shard");
            Call(pool, "SpawnEnemy", foe.transform.position + Vector3.up * .8f, Vector3.back, foe,
                1f, 4f, 8f, 1f, shot, .18f, 0f);
            Assert.That(Active(ordinary), Is.EqualTo(ordinary.Length), "The original capacity remains usable.");

            Call(pool, "Clear", true);
            Assert.That(Active(ordinary), Is.EqualTo(ordinary.Length - 1));
            Assert.That(Active(secondary), Is.EqualTo(extras), "A hostile-only clear leaves friendly extra waves alone.");
            Call(pool, "Clear", false);
            Assert.That(Active(ordinary) + Active(secondary), Is.Zero);
        }

        [Test]
        public void RejectedNewActiveHasAReasonWithoutSpendingACharge()
        {
            var actor = Game("Childhood.Stage02Run");
            var refusal = actor.GetMethod("ExpansionItemRefusal", Members);
            Type kind = Game("Childhood.ActiveItemKind");
            object memory = Enum.Parse(kind, "MemoryLoss");
            object freeze = Enum.Parse(kind, "DeadPixels");
            Assert.That(refusal.Invoke(null, new object[] { memory, 2, 3, false, false }), Is.EqualTo("Мало зарядов"));
            Assert.That(refusal.Invoke(null, new object[] { memory, 3, 3, true, false }), Is.EqualTo("Сначала зачисти"));
            Assert.That(refusal.Invoke(null, new object[] { memory, 3, 3, false, false }), Is.EqualTo("Нет награды для замены"));
            Assert.That(refusal.Invoke(null, new object[] { freeze, 4, 2, true, false }), Is.EqualTo("Нет летящих снарядов"));
            Assert.That(refusal.Invoke(null, new object[] { memory, 0, 3, false, true }), Is.EqualTo("Уже использовано"));
        }

        private static int Active(Array values)
        {
            int n = 0;
            foreach (Component projectile in values)
                if (projectile.gameObject.activeSelf)
                    n++;
            return n;
        }

        private IEnumerator Until(Func<bool> done)
        {
            float until = Time.realtimeSinceStartup + 4f;
            while (!done() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(done(), Is.True);
        }

        private GameObject Place(string name, Vector3 local)
        {
            if (fixture == null)
            {
                fixture = new GameObject("Expansion integration fixture");
                fixture.transform.position = new Vector3(750f, 0f, 750f);
            }
            var actor = new GameObject(name);
            actor.transform.SetParent(fixture.transform, false);
            actor.transform.localPosition = local;
            return actor;
        }

        private Component Player(string name, Vector3 local)
        {
            var actor = Place(name, local);
            var player = actor.AddComponent(Game("Combat.PlayerCombat"));
            ((Behaviour)actor.GetComponent(Game("Characters.GameplayHeroMotor"))).enabled = false;
            return player;
        }

        private static Type Game(string name) => Type.GetType($"FamilyPortrait.{name}, Assembly-CSharp", true);
        private static object Property(object target, string name) =>
            target.GetType().GetProperty(name, Members).GetValue(target);
        private static object Field(object target, string name) =>
            target.GetType().GetField(name, Members).GetValue(target);
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);
    }
}
#endif
