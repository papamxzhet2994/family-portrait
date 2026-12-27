using System;
using System.Reflection;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIEnemyTuningTests
    {
        private static (float hp, float speed, float tell, float rest, float shove, float impulse) Read(string archetype)
        {
            var enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", throwOnError: true);
            var method = enemy.GetMethod("FirstFloorTuning", BindingFlags.Static | BindingFlags.NonPublic);
            var kind = Enum.Parse(enemy.GetNestedType("Archetype"), archetype);
            return ((float, float, float, float, float, float))method.Invoke(null, new[] { kind });
        }

        private static object BaseStats => CombatType("PlayerStatValues").GetProperty("Defaults").GetValue(null);
        private static float BaseDamage => (float)CombatType("PlayerStatValues").GetField("Damage").GetValue(BaseStats);

        [TestCase("Whisper", 3)]
        [TestCase("Watcher", 3)]
        [TestCase("Toy", 4)]
        [TestCase("Crawler", 2)]
        [TestCase("Mockery", 4)]
        [TestCase("Tantrum", 5)]
        [TestCase("Mite", 1)]
        [TestCase("Fly", 2)]
        [TestCase("Dustling", 2)]
        [TestCase("WindUp", 2)]
        [TestCase("Tick", 2)]
        [TestCase("Spitter", 2)]
        [TestCase("Popper", 2)]
        [TestCase("Splitter", 2)]
        [TestCase("SplitterWhelp", 1)]
        public void NormalBaseScreamBreakpointsAndReactionTime(string kind, int baseHits)
        {
            var e = Read(kind);
            Assert.That(Math.Ceiling(e.hp / BaseDamage), Is.EqualTo(baseHits));
            Assert.That(e.speed, Is.InRange(.85f, 3f));
            Assert.That(e.tell, Is.InRange(.35f, .85f));
            Assert.That(e.rest, Is.GreaterThanOrEqualTo(.5f));
            Assert.That(e.shove, Is.InRange(.8f, 2.6f));
            Assert.That(e.impulse, Is.InRange(.65f, 1.25f));
        }

        [TestCase("", 3.2f, 2f, 36)]
        [TestCase("mothers_sweater,old_backpack,unsent_message", 3.2f, 2f, 36)]
        [TestCase("broken_microphone", 3.84f, 2f, 32)]
        [TestCase("broken_microphone,distortion,delay", 4.422f, 2.1f, 29)]
        [TestCase("broken_microphone,distortion,fuzz,mute", 7.945f, 1.276f, 18)]
        public void PrimaryScreamBreakpointsAcrossTheFullUntieredRoster(string items, float damage, float rate, int hits)
        {
            // Sum one-target hit counts, not DPS, number of enemies per room, or a simulated fight.
            var type = CombatType("RunItemLoadout");
            object loadout = Activator.CreateInstance(type, nonPublic: true);
            foreach (string item in items.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                Assert.That(type.GetMethod("TryEquip", Instance).Invoke(loadout, new object[] { item }), Is.True, item);
            object stats = type.GetMethod("Resolve", Instance).Invoke(loadout, new[] { BaseStats,
                Activator.CreateInstance(CombatType("StatModifiers")), Activator.CreateInstance(CombatType("RunItemContext")) });
            float shot = (float)stats.GetType().GetField("Damage").GetValue(stats);
            Assert.That(shot, Is.EqualTo(damage).Within(.0001f));
            Assert.That(stats.GetType().GetField("FireRate").GetValue(stats), Is.EqualTo(rate).Within(.0001f));
            Assert.That(HitsAcrossRoster(shot), Is.EqualTo(hits));
        }

        [Test]
        public void CloseRangeAndFocusedFireKeepTheirOwnBreakpoints()
        {
            var combat = CombatType("PlayerCombat");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var eardrum = combat.GetMethod("EardrumMultiplier", flags);
            var pressure = combat.GetMethod("PressureMultiplier", flags);
            float near = (float)eardrum.Invoke(null, new object[] { .60f });
            float far = (float)eardrum.Invoke(null, new object[] { 8f });
            float maxFocus = (float)pressure.Invoke(null, new object[] { 3, false });
            Assert.That(HitsAcrossRoster(BaseDamage * near), Is.EqualTo(26));
            Assert.That(near, Is.EqualTo(1.62f).Within(.0001f));
            Assert.That(far, Is.EqualTo(.75f).Within(.0001f));
            Assert.That(HitsAcrossRoster(BaseDamage * far), Is.EqualTo(47));
            Assert.That(maxFocus, Is.EqualTo(1.345f).Within(.0001f));
            Assert.That(pressure.Invoke(null, new object[] { 0, false }), Is.EqualTo(1f));
        }

        [TestCase(2.85f, 1.65f, 1f)]
        [TestCase(5.5f, -.6f, 1f)]
        [TestCase(5.5f, .48f, 1f)]
        [TestCase(5.5f, 1.65f, .71f)]
        [TestCase(8f, 1.65f, 1f)]
        public void PackOnlyBrakesALeadInTheOpenApproach(float distance, float lag, float pace)
        {
            Assert.That(PackValue("PackApproachPace", distance, lag), Is.EqualTo(pace).Within(.0001f));
        }

        [TestCase(2.6f, 1f)]
        [TestCase(4.3f, 0f)]
        [TestCase(5f, 0f)]
        public void PackLosesItsLinkToDistantPeers(float gap, float link)
        {
            Assert.That(PackValue("PackPaceLink", gap * gap), Is.EqualTo(link).Within(.0001f));
        }

        private static float PackValue(string method, params object[] args) =>
            (float)Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true)
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);

        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type CombatType(string name) =>
            Type.GetType($"FamilyPortrait.Combat.{name}, Assembly-CSharp", throwOnError: true);

        private static int HitsAcrossRoster(float damage)
        {
            int hits = 0;
            foreach (string kind in new[] { "Whisper", "Watcher", "Toy", "Crawler", "Mockery", "Tantrum", "Mite",
                "Fly", "Dustling", "WindUp", "Tick", "Spitter", "Popper", "Splitter" })
                hits += (int)Math.Ceiling(Read(kind).hp / damage);
            return hits;
        }

        [TestCase("Puppet")]
        [TestCase("Hollow")]
        [TestCase("Twins")]
        [TestCase("Grudge")]
        [TestCase("Reflection")]
        [TestCase("BrokenDoll")]
        public void SecondFloorArchetypesDoNotHaveAReplacementProfile(string kind) =>
            Assert.That(Read(kind).hp, Is.Zero);
    }
}
