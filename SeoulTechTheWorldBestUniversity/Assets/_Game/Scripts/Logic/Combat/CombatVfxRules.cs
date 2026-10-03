using System;

namespace Game.Combat
{
    /// <summary>
    /// 전투 파티클(T24) 규칙. CombatVfxDirector가 쓴다.
    ///   피격 효과: EnemyHit의 hpLeft &gt; 0일 때만 낸다. hpLeft = 0은 처치 타격이라 바로 뒤에 오는 EnemyKilled가
    ///     사망(보스 사망) 효과를 내므로 건너뛴다(같은 자리에 두 효과가 겹치지 않게, 10/4 결정).
    ///   종류별 풀 수: prewarm(Awake에서 미리 만들 수) 0~MaxPrewarm, maxActive(동시 재생 상한) 1 이상, prewarm ≤ maxActive.
    ///     기본값 피격 16/32·사망 8/16·보스 사망 1/2(10/4 A 승인).
    /// </summary>
    public static class CombatVfxRules
    {
        /// <summary>종류별 사전 생성 수 상한.</summary>
        public const int MaxPrewarm = 256;

        /// <summary>EnemyHit에서 피격 효과를 낼지. hpLeft = 0(처치 타격)이면 false(EnemyKilled가 사망 효과를 낸다).</summary>
        /// <param name="damage">이번 타격으로 실제 깎인 HP(HitRule.Resolve 결과라 1 이상)</param>
        /// <param name="hpLeft">맞은 뒤 남은 HP(처치 타격이면 0)</param>
        /// <exception cref="ArgumentOutOfRangeException">damage가 1 미만이거나 hpLeft가 0 미만(발행 쪽 버그)</exception>
        public static bool ShowsHitEffect(int damage, int hpLeft)
        {
            if (damage < 1)
                throw new ArgumentOutOfRangeException(nameof(damage), damage,
                    "[Combat] EnemyHit의 damage는 1 이상이어야 합니다(살아 있는 적의 피격 결과). " +
                    "RaiseEnemyHit을 부르는 Enemies 코드(Enemy·HealthController)가 HitResult.Damage를 그대로 넘기는지 확인하세요.");
            if (hpLeft < 0)
                throw new ArgumentOutOfRangeException(nameof(hpLeft), hpLeft,
                    "[Combat] EnemyHit의 hpLeft는 0 이상이어야 합니다(처치 타격이면 0). " +
                    "RaiseEnemyHit을 부르는 Enemies 코드가 남은 HP를 0 아래로 내려 보내지 않는지 확인하세요.");
            return hpLeft > 0;
        }

        /// <summary>prewarm·maxActive 조합이 쓸 수 있는 값인지(prewarm 0~MaxPrewarm, maxActive ≥ 1, prewarm ≤ maxActive).</summary>
        public static bool AreLimitsValid(int prewarm, int maxActive) =>
            maxActive >= 1 && prewarm >= 0 && prewarm <= MaxPrewarm && prewarm <= maxActive;

        /// <summary>
        /// 인스펙터 입력 보정(OnValidate용). maxActive를 1 이상으로 올린 뒤 prewarm을 0~min(MaxPrewarm, maxActive)로 자른다.
        /// 상한(maxActive)이 기준이라 prewarm이 더 크면 prewarm을 내린다. 결과는 항상 AreLimitsValid를 만족한다.
        /// </summary>
        public static void ClampLimits(ref int prewarm, ref int maxActive)
        {
            if (maxActive < 1) maxActive = 1;
            int prewarmCap = Math.Min(MaxPrewarm, maxActive);
            if (prewarm < 0) prewarm = 0;
            else if (prewarm > prewarmCap) prewarm = prewarmCap;
        }
    }
}
