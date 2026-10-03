using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 웨이브·난이도 곡선 값(T19). 공식은 Logic의 WaveRules, 시간 일정은 WaveSchedule이 맡고 이 SO는 값만 갖는다.
    /// 기본값은 10/4 결정: 30초 웨이브, 기본 HP 4 → w + 3, 적 수 10에서 5웨이브마다 +5(60 상한), 10웨이브마다 보스(적 수의 절반을 보스 1마리로).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemies/Wave Data")]
    public sealed class WaveData : ScriptableObject
    {
        [Min(0.01f)] public float StartSpawnInterval = 2f;
        [Header("웨이브")]
        [Tooltip("웨이브 길이(초). 라운드 시작 = 1웨이브, 경계 시각은 다음 웨이브. 웨이브는 끝나지 않는다.")]
        [Min(0.01f)] public float WaveSeconds = 30f;
        [Tooltip("웨이브당 일반 적 HP 증가율. HP(w) = round(기본 HP × (1 + 증가율 × (w−1))). 낙하 속도는 바뀌지 않는다.")]
        [Min(0f)] public float HpGrowthPerWave = 0.25f;
        [Tooltip("1웨이브 적 수.")]
        [Min(1)] public int BaseCount = 10;
        [Tooltip("적 수가 늘어나는 웨이브 간격.")]
        [Min(1)] public int CountStepWaves = 5;
        [Tooltip("간격마다 늘어나는 적 수.")]
        [Min(0)] public int CountStep = 5;
        [Tooltip("웨이브당 적 수 상한(BaseCount 이상).")]
        [Min(1)] public int MaxCount = 60;
        [Header("보스")]
        [Tooltip("보스 웨이브 주기(이 수의 배수 웨이브). 0 = 보스 없음.")]
        [Min(0)] public int BossEvery = 10;
        [Tooltip("보스 웨이브에서 보스 1마리로 바꿀 일반 적 비율. k = floor(적 수 × 비율), 보스 HP = 바뀐 k마리 HP 합.")]
        [Range(0.01f, 0.99f)] public float BossRatio = 0.5f;
        [Tooltip("보스 EnemyData(IsBoss). BossEvery > 0이면 필수. 속도·방어선 피해·보상은 이 값 그대로 쓴다.")]
        public EnemyData Boss;
        [Header("스폰")]
        [Range(0f, 0.49f)] public float XMargin01 = 0.08f;
        public EnemyData[] Normals = Array.Empty<EnemyData>();

        /// <summary>값과 참조를 검사한다. 잘못되면 에셋 이름과 원인을 담은 ArgumentException(수치 오류는 InnerException에 원래 예외).</summary>
        public void Validate()
        {
            if (StartSpawnInterval <= 0f || float.IsNaN(StartSpawnInterval) || float.IsInfinity(StartSpawnInterval))
                throw new ArgumentException("Invalid WaveData: " + name);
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
            try { return new WaveRules(WaveSeconds, HpGrowthPerWave, BaseCount, CountStepWaves, CountStep, MaxCount, BossEvery, BossRatio); }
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
            return new WaveSchedule(CreateRules(), XMargin01, hps, random);
        }
    }
}
