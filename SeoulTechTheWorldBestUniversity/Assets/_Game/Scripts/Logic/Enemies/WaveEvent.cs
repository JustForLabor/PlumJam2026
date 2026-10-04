namespace Game.Enemies
{
    public enum WaveEventKind
    {
        /// <summary>웨이브 시작. 그 웨이브의 Spawn보다 먼저 나온다.</summary>
        WaveStarted = 0,
        /// <summary>적 1마리 스폰(일반 또는 보스).</summary>
        Spawn = 1,
        /// <summary>웨이브 소탕(10/5 T44): 예정 스폰이 다 나왔고 필드가 비었다. 쉬는 시간이 시작된다. Wave = 소탕한 웨이브, IsBoss = 다음 웨이브가 보스인가.</summary>
        WaveCleared = 2,
        /// <summary>쉬는 시간 카운트다운(10/5 T44): 남은 시간이 정수 초를 지날 때마다(소탕 순간은 제외). Wave = 다음 웨이브, IsBoss = 그 웨이브가 보스인가, SecondsLeft = 남은 초(올림).</summary>
        Countdown = 3
    }

    /// <summary>
    /// WaveSchedule이 내는 일정 항목. Seconds = 그 항목이 나온 일정표 시각(초, WaveSchedule.Elapsed).
    /// 같은 Tick 안에서도 시간 순서대로 나온다.
    /// </summary>
    public readonly struct WaveEvent
    {
        public readonly WaveEventKind Kind;
        /// <summary>WaveStarted·Spawn: 그 웨이브. WaveCleared: 소탕한 웨이브. Countdown: 다음 웨이브.</summary>
        public readonly int Wave;
        /// <summary>WaveStarted: 보스 웨이브인가. Spawn: 보스를 스폰하는가. WaveCleared·Countdown: 다음 웨이브가 보스인가.</summary>
        public readonly bool IsBoss;
        /// <summary>일반 적 종류(WaveData.Normals 인덱스). 보스·WaveStarted·WaveCleared·Countdown은 −1.</summary>
        public readonly int TypeIndex;
        /// <summary>가로 위치 비율(여백 포함, 0~1). Spawn만.</summary>
        public readonly float X01;
        /// <summary>스폰할 적의 HP(절대값). Spawn만.</summary>
        public readonly int Hp;
        /// <summary>Countdown의 남은 초(올림, 1 이상). 그 밖은 0.</summary>
        public readonly int SecondsLeft;
        public readonly double Seconds;

        private WaveEvent(WaveEventKind kind, int wave, bool isBoss, int typeIndex, float x01, int hp, int secondsLeft, double seconds)
        {
            Kind = kind; Wave = wave; IsBoss = isBoss; TypeIndex = typeIndex; X01 = x01; Hp = hp; SecondsLeft = secondsLeft; Seconds = seconds;
        }

        internal static WaveEvent Started(int wave, bool isBoss, double seconds) =>
            new WaveEvent(WaveEventKind.WaveStarted, wave, isBoss, -1, 0f, 0, 0, seconds);
        internal static WaveEvent Normal(int wave, int typeIndex, float x01, int hp, double seconds) =>
            new WaveEvent(WaveEventKind.Spawn, wave, false, typeIndex, x01, hp, 0, seconds);
        internal static WaveEvent Boss(int wave, float x01, int hp, double seconds) =>
            new WaveEvent(WaveEventKind.Spawn, wave, true, -1, x01, hp, 0, seconds);
        internal static WaveEvent Cleared(int clearedWave, bool nextIsBoss, double seconds) =>
            new WaveEvent(WaveEventKind.WaveCleared, clearedWave, nextIsBoss, -1, 0f, 0, 0, seconds);
        internal static WaveEvent CountdownTo(int nextWave, bool nextIsBoss, int secondsLeft, double seconds) =>
            new WaveEvent(WaveEventKind.Countdown, nextWave, nextIsBoss, -1, 0f, 0, secondsLeft, seconds);

        public override string ToString()
        {
            switch (Kind)
            {
                case WaveEventKind.WaveStarted: return $"W{Wave} {(IsBoss ? "Boss" : "")}WaveStarted @{Seconds:0.###}s";
                case WaveEventKind.WaveCleared: return $"W{Wave} Cleared (next boss={IsBoss}) @{Seconds:0.###}s";
                case WaveEventKind.Countdown: return $"W{Wave} Countdown {SecondsLeft} (boss={IsBoss}) @{Seconds:0.###}s";
                default: return $"W{Wave} Spawn {(IsBoss ? "Boss" : "Normal#" + TypeIndex)} hp={Hp} x={X01:0.###} @{Seconds:0.###}s";
            }
        }
    }
}
