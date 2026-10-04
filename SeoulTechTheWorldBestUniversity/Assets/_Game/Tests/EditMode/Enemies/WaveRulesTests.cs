using System;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    public sealed class WaveRulesTests
    {
        // 10/4 결정 기본값: 기본 HP 4 → round(4 × 1.1^(w−1))(웨이브당 복리 10%), 적 수 10에서 5웨이브마다 +5, 60(W51)에서 상한.
        [TestCase(1, 4, 10)] [TestCase(5, 6, 10)] [TestCase(6, 6, 15)] [TestCase(10, 9, 15)] [TestCase(11, 10, 20)]
        [TestCase(15, 15, 20)] [TestCase(16, 17, 25)] [TestCase(20, 24, 25)] [TestCase(50, 427, 55)] [TestCase(51, 470, 60)] [TestCase(100, 50111, 60)]
        public void DefaultCurve_HpAndCount(int wave, int hp, int count)
        {
            var rules = Rules();
            Assert.That(rules.HpAt(4, wave), Is.EqualTo(hp));
            Assert.That(rules.CountAt(wave), Is.EqualTo(count));
        }

        // 10/4: 보스 웨이브도 일반 적은 Count(w) 그대로이고 보스 1마리를 더한다. 보스 HP 배율 = floor(Count(w) × BossRatio).
        [TestCase(10, 15, 7, 15)] [TestCase(20, 25, 12, 25)] [TestCase(30, 35, 17, 35)] [TestCase(60, 60, 30, 60)]
        public void BossWave_KeepsNormals_HpMultiplierIsFloorOfCountTimesRatio(int wave, int count, int replaced, int normals)
        {
            var rules = Rules();
            Assert.That(rules.IsBossWave(wave), Is.True);
            Assert.That(rules.CountAt(wave), Is.EqualTo(count));
            Assert.That(rules.BossHpMultiplier(wave), Is.EqualTo(replaced));
            Assert.That(rules.NormalCountAt(wave), Is.EqualTo(normals));
        }

        // 10/4 기본(WaveDefault): CountStep 0이면 모든 웨이브 10마리, 보스 웨이브는 일반 10 + 보스 1(보스 HP 배율 5).
        [TestCase(1)] [TestCase(10)] [TestCase(20)] [TestCase(51)] [TestCase(1000)] [TestCase(int.MaxValue)]
        public void FixedCount_StepZero_AlwaysBaseCount(int wave)
        {
            var rules = Rules(step: 0);
            Assert.That(rules.CountAt(wave), Is.EqualTo(10));
            Assert.That(rules.NormalCountAt(wave), Is.EqualTo(10));
            Assert.That(rules.BossHpMultiplier(wave), Is.EqualTo(rules.IsBossWave(wave) ? 5 : 0));
        }

        [TestCase(1)] [TestCase(9)] [TestCase(11)] [TestCase(19)] [TestCase(21)]
        public void NormalWave_HasNoBoss(int wave)
        {
            var rules = Rules();
            Assert.That(rules.IsBossWave(wave), Is.False);
            Assert.That(rules.BossHpMultiplier(wave), Is.EqualTo(0));
            Assert.That(rules.NormalCountAt(wave), Is.EqualTo(rules.CountAt(wave)));
        }

        [Test] public void BossEveryZero_NeverBoss()
        {
            var rules = Rules(baseCount: 1, bossEvery: 0);
            for (int wave = 1; wave <= 100; wave++) Assert.That(rules.IsBossWave(wave), Is.False);
        }

        // 인스펙터 값 그대로 곱한다: 0.7f(= 0.69999999)·0.9f도 10마리 기준 배율 7·9.
        [TestCase(0.5f, 5)] [TestCase(0.3f, 3)] [TestCase(0.7f, 7)] [TestCase(0.9f, 9)] [TestCase(0.15f, 1)] [TestCase(0.99f, 9)]
        public void BossHpMultiplier_UsesInspectorValue(float ratio, int replaced)
            => Assert.That(Rules(step: 0, bossEvery: 1, bossRatio: ratio).BossHpMultiplier(1), Is.EqualTo(replaced));

        [TestCase(0d, 1)] [TestCase(29.999d, 1)] [TestCase(30d, 2)] [TestCase(59.999d, 2)] [TestCase(60d, 3)] [TestCase(299.5d, 10)] [TestCase(300d, 11)]
        public void WaveAt_BoundaryBelongsToNextWave(double seconds, int wave) => Assert.That(Rules().WaveAt(seconds), Is.EqualTo(wave));

        [Test] public void WaveStart_MatchesWaveAt_EvenWithInexactLength()
        {
            foreach (float length in new[] { 30f, 0.1f, 7.3f, 1f / 3f })
            {
                var rules = Rules(waveSeconds: length);
                for (int wave = 1; wave <= 2000; wave++)
                {
                    double start = rules.WaveStartSeconds(wave);
                    Assert.That(rules.WaveAt(start), Is.EqualTo(wave), $"length {length}, wave {wave} start");
                    if (wave > 1) Assert.That(rules.WaveAt(Below(start)), Is.EqualTo(wave - 1), $"length {length}, just before wave {wave}");
                }
            }
        }

        [TestCase(3, 0.5f, 2, 4)] [TestCase(5, 0.5f, 2, 8)] [TestCase(2, 0.5f, 3, 4)] [TestCase(4, 0f, 99, 4)] [TestCase(10, 0.1f, 6, 16)] [TestCase(1, 0.25f, 3, 2)]
        public void Hp_RoundsHalfToEven_LikeEnemyInit(int baseHp, float growth, int wave, int expected)
            => Assert.That(Rules(growth: growth).HpAt(baseHp, wave), Is.EqualTo(expected));

        // 복리라 기본 HP 1·10%여도 약 233웨이브에서 int를 넘는다. double로 계산해 넘치지 않고 int 상한에서 멈춘다.
        [TestCase(1, 232)] [TestCase(1, 500)] [TestCase(1, int.MaxValue)] [TestCase(int.MaxValue, 2)]
        public void Compound_LargeWave_SaturatesWithoutOverflow(int baseHp, int wave)
        {
            int hp = Rules().HpAt(baseHp, wave);
            Assert.That(hp, Is.GreaterThan(1));
            if (wave >= 500 || baseHp == int.MaxValue) Assert.That(hp, Is.EqualTo(int.MaxValue));
        }

        // 10/4 사용자 결정 ×1.25(WaveDefault 0.25), 일반 적 기본 HP 1: 일반 HP와 보스 HP(= 일반 HP × k, k = floor(마릿수 × 0.5)).
        [TestCase(1, 1)] [TestCase(5, 2)] [TestCase(8, 5)] [TestCase(10, 7)] [TestCase(15, 23)] [TestCase(20, 69)] [TestCase(30, 646)]
        [TestCase(96, 1608611747)] [TestCase(97, 2010764683)] [TestCase(98, int.MaxValue)] [TestCase(500, int.MaxValue)] [TestCase(int.MaxValue, int.MaxValue)]
        public void Growth125_BaseHp1_ReferenceValuesAndSaturation(int wave, int hp)
            => Assert.That(Rules(growth: 0.25f).HpAt(1, wave), Is.EqualTo(hp));

        [TestCase(10, 49)] [TestCase(20, 828)]
        public void Growth125_BossHp_IsNormalHpTimesMultiplier(int wave, int bossHp)
        {
            var rules = Rules(growth: 0.25f);
            Assert.That(rules.HpAt(1, wave) * rules.BossHpMultiplier(wave), Is.EqualTo(bossHp));
        }

        [Test] public void Compound_IsMonotonicAndExactAtSmallWaves()
        {
            var rules = Rules();
            int previous = 0;
            for (int w = 1; w <= 500; w++)
            {
                int hp = rules.HpAt(1000, w);
                Assert.That(hp, Is.GreaterThanOrEqualTo(previous), $"wave {w}");
                previous = hp;
            }
            // 0.1f를 인스펙터 값(0.1)으로 쓰므로 1000 × 1.1^(w−1)과 같다: 1100, 1210, 1331, 1464.1 → 1464.
            Assert.That(rules.HpAt(1000, 2), Is.EqualTo(1100));
            Assert.That(rules.HpAt(1000, 4), Is.EqualTo(1331));
            Assert.That(rules.HpAt(1000, 5), Is.EqualTo(1464));
        }

        // 10/4 낙하 속도: 웨이브당 +3% 복리, 상한 2배(WaveDefault). 1.03^23 ≈ 1.974(W24), 1.03^24 ≈ 2.033 → W25부터 2.
        [TestCase(1, 1f)] [TestCase(2, 1.03f)] [TestCase(5, 1.12550881f)] [TestCase(10, 1.30477318f)] [TestCase(20, 1.75350586f)]
        [TestCase(24, 1.97358651f)] [TestCase(25, 2f)] [TestCase(30, 2f)] [TestCase(500, 2f)] [TestCase(int.MaxValue, 2f)]
        public void SpeedScale_CompoundsAndCapsAtMax(int wave, float expected)
            => Assert.That(SpeedRules(0.03f, 2f).SpeedScaleAt(wave), Is.EqualTo(expected).Within(1e-5f));

        [Test] public void SpeedScale_DefaultArguments_StayOne()
        {
            var rules = Rules();
            foreach (int wave in new[] { 1, 10, 100, int.MaxValue }) Assert.That(rules.SpeedScaleAt(wave), Is.EqualTo(1f), $"wave {wave}");
        }

        [Test] public void SpeedScale_ZeroGrowthOrMaxOne_StaysOne()
        {
            Assert.That(SpeedRules(0f, 2f).SpeedScaleAt(50), Is.EqualTo(1f));
            Assert.That(SpeedRules(0.5f, 1f).SpeedScaleAt(50), Is.EqualTo(1f));
        }

        [Test] public void SpeedScale_IsMonotonicWithinRange()
        {
            var rules = SpeedRules(0.03f, 2f);
            float previous = 0f;
            for (int w = 1; w <= 200; w++)
            {
                float scale = rules.SpeedScaleAt(w);
                Assert.That(scale, Is.InRange(1f, 2f), $"wave {w}");
                Assert.That(scale, Is.GreaterThanOrEqualTo(previous), $"wave {w}");
                previous = scale;
            }
        }

        [TestCase(-0.01f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(float.NegativeInfinity)]
        public void SpeedGrowth_Invalid_Throws(float growth)
            => Assert.Throws<ArgumentOutOfRangeException>(() => SpeedRules(growth, 2f));

        [TestCase(0.99f)] [TestCase(0f)] [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void MaxSpeedScale_Invalid_Throws(float max)
            => Assert.Throws<ArgumentOutOfRangeException>(() => SpeedRules(0.03f, max));

        [Test] public void SpeedScale_WaveBelowOne_Throws()
            => Assert.Throws<ArgumentOutOfRangeException>(() => SpeedRules(0.03f, 2f).SpeedScaleAt(0));

        [Test] public void HugeValues_Saturate()
        {
            var rules = new WaveRules(30f, 1e30f, 2, 1, int.MaxValue, int.MaxValue, 1, 0.99f);
            Assert.That(rules.HpAt(int.MaxValue, int.MaxValue), Is.EqualTo(int.MaxValue));
            Assert.That(rules.CountAt(int.MaxValue), Is.EqualTo(int.MaxValue));
            Assert.That(rules.CountAt(2), Is.EqualTo(int.MaxValue));
            Assert.That(rules.NormalCountAt(int.MaxValue), Is.GreaterThanOrEqualTo(1));
            Assert.That(rules.WaveAt(1e300), Is.EqualTo(int.MaxValue));
            Assert.That(rules.WaveStartSeconds(int.MaxValue), Is.EqualTo((int.MaxValue - 1d) * 30d));
        }

        // Enemy.Init(Runtime)의 HP 식을 그대로 옮긴 것. Runtime은 EditMode 테스트 어셈블리에서 참조할 수 없다.
        private static int EnemyInitHp(int baseHp, float hpScale)
            => (int)Math.Max(1d, Math.Min(int.MaxValue, Math.Round((double)baseHp * hpScale, MidpointRounding.ToEven)));

        [Test] public void HpScale_RoundTripsExactly_ThroughEnemyInit()
        {
            int[] bases = { 1, 2, 3, 4, 7, 10, 13, 97, 1000, 65537 };
            foreach (int b in bases)
            {
                for (int target = 1; target <= 30000; target++)
                    if (EnemyInitHp(b, WaveRules.HpScale(b, target)) != target) Assert.Fail($"base {b}, target {target}");
                var random = new Random(b);
                for (int i = 0; i < 20000; i++)
                {
                    int target = random.Next(1, 1 << 23);
                    if (EnemyInitHp(b, WaveRules.HpScale(b, target)) != target) Assert.Fail($"base {b}, target {target}");
                }
                for (int target = (1 << 23) - 2000; target < 1 << 23; target++)
                    if (EnemyInitHp(b, WaveRules.HpScale(b, target)) != target) Assert.Fail($"base {b}, target {target}");
            }
        }

        [Test] public void HpScale_HugeTarget_StaysFiniteAndClose()
        {
            float scale = WaveRules.HpScale(1, int.MaxValue);
            Assert.That(float.IsInfinity(scale), Is.False);
            Assert.That(EnemyInitHp(1, scale), Is.EqualTo(int.MaxValue));
            Assert.That(EnemyInitHp(7, WaveRules.HpScale(7, int.MaxValue)), Is.EqualTo(int.MaxValue).Within(1000));
        }

        [Test] public void InvalidSettings_Throw()
        {
            foreach (float bad in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => Rules(waveSeconds: bad), "waveSeconds " + bad);
            foreach (float bad in new[] { -0.01f, float.NaN, float.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => Rules(growth: bad), "growth " + bad);
            foreach (float bad in new[] { 0f, 1f, -0.5f, 1.5f, float.NaN, float.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => Rules(bossRatio: bad), "bossRatio " + bad);
            Assert.Throws<ArgumentOutOfRangeException>(() => Rules(baseCount: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rules(stepWaves: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rules(step: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rules(maxCount: 9));
            Assert.Throws<ArgumentOutOfRangeException>(() => Rules(bossEvery: -1));
            Assert.DoesNotThrow(() => Rules(growth: 0f, step: 0, maxCount: 10, bossEvery: 0));
        }

        [Test] public void BossWaveWithNothingToReplace_IsRejected()
        {
            // floor(1 × 0.5) = 0, floor(3 × 0.3) = 0: 보스 웨이브에 보스로 바꿀 일반 적이 없다.
            Assert.Throws<ArgumentException>(() => Rules(baseCount: 1, bossRatio: 0.5f));
            Assert.Throws<ArgumentException>(() => Rules(baseCount: 3, bossRatio: 0.3f));
            Assert.DoesNotThrow(() => Rules(baseCount: 1, bossRatio: 0.5f, bossEvery: 0));
            Assert.DoesNotThrow(() => Rules(baseCount: 2, bossRatio: 0.5f));
        }

        [Test] public void InvalidQueries_Throw()
        {
            var rules = Rules();
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.HpAt(4, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.HpAt(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.CountAt(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.IsBossWave(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.BossHpMultiplier(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.WaveStartSeconds(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.WaveAt(-0.001d));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.WaveAt(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.WaveAt(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveRules.HpScale(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveRules.HpScale(4, 0));
        }

        private static double Below(double value) => BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(value) - 1);

        private static WaveRules SpeedRules(float growth, float max)
            => new WaveRules(30f, 0.1f, 10, 5, 5, 60, 10, 0.5f, growth, max);

        internal static WaveRules Rules(float waveSeconds = 30f, float growth = 0.1f, int baseCount = 10, int stepWaves = 5,
            int step = 5, int maxCount = 60, int bossEvery = 10, float bossRatio = 0.5f)
            => new WaveRules(waveSeconds, growth, baseCount, stepWaves, step, maxCount, bossEvery, bossRatio);
    }
}
