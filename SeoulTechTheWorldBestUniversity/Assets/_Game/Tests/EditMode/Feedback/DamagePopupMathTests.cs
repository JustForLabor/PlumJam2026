using System;
using System.Collections.Generic;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class DamagePopupMathTests
    {
        // Feedback 문서 '설정 SO' 기본값
        private const float Lifetime = 0.6f;   // popupLifetime
        private const float Rise = 0.8f;       // popupRise
        private const float KillScale = 1.3f;  // popupKillScale
        private const int MaxActive = 24;      // popupMaxActive

        [Test]
        public void IsKillingBlow_HpLeftZero_TrueOtherwiseFalse()
        {
            Assert.That(DamagePopupMath.IsKillingBlow(4, 0), Is.True, "처치 타격");
            Assert.That(DamagePopupMath.IsKillingBlow(3, 1), Is.False);
            Assert.That(DamagePopupMath.IsKillingBlow(1, 999), Is.False);
        }

        [Test]
        public void RiseOffset_StartsAtZeroEasesOutAndStopsAtRise()
        {
            Assert.That(DamagePopupMath.RiseOffset(0f, Lifetime, Rise), Is.EqualTo(0f));
            Assert.That(DamagePopupMath.RiseOffset(Lifetime * 0.5f, Lifetime, Rise), Is.EqualTo(Rise * 0.75f).Within(1e-6f), "1 − (1 − 0.5)²");
            Assert.That(DamagePopupMath.RiseOffset(Lifetime, Lifetime, Rise), Is.EqualTo(Rise).Within(1e-6f));
            Assert.That(DamagePopupMath.RiseOffset(Lifetime + 1f, Lifetime, Rise), Is.EqualTo(Rise).Within(1e-6f), "수명 뒤(마지막 프레임)는 끝 위치에서 멈춤");

            // ease-out: 앞 절반에 더 많이 오르고, 계속 올라가기만 한다.
            float firstHalf = DamagePopupMath.RiseOffset(Lifetime * 0.5f, Lifetime, Rise);
            Assert.That(firstHalf, Is.GreaterThan(Rise - firstHalf));
            float previous = 0f;
            for (int i = 1; i <= 60; i++)
            {
                float current = DamagePopupMath.RiseOffset(Lifetime * i / 60f, Lifetime, Rise);
                Assert.That(current, Is.GreaterThanOrEqualTo(previous));
                previous = current;
            }

            Assert.That(DamagePopupMath.RiseOffset(Lifetime * 0.5f, Lifetime, 0f), Is.EqualTo(0f), "rise 0 = 제자리");
        }

        [Test]
        public void Alpha_OpaqueUntilFadeStartThenLinearToZero()
        {
            Assert.That(DamagePopupMath.Alpha(0f, Lifetime), Is.EqualTo(1f));
            Assert.That(DamagePopupMath.Alpha(Lifetime * DamagePopupMath.FadeStart, Lifetime), Is.EqualTo(1f));
            Assert.That(DamagePopupMath.Alpha(Lifetime * 0.75f, Lifetime), Is.EqualTo(0.5f).Within(1e-6f), "남은 절반 구간의 가운데");
            Assert.That(DamagePopupMath.Alpha(Lifetime, Lifetime), Is.EqualTo(0f));
            Assert.That(DamagePopupMath.Alpha(Lifetime * 2f, Lifetime), Is.EqualTo(0f));
        }

        [Test]
        public void IsFinished_AtLifetime_True()
        {
            Assert.That(DamagePopupMath.IsFinished(0f, Lifetime), Is.False);
            Assert.That(DamagePopupMath.IsFinished(Lifetime * 0.99f, Lifetime), Is.False);
            Assert.That(DamagePopupMath.IsFinished(Lifetime, Lifetime), Is.True);
            Assert.That(DamagePopupMath.IsFinished(Lifetime + 0.1f, Lifetime), Is.True);
        }

        [Test]
        public void Scale_KillingBlowUsesKillScaleTimesPopupScale()
        {
            Assert.That(DamagePopupMath.Scale(false, KillScale, 1f), Is.EqualTo(1f));
            Assert.That(DamagePopupMath.Scale(true, KillScale, 1f), Is.EqualTo(KillScale));
            Assert.That(DamagePopupMath.Scale(true, KillScale, 2f), Is.EqualTo(KillScale * 2f).Within(1e-6f));
            Assert.That(DamagePopupMath.Scale(true, KillScale, 0f), Is.EqualTo(0f), "popupScale 0 = 끔과 같음");
        }

        [Test]
        public void JitterX_MapsZeroToOneOntoMinusToPlusJitter()
        {
            Assert.That(DamagePopupMath.JitterX(0f, 0.25f), Is.EqualTo(-0.25f));
            Assert.That(DamagePopupMath.JitterX(0.5f, 0.25f), Is.EqualTo(0f));
            Assert.That(DamagePopupMath.JitterX(1f, 0.25f), Is.EqualTo(0.25f));
            Assert.That(DamagePopupMath.JitterX(0.9f, 0f), Is.EqualTo(0f), "jitterX 0 = 흩뜨리지 않음");
        }

        [Test]
        public void CanShow_BelowMaxTrueAtMaxFalse()
        {
            Assert.That(DamagePopupMath.CanShow(0, MaxActive), Is.True);
            Assert.That(DamagePopupMath.CanShow(MaxActive - 1, MaxActive), Is.True);
            Assert.That(DamagePopupMath.CanShow(MaxActive, MaxActive), Is.False, "상한이면 새 팝업 생략(재활용하지 않음)");
            Assert.That(DamagePopupMath.CanShow(0, 1), Is.True);
            Assert.That(DamagePopupMath.CanShow(1, 1), Is.False);
        }

        [Test]
        public void AreLimitsValid_DefaultsValidAndBoundsChecked()
        {
            Assert.That(DamagePopupMath.AreLimitsValid(16, 24), Is.True, "기본값");
            Assert.That(DamagePopupMath.AreLimitsValid(0, 1), Is.True);
            Assert.That(DamagePopupMath.AreLimitsValid(24, 24), Is.True);
            Assert.That(DamagePopupMath.AreLimitsValid(25, 24), Is.False, "prewarm > maxActive");
            Assert.That(DamagePopupMath.AreLimitsValid(-1, 24), Is.False);
            Assert.That(DamagePopupMath.AreLimitsValid(0, 0), Is.False);
            Assert.That(DamagePopupMath.AreLimitsValid(DamagePopupMath.MaxPrewarm + 1, DamagePopupMath.MaxPrewarm + 1), Is.False);
        }

        private static IEnumerable<TestCaseData> InvalidCalls()
        {
            yield return Invalid("KillingBlowZeroDamage", () => DamagePopupMath.IsKillingBlow(0, 3));
            yield return Invalid("KillingBlowNegativeHpLeft", () => DamagePopupMath.IsKillingBlow(2, -1));
            yield return Invalid("RiseNegativeElapsed", () => DamagePopupMath.RiseOffset(-0.1f, Lifetime, Rise));
            yield return Invalid("RiseNaNElapsed", () => DamagePopupMath.RiseOffset(float.NaN, Lifetime, Rise));
            yield return Invalid("RiseZeroLifetime", () => DamagePopupMath.RiseOffset(0f, 0f, Rise));
            yield return Invalid("RiseInfiniteLifetime", () => DamagePopupMath.RiseOffset(0f, float.PositiveInfinity, Rise));
            yield return Invalid("RiseNegativeRise", () => DamagePopupMath.RiseOffset(0f, Lifetime, -0.8f));
            yield return Invalid("AlphaNegativeElapsed", () => DamagePopupMath.Alpha(-0.1f, Lifetime));
            yield return Invalid("AlphaNaNLifetime", () => DamagePopupMath.Alpha(0f, float.NaN));
            yield return Invalid("FinishedZeroLifetime", () => DamagePopupMath.IsFinished(0f, 0f));
            yield return Invalid("ScaleZeroKillScale", () => DamagePopupMath.Scale(true, 0f, 1f));
            yield return Invalid("ScaleNegativePopupScale", () => DamagePopupMath.Scale(false, KillScale, -1f));
            yield return Invalid("ScaleNaNPopupScale", () => DamagePopupMath.Scale(false, KillScale, float.NaN));
            yield return Invalid("JitterRandomAboveOne", () => DamagePopupMath.JitterX(1.1f, 0.25f));
            yield return Invalid("JitterRandomNaN", () => DamagePopupMath.JitterX(float.NaN, 0.25f));
            yield return Invalid("JitterNegative", () => DamagePopupMath.JitterX(0.5f, -0.25f));
            yield return Invalid("CanShowZeroMax", () => DamagePopupMath.CanShow(0, 0));
            yield return Invalid("CanShowNegativeActive", () => DamagePopupMath.CanShow(-1, MaxActive));
            yield return Invalid("CanShowActiveOverMax", () => DamagePopupMath.CanShow(MaxActive + 1, MaxActive));
        }

        private static TestCaseData Invalid(string name, TestDelegate call) =>
            new TestCaseData(call).SetName("InvalidArguments_ThrowArgumentOutOfRange_" + name);

        [TestCaseSource(nameof(InvalidCalls))]
        public void InvalidArguments_ThrowArgumentOutOfRange(TestDelegate call)
        {
            Assert.That(call, Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
