using System;

namespace Game.Feedback
{
    /// <summary>
    /// 데미지 숫자 팝업(T25) 규칙. DamagePopup·DamagePopupPlayer·FeedbackDirector가 쓴다.
    ///   처치 타격: EnemyHit의 hpLeft = 0. 강조색·killScale 배 크기로 낸다(처치 타격도 EnemyKilled보다 먼저 EnemyHit으로 온다).
    ///   움직임: 수명 동안 rise만큼 ease-out으로 올라가고(처음 빠르게, 끝에서 멈추듯), 수명의 FadeStart 지점부터 끝까지 알파가 1 → 0.
    ///   동시 상한: 표시 중인 팝업이 maxActive개면 새 팝업은 생략한다(가장 오래된 것을 끊어 재활용하지 않음, Feedback 문서).
    /// 시간은 호출자가 넘기는 elapsed(초)만 쓴다(DamagePopup이 scaled dt로 누적해 일시정지·히트스톱 때 같이 멈춤).
    /// </summary>
    public static class DamagePopupMath
    {
        /// <summary>수명 중 이 비율까지는 불투명, 이후 끝까지 선형으로 투명해진다.</summary>
        public const float FadeStart = 0.5f;

        /// <summary>Awake에서 미리 만들 수 상한.</summary>
        public const int MaxPrewarm = 256;

        /// <summary>EnemyHit이 처치 타격(hpLeft = 0)인지.</summary>
        /// <param name="damage">이번 타격으로 실제 깎인 HP(HitRule.Resolve 결과라 1 이상)</param>
        /// <param name="hpLeft">맞은 뒤 남은 HP(처치 타격이면 0)</param>
        /// <exception cref="ArgumentOutOfRangeException">damage가 1 미만이거나 hpLeft가 0 미만(발행 쪽 버그)</exception>
        public static bool IsKillingBlow(int damage, int hpLeft)
        {
            if (damage < 1)
                throw new ArgumentOutOfRangeException(nameof(damage), damage,
                    "[Feedback] EnemyHit의 damage는 1 이상이어야 합니다(살아 있는 적의 피격 결과). " +
                    "RaiseEnemyHit을 부르는 Enemies 코드가 HitResult.Damage를 그대로 넘기는지 확인하세요.");
            if (hpLeft < 0)
                throw new ArgumentOutOfRangeException(nameof(hpLeft), hpLeft,
                    "[Feedback] EnemyHit의 hpLeft는 0 이상이어야 합니다(처치 타격이면 0). " +
                    "RaiseEnemyHit을 부르는 Enemies 코드가 남은 HP를 0 아래로 내려 보내지 않는지 확인하세요.");
            return hpLeft == 0;
        }

        /// <summary>시작 위치에서 위로 올라간 거리 = rise × (1 − (1 − p)²), p = elapsed / lifetime(1에서 멈춤). 0에서 시작해 수명 끝에 rise.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed·rise가 음수·NaN·무한대, lifetime이 0 이하·NaN·무한대</exception>
        public static float RiseOffset(float elapsed, float lifetime, float rise)
        {
            ShakeChecks.NonNegative(rise, nameof(rise));
            float remaining = 1f - Progress(elapsed, lifetime);
            return rise * (1f - remaining * remaining);
        }

        /// <summary>알파 배율 0~1. p ≤ FadeStart면 1, 이후 선형으로 줄어 p = 1(수명 끝)에서 정확히 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN·무한대, lifetime이 0 이하·NaN·무한대</exception>
        public static float Alpha(float elapsed, float lifetime)
        {
            float p = Progress(elapsed, lifetime);
            if (p <= FadeStart)
                return 1f;
            return (1f - p) / (1f - FadeStart);
        }

        /// <summary>수명이 끝났는지(elapsed ≥ lifetime). 끝나면 팝업은 Finished를 내고 풀로 돌아간다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">elapsed가 음수·NaN·무한대, lifetime이 0 이하·NaN·무한대</exception>
        public static bool IsFinished(float elapsed, float lifetime)
        {
            ShakeChecks.NonNegative(elapsed, nameof(elapsed));
            ShakeChecks.Positive(lifetime, nameof(lifetime));
            return elapsed >= lifetime;
        }

        /// <summary>크기 배율 = (처치 타격이면 killScale, 아니면 1) × popupScale. popupScale 0 = 끔과 같음(호출자가 생략).</summary>
        /// <exception cref="ArgumentOutOfRangeException">killScale이 0 이하·NaN·무한대, popupScale이 음수·NaN·무한대</exception>
        public static float Scale(bool killingBlow, float killScale, float popupScale)
        {
            ShakeChecks.Positive(killScale, nameof(killScale));
            ShakeChecks.NonNegative(popupScale, nameof(popupScale));
            return (killingBlow ? killScale : 1f) * popupScale;
        }

        /// <summary>시작 x 흩뜨림 = (2 × random01 − 1) × jitterX, 즉 −jitterX ~ +jitterX. 같은 자리 연타의 숫자가 겹치지 않게 한다.</summary>
        /// <param name="random01">0~1 균등 난수(UnityEngine.Random.value 등, 양 끝 포함)</param>
        /// <exception cref="ArgumentOutOfRangeException">random01이 0~1 밖·NaN, jitterX가 음수·NaN·무한대</exception>
        public static float JitterX(float random01, float jitterX)
        {
            if (!(random01 >= 0f && random01 <= 1f))
                throw new ArgumentOutOfRangeException(nameof(random01), random01, "random01은 0 ~ 1이어야 합니다.");
            ShakeChecks.NonNegative(jitterX, nameof(jitterX));
            return (2f * random01 - 1f) * jitterX;
        }

        /// <summary>새 팝업을 낼 수 있는지: 표시 중인 수가 상한 미만이면 true, 상한이면 false(그 팝업은 생략).</summary>
        /// <exception cref="ArgumentOutOfRangeException">activeCount가 음수, maxActive가 1 미만, activeCount가 maxActive 초과(상한 관리 오류)</exception>
        public static bool CanShow(int activeCount, int maxActive)
        {
            if (maxActive < 1)
                throw new ArgumentOutOfRangeException(nameof(maxActive), maxActive, "maxActive는 1 이상이어야 합니다.");
            if (activeCount < 0 || activeCount > maxActive)
                throw new ArgumentOutOfRangeException(nameof(activeCount), activeCount,
                    $"activeCount는 0 ~ maxActive({maxActive})여야 합니다. 상한을 넘겨 꺼낸 팝업이 있다면 상한 검사를 거치지 않은 경로가 있습니다.");
            return activeCount < maxActive;
        }

        /// <summary>풀 수 조합이 쓸 수 있는 값인지(prewarm 0~MaxPrewarm, maxActive ≥ 1, prewarm ≤ maxActive). 기본값 16/24.</summary>
        public static bool AreLimitsValid(int prewarm, int maxActive) =>
            maxActive >= 1 && prewarm >= 0 && prewarm <= MaxPrewarm && prewarm <= maxActive;

        // 진행도 p = elapsed / lifetime, 수명이 지나면 1(마지막 프레임의 elapsed는 lifetime을 넘을 수 있다).
        private static float Progress(float elapsed, float lifetime)
        {
            ShakeChecks.NonNegative(elapsed, nameof(elapsed));
            ShakeChecks.Positive(lifetime, nameof(lifetime));
            return elapsed >= lifetime ? 1f : elapsed / lifetime;
        }
    }
}
