using System;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브·난이도 곡선 공식(T19). WaveData 값을 복사해 만드는 불변 객체이고, 값은 생성할 때 한 번 검사한다.
    /// 웨이브 w(1부터)는 시각 [WaveSeconds × (w−1), WaveSeconds × w)를 차지한다(경계 시각은 다음 웨이브). 웨이브는 끝나지 않는다.
    ///   HP(w)    = max(1, round(기본 HP × (1 + HpGrowthPerWave)^(w−1)))  ← 웨이브당 복리(10/4), Enemy.Init과 같은 MidpointRounding.ToEven, int 상한에서 멈춤
    ///   Count(w) = min(MaxCount, BaseCount + CountStep × floor((w−1) / CountStepWaves))
    ///   보스 웨이브 = BossEvery의 배수(0 = 보스 없음). 일반 적 k = floor(Count(w) × BossRatio)마리를 보스 1마리로 바꾼다(보존형).
    /// 낙하 속도는 웨이브와 관계없이 EnemyData 값 그대로다.
    /// </summary>
    public sealed class WaveRules
    {
        private const string Where = " WaveData 에셋을 확인하세요.";

        private readonly double hpGrowthFactor; // 1 + HpGrowthPerWave(웨이브당 HP 배율)

        /// <exception cref="ArgumentOutOfRangeException">범위 밖·NaN·무한대 값</exception>
        /// <exception cref="ArgumentException">bossEvery &gt; 0인데 floor(baseCount × bossRatio)가 0(보스 웨이브에 보스로 바꿀 일반 적이 없음)</exception>
        public WaveRules(float waveSeconds, float hpGrowthPerWave, int baseCount, int countStepWaves,
            int countStep, int maxCount, int bossEvery, float bossRatio)
        {
            if (!(waveSeconds > 0f) || float.IsInfinity(waveSeconds))
                throw new ArgumentOutOfRangeException(nameof(waveSeconds), waveSeconds, "웨이브 길이(WaveSeconds)는 0보다 큰 유한한 값이어야 합니다." + Where);
            if (!(hpGrowthPerWave >= 0f) || float.IsInfinity(hpGrowthPerWave))
                throw new ArgumentOutOfRangeException(nameof(hpGrowthPerWave), hpGrowthPerWave, "웨이브당 HP 증가율(HpGrowthPerWave)은 0 이상의 유한한 값이어야 합니다." + Where);
            if (baseCount < 1)
                throw new ArgumentOutOfRangeException(nameof(baseCount), baseCount, "1웨이브 적 수(BaseCount)는 1 이상이어야 합니다." + Where);
            if (countStepWaves < 1)
                throw new ArgumentOutOfRangeException(nameof(countStepWaves), countStepWaves, "적 수가 늘어나는 웨이브 간격(CountStepWaves)은 1 이상이어야 합니다." + Where);
            if (countStep < 0)
                throw new ArgumentOutOfRangeException(nameof(countStep), countStep, "간격마다 늘어나는 적 수(CountStep)는 0 이상이어야 합니다." + Where);
            if (maxCount < baseCount)
                throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount, $"웨이브당 최대 적 수(MaxCount)는 BaseCount({baseCount}) 이상이어야 합니다." + Where);
            if (bossEvery < 0)
                throw new ArgumentOutOfRangeException(nameof(bossEvery), bossEvery, "보스 주기(BossEvery)는 0(보스 없음) 이상이어야 합니다." + Where);
            if (!(bossRatio > 0f && bossRatio < 1f))
                throw new ArgumentOutOfRangeException(nameof(bossRatio), bossRatio, "보스로 바꿀 비율(BossRatio)은 0보다 크고 1보다 작아야 합니다." + Where);
            WaveSeconds = waveSeconds; HpGrowthPerWave = hpGrowthPerWave; BaseCount = baseCount; CountStepWaves = countStepWaves;
            CountStep = countStep; MaxCount = maxCount; BossEvery = bossEvery; BossRatio = bossRatio;
            // 인스펙터에 보이는 값(float → decimal은 유효숫자 7자리)으로 복리 배율을 만든다: 0.1f는 실제로 0.100000001이라
            // double로 그대로 쓰면 웨이브가 쌓일수록 1.1^(w−1)에서 벗어난다. decimal 범위(약 7.9e28)를 넘는 값은 그대로 쓴다.
            hpGrowthFactor = 1d + (hpGrowthPerWave < 1e28f ? (double)(decimal)hpGrowthPerWave : hpGrowthPerWave);
            // Count(w) ≥ BaseCount이므로 1웨이브 기준으로 1 이상이면 모든 보스 웨이브에서 k ≥ 1이다.
            if (bossEvery > 0 && Replaced(baseCount) < 1)
                throw new ArgumentException($"보스 웨이브에서 보스로 바꿀 일반 적 수 floor(BaseCount {baseCount} × BossRatio {bossRatio})가 0입니다. " +
                    "BaseCount나 BossRatio를 늘리거나, 보스를 쓰지 않으려면 BossEvery를 0으로 두세요." + Where, nameof(bossRatio));
        }

        public float WaveSeconds { get; }
        public float HpGrowthPerWave { get; }
        public int BaseCount { get; }
        public int CountStepWaves { get; }
        public int CountStep { get; }
        public int MaxCount { get; }
        public int BossEvery { get; }
        public float BossRatio { get; }

        /// <summary>시각 seconds(라운드 시작 = 0초)가 속한 웨이브(1부터). 경계 시각은 다음 웨이브다. int 상한에서 멈춘다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">seconds가 0 미만·NaN·무한대</exception>
        public int WaveAt(double seconds)
        {
            if (!(seconds >= 0d) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "0 이상의 유한한 시각이어야 합니다.");
            double index = Math.Floor(seconds / WaveSeconds);
            int wave = index >= int.MaxValue - 1d ? int.MaxValue : (int)index + 1;
            // 나눗셈 반올림 오차로 경계가 어긋나지 않게, 일정표가 쓰는 WaveStartSeconds를 기준으로 맞춘다.
            if (seconds < WaveStartSeconds(wave)) wave--;
            else if (wave < int.MaxValue && seconds >= WaveStartSeconds(wave + 1)) wave++;
            return wave;
        }

        /// <summary>wave 웨이브가 시작하는 시각(초) = WaveSeconds × (wave − 1).</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public double WaveStartSeconds(int wave)
        {
            RequireWave(wave);
            return (wave - 1d) * WaveSeconds;
        }

        /// <summary>
        /// 기본 HP가 baseHp인 일반 적의 wave 웨이브 HP = baseHp × (1 + HpGrowthPerWave)^(wave−1)(웨이브당 복리, 10/4).
        /// 반올림은 Enemy.Init과 같은 ToEven. double로 계산해 큰 웨이브에서 넘치지 않고(무한대 포함) int 상한에서 멈춘다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">baseHp 또는 wave가 1 미만</exception>
        public int HpAt(int baseHp, int wave)
        {
            if (baseHp < 1)
                throw new ArgumentOutOfRangeException(nameof(baseHp), baseHp, "적 기본 HP는 1 이상이어야 합니다. EnemyData를 확인하세요.");
            RequireWave(wave);
            double hp = Math.Round(baseHp * Math.Pow(hpGrowthFactor, wave - 1d), MidpointRounding.ToEven);
            return (int)Math.Max(1d, Math.Min(int.MaxValue, hp));
        }

        /// <summary>wave 웨이브의 적 수 Count(w). 보스 웨이브에서는 보스로 바꾸기 전 수다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public int CountAt(int wave)
        {
            RequireWave(wave);
            long count = BaseCount + (long)CountStep * ((wave - 1) / CountStepWaves);
            return (int)Math.Min(MaxCount, count);
        }

        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public bool IsBossWave(int wave)
        {
            RequireWave(wave);
            return BossEvery > 0 && wave % BossEvery == 0;
        }

        /// <summary>보스 1마리로 바뀌는 일반 적 수 k = floor(Count(w) × BossRatio). 보스 웨이브가 아니면 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public int BossReplacedCount(int wave) => IsBossWave(wave) ? Replaced(CountAt(wave)) : 0;

        /// <summary>wave 웨이브에 나오는 일반 적 수 = Count(w) − k. 보스 웨이브에서도 1 이상이다(BossRatio &lt; 1).</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public int NormalCountAt(int wave) => CountAt(wave) - BossReplacedCount(wave);

        /// <summary>
        /// 목표 HP를 Enemy.Init·IEnemySpawner.Spawn의 hpScale(= targetHp / baseHp)로 바꾼다.
        /// Enemy.Init은 round(baseHp × hpScale, ToEven)로 되돌린다. float hpScale의 상대 오차가 2^-24 이하라
        /// targetHp &lt; 2^23(8,388,608)이면 정확히 targetHp가 되고, 그보다 크면 상대 오차 1e-7 수준의 근삿값이다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">baseHp 또는 targetHp가 1 미만</exception>
        public static float HpScale(int baseHp, int targetHp)
        {
            if (baseHp < 1)
                throw new ArgumentOutOfRangeException(nameof(baseHp), baseHp, "적 기본 HP는 1 이상이어야 합니다. EnemyData를 확인하세요.");
            if (targetHp < 1)
                throw new ArgumentOutOfRangeException(nameof(targetHp), targetHp, "목표 HP는 1 이상이어야 합니다.");
            return (float)((double)targetHp / baseHp);
        }

        // floor(count × BossRatio). 인스펙터에 보이는 값(float → decimal은 유효숫자 7자리로 반올림)으로 곱한다:
        // 0.7f는 실제로 0.69999999라 double로 곱하면 floor(10 × 0.7)이 6이 된다.
        private int Replaced(int count) => (int)Math.Floor((decimal)BossRatio * count);

        private static void RequireWave(int wave)
        {
            if (wave < 1)
                throw new ArgumentOutOfRangeException(nameof(wave), wave, "웨이브 번호는 1 이상이어야 합니다(첫 웨이브 = 1).");
        }
    }
}
