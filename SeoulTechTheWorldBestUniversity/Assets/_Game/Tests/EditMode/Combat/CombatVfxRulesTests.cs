using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class CombatVfxRulesTests
    {
        [TestCase(1, 1)]
        [TestCase(5, 100)]
        [TestCase(int.MaxValue, int.MaxValue)]
        public void ShowsHitEffect_HpLeftPositive_ReturnsTrue(int damage, int hpLeft)
        {
            Assert.That(CombatVfxRules.ShowsHitEffect(damage, hpLeft), Is.True);
        }

        [TestCase(1)]
        [TestCase(999)]
        public void ShowsHitEffect_KillingBlow_ReturnsFalse(int damage)
        {
            // 처치 타격(hpLeft = 0)은 바로 뒤 EnemyKilled가 사망 효과를 낸다(겹침 방지).
            Assert.That(CombatVfxRules.ShowsHitEffect(damage, 0), Is.False);
        }

        [TestCase(0, 5)]
        [TestCase(-1, 5)]
        [TestCase(int.MinValue, 0)]
        public void ShowsHitEffect_DamageBelowOne_ThrowsArgumentOutOfRange(int damage, int hpLeft)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => CombatVfxRules.ShowsHitEffect(damage, hpLeft));
            Assert.That(e.ParamName, Is.EqualTo("damage"));
        }

        [TestCase(1, -1)]
        [TestCase(10, int.MinValue)]
        public void ShowsHitEffect_NegativeHpLeft_ThrowsArgumentOutOfRange(int damage, int hpLeft)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => CombatVfxRules.ShowsHitEffect(damage, hpLeft));
            Assert.That(e.ParamName, Is.EqualTo("hpLeft"));
        }

        [TestCase(16, 32)]
        [TestCase(8, 16)]
        [TestCase(1, 2)]
        [TestCase(0, 1)]
        [TestCase(5, 5)]
        [TestCase(256, 256)]
        [TestCase(256, 10000)]
        public void AreLimitsValid_InRange_ReturnsTrue(int prewarm, int maxActive)
        {
            Assert.That(CombatVfxRules.AreLimitsValid(prewarm, maxActive), Is.True);
        }

        [TestCase(0, 0)]
        [TestCase(0, -1)]
        [TestCase(-1, 10)]
        [TestCase(257, 1000)]
        [TestCase(6, 5)]
        public void AreLimitsValid_OutOfRange_ReturnsFalse(int prewarm, int maxActive)
        {
            Assert.That(CombatVfxRules.AreLimitsValid(prewarm, maxActive), Is.False);
        }

        [TestCase(16, 32, 16, 32)]
        [TestCase(-3, 4, 0, 4)]
        [TestCase(20, 10, 10, 10)]
        [TestCase(300, 1000, 256, 1000)]
        [TestCase(5, 0, 1, 1)]
        [TestCase(-1, -5, 0, 1)]
        public void ClampLimits_ProducesValidLimits(int prewarm, int maxActive, int expectedPrewarm, int expectedMaxActive)
        {
            CombatVfxRules.ClampLimits(ref prewarm, ref maxActive);

            Assert.That(prewarm, Is.EqualTo(expectedPrewarm));
            Assert.That(maxActive, Is.EqualTo(expectedMaxActive));
            Assert.That(CombatVfxRules.AreLimitsValid(prewarm, maxActive), Is.True);
        }
    }
}
