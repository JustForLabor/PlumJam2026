using System;

namespace Game.Core
{
    /// <summary>
    /// 히트스톱 남은 시간 규칙. 겹친 요청은 긴 쪽 유지, 상한 있음, 실시간(unscaled) Tick.
    /// 'Playing에서만 적용'과 Time.timeScale 변경은 GameManager가 판단한다.
    /// </summary>
    public sealed class HitStopTimer
    {
        private readonly float maxSeconds;

        /// <exception cref="ArgumentOutOfRangeException">maxSeconds가 0 이하이거나 NaN</exception>
        public HitStopTimer(float maxSeconds)
        {
            if (!(maxSeconds > 0f))
                throw new ArgumentOutOfRangeException(nameof(maxSeconds), maxSeconds, "0보다 커야 합니다.");
            this.maxSeconds = maxSeconds;
        }

        public float MaxSeconds => maxSeconds;
        public float Remaining { get; private set; }
        public bool IsActive => Remaining > 0f;

        /// <summary>seconds가 0 이하이거나 NaN이면 무시(false). min(seconds, 상한)이 남은 시간보다 길 때만 갱신하고 true.</summary>
        public bool Request(float seconds)
        {
            if (!(seconds > 0f)) return false;
            float clamped = Math.Min(seconds, maxSeconds);
            if (clamped <= Remaining) return false;
            Remaining = clamped;
            return true;
        }

        /// <summary>활성 중이면 남은 시간을 줄이고, 이번 Tick에 끝나면 true(= timeScale 복귀 시점).</summary>
        /// <exception cref="ArgumentOutOfRangeException">unscaledDt가 0 미만이거나 NaN</exception>
        public bool Tick(float unscaledDt)
        {
            if (!(unscaledDt >= 0f))
                throw new ArgumentOutOfRangeException(nameof(unscaledDt), unscaledDt, "0 이상이어야 합니다.");
            if (!IsActive) return false;
            Remaining = Math.Max(0f, Remaining - unscaledDt);
            return Remaining <= 0f;
        }

        /// <summary>즉시 끝낸다. 이미 비활성이면 아무 일 없음.</summary>
        public void Cancel() => Remaining = 0f;
    }
}
