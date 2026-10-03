using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 발사 타이머·대기열 구동, 탄약 소모·발사·출격, 미사일 일괄 구동, Combat 이벤트 발행(Raise는 여기서만).
    /// 10/3 골격: 인스펙터 연결과 HUD가 읽는 공개 값만 제공한다. 발사 흐름은 T09에서,
    /// 미사일·풀(missilePrefab·poolRoot)은 C의 IPoolable·ComponentPool이 main에 들어온 뒤 T12에서 채운다.
    /// </summary>
    public sealed class FireController : MonoBehaviour
    {
        [SerializeField] private CombatConfig config;

        [Tooltip("CraftGrid(B)의 CraftGridView")]
        [SerializeField] private InterfaceRef<IAmmoSource> ammoSource;

        [Tooltip("PowerFormula")]
        [SerializeField] private InterfaceRef<IPowerFormula> powerFormula;

        [Tooltip("EnemyRegistry(C)")]
        [SerializeField] private InterfaceRef<ITargetProvider> targets;

        [Tooltip("PlayfieldBounds(B)")]
        [SerializeField] private InterfaceRef<IPlayfield> playfield;

        [Tooltip("선택. MetaService(C). 라운드 시작 때 이월 강화 여부를 읽는다. 비우면 강화 레벨 0(이월 꺼짐)")]
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;

        private FireTimer timer;
        private LaunchQueue queue;
        private IAmmoSource ammo;
        private IPowerFormula formula;
        private ITargetProvider targetProvider;
        private IPlayfield field;
#pragma warning disable 0414 // 이월 강화 여부는 발사 흐름(T09)에서 라운드 시작 때 읽는다. 칸은 MainScene 연결용으로 미리 둔다(10/3 결정).
        private IUpgradeQuery upgradeQuery;
#pragma warning restore 0414

        /// <summary>발사 간격(초). 강화·스킬로 런타임 변경 가능하고 RoundStarted 때 config 값으로 돌아간다(T09).</summary>
        public float Interval
        {
            get => timer != null ? timer.Interval : 0f;
            set
            {
                if (timer == null)
                {
                    Debug.LogError("[Combat] FireController가 초기화되지 않아 Interval을 바꿀 수 없습니다.", this);
                    return;
                }
                timer.Interval = value;
            }
        }

        /// <summary>다음 자동 발사까지 남은 시간. HUD 게이지 폴링·늦게 켜진 HUD의 초기값용.</summary>
        public float Remaining => timer != null ? timer.Remaining : 0f;

        /// <summary>즉시 발사 가능 여부. 늦게 켜진 HUD의 초기값용(변화는 FireNowAvailabilityChanged).</summary>
        public bool CanFireNow => timer != null && timer.CanFireNow;

        /// <summary>포대 위 대기 미사일 수(변화는 MissileQueueChanged).</summary>
        public int WaitingMissiles => queue != null ? queue.Count : 0;

        /// <summary>날아가는 미사일 수. 미사일은 T12에서 추가되므로 그 전까지 0.</summary>
        public int FlyingMissiles => 0;

        /// <summary>= IPlayfield.TurretPosition + config.WaitingOffset(월드 유닛). 출격 지점이자 복귀 목표(슬롯 0).</summary>
        public Vector3 WaitingPosition =>
            field != null && config != null
                ? field.TurretPosition + (Vector3)config.WaitingOffset
                : transform.position;

        private void Awake()
        {
            ammo = ammoSource.Value;
            formula = powerFormula.Value;
            targetProvider = targets.Value;
            field = playfield.Value;
            upgradeQuery = upgrades.Value;

            bool ok = Require(config != null, "config")
                      & Require(ammo != null, "ammoSource")
                      & Require(formula != null, "powerFormula")
                      & Require(targetProvider != null, "targets")
                      & Require(field != null, "playfield");
            if (!ok)
            {
                enabled = false;
                return;
            }

            timer = new FireTimer(config.FireInterval, config.MinManualInterval);
            queue = new LaunchQueue(config.LaunchInterval, config.MaxWaiting);
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Combat] FireController: {fieldName}가 비어 있습니다.", this);
            return present;
        }
    }
}
