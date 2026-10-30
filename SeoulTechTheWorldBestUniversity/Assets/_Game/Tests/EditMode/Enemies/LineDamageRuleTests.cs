using System;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    // 10/30: 보스가 방어선에 닿으면 남은 체력과 관계없이 게임 오버.
    public class LineDamageRuleTests
    {
        [TestCase(1)]
        [TestCase(3)]
        public void For_Normal_UsesLineDamage(int lineDamage)
        {
            Assert.That(LineDamageRule.For(false, lineDamage), Is.EqualTo(lineDamage));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void For_Boss_IsLethal(int lineDamage)
        {
            Assert.That(LineDamageRule.For(true, lineDamage), Is.EqualTo(LineDamageRule.Lethal));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(1000)]
        public void For_Boss_KillsPlayerAtAnyMaxHp(int maxHp)
        {
            var health = new PlayerHealth(maxHp);
            bool died = false; health.Died += () => died = true;
            health.TryDamage(LineDamageRule.For(true, 3));
            Assert.That(health.IsDead, Is.True);
            Assert.That(died, Is.True);
        }

        [Test]
        public void For_Normal_DoesNotKillHealthyPlayer()
        {
            var health = new PlayerHealth(5);
            health.TryDamage(LineDamageRule.For(false, 1));
            Assert.That(health.Current, Is.EqualTo(4));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void For_InvalidLineDamage_Throws(int lineDamage)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LineDamageRule.For(false, lineDamage));
            Assert.Throws<ArgumentOutOfRangeException>(() => LineDamageRule.For(true, lineDamage));
        }
    }
}
