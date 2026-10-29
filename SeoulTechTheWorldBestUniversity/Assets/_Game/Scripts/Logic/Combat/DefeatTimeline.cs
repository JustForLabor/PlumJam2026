using System;

namespace Game.Combat
{
    /// <summary>패배 연출 단계. 값은 저장하지 않지만 enum 규칙대로 번호를 적는다.</summary>
    public enum DefeatPhase
    {
        Shake = 0,
        Shatter = 1,
        Hold = 2,
        Done = 3,
    }

    /// <summary>
    /// 패배 연출 시간표(10/29 피드백): 암전과 함께 포대가 shakeSeconds 동안 점점 세게 떨리고(진폭 = 최대 × (t/떨림 시간)²),
    /// 조각나서 shatterSeconds 동안 흩어진 뒤, holdSeconds 쉬고 끝난다(그때 결과 화면이 내려온다).
    /// </summary>
    public sealed class DefeatTimeline
    {
        public float ShakeSeconds { get; }
        public float ShatterSeconds { get; }
        public float HoldSeconds { get; }
        public float TotalSeconds => ShakeSeconds + ShatterSeconds + HoldSeconds;

        /// <exception cref="ArgumentOutOfRangeException">shakeSeconds·shatterSeconds가 0 이하, holdSeconds가 음수(NaN·무한대 포함)</exception>
        public DefeatTimeline(float shakeSeconds, float shatterSeconds, float holdSeconds)
        {
            if (!(shakeSeconds > 0f) || float.IsInfinity(shakeSeconds)) throw new ArgumentOutOfRangeException(nameof(shakeSeconds), shakeSeconds, "떨림 시간은 0보다 큰 유한한 값이어야 합니다.");
            if (!(shatterSeconds > 0f) || float.IsInfinity(shatterSeconds)) throw new ArgumentOutOfRangeException(nameof(shatterSeconds), shatterSeconds, "조각 시간은 0보다 큰 유한한 값이어야 합니다.");
            if (!(holdSeconds >= 0f) || float.IsInfinity(holdSeconds)) throw new ArgumentOutOfRangeException(nameof(holdSeconds), holdSeconds, "쉬는 시간은 0 이상의 유한한 값이어야 합니다.");
            ShakeSeconds = shakeSeconds;
            ShatterSeconds = shatterSeconds;
            HoldSeconds = holdSeconds;
        }

        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN</exception>
        public DefeatPhase PhaseAt(float elapsed)
        {
            RequireElapsed(elapsed);
            if (elapsed < ShakeSeconds) return DefeatPhase.Shake;
            if (elapsed < ShakeSeconds + ShatterSeconds) return DefeatPhase.Shatter;
            if (elapsed < TotalSeconds) return DefeatPhase.Hold;
            return DefeatPhase.Done;
        }

        /// <summary>떨림 진폭(0 ~ max). 떨림 단계에서만 0이 아니다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN</exception>
        public float ShakeAmplitude(float elapsed, float max)
        {
            if (PhaseAt(elapsed) != DefeatPhase.Shake) return 0f;
            float t = elapsed / ShakeSeconds;
            return max * t * t;
        }

        /// <summary>조각 진행도(0~1). 떨림 단계는 0, 조각 단계가 끝나면 1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN</exception>
        public float ShatterProgress(float elapsed)
        {
            RequireElapsed(elapsed);
            if (elapsed <= ShakeSeconds) return 0f;
            return Math.Min(1f, (elapsed - ShakeSeconds) / ShatterSeconds);
        }

        private static void RequireElapsed(float elapsed)
        {
            if (!(elapsed >= 0f)) throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "지난 시간은 0 이상이어야 합니다.");
        }
    }
}
