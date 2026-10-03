using System;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 발사 타이머·대기열 구동, 탄약 소모·발사·출격, 미사일 일괄 구동, Combat 이벤트 발행(Raise는 여기서만).
    /// T09: 발사 흐름 ①~③(타이머·즉시 발사 → 탄약 소모 → 대기열·발사 이벤트)과 라운드 시작·메뉴 진입 초기화.
    /// 출격(④: LaunchQueue.Tick으로 꺼내 미사일 발사)과 미사일(⑤)·풀(missilePrefab·poolRoot)은
    /// C의 IPoolable·ComponentPool이 main에 들어온 뒤 T12에서 채운다. 그 전까지 미사일은 포대 위 대기 자리에 쌓이기만 한다.
    /// Playing일 때만 구동한다. Playing 여부는 StateChanged로 캐시하고, 켜질 때만 GameManager.Instance.State를 한 번 읽는다(폴링하지 않음).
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
        private IUpgradeQuery upgradeQuery;

        private bool playing;
        private int notifiedWaiting;      // 마지막으로 MissileQueueChanged에 실은 값
        private bool notifiedCanFireNow;  // 마지막으로 FireNowAvailabilityChanged에 실은 값

        /// <summary>발사 간격(초). 강화·스킬로 런타임 변경 가능하고 RoundStarted 때 config 값으로 돌아간다.</summary>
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

        /// <summary>(Missile용) 이월 강화를 샀는지. RoundStarted 때 읽어 둔다(상점은 라운드 밖에서만 바뀐다고 가정).</summary>
        internal bool CarryOverEnabled { get; private set; }

        /// <summary>(Missile용) 미사일 속도·선회·도착 거리.</summary>
        internal CombatConfig Config => config;

        /// <summary>(Missile용) 목표 재지정. 화면(전장) 안에 들어온 적만 고르는 것은 구현(C)이 보장한다.</summary>
        internal ITargetProvider Targets => targetProvider;

        /// <summary>(Missile용) 전장 높이(미사일 속도 기준). 값은 매 프레임 읽는다.</summary>
        internal IPlayfield Field => field;

        /// <summary>대기 미사일 위력. index 0 = 맨 앞(다음 출격, 포대 위 슬롯 0). 포대의 슬롯 숫자 표시용.</summary>
        /// <exception cref="ArgumentOutOfRangeException">index가 0 미만이거나 WaitingMissiles 이상</exception>
        public int GetWaitingPower(int index)
        {
            if (queue == null)
                throw new ArgumentOutOfRangeException(nameof(index), index, "FireController가 초기화되지 않아 대기 미사일이 없습니다.");
            return queue.PowerAt(index);
        }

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

        private void OnEnable()
        {
            // Awake 검증에 실패했는데 누가 다시 켠 경우: 구독하지 않으므로 Playing이 되지 않고 아무것도 구동하지 않는다.
            if (timer == null) return;
            EventManager.StateChanged += OnStateChanged;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.FireNowRequested += OnFireNowRequested;
            // 게임 도중 다시 켜지면 꺼져 있던 동안의 StateChanged를 못 받았으므로 현재 상태를 한 번 읽는다(10/3 결정).
            // 씬 시작 때는 GameManager가 아직 Boot라 false이고 이후 StateChanged로 갱신된다. GameManager가 없는 개인 씬은 멈춰 있다.
            GameManager manager = GameManager.Instance;
            playing = manager != null && manager.State == GameState.Playing;
        }

        private void OnDisable()
        {
            EventManager.StateChanged -= OnStateChanged;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.FireNowRequested -= OnFireNowRequested;
            // 꺼져 있는 동안은 구동하지 않는다. 다시 켜지면 OnEnable에서 현재 상태를 읽는다.
            playing = false;
        }

        private void Update()
        {
            // GameOver·Paused·Menu에서는 아무것도 구동하지 않는다(Paused·히트스톱은 deltaTime 0이기도 하다).
            if (!playing) return;

            if (timer.Tick(Time.deltaTime)) Fire();

            // 출격(④: queue.Tick(dt, hasTarget) → 미사일 발사)과 미사일 일괄 구동(⑤)은 T12.

            // 최소 간격이 지나 즉시 발사가 가능해진 것 등 시간 흐름으로 생긴 변화를 알린다.
            NotifyFireNowIfChanged();
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            playing = to == GameState.Playing;
            if (to == GameState.Menu)
            {
                // 메뉴로 나가면 남은 대기 미사일을 비운다(날아가는 미사일 정리는 T12).
                queue.Clear();
                NotifyQueueIfChanged();
            }
        }

        /// <summary>
        /// 새 라운드: 대기열 비움 → 간격 복원 → 타이머 Restart(바로 즉시 발사 가능, 10/3 결정) → 이월 강화 캐시 →
        /// 초기값 3종(FireTimerReset·MissileQueueChanged(0)·FireNowAvailabilityChanged(true))을 변화와 무관하게 재발행.
        /// UI는 RoundStarted를 구독하지 않고 이 3종으로 초기화한다. RoundStarted 다음에 StateChanged(→Playing)가 온다.
        /// </summary>
        private void OnRoundStarted()
        {
            queue.Clear();
            timer.Interval = config.FireInterval;
            timer.Restart();
            CarryOverEnabled = upgradeQuery != null && upgradeQuery.GetLevel(UpgradeId.CarryOver) > 0;

            notifiedWaiting = queue.Count;
            notifiedCanFireNow = timer.CanFireNow;
            EventManager.RaiseFireTimerReset(timer.Interval);
            EventManager.RaiseMissileQueueChanged(notifiedWaiting);
            EventManager.RaiseFireNowAvailabilityChanged(notifiedCanFireNow);
        }

        // UI 즉시 발사 버튼. Playing이 아니거나 최소 간격이 안 지났으면 무시한다.
        private void OnFireNowRequested()
        {
            if (!playing || !timer.TryFireNow()) return;
            Fire();
        }

        /// <summary>
        /// 발사 1회. 타이머는 호출 전에 이미 Reset됐다(Tick 만료 또는 TryFireNow).
        /// 탄약 소모 성공 → 위력 → 대기열(가득 차면 큰 쪽만 남음) / 실패 → 불발.
        /// 발행 순서: Fired 또는 Misfired → (MissileDiscarded) → FireTimerReset → MissileQueueChanged(바뀐 때만) → FireNowAvailabilityChanged(바뀐 때만).
        /// </summary>
        private void Fire()
        {
            if (ammo.TryConsume(out int level))
            {
                int power = formula.PowerOf(level);
                if (power < 1)
                {
                    // 설정 오류(PowerFormula의 config 누락, level ≤ 0 등). 블록은 이미 소모됐지만 대기열에 넣지 않고 Fired도 내지 않는다.
                    Debug.LogError($"[Combat] 레벨 {level} 블록의 위력이 {power}입니다(1 이상이어야 함). PowerFormula 설정을 확인하세요.", this);
                }
                else
                {
                    queue.TryEnqueue(power, out int discarded);
                    EventManager.RaiseFired(power, level);
                    if (discarded > 0) EventManager.RaiseMissileDiscarded(discarded);
                }
            }
            else
            {
                EventManager.RaiseMisfired();
            }

            EventManager.RaiseFireTimerReset(timer.Interval);
            NotifyQueueIfChanged();
            NotifyFireNowIfChanged();
        }

        /// <summary>
        /// (Missile용) 목표를 잃고 대기 위치로 돌아온 미사일을 대기열 뒤에 다시 넣는다.
        /// 대기 자리가 차 있으면(IsFull) 넣지 않고 소멸 → MissileDiscarded(power)(10/3 결정).
        /// 들어가면 MissileQueueChanged(바뀐 때만)로 포대 슬롯·HUD가 다시 그린다.
        /// </summary>
        internal void Requeue(int power)
        {
            if (queue == null) return;
            if (queue.IsFull)
            {
                EventManager.RaiseMissileDiscarded(power);
                return;
            }
            queue.TryEnqueue(power, out _);
            NotifyQueueIfChanged();
        }

        private void NotifyQueueIfChanged()
        {
            if (queue.Count == notifiedWaiting) return;
            notifiedWaiting = queue.Count;
            EventManager.RaiseMissileQueueChanged(notifiedWaiting);
        }

        // 발사 직후에는 보통 false가 되고, 최소 간격이 0이면 true 그대로라 발행하지 않는다.
        private void NotifyFireNowIfChanged()
        {
            bool canFire = timer.CanFireNow;
            if (canFire == notifiedCanFireNow) return;
            notifiedCanFireNow = canFire;
            EventManager.RaiseFireNowAvailabilityChanged(canFire);
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Combat] FireController: {fieldName}가 비어 있습니다.", this);
            return present;
        }
    }
}
