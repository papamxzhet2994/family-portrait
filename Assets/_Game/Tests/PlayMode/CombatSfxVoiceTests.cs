#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;

namespace FamilyPortrait.Tests
{
    public sealed class CombatSfxVoiceTests
    {
        private static readonly MethodInfo SelectVoice = Type.GetType(
            "FamilyPortrait.Audio.Stage02Audio, Assembly-CSharp", true).GetMethod(
                "FreeAccentVoice", BindingFlags.Static | BindingFlags.NonPublic);

        [TestCase(4)]
        [TestCase(10)]
        [TestCase(20)]
        public void SameFrameAccentFloodLeavesTwoVoicesFree(int count)
        {
            uint busy = 0u;
            for (int i = 0; i < count - 2; i++)
            {
                Assert.That(Select(count, busy), Is.EqualTo(i));
                busy |= 1u << i;
            }
            for (int i = 0; i < 32; i++)
                Assert.That(Select(count, busy), Is.EqualTo(-1));
            // An accent may reclaim a voice that has ended, never a busy one.
            busy &= ~(1u << 1);
            Assert.That(Select(count, busy), Is.EqualTo(1));
        }

        private static int Select(int count, uint busy) => (int)SelectVoice.Invoke(null, new object[] { count, busy });
    }
}
#endif
