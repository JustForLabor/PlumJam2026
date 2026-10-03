using System;

namespace Game.Core
{
    /// <summary>
    /// 히트스톱 남은 시간 규칙. 겹친 요청은 긴 쪽 유지, 상한 있음, 실시간(unscaled) Tick.
    /// 요청 0초는 '히트스톱 끔'으로 무시하고, 음수·NaN·무한대는 호출한 쪽 버그라 예외로 막는다(ValidateRequest).
    /// 'Playing에서만 적용'과 Time.timeScale 변경은 GameManager가 판단한다.
    /// </summary>
    public sealed class HitStopTimer
    {
        private readonly float maxSeconds;

        /// <exception cref="ArgumentOutOfRangeException">maxSeconds가 0 이하·NaN·무한대</exception>
        public HitStopTimer(float maxSeconds)
        {
            if (!(maxSeconds > 0f) || float.IsInfinity(maxSeconds))
                throw new ArgumentOutOfRangeException(nameof(maxSeconds), maxSeconds,
                    "히트스톱 상한(초)은 0보다 큰 유한한 값이어야 합니다. GameManager 인스펙터의 maxHitStopSeconds를 확인하세요.");
            this.maxSeconds = maxSeconds;
        }

        public float MaxSeconds => maxSeconds;
        public float Remaining { get; private set; }
        public bool IsActive => Remaining > 0f;

        /// <summary>
        /// 히트스톱 요청 길이(초) 검사. 0(끔)과 양수의 유한한 값만 통과한다.
        /// GameManager가 상태와 관계없이 먼저 부르므로 Playing이 아닐 때 들어온 잘못된 값도 조용히 묻히지 않는다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">seconds가 음수·NaN·무한대</exception>
        public static void ValidateRequest(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds,
                    "히트스톱 길이(초)는 0(끔) 이상의 유한한 값이어야 합니다. "
                    + "RequestHitStop을 호출한 쪽이 넘긴 값(Feedback의 히트스톱 설정 등)을 확인하세요.");
        }

        /// <summary>
        /// 히트스톱 요청(초). 0은 '히트스톱 끔' 설정값이 그대로 넘어온 것이라 무시하고 false.
        /// 양수는 min(seconds, 상한)이 남은 시간보다 길 때만 갱신하고 true(겹친 요청은 긴 쪽 유지).
        /// 잘못된 값은 남은 시간을 바꾸기 전에 예외로 막는다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">seconds가 음수·NaN·무한대</exception>
        public bool Request(float seconds)
        {
            ValidateRequest(seconds);
            if (seconds == 0f) return false;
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
