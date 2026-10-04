using System;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브·난이도 곡선 공식(T19). WaveData 값을 복사해 만드는 불변 객체이고, 값은 생성할 때 한 번 검사한다.
    /// 웨이브 w(1부터)는 시각 [WaveSeconds × (w−1), WaveSeconds × w)를 차지한다(경계 시각은 다음 웨이브). 웨이브는 끝나지 않는다.
    ///   HP(w)    = max(1, round(기본 HP × (1 + HpGrowthPerWave)^(w−1)))  ← 웨이브당 복리(10/4), Enemy.Init과 같은 MidpointRounding.ToEven, int 상한에서 멈춤
    ///   Count(w) = min(MaxCount, BaseCount + CountStep × floor((w−1) / CountStepWaves))
    ///   보스 웨이브 = BossEvery의 배수(0 = 보스 없음). 일반 적 Count(w)마리는 그대로 두고 보스 1마리를 더한다(10/4).
    ///   보스 HP = 일반 적 HP(w) × k, k = floor(Count(w) × BossRatio)(보스 HP 배율. 기본 10 × 0.5 = 5)
    ///   속도 배율(w) = min(MaxSpeedScale, (1 + SpeedGrowthPerWave)^(w−1))  ← 10/4, 일반 적·보스 모두 EnemyData 속도에 곱함
    /// </summary>
    public sealed class WaveRules
    {
        private const string Where = " WaveData 에셋을 확인하세요.";

        private readonly double hpGrowthFactor; // 1 + HpGrowthPerWave(웨이브당 HP 배율)
        private readonly double speedGrowthFactor; // 1 + SpeedGrowthPerWave(웨이브당 속도 배율)

        /// <exception cref="ArgumentOutOfRangeException">범위 밖·NaN·무한대 값</exception>
        /// <exception cref="ArgumentException">bossEvery &gt; 0인데 floor(baseCount × bossRatio)가 0(보스 HP 배율이 0)</exception>
        /// <param name="speedGrowthPerWave">웨이브당 낙하 속도 복리 증가율(0 = 속도 고정). 생략하면 0.</param>
        /// <param name="maxSpeedScale">속도 배율 상한(1 이상). 생략하면 1(속도 고정).</param>
        public WaveRules(float waveSeconds, float hpGrowthPerWave, int baseCount, int countStepWaves,
            int countStep, int maxCount, int bossEvery, float bossRatio, float speedGrowthPerWave = 0f, float maxSpeedScale = 1f)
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
            if (!(speedGrowthPerWave >= 0f) || float.IsInfinity(speedGrowthPerWave))
                throw new ArgumentOutOfRangeException(nameof(speedGrowthPerWave), speedGrowthPerWave, "웨이브당 속도 증가율(SpeedGrowthPerWave)은 0 이상의 유한한 값이어야 합니다." + Where);
            if (!(maxSpeedScale >= 1f) || float.IsInfinity(maxSpeedScale))
                throw new ArgumentOutOfRangeException(nameof(maxSpeedScale), maxSpeedScale, "속도 배율 상한(MaxSpeedScale)은 1 이상의 유한한 값이어야 합니다(1 = 속도 고정)." + Where);
            if (!(bossRatio > 0f && bossRatio < 1f))
                throw new ArgumentOutOfRangeException(nameof(bossRatio), bossRatio, "보스 HP 배율 비율(BossRatio)은 0보다 크고 1보다 작아야 합니다." + Where);
            WaveSeconds = waveSeconds; HpGrowthPerWave = hpGrowthPerWave; BaseCount = baseCount; CountStepWaves = countStepWaves;
            CountStep = countStep; MaxCount = maxCount; BossEvery = bossEvery; BossRatio = bossRatio;
            // 인스펙터에 보이는 값(float → decimal은 유효숫자 7자리)으로 복리 배율을 만든다: 0.1f는 실제로 0.100000001이라
            // double로 그대로 쓰면 웨이브가 쌓일수록 1.1^(w−1)에서 벗어난다. decimal 범위(약 7.9e28)를 넘는 값은 그대로 쓴다.
            hpGrowthFactor = 1d + InspectorValue(hpGrowthPerWave);
            SpeedGrowthPerWave = speedGrowthPerWave; MaxSpeedScale = maxSpeedScale;
            speedGrowthFactor = 1d + InspectorValue(speedGrowthPerWave);
            // Count(w) ≥ BaseCount이므로 1웨이브 기준으로 1 이상이면 모든 보스 웨이브에서 보스 HP 배율 k ≥ 1이다.
            if (bossEvery > 0 && Replaced(baseCount) < 1)
                throw new ArgumentException($"보스 HP 배율 floor(BaseCount {baseCount} × BossRatio {bossRatio})가 0입니다(보스 HP 0). " +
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
        public float SpeedGrowthPerWave { get; }
        public float MaxSpeedScale { get; }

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

        /// <summary>
        /// wave 웨이브의 낙하 속도 배율 = min(MaxSpeedScale, (1 + SpeedGrowthPerWave)^(wave−1))(웨이브당 복리, 10/4).
        /// Enemy.Init·IEnemySpawner.Spawn의 speedScale로 넘긴다(일반 적·보스 공통). 1 이상 MaxSpeedScale 이하이고, 큰 웨이브에서 무한대가 돼도 상한에서 멈춘다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public float SpeedScaleAt(int wave)
        {
            RequireWave(wave);
            return (float)Math.Min(MaxSpeedScale, Math.Pow(speedGrowthFactor, wave - 1d));
        }

        /// <summary>wave 웨이브의 일반 적 수 Count(w). 보스 웨이브에서는 여기에 보스 1마리가 더해진다.</summary>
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

        /// <summary>보스 HP 배율 k = floor(Count(w) × BossRatio). 보스 HP = 일반 적 HP(w) × k(종류가 여럿이면 k마리 HP 합). 보스 웨이브가 아니면 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public int BossHpMultiplier(int wave) => IsBossWave(wave) ? Replaced(CountAt(wave)) : 0;

        /// <summary>wave 웨이브에 나오는 일반 적 수 = Count(w). 보스 웨이브에서도 일반 적을 보스로 바꾸지 않는다(10/4, 보스는 1마리 추가).</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 1 미만</exception>
        public int NormalCountAt(int wave) => CountAt(wave);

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

        // 인스펙터에 보이는 값(float → decimal은 유효숫자 7자리): 0.1f(0.100000001)의 오차가 복리로 쌓이지 않게 한다.
        // decimal 범위(약 7.9e28)를 넘는 값은 그대로 쓴다.
        private static double InspectorValue(float value) => value < 1e28f ? (double)(decimal)value : value;

        private static void RequireWave(int wave)
        {
            if (wave < 1)
                throw new ArgumentOutOfRangeException(nameof(wave), wave, "웨이브 번호는 1 이상이어야 합니다(첫 웨이브 = 1).");
        }
    }
}
