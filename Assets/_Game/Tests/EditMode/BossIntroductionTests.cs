using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class BossIntroductionTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly Type Hud = Type.GetType("FamilyPortrait.Childhood.Stage02Hud, Assembly-CSharp", true);
        private static readonly Type Intro = Type.GetType("FamilyPortrait.Childhood.BossIntroduction, Assembly-CSharp", true);

        [TestCase("ChildhoodI/dinner-arena", 0, "БОЛЬШОЙ РОТ")]
        [TestCase("ChildhoodI/mr-cuddles-arena", 1, "МИСТЕР ОБНИМАШКА")]
        [TestCase("ChildhoodI/no-signal-arena", 2, "НЕТ СИГНАЛА")]
        [TestCase("ChildhoodII/ch2-puppet-master", 3, "КУКЛОВОД")]
        [TestCase("ChildhoodII/ch2-other-me", 4, "ДРУГОЙ Я")]
        [TestCase("ChildhoodII/ch2-uninvited", 5, "НЕЗВАНЫЙ")]
        public void ArenaUsesItsOwnCaptionAndPortrait(string arena, int cell, string title)
        {
            string[] parts = arena.Split('/');
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/_Game/Floors/{parts[0]}/Rooms/{parts[1]}.prefab");
            var boss = room.GetComponentsInChildren<MonoBehaviour>(true).Single(c =>
                c != null && c.GetType().BaseType?.Name == "BossEncounter");
            var id = boss.GetType().GetProperty("EncounterId").GetValue(boss);
            Assert.That(Hud.GetMethod("BossName", Static).Invoke(null, new object[] { boss }), Is.EqualTo(title));
            var index = (int)Hud.GetMethod("BossIndex", Static).Invoke(null, new[] { id }) - 16;
            var uv = (Rect)Intro.GetMethod("PortraitRect", Static).Invoke(null, new object[] { index });
            Assert.That(uv.center.x, Is.EqualTo((cell % 3 + .5f) / 3).Within(.0001f));
            Assert.That(uv.center.y, Is.EqualTo(cell < 3 ? .75f : .25f).Within(.0001f));
            Assert.That(uv.width, Is.InRange(.32f, 1f / 3));
            Assert.That(uv.height, Is.InRange(.48f, .5f));
        }

        [Test]
        public void PaperAndPortraitsAreAvailableInPlayerResources()
        {
            var atlas = Resources.Load<Texture2D>("BossIntro/Nightmares");
            Assert.That(atlas.width, Is.EqualTo(1536));
            Assert.That(atlas.height, Is.EqualTo(1024));
            Assert.That(Resources.Load<Texture2D>("BossIntro/Adam"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("BossIntro/Wallpaper"), Is.Not.Null);
            var paper = Resources.Load<Material>("BossIntro/TornPaper");
            Assert.That(paper.shader.name, Is.EqualTo("FamilyPortrait/UI/TornPaper"));
            Assert.That(ShaderUtil.ShaderHasError(paper.shader), Is.False);
            var charcoal = Resources.Load<Material>("BossIntro/Charcoal");
            Assert.That(charcoal.shader, Is.EqualTo(paper.shader));
            Assert.That(charcoal.IsKeywordEnabled("_PORTRAIT_ON"), Is.True);
        }
    }
}
