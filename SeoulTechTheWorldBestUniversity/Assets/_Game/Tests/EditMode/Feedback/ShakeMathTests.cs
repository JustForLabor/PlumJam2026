using System;
using System.Collections.Generic;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class ShakeMathTests
    {
        // Feedback 문서 '설정 SO' 기본값
        private const float Decay = 1.6f;      // traumaDecayPerSec
        private const float MaxOffset = 0.3f;  // shakeMaxOffset
        private const float Duration = 0.25f;  // wiggleDuration
        private const float Cycles = 3f;       // wiggleCycles

        [Test]
        public void Add_OverOne_ClampsToOne()
        {
            var shake = new TraumaShake(Decay);

            shake.Add(0.12f);
            shake.Add(0.3f);
            Assert.That(shake.Trauma, Is.EqualTo(0.42f).Within(1e-6f), "1 미만이면 그대로 합산");

            shake.Add(0.7f);
            Assert.That(shake.Trauma, Is.EqualTo(1f));
            Assert.That(shake.Amplitude, Is.EqualTo(1f));
        }

        [Test]
        public void Tick_Decay_ReducesLinearlyAndStopsAtZero()
        {
            var shake = new TraumaShake(Decay);
            shake.Add(0.8f);

            shake.Tick(0.25f);
            Assert.That(shake.Trauma, Is.EqualTo(0.4f).Within(1e-6f), "0.8 − 1.6 × 0.25");

            shake.Tick(1f);
            Assert.That(shake.Trauma, Is.EqualTo(0f));
            shake.Tick(1f);
            Assert.That(shake.Trauma, Is.EqualTo(0f), "0 아래로 내려가지 않음");
        }

        [Test]
        public void Tick_ZeroDt_ChangesNothing()
        {
            var shake = new TraumaShake(Decay);
            shake.Add(0.5f);
            shake.Tick(0.1f);
            float trauma = shake.Trauma;
            float noiseTime = shake.NoiseTime;

            shake.Tick(0f);

            Assert.That(shake.Trauma, Is.EqualTo(trauma));
            Assert.That(shake.NoiseTime, Is.EqualTo(noiseTime));
        }

        [Test]
        public void Offset_HalfTrauma_IsQuarterOfMaxOffset()
        {
            var shake = new TraumaShake(Decay);
            shake.Add(0.5f);

            Assert.That(shake.Amplitude, Is.EqualTo(0.25f), "진폭 = trauma²");
            Assert.That(shake.Offset(1f, MaxOffset), Is.EqualTo(0.075f).Within(1e-6f));
            Assert.That(shake.Offset(-1f, MaxOffset), Is.EqualTo(-0.075f).Within(1e-6f));
            Assert.That(shake.Offset(0.5f, MaxOffset), Is.EqualTo(0.0375f).Within(1e-6f), "노이즈에 비례");

            shake.Add(1f);
            Assert.That(shake.Offset(1f, MaxOffset), Is.EqualTo(MaxOffset), "trauma 1 · noise 1 = 최대 이동");
            Assert.That(shake.Offset(-1f, MaxOffset), Is.EqualTo(-MaxOffset));
        }

        [Test]
        public void Offset_ZeroTrauma_IsExactlyZero()
        {
            var fresh = new TraumaShake(Decay);
            Assert.That(fresh.Offset(1f, MaxOffset), Is.EqualTo(0f), "처음 상태");

            var decayed = new TraumaShake(Decay);
            decayed.Add(0.3f);
            decayed.Tick(1f);
            Assert.That(decayed.Offset(-1f, MaxOffset), Is.EqualTo(0f), "감쇠로 0");

            var cleared = new TraumaShake(Decay);
            cleared.Add(1f);
            cleared.Clear();
            Assert.That(cleared.Trauma, Is.EqualTo(0f));
            Assert.That(cleared.Offset(1f, MaxOffset), Is.EqualTo(0f), "Clear로 0");
        }

        [Test]
        public void Restart_FromMidway_StartsLikeFresh()
        {
            // 셰이크: 흔들리는 중 Clear 후 다시 Add = 새로 만든 것과 같다(노이즈 시계 포함, 감쇠율은 유지).
            var restarted = new TraumaShake(Decay);
            restarted.Add(0.9f);
            restarted.Tick(0.1f);
            restarted.Tick(0.05f);
            restarted.Clear();
            restarted.Add(0.3f);
            restarted.Tick(0.1f);

            var fresh = new TraumaShake(Decay);
            fresh.Add(0.3f);
            fresh.Tick(0.1f);

            Assert.That(restarted.Trauma, Is.EqualTo(fresh.Trauma));
            Assert.That(restarted.NoiseTime, Is.EqualTo(fresh.NoiseTime));
            Assert.That(restarted.DecayPerSecond, Is.EqualTo(Decay));

            // 그리드: 흔들리는 중 다시 Play = elapsed를 0으로. 곡선이 elapsed만의 함수라 기준 위치(0)에서 같은 곡선을 다시 탄다.
            float firstRun = Wiggle.Evaluate(0.03f, Duration, Cycles);
            Assert.That(Wiggle.Evaluate(0.13f, Duration, Cycles), Is.Not.EqualTo(0f), "재시작 직전은 흔들리는 중");
            Assert.That(Wiggle.Evaluate(0f, Duration, Cycles), Is.EqualTo(0f));
            Assert.That(Wiggle.Evaluate(0.03f, Duration, Cycles), Is.EqualTo(firstRun));
        }

        [Test]
        public void Evaluate_AtStartAndAfterDuration_IsExactlyZero()
        {
            Assert.That(Wiggle.Evaluate(0f, Duration, Cycles), Is.EqualTo(0f));
            Assert.That(Wiggle.Evaluate(Duration, Duration, Cycles), Is.EqualTo(0f));
            Assert.That(Wiggle.Evaluate(Duration + 0.5f, Duration, Cycles), Is.EqualTo(0f));
            Assert.That(Math.Abs(Wiggle.Evaluate(Duration * 0.999f, Duration, Cycles)), Is.LessThan(0.01f), "끝 직전도 0 근처라 원위치로 튀지 않음");
        }

        [Test]
        public void Evaluate_ThreeCycles_SwingsThreeRoundTripsWithDecayingPeaks()
        {
            // 반 왕복 경계(p = k/6)를 피해 구간 가운데에서 샘플한다.
            const int samples = 600;
            int signChanges = 0;
            float previous = 0f;
            float firstPeak = 0f;
            float lastPeak = 0f;
            for (int i = 0; i < samples; i++)
            {
                float elapsed = Duration * (i + 0.5f) / samples;
                float value = Wiggle.Evaluate(elapsed, Duration, Cycles);
                Assert.That(Math.Abs(value), Is.LessThanOrEqualTo(1f));

                if (previous != 0f && Math.Sign(value) != Math.Sign(previous))
                    signChanges++;
                previous = value;

                if (i < samples / 6)
                    firstPeak = Math.Max(firstPeak, Math.Abs(value));
                if (i >= samples * 5 / 6)
                    lastPeak = Math.Max(lastPeak, Math.Abs(value));
            }

            Assert.That(signChanges, Is.EqualTo(5), "3번 왕복 = 반 왕복 6개 = 부호 전환 5번");
            Assert.That(firstPeak, Is.GreaterThan(lastPeak * 2f), "갈수록 작아짐");
        }

        private static IEnumerable<TestCaseData> InvalidCalls()
        {
            yield return Invalid("CtorNegativeDecay", _ => new TraumaShake(-1f));
            yield return Invalid("CtorNaNDecay", _ => new TraumaShake(float.NaN));
            yield return Invalid("DecayInfinity", s => s.DecayPerSecond = float.PositiveInfinity);
            yield return Invalid("AddNegative", s => s.Add(-0.1f));
            yield return Invalid("AddNaN", s => s.Add(float.NaN));
            yield return Invalid("AddInfinity", s => s.Add(float.PositiveInfinity));
            yield return Invalid("TickNegative", s => s.Tick(-0.01f));
            yield return Invalid("TickNaN", s => s.Tick(float.NaN));
            yield return Invalid("OffsetNoiseOutOfRange", s => s.Offset(1.5f, MaxOffset));
            yield return Invalid("OffsetNoiseNaN", s => s.Offset(float.NaN, MaxOffset));
            yield return Invalid("OffsetNegativeMax", s => s.Offset(1f, -0.3f));
            yield return Invalid("EvaluateNegativeElapsed", _ => Wiggle.Evaluate(-0.1f, Duration, Cycles));
            yield return Invalid("EvaluateNaNElapsed", _ => Wiggle.Evaluate(float.NaN, Duration, Cycles));
            yield return Invalid("EvaluateZeroDuration", _ => Wiggle.Evaluate(0f, 0f, Cycles));
            yield return Invalid("EvaluateNaNDuration", _ => Wiggle.Evaluate(0f, float.NaN, Cycles));
            yield return Invalid("EvaluateZeroCycles", _ => Wiggle.Evaluate(0f, Duration, 0f));
            yield return Invalid("EvaluateInfiniteCycles", _ => Wiggle.Evaluate(0f, Duration, float.PositiveInfinity));
        }

        private static TestCaseData Invalid(string name, Action<TraumaShake> call) =>
            new TestCaseData(call).SetName("InvalidArguments_ThrowAndKeepState_" + name);

        [TestCaseSource(nameof(InvalidCalls))]
        public void InvalidArguments_ThrowAndKeepState(Action<TraumaShake> call)
        {
            var shake = new TraumaShake(Decay);
            shake.Add(0.5f);
            shake.Tick(0.1f);
            float trauma = shake.Trauma;
            float noiseTime = shake.NoiseTime;

            Assert.That(() => call(shake), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(shake.Trauma, Is.EqualTo(trauma), "실패한 호출이 상태를 바꾸면 안 됨");
            Assert.That(shake.NoiseTime, Is.EqualTo(noiseTime));
            Assert.That(shake.DecayPerSecond, Is.EqualTo(Decay));
        }
    }
}
