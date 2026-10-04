using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브·난이도 곡선 값(T19). 공식은 Logic의 WaveRules, 시간 일정은 WaveSchedule이 맡고 이 SO는 값만 갖는다.
    /// 기본값은 10/4 결정: 30초 웨이브, HP 웨이브당 ×1.12(복리, 10/5 T45 1차 조정: 0.25 → 0.12), 낙하 속도 웨이브당 +3%(상한 2배), 적 수 10 고정(CountStep 0),
    /// 10웨이브마다 일반 10마리 + 보스 1마리(보스 HP = 일반 HP × floor(10 × BossRatio) = × 5).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemies/Wave Data")]
    public sealed class WaveData : ScriptableObject
    {
        [Header("웨이브 (이 에셋의 수치는 스포너 시작(Awake) 때 1회 읽음 · 플레이 중 변경은 다음 실행부터)")]
        [Tooltip("웨이브 제한 시간(초, 쉬는 시간 제외). 이 시간이 지나면 남은 적이 있어도 쉬는 시간 없이 다음 웨이브. 적은 이 시간에 고르게 나온다. 웨이브는 끝없이 이어진다.")]
        [Min(0.01f)] public float WaveSeconds = 30f;
        [Tooltip("소탕(예정 스폰이 다 나왔고 필드가 빔) 뒤 다음 웨이브까지 쉬는 시간(초, 10/5 T44). 0 = 바로 다음 웨이브. 시간 초과로 넘어갈 때는 쉬지 않는다.")]
        [Min(0f)] public float IntermissionSeconds = 3f;
        [Tooltip("빠른 진행 토글을 켰을 때 웨이브 적을 모두 내보내는 시간(초, 10/5 T44). 스폰 시계 배속 = WaveSeconds ÷ 이 값(30 ÷ 10 = 3배). WaveSeconds 이상이면 빨라지지 않는다.")]
        [Min(0.01f)] public float FastSpawnSeconds = 10f;
        [Tooltip("웨이브당 일반 적 HP 복리 증가율(0.12 = 웨이브마다 ×1.12). HP(w) = round(기본 HP × (1 + 증가율)^(w−1)).")]
        [Min(0f)] public float HpGrowthPerWave = 0.12f;
        [Tooltip("웨이브당 낙하 속도 복리 증가율(0.03 = 웨이브마다 +3%, 0 = 속도 고정). 배율(w) = min(MaxSpeedScale, (1 + 증가율)^(w−1)), 일반 적·보스 모두 EnemyData 속도에 곱한다.")]
        [Min(0f)] public float SpeedGrowthPerWave = 0.03f;
        [Tooltip("낙하 속도 배율 상한(배, 1 이상, 예 2 = 최대 2배, 1 = 속도 고정).")]
        [Min(1f)] public float MaxSpeedScale = 2f;
        [Tooltip("1웨이브 적 수(마리, 예 10).")]
        [Min(1)] public int BaseCount = 10;
        [Tooltip("적 수가 늘어나는 웨이브 간격(웨이브, 예 5 = 5웨이브마다). CountStep이 0이면 쓰지 않음.")]
        [Min(1)] public int CountStepWaves = 5;
        [Tooltip("간격마다 늘어나는 적 수(마리, 0 = 모든 웨이브 BaseCount로 고정, 10/4 기본).")]
        [Min(0)] public int CountStep = 0;
        [Tooltip("웨이브당 적 수 상한(마리, BaseCount 이상, 예 60).")]
        [Min(1)] public int MaxCount = 60;
        [Header("보스")]
        [Tooltip("보스 웨이브 주기(웨이브, 예 10 = 10·20·30웨이브). 0 = 보스 없음.")]
        [Min(0)] public int BossEvery = 10;
        [Tooltip("보스 HP 배율 비율. 보스 HP = 일반 적 HP × floor(적 수 × 비율)(기본 10 × 0.5 = 5배). 보스 웨이브에도 일반 적은 줄지 않고 보스 1마리가 더해진다.")]
        [Range(0.01f, 0.99f)] public float BossRatio = 0.5f;
        [Tooltip("보스 EnemyData(IsBoss). BossEvery > 0이면 필수. 속도·방어선 피해·보상은 이 값 그대로 쓴다(스폰 때 읽음). HP는 이 데이터의 Hp가 아니라 위 공식.")]
        public EnemyData Boss;
        [Header("스폰")]
        [Tooltip("좌우 여백(전장 너비 대비 비율, 0 이상 0.5 미만, 예 0.08 = 양쪽 8%). 적 가로 위치는 이 여백 안쪽에서 무작위.")]
        [Range(0f, 0.49f)] public float XMargin01 = 0.08f;
        [Tooltip("일반 적 종류(IsBoss 끈 EnemyData, 1개 이상). 스폰마다 무작위로 한 종류. 기본 HP는 시작 때 복사, 속도·피해·보상은 스폰 때 읽음.")]
        public EnemyData[] Normals = Array.Empty<EnemyData>();

        /// <summary>값과 참조를 검사한다. 잘못되면 에셋 이름과 원인을 담은 ArgumentException(수치 오류는 InnerException에 원래 예외).</summary>
        public void Validate()
        {
            if (!(IntermissionSeconds >= 0f) || float.IsInfinity(IntermissionSeconds))
                throw new ArgumentException($"[Enemies] WaveData '{name}': IntermissionSeconds({IntermissionSeconds})는 0 이상의 유한한 값이어야 합니다.");
            if (!(FastSpawnSeconds > 0f) || float.IsInfinity(FastSpawnSeconds))
                throw new ArgumentException($"[Enemies] WaveData '{name}': FastSpawnSeconds({FastSpawnSeconds})는 0보다 큰 유한한 값이어야 합니다.");
            if (!(XMargin01 >= 0f && XMargin01 < 0.5f))
                throw new ArgumentException($"[Enemies] WaveData '{name}': XMargin01({XMargin01})은 0 이상 0.5 미만이어야 합니다.");
            if (Normals == null || Normals.Length == 0)
                throw new ArgumentException($"[Enemies] WaveData '{name}': Normals에 일반 적 EnemyData가 하나 이상 있어야 합니다.");
            for (int i = 0; i < Normals.Length; i++)
            {
                var data = Normals[i];
                if (data == null || data.IsBoss)
                    throw new ArgumentException($"[Enemies] WaveData '{name}': Normals[{i}]가 비었거나 보스(IsBoss)입니다. 일반 적 EnemyData를 넣으세요.");
                data.Validate();
            }
            CreateRules();
            if (BossEvery <= 0) return;
            if (Boss == null || !Boss.IsBoss)
                throw new ArgumentException($"[Enemies] WaveData '{name}': BossEvery({BossEvery}) > 0이면 Boss에 IsBoss인 EnemyData가 필요합니다. 보스를 쓰지 않으려면 BossEvery를 0으로 두세요.");
            Boss.Validate();
        }

        /// <summary>수치 값으로 WaveRules를 만든다. 값이 잘못되면 에셋 이름을 붙인 ArgumentException(InnerException = WaveRules의 예외).</summary>
        public WaveRules CreateRules()
        {
            try { return new WaveRules(WaveSeconds, HpGrowthPerWave, BaseCount, CountStepWaves, CountStep, MaxCount, BossEvery, BossRatio, SpeedGrowthPerWave, MaxSpeedScale); }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"[Enemies] WaveData '{name}' 값이 잘못됐습니다. 인스펙터에서 확인하세요: {exception.Message}", exception);
            }
        }

        /// <summary>Validate 뒤 일정표를 만든다. 일반 적 기본 HP는 지금 값을 복사한다. random은 종류·가로 위치용(seed 고정 시 재현).</summary>
        /// <exception cref="ArgumentException">Validate 실패</exception>
        /// <exception cref="ArgumentNullException">random이 null</exception>
        public WaveSchedule CreateSchedule(System.Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            Validate();
            var hps = new int[Normals.Length];
            for (int i = 0; i < hps.Length; i++) hps[i] = Normals[i].Hp;
            return new WaveSchedule(CreateRules(), XMargin01, hps, random, IntermissionSeconds, FastSpawnSeconds);
        }
    }
}
