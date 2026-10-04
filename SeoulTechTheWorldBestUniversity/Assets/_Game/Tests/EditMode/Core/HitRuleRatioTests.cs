using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    // 10/5 T46: 약한 탄 피해 비율을 에셋 값으로 뺐다. 기본 0.5는 예전 규칙 max(1, 위력 ÷ 2)와 정수 결과까지 같아야 한다.
    public class HitRuleRatioTests
    {
        private static readonly int[] Hps = { 1, 2, 3, 4, 7, 8, 50, 99, 100, 101, 150, 199, 200, 201, 1000, int.MaxValue };

        // ⓐ 위력 1~200 × HP 여러 값: 비율 0.5 = 예전 규칙, 인자 2개 Resolve도 같음.
        [Test] public void HalfRatio_SameAsOldRule_Power1To200()
        {
            for (int power = 1; power <= 200; power++)
                foreach (int hp in Hps)
                {
                    var old = OldRule(power, hp);
                    AssertSame(HitRule.Resolve(power, hp, 0.5f), old, power, hp);
                    AssertSame(HitRule.Resolve(power, hp), old, power, hp);
                }
        }

        [TestCase(int.MaxValue - 1, int.MaxValue)] [TestCase(int.MaxValue - 2, int.MaxValue)] [TestCase(1_000_001, 2_000_000)] [TestCase(16_777_217, int.MaxValue)]
        public void HalfRatio_SameAsOldRule_LargePower(int power, int hp)
            => AssertSame(HitRule.Resolve(power, hp, HitRule.DefaultWeakHitRatio), OldRule(power, hp), power, hp);

        [TestCase(10, 100, 0.7f, 7)] [TestCase(9, 100, 0.7f, 6)] [TestCase(10, 100, 1f, 10)] [TestCase(10, 100, 0f, 1)] [TestCase(1, 100, 0.25f, 1)] [TestCase(40, 100, 0.25f, 10)]
        public void OtherRatio_FloorOfPowerTimesRatio_AtLeastOne(int power, int hp, float ratio, int damage)
        {
            HitResult r = HitRule.Resolve(power, hp, ratio);
            Assert.That(r.Damage, Is.EqualTo(damage)); Assert.That(r.Killed, Is.False); Assert.That(r.Overflow, Is.EqualTo(0));
        }

        [TestCase(0.3f)] [TestCase(0f)] [TestCase(1f)]
        public void Kill_DoesNotDependOnRatio(float ratio)
        {
            HitResult r = HitRule.Resolve(30, 20, ratio);
            Assert.That(r.Killed, Is.True); Assert.That(r.Damage, Is.EqualTo(20)); Assert.That(r.Overflow, Is.EqualTo(10));
        }

        [TestCase(-0.01f)] [TestCase(1.01f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidRatio_Throws(float ratio)
            => Assert.Throws<ArgumentOutOfRangeException>(() => HitRule.Resolve(5, 10, ratio));

        [Test] public void DefaultRatio_IsHalf() => Assert.That(HitRule.DefaultWeakHitRatio, Is.EqualTo(0.5f));

        // T46 이전 HitRule 그대로(비교 기준).
        private static (int Damage, bool Killed, int Overflow) OldRule(int power, int hp)
            => power >= hp ? (hp, true, power - hp) : (Math.Max(1, power / 2), false, 0);

        private static void AssertSame(HitResult actual, (int Damage, bool Killed, int Overflow) expected, int power, int hp)
        {
            if (actual.Damage != expected.Damage || actual.Killed != expected.Killed || actual.Overflow != expected.Overflow)
                Assert.Fail($"power {power}, hp {hp}: ({actual.Damage}, {actual.Killed}, {actual.Overflow}) != {expected}");
        }
    }
}
