using System;

namespace Game.Craft
{
    /// <summary>그리드가 가득 찼을 때 생성 처리.</summary>
    public enum WhenFullPolicy
    {
        /// <summary>생성을 건너뛰고 버린다(누적·예약 없음, 게임오버 아님).</summary>
        PauseSpawn = 0
    }

    /// <summary>생성할 레벨과 가중치.</summary>
    public readonly struct WeightedLevel
    {
        public readonly int Level;
        public readonly int Weight;

        /// <exception cref="ArgumentOutOfRangeException">level &lt; 1, weight &lt; 0</exception>
        public WeightedLevel(int level, int weight)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), level, "1 이상이어야 합니다.");
            if (weight < 0) throw new ArgumentOutOfRangeException(nameof(weight), weight, "0 이상이어야 합니다.");
            Level = level;
            Weight = weight;
        }

        public override string ToString() => $"Lv{Level}×{Weight}";
    }

    /// <summary>블록 생성 "조건" 값 객체. 기본값 = 2048 규칙(유효 이동마다 1개, 타이머·처치 생성 끔). SO 값을 복사해 채운다.</summary>
    public sealed class SpawnRules
    {
        /// <summary>유효 이동 1회당 생성 수.</summary>
        public int PerMove = 1;

        /// <summary>타이머 생성 주기(초). 0 = 끔.</summary>
        public float Interval = 0f;

        /// <summary>타이머 주기마다 생성 수.</summary>
        public int PerTimer = 1;

        /// <summary>적 처치 1회당 생성 수.</summary>
        public int PerKill = 0;

        public WeightedLevel[] Levels = { new WeightedLevel(1, 90), new WeightedLevel(2, 10) };

        /// <summary>라운드 시작 때 생성 수.</summary>
        public int StartCount = 2;

        public WhenFullPolicy WhenFull = WhenFullPolicy.PauseSpawn;

        /// <summary>발사로 그리드가 완전히 비면 랜덤 빈 칸에 즉시 생성할 수(0 = 끔). 팀장 결정.</summary>
        public int EmptyRefillCount = 2;

        public SpawnRules Clone()
        {
            var copy = (SpawnRules)MemberwiseClone();
            copy.Levels = Levels == null ? null : (WeightedLevel[])Levels.Clone();
            return copy;
        }

        /// <summary>
        /// Levels의 레벨마다 bonus를 더한 복사본(가중치는 그대로). 세이브포인트 시작 판의 새 블록(10/30).
        /// maxLevel이 0보다 크면 그 레벨에서 멈춘다. bonus 0이면 그냥 복사본.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">bonus·maxLevel이 음수</exception>
        /// <exception cref="ArgumentException">Levels가 null</exception>
        public SpawnRules WithLevelBonus(int bonus, int maxLevel)
        {
            if (bonus < 0) throw new ArgumentOutOfRangeException(nameof(bonus), bonus, "레벨 보너스는 0 이상이어야 합니다.");
            if (maxLevel < 0) throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "0(상한 없음) 이상이어야 합니다.");
            if (Levels == null) throw new ArgumentException("Levels가 비어 있습니다.", nameof(Levels));

            SpawnRules copy = Clone();
            for (int i = 0; i < copy.Levels.Length; i++)
            {
                long level = (long)copy.Levels[i].Level + bonus;
                if (maxLevel > 0) level = Math.Min(level, Math.Max(maxLevel, copy.Levels[i].Level));
                copy.Levels[i] = new WeightedLevel((int)Math.Min(level, int.MaxValue), copy.Levels[i].Weight);
            }
            return copy;
        }

        /// <param name="maxLevel">판의 최고 레벨. 0이면 레벨 상한 검사를 하지 않는다.</param>
        /// <exception cref="ArgumentException">음수, 가중치 합 0, 레벨이 maxLevel 초과 등</exception>
        public void Validate(int maxLevel)
        {
            if (maxLevel < 0) throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "0(상한 없음) 이상이어야 합니다.");

            RequireNonNegative(PerMove, nameof(PerMove));
            RequireNonNegative(PerTimer, nameof(PerTimer));
            RequireNonNegative(PerKill, nameof(PerKill));
            RequireNonNegative(StartCount, nameof(StartCount));
            RequireNonNegative(EmptyRefillCount, nameof(EmptyRefillCount));

            if (float.IsNaN(Interval) || float.IsInfinity(Interval) || Interval < 0f)
                throw new ArgumentException($"Interval은 0 이상의 유한한 값이어야 합니다: {Interval}", nameof(Interval));
            if (!Enum.IsDefined(typeof(WhenFullPolicy), WhenFull))
                throw new ArgumentException($"정의되지 않은 WhenFull: {WhenFull}", nameof(WhenFull));

            if (Levels == null || Levels.Length == 0)
                throw new ArgumentException("Levels가 비어 있습니다.", nameof(Levels));

            long weightSum = 0;
            foreach (WeightedLevel entry in Levels)
            {
                if (entry.Level < 1)
                    throw new ArgumentException($"Levels의 레벨은 1 이상이어야 합니다: {entry}", nameof(Levels));
                if (entry.Weight < 0)
                    throw new ArgumentException($"Levels의 가중치는 0 이상이어야 합니다: {entry}", nameof(Levels));
                if (maxLevel > 0 && entry.Level > maxLevel)
                    throw new ArgumentException($"Levels의 레벨 {entry.Level}이 MaxLevel {maxLevel}을 넘습니다.", nameof(Levels));
                weightSum += entry.Weight;
            }

            if (weightSum <= 0)
                throw new ArgumentException("Levels의 가중치 합이 0입니다.", nameof(Levels));
        }

        private static void RequireNonNegative(int value, string name)
        {
            if (value < 0)
                throw new ArgumentException($"{name}는 0 이상이어야 합니다: {value}", name);
        }
    }
}
