using System;

namespace Game.Feedback
{
    /// <summary>
    /// 카메라 셰이크의 trauma 누적·감쇠. 진폭 = trauma²라 작은 trauma(일반 처치)는 살짝, 큰 trauma(보스 처치)만 크게 흔들린다.
    /// 시계는 Tick(dt)으로만 흐른다(CameraShake가 unscaled dt를 넣어 히트스톱 중에도 흔들림이 이어짐).
    /// 노이즈(Perlin)는 UnityEngine이라 여기서 만들지 않는다: Runtime이 NoiseTime 위치에서 샘플한 값(-1~1)을 Offset에 넘긴다.
    /// </summary>
    public sealed class TraumaShake
    {
        private float _decayPerSecond;

        /// <exception cref="ArgumentOutOfRangeException">decayPerSecond가 음수·NaN·무한대</exception>
        public TraumaShake(float decayPerSecond)
        {
            DecayPerSecond = decayPerSecond;
        }

        /// <summary>초당 trauma 감소량(선형). 0 = 감쇠 없음.</summary>
        /// <exception cref="ArgumentOutOfRangeException">음수·NaN·무한대</exception>
        public float DecayPerSecond
        {
            get => _decayPerSecond;
            set
            {
                ShakeChecks.NonNegative(value, nameof(DecayPerSecond));
                _decayPerSecond = value;
            }
        }

        /// <summary>0~1. Add로 합산하다 1에서 멈추고, Tick마다 DecayPerSecond × dt씩 줄다 0에서 멈춘다.</summary>
        public float Trauma { get; private set; }

        /// <summary>흔들림 진폭 배율 = Trauma², 0~1.</summary>
        public float Amplitude => Trauma * Trauma;

        /// <summary>
        /// 노이즈 샘플 위치(초). trauma가 0보다 클 때만 흐른다: 0이면 오프셋도 0이라 멈춰 두어 긴 판에서 값이 한없이 커지지 않게 한다.
        /// Clear하면 0.
        /// </summary>
        public float NoiseTime { get; private set; }

        /// <summary>trauma를 더한다(이벤트마다 합산). 합이 1을 넘으면 1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">amount가 음수·NaN·무한대</exception>
        public void Add(float amount)
        {
            ShakeChecks.NonNegative(amount, nameof(amount));
            Trauma = Math.Min(1f, Trauma + amount);
        }

        /// <summary>dt초 진행: 노이즈 시계를 움직이고 trauma를 선형으로 줄인다(0에서 멈춤).</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN·무한대</exception>
        public void Tick(float dt)
        {
            ShakeChecks.NonNegative(dt, nameof(dt));
            if (Trauma <= 0f)
                return;
            NoiseTime += dt;
            Trauma = Math.Max(0f, Trauma - _decayPerSecond * dt);
        }

        /// <summary>trauma와 노이즈 시계를 0으로(새로 만든 것과 같은 상태). DecayPerSecond는 그대로.</summary>
        public void Clear()
        {
            Trauma = 0f;
            NoiseTime = 0f;
        }

        /// <summary>
        /// 한 축의 오프셋 = noise × Amplitude × maxOffset. noise는 축마다 따로 샘플한 -1~1 노이즈,
        /// maxOffset은 trauma 1·noise ±1일 때의 최대 이동(shakeMaxOffset × shakeIntensity). trauma가 0이면 정확히 0.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">noise가 -1~1 밖·NaN, maxOffset이 음수·NaN·무한대</exception>
        public float Offset(float noise, float maxOffset)
        {
            if (!(noise >= -1f && noise <= 1f))
                throw new ArgumentOutOfRangeException(nameof(noise), noise, "noise는 -1 ~ 1이어야 합니다.");
            ShakeChecks.NonNegative(maxOffset, nameof(maxOffset));
            return noise * Amplitude * maxOffset;
        }
    }

    /// <summary>
    /// 그리드 불발 흔들림 곡선(감쇠 사인): sin(2π · cycles · p) × (1 − p), p = elapsed / duration.
    /// 시작(p = 0)과 끝(p ≥ 1)이 정확히 0이라 끝나면 원위치다. cycles번 왕복하며(부호가 2·cycles − 1번 바뀜) 갈수록 작아진다.
    /// 상태가 없는 순수 함수라 '처음부터 다시 재생' = elapsed를 0으로 되돌리기다.
    /// </summary>
    public static class Wiggle
    {
        /// <summary>-1 ~ 1. elapsed ≥ duration이면 정확히 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN·무한대, duration·cycles가 0 이하·NaN·무한대</exception>
        public static float Evaluate(float elapsed, float duration, float cycles)
        {
            ShakeChecks.NonNegative(elapsed, nameof(elapsed));
            ShakeChecks.Positive(duration, nameof(duration));
            ShakeChecks.Positive(cycles, nameof(cycles));

            if (elapsed >= duration)
                return 0f;
            double p = (double)elapsed / duration;
            return (float)(Math.Sin(2.0 * Math.PI * cycles * p) * (1.0 - p));
        }
    }

    internal static class ShakeChecks
    {
        /// <exception cref="ArgumentOutOfRangeException">음수·NaN·무한대</exception>
        public static void NonNegative(float value, string paramName)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(paramName, value, $"{paramName}는 0 이상의 유한한 값이어야 합니다.");
        }

        /// <exception cref="ArgumentOutOfRangeException">0 이하·NaN·무한대</exception>
        public static void Positive(float value, string paramName)
        {
            if (!(value > 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(paramName, value, $"{paramName}는 0보다 큰 유한한 값이어야 합니다.");
        }
    }
}
