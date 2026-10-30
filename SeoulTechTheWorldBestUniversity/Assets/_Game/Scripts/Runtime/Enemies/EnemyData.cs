using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        [Header("능력치")]
        [Tooltip("1웨이브 기본 HP(예 3). 웨이브 w의 HP = round(이 값 × (1 + WaveData.HpGrowthPerWave)^(w−1)). 일반 적은 스포너 시작(Awake) 때 복사하므로 플레이 중 변경은 다음 실행부터. 보스는 이 값을 쓰지 않음(보스 HP = 일반 적 HP 합, WaveData 참고).")]
        [Min(1)] public int Hp = 4;
        [Tooltip("초당 낙하 진행률(출발 높이 → 방어선 거리 대비 비율, 예 0.06 → 1웨이브 약 17초에 방어선 도달). 웨이브 속도 배율(WaveData)을 곱함. 스폰 때 읽음.")]
        [Min(0)] public float SpeedRatioPerSec = 0.08f;
        [Tooltip("방어선에 닿았을 때 잃는 플레이어 HP(하트 수, 예 일반 1). 닿는 순간 읽음. 보스는 이 값과 관계없이 즉사(게임 오버, 10/30 LineDamageRule).")]
        [Min(1)] public int LineDamage = 1;
        [Tooltip("처치 보상(재화, 예 일반 1·보스 10). 처치 순간 읽음.")]
        [Min(0)] public int Reward = 1;
        [Tooltip("보스 여부. WaveData.Boss에는 켠 것, WaveData.Normals에는 끈 것만 넣을 수 있음(시작 때 검사).")]
        public bool IsBoss;
        [Header("피격")]
        [Tooltip("약한 탄(위력 < 이 적의 남은 HP)에 깎이는 HP 비율(0~1). 피해 = max(1, 내림(위력 × 이 값)), 예 0.5 = 반감(T01, 위력 10 → 5). 위력 ≥ HP면 이 값과 관계없이 처치. 맞을 때마다 읽음(10/5 T46).")]
        [Range(0f, 1f)] public float WeakHitRatio = HitRule.DefaultWeakHitRatio;
        [Header("풀")]
        [Tooltip("이 적의 프리팹(Enemy 컴포넌트). 이 데이터의 풀을 처음 만들 때(라운드 시작) 읽음.")]
        public Enemy Prefab;
        [Tooltip("풀을 처음 만들 때 미리 만들어 둘 개수(개, 예 6). 라운드 시작 때 풀이 없으면 읽음(이후 라운드는 기존 풀 재사용).")]
        [Range(0, 256)] public int Prewarm = 6;
        public void Validate()
        {
            if (Hp < 1 || LineDamage < 1 || Reward < 0 || Prewarm < 0 || Prewarm > 256 || Prefab == null || !(WeakHitRatio >= 0f && WeakHitRatio <= 1f) ||
                float.IsNaN(SpeedRatioPerSec) || float.IsInfinity(SpeedRatioPerSec) || SpeedRatioPerSec < 0f)
                throw new ArgumentException("Invalid EnemyData: " + name);
        }
    }
}
