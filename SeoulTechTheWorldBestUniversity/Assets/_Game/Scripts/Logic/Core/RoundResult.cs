using System;

namespace Game.Core
{
    /// <summary>라운드 결과. RoundEnded로 전달된다. Currency는 표시용(지급은 Meta가 EnemyKilled로 처리).</summary>
    public readonly struct RoundResult
    {
        public readonly int Wave;
        public readonly int Kills;
        public readonly int Currency;
        public readonly float Seconds;

        /// <exception cref="ArgumentOutOfRangeException">음수 값</exception>
        public RoundResult(int wave, int kills, int currency, float seconds)
        {
            if (wave < 0) throw new ArgumentOutOfRangeException(nameof(wave), wave, "0 이상이어야 합니다.");
            if (kills < 0) throw new ArgumentOutOfRangeException(nameof(kills), kills, "0 이상이어야 합니다.");
            if (currency < 0) throw new ArgumentOutOfRangeException(nameof(currency), currency, "0 이상이어야 합니다.");
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "0 이상이어야 합니다.");
            Wave = wave;
            Kills = kills;
            Currency = currency;
            Seconds = seconds;
        }

        public override string ToString() => $"Wave={Wave}, Kills={Kills}, Currency={Currency}, Seconds={Seconds:0.0}";
    }
}
