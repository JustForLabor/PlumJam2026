using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 발사·출격·미사일·위력 튜닝값. 에셋 위치는 Data/Combat/CombatConfig.asset.
    /// 수치 변경은 A 승인 후 반영한다(10/3 결정).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combat/CombatConfig", fileName = "CombatConfig")]
    public sealed class CombatConfig : ScriptableObject
    {
        [Header("발사")]
        [Tooltip("발사 버튼 최소 간격(초, 예 1). 마지막 발사·불발 뒤 이만큼 지나야 다시 발사 가능(연타 방지). 0 = 제한 없음. 시작(Awake) 때 한 번 읽음 — 플레이 중 변경은 다음 실행부터.")]
        [Min(0f)]
        [SerializeField] private float minManualInterval = 1f;

        [Header("대기·출격")]
        [Tooltip("대기 미사일이 차례로 출격하는 간격(초, 예 0.1). 시작(Awake) 때 한 번 읽음.")]
        [Min(0f)]
        [SerializeField] private float launchInterval = 0.1f;

        [Tooltip("포대 위 대기 미사일 최대 수. 가득 차면 위력이 큰 쪽만 남는다. 0 = 상한 없음. 상점 강화로 늘릴 수 있음. 시작(Awake)·라운드 시작 때 읽음.")]
        [Min(0)]
        [SerializeField] private int maxWaiting = 1;

        [Tooltip("대기 미사일 칸 업그레이드(WaitingSlots) 1레벨당 늘어나는 칸 수. 상한 = maxWaiting + 레벨 × 이 값(maxWaiting 0 = 상한 없음은 그대로). 라운드 시작 때 읽음.")]
        [Min(0)]
        [SerializeField] private int waitingSlotsPerLevel = 1;

        [Tooltip("대기 슬롯 0 위치 = 포대 위치 + 이 값(월드 유닛, 예 (0, 0.6)). 출격 지점이자 복귀 목표. 매 프레임 읽음.")]
        [SerializeField] private Vector2 waitingOffset = new Vector2(0f, 0.6f);

        [Tooltip("대기 슬롯 사이 간격(월드 유닛, 예 0.35). 포대가 매 프레임 읽음.")]
        [Min(0f)]
        [SerializeField] private float waitingSlotSpacing = 0.35f;

        [Header("미사일")]
        [Tooltip("초당 이동 거리 = 이 값 × 전장 높이(BattlefieldWorld.height). 단위 = 전장 높이/초(예 1.5). 매 프레임 읽음.")]
        [Min(0.01f)]
        [SerializeField] private float missileSpeedRatioPerSec = 1.5f;

        [Tooltip("쫓기 시작할 때의 초당 최대 선회 각도(도). 선회 반경 = 속도 / 각속도라 낮으면 가까운 목표 주위를 맴돌 수 있어, 같은 대상을 쫓는 동안 아래 가속으로 늘리고 일정 시간 뒤에는 곧장 꺾는다(10/5 T43). 예 720. 매 프레임 읽음.")]
        [Min(1f)]
        [SerializeField] private float missileTurnDegPerSec = 720f;

        [Tooltip("같은 대상을 쫓은 시간 1초당 늘어나는 선회(도/초²). 선회값 = MissileTurnDegPerSec + 이 값 × 쫓은 시간(맴돌던 원이 나선으로 좁혀짐). 0 = 가속 없음. 대상이 바뀌면 쫓은 시간 0부터. 예 2880. 매 프레임 읽음.")]
        [Min(0f)]
        [SerializeField] private float missileTurnAccelDegPerSec2 = 2880f;

        [Tooltip("같은 대상을 이 시간(초) 이상 쫓으면 선회 제한 없이 매 프레임 목표 방향으로 곧장 향한다(맴돌기 안전망, 최대 피격 지연 ≈ 이 시간 + 직선 비행 시간). 예 1.2. 매 프레임 읽음.")]
        [Min(0f)]
        [SerializeField] private float missileDirectSteerAfterSec = 1.2f;

        [Tooltip("목표와 이 거리(월드 유닛, 예 0.3) 안이면 도착(명중·복귀). 매 프레임 읽음.")]
        [Min(0.01f)]
        [SerializeField] private float arriveDistance = 0.3f;

        [Header("위력")]
        [Tooltip("기본 데미지(강화 0레벨, 위력 단위 = 적 HP, 예 2). 레벨 L 미사일 위력 = 기본 데미지 × 배율표[L−1]. 처음 쓸 때·라운드 시작 때 읽음.")]
        [Min(1)]
        [SerializeField] private int baseDamage = 1;

        [Tooltip("기본 데미지 강화(BaseDamage) 1레벨당 기본 데미지 증가량(예 0). 기본 데미지 = baseDamage + 레벨 × 이 값. 기본 데미지가 배율표에 곱해져 강화 효과가 크므로 10/29부터 0(아래 퍼센트 보너스 사용). 처음 쓸 때·라운드 시작 때 읽음.")]
        [Min(0)]
        [SerializeField] private int baseDamagePerUpgradeLevel = 0;

        [Tooltip("기본 데미지 강화(BaseDamage) 1레벨당 모든 블록 위력 보너스(%, 예 10). 위력 = floor(기본 데미지 × 배율 × (100 + 레벨 × 이 값) / 100). 10/29 피드백. 처음 쓸 때·라운드 시작 때 읽음.")]
        [Min(0)]
        [SerializeField] private int damageBonusPercentPerUpgradeLevel = 10;

        [Tooltip("배율표(각 칸 1 이상). 인덱스 = level − 1. 예 {1,2,4,…} → 레벨 3 = 기본 데미지 × 4. 표보다 높은 레벨은 마지막 값에서 레벨마다 2배. 처음 쓸 때 한 번 복사해 씀 — 플레이 중 변경은 다음 실행부터.")]
        [SerializeField] private int[] multiplierByLevel = { 1, 2, 4, 8, 16, 32, 64 };

        [Tooltip("이월 기본 켜짐. 켜면 강화 없이도 처치 후 남은 위력이 다음 적으로 넘어간다(10/4 범위 축소로 상점 제외). 끄면 이월 강화(CarryOver)를 산 경우에만 켜짐. 라운드 시작 때 읽음.")]
        [SerializeField] private bool carryOverByDefault = true;

        [Header("치명타")]
        [Tooltip("치명타 업그레이드(CritChance) 1레벨당 확률. 확률 = 레벨 × 이 값(1 이상이면 항상). 발사 때 미사일 1발마다 판정. 0~1(예 0.05 = 5%). 라운드 시작 때 읽음.")]
        [Range(0f, 1f)]
        [SerializeField] private float critChancePerLevel = 0.05f;

        [Tooltip("치명타 미사일의 위력 배율(배, 예 2 = 위력 2배). 발사할 때마다 읽음.")]
        [Min(1)]
        [SerializeField] private int critMultiplier = 2;

        public float MinManualInterval => minManualInterval;
        public float LaunchInterval => launchInterval;
        public int MaxWaiting => maxWaiting;
        public int WaitingSlotsPerLevel => waitingSlotsPerLevel;
        public Vector2 WaitingOffset => waitingOffset;
        public float WaitingSlotSpacing => waitingSlotSpacing;
        public float MissileSpeedRatioPerSec => missileSpeedRatioPerSec;
        public float MissileTurnDegPerSec => missileTurnDegPerSec;
        public float MissileTurnAccelDegPerSec2 => missileTurnAccelDegPerSec2;
        public float MissileDirectSteerAfterSec => missileDirectSteerAfterSec;
        public float ArriveDistance => arriveDistance;
        public int BaseDamage => baseDamage;
        public int BaseDamagePerUpgradeLevel => baseDamagePerUpgradeLevel;
        public int DamageBonusPercentPerUpgradeLevel => damageBonusPercentPerUpgradeLevel;

        /// <summary>
        /// 기본 데미지 강화 upgradeLevel일 때 블록 레벨 blockLevel의 위력 = UpgradeDamage.Apply(calculator(BaseDamageAt(강화), 블록 레벨), 강화, 퍼센트).
        /// PowerFormula와 밸런스 창 미리보기가 같은 값을 쓰도록 여기 한 곳에 둔다.
        /// </summary>
        /// <exception cref="ArgumentNullException">calculator가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">blockLevel &lt; 1 또는 upgradeLevel &lt; 0</exception>
        public int PowerAt(DamageCalculator calculator, int blockLevel, int upgradeLevel)
        {
            if (calculator == null) throw new ArgumentNullException(nameof(calculator));
            return UpgradeDamage.Apply(calculator.Calculate(BaseDamageAt(upgradeLevel), blockLevel), upgradeLevel, damageBonusPercentPerUpgradeLevel);
        }

        /// <summary>
        /// 기본 데미지 강화 level일 때의 기본 데미지 = baseDamage + level × baseDamagePerUpgradeLevel(int 상한에서 멈춤).
        /// PowerFormula와 밸런스 창 미리보기가 같은 값을 쓰도록 여기 한 곳에 둔다(10/5 T46).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">level이 음수</exception>
        public int BaseDamageAt(int level)
        {
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level), level, "강화 레벨은 0 이상이어야 합니다.");
            long value = baseDamage + (long)level * baseDamagePerUpgradeLevel;
            return (int)Math.Min(value, int.MaxValue);
        }
        public bool CarryOverByDefault => carryOverByDefault;
        public float CritChancePerLevel => critChancePerLevel;
        public int CritMultiplier => critMultiplier;

        /// <summary>배율표 복사본으로 만든다(에셋 원본 보호).</summary>
        public DamageCalculator CreateCalculator() => new DamageCalculator(multiplierByLevel);

        private void OnValidate()
        {
            minManualInterval = Mathf.Max(0f, minManualInterval);
            launchInterval = Mathf.Max(0f, launchInterval);
            maxWaiting = Mathf.Max(0, maxWaiting);
            waitingSlotsPerLevel = Mathf.Max(0, waitingSlotsPerLevel);
            waitingSlotSpacing = Mathf.Max(0f, waitingSlotSpacing);
            missileSpeedRatioPerSec = Mathf.Max(0.01f, missileSpeedRatioPerSec);
            missileTurnDegPerSec = Mathf.Max(1f, missileTurnDegPerSec);
            missileTurnAccelDegPerSec2 = Mathf.Max(0f, missileTurnAccelDegPerSec2);
            missileDirectSteerAfterSec = Mathf.Max(0f, missileDirectSteerAfterSec);
            arriveDistance = Mathf.Max(0.01f, arriveDistance);
            baseDamage = Mathf.Max(1, baseDamage);
            baseDamagePerUpgradeLevel = Mathf.Max(0, baseDamagePerUpgradeLevel);
            damageBonusPercentPerUpgradeLevel = Mathf.Max(0, damageBonusPercentPerUpgradeLevel);
            critChancePerLevel = Mathf.Clamp01(critChancePerLevel);
            critMultiplier = Mathf.Max(1, critMultiplier);
            if (multiplierByLevel == null || multiplierByLevel.Length == 0)
                multiplierByLevel = new[] { 1 };
            for (int i = 0; i < multiplierByLevel.Length; i++)
                multiplierByLevel[i] = Mathf.Max(1, multiplierByLevel[i]);
        }
    }
}
