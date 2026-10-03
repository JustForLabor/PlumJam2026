using System;

namespace Game.Enemies
{
    public readonly struct SpawnEntry
    {
        public readonly int FromWave, Weight;
        public SpawnEntry(int fromWave, int weight) { FromWave = fromWave; Weight = weight; }
    }

    public sealed class WaveRules
    {
        public float WaveSeconds = 30, StartSpawnInterval = 2, SpawnIntervalFactor = .92f, MinSpawnInterval = .4f;
        public float SpeedScaleStep = .06f, MaxSpeedScale = 2.5f, HpScaleStep, XMargin01 = .08f;
        public int BossEvery = 5, BossTypeCount;
        public SpawnEntry[] Normals;

        public void Validate()
        {
            if (!Positive(WaveSeconds) || !Positive(StartSpawnInterval) || !Positive(MinSpawnInterval)
                || MinSpawnInterval > StartSpawnInterval || !Positive(SpawnIntervalFactor) || SpawnIntervalFactor > 1
                || !NonNegative(SpeedScaleStep) || !Positive(MaxSpeedScale) || MaxSpeedScale < 1
                || !NonNegative(HpScaleStep) || !NonNegative(XMargin01) || XMargin01 >= .5f
                || BossEvery < 0 || BossTypeCount < 0 || Normals == null || Normals.Length == 0)
                throw new ArgumentException("Invalid wave configuration.");
            long total = 0;
            bool firstWave = false;
            foreach (var entry in Normals)
            {
                if (entry.FromWave < 1 || entry.Weight < 1) throw new ArgumentException("Invalid spawn entry.");
                total += entry.Weight;
                firstWave |= entry.FromWave == 1;
            }
            if (!firstWave || total > int.MaxValue) throw new ArgumentException("Wave one needs candidates; total weight must fit Int32.");
        }
        public static bool NonNegative(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;
        public static bool Positive(float value) => NonNegative(value) && value > 0;
        private static void CheckWave(int wave) { if (wave < 1) throw new ArgumentException("Wave must be positive."); }
        public bool IsBossWave(int wave) { CheckWave(wave); return BossEvery > 0 && BossTypeCount > 0 && wave % BossEvery == 0; }
        public float SpawnIntervalAt(int wave) { CheckWave(wave); return Math.Max(MinSpawnInterval, (float)(StartSpawnInterval * Math.Pow(SpawnIntervalFactor, wave - 1))); }
        public float SpeedScaleAt(int wave) { CheckWave(wave); return (float)Math.Min(MaxSpeedScale, 1d + SpeedScaleStep * (wave - 1d)); }
        public float HpScaleAt(int wave) { CheckWave(wave); return (float)Math.Min(float.MaxValue, 1d + HpScaleStep * (wave - 1d)); }
        internal WaveRules Copy()
        {
            var copy = (WaveRules)MemberwiseClone();
            copy.Normals = (SpawnEntry[])Normals.Clone();
            return copy;
        }
    }
}
