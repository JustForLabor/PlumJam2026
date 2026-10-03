namespace Game.Enemies
{
    public enum WaveEventKind
    {
        /// <summary>웨이브 시작. 그 웨이브의 Spawn보다 먼저 나온다.</summary>
        WaveStarted = 0,
        /// <summary>적 1마리 스폰(일반 또는 보스).</summary>
        Spawn = 1
    }

    /// <summary>WaveSchedule이 시간 순서대로 내보내는 일정 항목 하나.</summary>
    public readonly struct WaveEvent
    {
        public readonly WaveEventKind Kind;
        /// <summary>항목이 속한 웨이브(1부터).</summary>
        public readonly int Wave;
        /// <summary>WaveStarted: 보스 웨이브인가. Spawn: 보스를 스폰하는가.</summary>
        public readonly bool IsBoss;
        /// <summary>일반 적 Spawn: WaveData.Normals 인덱스. 보스 Spawn과 WaveStarted는 -1.</summary>
        public readonly int TypeIndex;
        /// <summary>Spawn: 전장 가로 위치 0~1. XMargin01 여백이 이미 들어 있으므로 한 번만 적용한다. WaveStarted는 0.</summary>
        public readonly float X01;
        /// <summary>Spawn: 목표 HP(절대값). WaveStarted는 0.</summary>
        public readonly int Hp;
        /// <summary>예정 시각(라운드 시작 = 0초).</summary>
        public readonly double Seconds;

        private WaveEvent(WaveEventKind kind, int wave, bool isBoss, int typeIndex, float x01, int hp, double seconds)
        {
            Kind = kind; Wave = wave; IsBoss = isBoss; TypeIndex = typeIndex; X01 = x01; Hp = hp; Seconds = seconds;
        }

        internal static WaveEvent Started(int wave, bool isBoss, double seconds) =>
            new WaveEvent(WaveEventKind.WaveStarted, wave, isBoss, -1, 0f, 0, seconds);
        internal static WaveEvent Normal(int wave, int typeIndex, float x01, int hp, double seconds) =>
            new WaveEvent(WaveEventKind.Spawn, wave, false, typeIndex, x01, hp, seconds);
        internal static WaveEvent Boss(int wave, float x01, int hp, double seconds) =>
            new WaveEvent(WaveEventKind.Spawn, wave, true, -1, x01, hp, seconds);

        public override string ToString() => Kind == WaveEventKind.WaveStarted
            ? $"W{Wave} {(IsBoss ? "Boss" : "")}WaveStarted @{Seconds:0.###}s"
            : $"W{Wave} Spawn {(IsBoss ? "Boss" : "Normal#" + TypeIndex)} hp={Hp} x={X01:0.###} @{Seconds:0.###}s";
    }
}
