using System;
using System.Collections.Generic;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브 진행 일정(T19, T14 SpawnSchedule 대체). Start = 라운드 시작 = 1웨이브 시작. 시간은 호출자가 Playing일 때만 scaled dt로 넘긴다.
    /// Start·Tick이 끝나면 예정 시각 ≤ Elapsed인 항목이 모두 시간 순서대로 output에 들어가 있다
    /// (dt가 커서 여러 웨이브를 한 번에 건너도 순서가 같다). 한 웨이브 안에서는 WaveStarted가 그 웨이브의 Spawn보다 먼저다.
    ///   일반 웨이브: Count(w)마리를 웨이브 시작 + i × WaveSeconds / Count(w) (i = 0..Count(w)−1)에.
    ///   보스 웨이브: 보스 1마리를 웨이브 시작에, 일반 n = Count(w)마리를 웨이브 시작 + i × WaveSeconds / (n + 1) (i = 1..n)에(보스는 추가, 10/4).
    ///   보스 HP = 일반 적 k마리 HP의 합, k = Rules.BossHpMultiplier(w)(종류는 일반 스폰처럼 무작위로 뽑는다. 종류가 하나면 HP(w) × k).
    /// 웨이브 시계는 적이 살아 있어도(보스 포함) 멈추지 않는다.
    /// 일반 적 종류(Normals 인덱스)와 가로 위치는 주어진 System.Random으로 뽑는다(T14와 같이 종류 → 위치 순).
    /// </summary>
    public sealed class WaveSchedule
    {
        private readonly float margin;
        private readonly int[] normalHps;
        private readonly Random random;
        private double waveStart;
        private int slot, slots; // 현재 웨이브에서 다음에 낼 칸과 칸 수(보스 웨이브는 0번 칸이 보스)

        /// <param name="rules">웨이브 공식.</param>
        /// <param name="xMargin01">가로 여백(0 이상 0.5 미만). 위치는 [xMargin01, 1 − xMargin01].</param>
        /// <param name="normalHps">일반 적 종류별 기본 HP(WaveData.Normals 순서). 복사해 둔다.</param>
        /// <param name="random">종류·위치 난수. seed를 고정하면 같은 일정이 나온다.</param>
        /// <exception cref="ArgumentNullException">rules, normalHps, random이 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">xMargin01이 범위 밖·NaN, 기본 HP가 1 미만</exception>
        /// <exception cref="ArgumentException">normalHps가 비어 있음</exception>
        public WaveSchedule(WaveRules rules, float xMargin01, int[] normalHps, Random random)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (!(xMargin01 >= 0f && xMargin01 < 0.5f))
                throw new ArgumentOutOfRangeException(nameof(xMargin01), xMargin01, "가로 여백(XMargin01)은 0 이상 0.5 미만이어야 합니다. WaveData 에셋을 확인하세요.");
            if (normalHps == null) throw new ArgumentNullException(nameof(normalHps));
            if (normalHps.Length == 0)
                throw new ArgumentException("일반 적 종류가 하나 이상 있어야 합니다. WaveData.Normals를 확인하세요.", nameof(normalHps));
            foreach (int hp in normalHps)
                if (hp < 1) throw new ArgumentOutOfRangeException(nameof(normalHps), hp, "일반 적 기본 HP는 1 이상이어야 합니다. EnemyData를 확인하세요.");
            Rules = rules; margin = xMargin01; this.normalHps = (int[])normalHps.Clone();
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public WaveRules Rules { get; }
        public bool IsRunning { get; private set; }
        /// <summary>일정표 시각(초). Start 때 시작 웨이브의 시작 시각(1웨이브면 0)에서 출발해 Tick만큼 흐른다. 멈춰 있으면 0.</summary>
        public double Elapsed { get; private set; }
        /// <summary>마지막으로 WaveStarted를 낸 웨이브(라운드 밖 0). Start·Tick이 끝난 뒤에는 Rules.WaveAt(Elapsed)와 같다.</summary>
        public int Wave { get; private set; }
        /// <summary>현재 웨이브가 보스 웨이브인가(라운드 밖 false).</summary>
        public bool IsBossWave { get; private set; }

        /// <summary>새 라운드를 0초부터 시작한다(진행 중이던 일정은 버린다). 0초 항목인 1웨이브 WaveStarted와 첫 스폰을 바로 output에 넣는다.</summary>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public void Start(List<WaveEvent> output) => Start(output, 1);

        /// <summary>
        /// 새 라운드를 startWave 웨이브의 시작 시각(Rules.WaveStartSeconds)부터 시작한다. 그 앞 웨이브는 건너뛰고(WaveStarted·스폰 없음),
        /// startWave의 WaveStarted와 그 시각 항목을 바로 output에 넣는다. Elapsed는 일정표 시각이라 WaveStartSeconds(startWave)에서 출발한다.
        /// 개발 빌드의 시작 웨이브 점프(보스·후반 확인)용. startWave = 1이면 Start(output)과 같다.
        /// </summary>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">startWave가 1 미만</exception>
        public void Start(List<WaveEvent> output, int startWave)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (startWave < 1) throw new ArgumentOutOfRangeException(nameof(startWave), startWave, "시작 웨이브는 1 이상이어야 합니다.");
            Reset(); IsRunning = true;
            Wave = startWave - 1; Elapsed = Rules.WaveStartSeconds(startWave);
            Drain(output);
        }

        /// <summary>멈추고 라운드 밖 상태로 돌린다. 다음 Start 전까지 Tick은 아무것도 내지 않는다.</summary>
        public void Reset()
        {
            IsRunning = false; IsBossWave = false; Elapsed = waveStart = 0d; Wave = slot = slots = 0;
        }

        /// <summary>시간을 dt초 흘리고, 그동안 예정 시각이 된 항목을 순서대로 output에 더한다(output을 비우지 않는다). dt = 0이면 아무것도 하지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만·NaN·무한대</exception>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public void Tick(float dt, List<WaveEvent> output)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상의 유한한 값이어야 합니다.");
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (!IsRunning || dt == 0f) return;
            Elapsed += dt;
            Drain(output);
        }

        private void Drain(List<WaveEvent> output)
        {
            while (true)
            {
                if (slot < slots)
                {
                    double at = waveStart + (double)Rules.WaveSeconds * slot / slots;
                    if (at > Elapsed) return;
                    output.Add(IsBossWave && slot == 0 ? SpawnBoss(at) : SpawnNormal(at));
                    slot++;
                    continue;
                }
                if (Wave == int.MaxValue) return; // 도달할 수 없는 상한(30초 웨이브로 약 2천 년). int 넘침만 막는다.
                double next = Rules.WaveStartSeconds(Wave + 1);
                if (next > Elapsed) return;
                Wave++; waveStart = next; IsBossWave = Rules.IsBossWave(Wave); slot = 0;
                slots = IsBossWave ? Rules.NormalCountAt(Wave) + 1 : Rules.CountAt(Wave);
                output.Add(WaveEvent.Started(Wave, IsBossWave, next));
            }
        }

        private WaveEvent SpawnNormal(double at)
        {
            int type = random.Next(normalHps.Length);
            return WaveEvent.Normal(Wave, type, NextX01(), Rules.HpAt(normalHps[type], Wave), at);
        }

        private WaveEvent SpawnBoss(double at)
        {
            long hp = 0;
            for (int i = Rules.BossHpMultiplier(Wave); i > 0; i--)
                hp = Math.Min(int.MaxValue, hp + Rules.HpAt(normalHps[random.Next(normalHps.Length)], Wave));
            return WaveEvent.Boss(Wave, NextX01(), (int)hp, at);
        }

        private float NextX01() => margin + (float)random.NextDouble() * (1f - 2f * margin);
    }
}
