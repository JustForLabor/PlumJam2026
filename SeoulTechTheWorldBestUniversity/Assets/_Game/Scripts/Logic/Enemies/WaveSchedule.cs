using System;
using System.Collections.Generic;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브 진행(T19, 10/5 T44 웨이브별 상태로 개편). Start = 라운드 시작 = 첫 웨이브 시작. 시간은 호출자가 Playing일 때만 scaled dt로 넘긴다.
    /// 웨이브마다 두 상태를 오간다.
    ///   진행 중: 웨이브 시계(실제 경과)와 스폰 시계가 흐른다. 스폰 시계는 보통 실제와 같고, 빠른 진행이면 WaveSeconds ÷ FastSpawnSeconds배(30 ÷ 10 = 3배)로 흐른다.
    ///     일반 웨이브: Count(w)마리를 스폰 시계 i × WaveSeconds / Count(w) (i = 0..Count(w)−1)에.
    ///     보스 웨이브: 보스 1마리를 0에, 일반 n = Count(w)마리를 i × WaveSeconds / (n + 1) (i = 1..n)에(보스는 추가, 10/4).
    ///     보스 HP = 일반 적 k마리 HP의 합, k = Rules.BossHpMultiplier(w)(종류는 일반 스폰처럼 무작위로 뽑는다. 종류가 하나면 HP(w) × k).
    ///     → 소탕: 예정 스폰이 다 나왔고 필드가 비었으면(fieldEmpty, 이전 웨이브에서 넘어온 적 포함) WaveCleared를 내고 쉬는 시간으로.
    ///       이번 Tick에 스폰을 냈으면 그 적은 아직 필드에 없으므로(호출자가 output을 처리한 뒤에 생김) 다음 Tick부터 본다.
    ///     → 시간 초과: 웨이브 시계가 WaveSeconds가 되면 쉬는 시간 없이 바로 다음 웨이브(남은 적은 그대로).
    ///     보스 웨이브(10/30 규칙): 소탕·시간 초과가 없고 보스를 처치해야만(BossDefeated) 끝난다. 예정된 일반 적만 나오고 그 뒤로는 더 나오지 않는다.
    ///       보스가 방어선에 닿으면 그대로 게임 오버(LineDamageRule, 호출자 몫).
    ///   쉬는 시간(소탕 때만): IntermissionSeconds 동안 스폰 없음·웨이브 시계 정지. 남은 시간이 정수 초를 지날 때마다 Countdown, 끝나면 다음 WaveStarted.
    /// Start·Tick이 끝나면 그동안 일어난 항목이 시간 순서대로 output에 들어가 있다(dt가 커서 여러 웨이브를 건너도 같다).
    /// 한 웨이브 안에서는 WaveStarted가 그 웨이브의 Spawn보다 먼저다. 빠른 진행 여부는 Tick마다 받으므로 웨이브 중간에 바꾸면 그 순간부터 남은 스폰 간격이 바뀐다.
    /// 일반 적 종류(Normals 인덱스)와 가로 위치는 주어진 System.Random으로 뽑는다(T14와 같이 종류 → 위치 순).
    /// </summary>
    public sealed class WaveSchedule
    {
        private readonly float margin;
        private readonly int[] normalHps;
        private readonly Random random;
        private int slot, slots;      // 현재 웨이브에서 다음에 낼 칸과 칸 수(보스 웨이브는 0번 칸이 보스)
        // 시각은 모두 일정표 시각(Elapsed와 같은 축)으로 들고 비교한다. 남은 dt를 빼 가며 누적하면 큰 dt에서 경계가 오차로 어긋난다.
        private double waveStart;     // 현재 웨이브 시작 시각
        private double clearedAt;     // 소탕 시각(쉬는 시간 시작). 쉬는 시간에는 웨이브 시계가 여기서 멈춰 있다
        private double spawnClock;    // 현재 웨이브 스폰 시계(0..WaveSeconds, 빠른 진행이면 실제보다 빨리 흐름)
        private int nextCountdown;    // 쉬는 시간에 다음으로 낼 Countdown의 남은 초(0 = 더 없음)

        /// <param name="rules">웨이브 공식.</param>
        /// <param name="xMargin01">가로 여백(0 이상 0.5 미만). 위치는 [xMargin01, 1 − xMargin01].</param>
        /// <param name="normalHps">일반 적 종류별 기본 HP(WaveData.Normals 순서). 복사해 둔다.</param>
        /// <param name="random">종류·위치 난수. seed를 고정하면 같은 일정이 나온다.</param>
        /// <param name="intermissionSeconds">소탕 뒤 쉬는 시간(초, 0 이상). 0이면 소탕 즉시 다음 웨이브.</param>
        /// <param name="fastSpawnSeconds">빠른 진행일 때 웨이브 적을 모두 내보내는 시간(초, 0보다 큼). WaveSeconds 이상이면 빨라지지 않는다.</param>
        /// <exception cref="ArgumentNullException">rules, normalHps, random이 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">xMargin01이 범위 밖·NaN, 기본 HP가 1 미만, 쉬는 시간·빠른 진행 시간이 범위 밖·NaN·무한대</exception>
        /// <exception cref="ArgumentException">normalHps가 비어 있음</exception>
        public WaveSchedule(WaveRules rules, float xMargin01, int[] normalHps, Random random,
                            float intermissionSeconds = 3f, float fastSpawnSeconds = 10f)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (!(xMargin01 >= 0f && xMargin01 < 0.5f))
                throw new ArgumentOutOfRangeException(nameof(xMargin01), xMargin01, "가로 여백(XMargin01)은 0 이상 0.5 미만이어야 합니다. WaveData 에셋을 확인하세요.");
            if (normalHps == null) throw new ArgumentNullException(nameof(normalHps));
            if (normalHps.Length == 0)
                throw new ArgumentException("일반 적 종류가 하나 이상 있어야 합니다. WaveData.Normals를 확인하세요.", nameof(normalHps));
            foreach (int hp in normalHps)
                if (hp < 1) throw new ArgumentOutOfRangeException(nameof(normalHps), hp, "일반 적 기본 HP는 1 이상이어야 합니다. EnemyData를 확인하세요.");
            if (!(intermissionSeconds >= 0f) || float.IsInfinity(intermissionSeconds))
                throw new ArgumentOutOfRangeException(nameof(intermissionSeconds), intermissionSeconds, "쉬는 시간(IntermissionSeconds)은 0 이상의 유한한 값이어야 합니다. WaveData 에셋을 확인하세요.");
            if (!(fastSpawnSeconds > 0f) || float.IsInfinity(fastSpawnSeconds))
                throw new ArgumentOutOfRangeException(nameof(fastSpawnSeconds), fastSpawnSeconds, "빠른 진행 스폰 시간(FastSpawnSeconds)은 0보다 큰 유한한 값이어야 합니다. WaveData 에셋을 확인하세요.");
            Rules = rules; margin = xMargin01; this.normalHps = (int[])normalHps.Clone();
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            IntermissionSeconds = intermissionSeconds;
            FastSpawnSeconds = fastSpawnSeconds;
            // 빠른 진행 배속 = WaveSeconds ÷ FastSpawnSeconds(1 미만이면 1: 빠른 진행이 느리게 만들지는 않는다).
            FastRate = Math.Max(1d, (double)rules.WaveSeconds / fastSpawnSeconds);
        }

        public WaveRules Rules { get; }
        public float IntermissionSeconds { get; }
        public float FastSpawnSeconds { get; }
        /// <summary>빠른 진행일 때 스폰 시계 배속(1 이상).</summary>
        public double FastRate { get; }
        public bool IsRunning { get; private set; }
        /// <summary>
        /// 일정표 시각(초). Start 때 시작 웨이브의 시작 시각(Rules.WaveStartSeconds, 1웨이브면 0)에서 출발해 Tick만큼 흐른다(쉬는 시간 포함). 멈춰 있으면 0.
        /// 소탕·쉬는 시간이 끼면 Rules.WaveAt(Elapsed)와 Wave가 달라진다.
        /// </summary>
        public double Elapsed { get; private set; }
        /// <summary>마지막으로 WaveStarted를 낸 웨이브(라운드 밖 0). 쉬는 시간에는 소탕한 웨이브.</summary>
        public int Wave { get; private set; }
        /// <summary>현재 웨이브가 보스 웨이브인가(라운드 밖 false).</summary>
        public bool IsBossWave { get; private set; }
        /// <summary>소탕 뒤 쉬는 시간인가.</summary>
        public bool IsIntermission { get; private set; }
        /// <summary>현재 웨이브 실제 경과(초, 쉬는 시간 제외). WaveSeconds가 되면 다음 웨이브(보스 웨이브는 WaveSeconds를 넘어 계속 흐름).</summary>
        public double WaveClock => !IsRunning ? 0d : (IsIntermission ? clearedAt : Elapsed) - waveStart;
        /// <summary>이번 웨이브의 예정 스폰이 모두 나왔는가.</summary>
        public bool AllSpawned => IsRunning && !IsIntermission && slot >= slots;

        /// <summary>새 라운드를 1웨이브부터 시작한다(진행 중이던 일정은 버린다). 1웨이브 WaveStarted와 첫 스폰을 바로 output에 넣는다.</summary>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public void Start(List<WaveEvent> output) => Start(output, 1);

        /// <summary>
        /// 새 라운드를 startWave 웨이브부터 시작한다. 그 앞 웨이브는 건너뛰고(WaveStarted·스폰 없음),
        /// startWave의 WaveStarted와 첫 스폰을 바로 output에 넣는다. Elapsed는 Rules.WaveStartSeconds(startWave)에서 출발한다.
        /// 개발 빌드의 시작 웨이브 점프(보스·후반 확인)용. startWave = 1이면 Start(output)과 같다.
        /// </summary>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">startWave가 1 미만</exception>
        public void Start(List<WaveEvent> output, int startWave)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (startWave < 1) throw new ArgumentOutOfRangeException(nameof(startWave), startWave, "시작 웨이브는 1 이상이어야 합니다.");
            Reset(); IsRunning = true;
            Elapsed = Rules.WaveStartSeconds(startWave);
            BeginWave(startWave, output);
            EmitDueSpawns(output);
        }

        /// <summary>멈추고 라운드 밖 상태로 돌린다. 다음 Start 전까지 Tick은 아무것도 내지 않는다.</summary>
        public void Reset()
        {
            IsRunning = false; IsBossWave = false; IsIntermission = false; Elapsed = 0d; Wave = slot = slots = 0;
            waveStart = clearedAt = spawnClock = 0d; nextCountdown = 0;
        }

        /// <summary>필드가 비었는지 모르는 호출(소탕 없음)과 보통 속도로 Tick(dt, false, false, output)과 같다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만·NaN·무한대</exception>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public void Tick(float dt, List<WaveEvent> output) => Tick(dt, false, false, output);

        /// <summary>
        /// 시간을 dt초 흘리고, 그동안 일어난 항목을 순서대로 output에 더한다(output을 비우지 않는다). dt = 0이면 아무것도 하지 않는다(일시정지·히트스톱).
        /// </summary>
        /// <param name="dt">경과 시간(초, scaled)</param>
        /// <param name="fieldEmpty">이번 Tick 직전 필드에 살아 있는 적이 없는가(처치·방어선 도달 모두 빠짐, 이전 웨이브 적 포함)</param>
        /// <param name="fast">빠른 진행 토글. 켜져 있으면 스폰 시계가 FastRate배로 흐른다(웨이브 시계·쉬는 시간과는 무관).</param>
        /// <param name="output">항목을 더할 목록</param>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만·NaN·무한대</exception>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public void Tick(float dt, bool fieldEmpty, bool fast, List<WaveEvent> output)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상의 유한한 값이어야 합니다.");
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (!IsRunning || dt == 0f) return;

            double end = Elapsed + dt;   // 이번 Tick이 끝나는 일정표 시각
            bool spawned = false;         // 이번 Tick에 스폰을 냈으면 그 적이 아직 필드에 없으므로 소탕으로 보지 않는다
            while (true)
            {
                if (IsIntermission)
                {
                    // 쉬는 시간: 다음 Countdown 시각 또는 끝(소탕 + IntermissionSeconds)까지 간다.
                    double restEnd = clearedAt + IntermissionSeconds;
                    double at = nextCountdown >= 1 ? restEnd - nextCountdown : restEnd;
                    if (at > end) { Elapsed = end; return; } // dt를 다 썼다
                    Elapsed = Math.Max(Elapsed, at);
                    if (nextCountdown >= 1)
                    {
                        output.Add(WaveEvent.CountdownTo(Wave + 1, Rules.IsBossWave(Wave + 1), nextCountdown, Elapsed));
                        nextCountdown--;
                        continue;
                    }
                    BeginWave(Wave + 1, output);
                    spawned |= EmitDueSpawns(output);
                    continue;
                }

                // 진행 중: 소탕은 남은 시간을 쓰기 전에 본다(필드가 빈 순간 = 이번 Tick 시작). 보스 웨이브는 BossDefeated로만 끝난다.
                if (!IsBossWave && slot >= slots && fieldEmpty && !spawned && Wave < int.MaxValue)
                {
                    BeginIntermission(output);
                    continue;
                }
                if (Elapsed >= end) return;

                double rate = fast ? FastRate : 1d;
                double waveEnd = IsBossWave ? double.PositiveInfinity : waveStart + Rules.WaveSeconds;   // 보스 웨이브는 시간 초과 없음
                double spawnAt = slot < slots ? Elapsed + Math.Max(0d, SpawnTime(slot) - spawnClock) / rate : double.PositiveInfinity;
                double next = Math.Min(end, Math.Min(waveEnd, spawnAt));
                // 스폰 시각에 닿았으면 스폰 시계를 그 칸 시각에 정확히 맞춰 누적 오차가 다음 칸으로 번지지 않게 한다.
                spawnClock = next >= spawnAt ? SpawnTime(slot) : spawnClock + (next - Elapsed) * rate;
                Elapsed = next;
                spawned |= EmitDueSpawns(output);

                if (Elapsed >= waveEnd)
                {
                    if (Wave == int.MaxValue) { Elapsed = end; return; } // 도달할 수 없는 상한(30초 웨이브로 약 2천 년). int 넘침만 막는다.
                    // 시간 초과: 쉬는 시간 없이 바로 다음 웨이브(남은 적은 그대로). 시작 시각은 웨이브 길이만큼 정확히.
                    Elapsed = waveEnd;
                    BeginWave(Wave + 1, output);
                    spawned |= EmitDueSpawns(output);
                    continue;
                }
            }
        }

        /// <summary>
        /// 보스 클리어(10/29 피드백): 진행 중인 보스 웨이브에서 보스가 처치되면 남은 예정 스폰을 버리고 바로 소탕(WaveCleared → 쉬는 시간)으로 넘어간다.
        /// 필드에 남은 적 처리는 호출자 몫(EnemySpawner가 같이 처치한다). 보스 웨이브가 아니거나 쉬는 시간·라운드 밖이면 아무것도 하지 않는다
        /// (보스 웨이브는 시간 초과가 없어(10/30) 지난 웨이브 보스를 잡는 경우는 생기지 않는다).
        /// </summary>
        /// <returns>소탕으로 넘어갔으면 true</returns>
        /// <exception cref="ArgumentNullException">output이 null</exception>
        public bool BossDefeated(List<WaveEvent> output)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (!IsRunning || IsIntermission || !IsBossWave || Wave == int.MaxValue) return false;
            slot = slots;
            BeginIntermission(output);
            return true;
        }

        private void BeginWave(int wave, List<WaveEvent> output)
        {
            Wave = wave; IsBossWave = Rules.IsBossWave(wave); IsIntermission = false;
            slot = 0; slots = IsBossWave ? Rules.NormalCountAt(wave) + 1 : Rules.CountAt(wave);
            waveStart = Elapsed; spawnClock = 0d;
            output.Add(WaveEvent.Started(Wave, IsBossWave, Elapsed));
        }

        private void BeginIntermission(List<WaveEvent> output)
        {
            IsIntermission = true; clearedAt = Elapsed;
            // 소탕 순간에는 올림한 남은 초가 보이므로, 그다음 정수부터 Countdown을 낸다(3초면 2·1).
            nextCountdown = (int)Math.Ceiling(IntermissionSeconds) - 1;
            output.Add(WaveEvent.Cleared(Wave, Rules.IsBossWave(Wave + 1), Elapsed));
        }

        // 스폰 시계 = 칸 i의 시각. 보스 웨이브는 0번 칸이 보스이고 n + 1칸을 고르게 나눈다(일반 웨이브와 같은 식).
        private double SpawnTime(int index) => (double)Rules.WaveSeconds * index / slots;

        private bool EmitDueSpawns(List<WaveEvent> output)
        {
            bool any = false;
            while (slot < slots && SpawnTime(slot) <= spawnClock)
            {
                output.Add(IsBossWave && slot == 0 ? SpawnBoss(Elapsed) : SpawnNormal(Elapsed));
                slot++; any = true;
            }
            return any;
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
