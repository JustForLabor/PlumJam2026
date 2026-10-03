using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Common;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 발사 버튼 최소 간격·대기열 구동, 탄약 소모·발사·출격, 미사일 일괄 구동, Combat 이벤트 발행(Raise는 여기서만).
    /// 발사(①~③ 탄약 소모 → 대기열·발사 이벤트, T09)는 발사 버튼(FireNowRequested)으로만 한다(10/4 T42: 자동 발사 타이머 삭제).
    /// 매 프레임(Update): 최소 간격 경과 누적
    ///   → ④ 출격: 화면 안에 적이 있으면 LaunchQueue.Tick으로 꺼내 풀에서 미사일을 받아 WaitingPosition에서 Launch(T12)
    ///   → ⑤ 활성 미사일을 역순으로 Step, 끝난 미사일은 풀 반환(T12) → 발사 버튼 가능 여부 변화 알림.
    /// RoundStarted·Menu 진입 때 대기열을 비우고 날아가는 미사일을 모두 풀에 돌려준다.
    /// GameOver·Paused에서는 Step하지 않으므로 미사일은 그 자리에 멈춰 있다.
    /// Playing이어도 Time.deltaTime이 0(히트스톱)인 프레임은 출격(④)·미사일 Step(⑤)을 포함해 아무것도 구동하지 않는다.
    /// Playing일 때만 구동한다. Playing 여부는 StateChanged로 캐시하고, 켜질 때만 GameManager.Instance.State를 한 번 읽는다(폴링하지 않음).
    /// 초기화(Awake 연결 검증 통과) 전이나 검증 실패로 꺼진 뒤의 접근(공개·내부 멤버, 다시 켜기)은 모두 InvalidOperationException.
    /// </summary>
    public sealed class FireController : MonoBehaviour
    {
        // ComponentPool의 비활성 보관 상한(기본값과 같음). 사전 생성 수도 이를 넘을 수 없다.
        private const int MissilePoolMaxSize = 256;

        [SerializeField] private CombatConfig config;

        [Tooltip("CraftGrid(B)의 CraftGridView")]
        [SerializeField] private InterfaceRef<IAmmoSource> ammoSource;

        [Tooltip("PowerFormula")]
        [SerializeField] private InterfaceRef<IPowerFormula> powerFormula;

        [Tooltip("EnemyRegistry(C)")]
        [SerializeField] private InterfaceRef<ITargetProvider> targets;

        [Tooltip("PlayfieldBounds(B)")]
        [SerializeField] private InterfaceRef<IPlayfield> playfield;

        [Tooltip("선택. MetaService(C). 라운드 시작 때 이월 강화 여부를 읽는다. 비우면 강화 레벨 0(이월은 config 기본값만 따름)")]
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;

        [Tooltip("유도탄 프리팹(Prefabs/Combat/Missile.prefab)")]
        [SerializeField] private Missile missilePrefab;

        [Tooltip("선택. 미사일 풀과 날아가는 미사일의 부모. 움직이지 않고 스케일 1인 오브젝트. 비우면 이 오브젝트")]
        [SerializeField] private Transform poolRoot;

        [Tooltip("Awake에서 미리 만들어 둘 미사일 수(0~256)")]
        [SerializeField] private int missilePrewarm = 16;

        private readonly List<Missile> flying = new List<Missile>();
        private ComponentPool<Missile> pool;
        private FireCooldown cooldown;
        private LaunchQueue queue;
        private IAmmoSource ammo;
        private IPowerFormula formula;
        private ITargetProvider targetProvider;
        private IPlayfield field;
        private IUpgradeQuery upgradeQuery;

        private bool initialized;         // Awake 연결 검증을 통과해 cooldown·queue·pool을 만들었는지
        private bool carryOverEnabled;
        private float critChance;          // RoundStarted 때 읽은 치명타 확률(CritChance 레벨 × 레벨당 확률, 10/4 T38)
        private readonly System.Random critRandom = new System.Random();
        private bool playing;
        private int notifiedWaiting;      // 마지막으로 MissileQueueChanged에 실은 값
        private bool notifiedCanFireNow;  // 마지막으로 FireNowAvailabilityChanged에 실은 값

        // 아래 공개·내부 멤버는 모두 초기화 전·검증 실패 상태에서 InvalidOperationException(RequireInitialized).

        /// <summary>발사 버튼 가능 여부(최소 간격). 늦게 켜진 HUD의 초기값용(변화는 FireNowAvailabilityChanged).</summary>
        /// <exception cref="InvalidOperationException">초기화 전·검증 실패</exception>
        public bool CanFireNow
        {
            get
            {
                RequireInitialized();
                return cooldown.CanFireNow;
            }
        }

        /// <summary>포대 위 대기 미사일 수(변화는 MissileQueueChanged).</summary>
        /// <exception cref="InvalidOperationException">초기화 전·검증 실패</exception>
        public int WaitingMissiles
        {
            get
            {
                RequireInitialized();
                return queue.Count;
            }
        }

        /// <summary>출격해 아직 풀에 돌아가지 않은 미사일 수(목표 추격·복귀 비행 중, GameOver에서 멈춰 있는 것 포함).</summary>
        /// <exception cref="InvalidOperationException">초기화 전·검증 실패</exception>
        public int FlyingMissiles
        {
            get
            {
                RequireInitialized();
                return flying.Count;
            }
        }

        /// <summary>= IPlayfield.TurretPosition + config.WaitingOffset(월드 유닛). 출격 지점이자 복귀 목표(슬롯 0).</summary>
        /// <exception cref="InvalidOperationException">초기화 전·검증 실패</exception>
        public Vector3 WaitingPosition
        {
            get
            {
                RequireInitialized();
                return field.TurretPosition + (Vector3)config.WaitingOffset;
            }
        }

        /// <summary>(Missile용) 이월 여부(config 기본 켜짐 또는 이월 강화 구매). RoundStarted 때 읽어 둔다(상점은 라운드 밖에서만 바뀐다고 가정).</summary>
        internal bool CarryOverEnabled
        {
            get
            {
                RequireInitialized();
                return carryOverEnabled;
            }
        }

        /// <summary>(Missile용) 미사일 속도·선회·도착 거리.</summary>
        internal CombatConfig Config
        {
            get
            {
                RequireInitialized();
                return config;
            }
        }

        /// <summary>(Missile용) 목표 재지정. 화면(전장) 안에 들어온 적만 고르는 것은 구현(C)이 보장한다.</summary>
        internal ITargetProvider Targets
        {
            get
            {
                RequireInitialized();
                return targetProvider;
            }
        }

        /// <summary>(Missile용) 전장 높이(미사일 속도 기준). 값은 매 프레임 읽는다.</summary>
        internal IPlayfield Field
        {
            get
            {
                RequireInitialized();
                return field;
            }
        }

        /// <summary>대기 미사일 위력. index 0 = 맨 앞(다음 출격, 포대 위 슬롯 0). 포대의 슬롯 숫자 표시용.</summary>
        /// <exception cref="InvalidOperationException">초기화 전·검증 실패</exception>
        /// <exception cref="ArgumentOutOfRangeException">index가 0 미만이거나 WaitingMissiles 이상</exception>
        public int GetWaitingPower(int index)
        {
            RequireInitialized();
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
                      & Require(field != null, "playfield")
                      & Require(missilePrefab != null, "missilePrefab");
            if (!ok)
            {
                enabled = false;
                return;
            }

            cooldown = new FireCooldown(config.MinManualInterval);
            queue = new LaunchQueue(config.LaunchInterval, config.MaxWaiting);
            pool = new ComponentPool<Missile>(missilePrefab, poolRoot != null ? poolRoot : transform,
                                              Mathf.Clamp(missilePrewarm, 0, MissilePoolMaxSize), MissilePoolMaxSize);
            initialized = true;
        }

        private void OnValidate()
        {
            missilePrewarm = Mathf.Clamp(missilePrewarm, 0, MissilePoolMaxSize);
        }

        // 풀이 만든 미사일(날아가는 것 포함)과 보관 루트를 파괴한다. 반환 훅은 부르지 않는다(ComponentPool 규약).
        private void OnDestroy()
        {
            pool?.Dispose();
            flying.Clear();
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            // 예외가 나면 구독하지 않으므로 Playing이 되지 않고 Update도 아무것도 구동하지 않는다.
            RequireInitialized();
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
            // GameOver에서 날아가던 미사일은 Step하지 않으므로 그 자리에 멈춰 있다.
            if (!playing) return;

            // 히트스톱·일시정지(deltaTime 0)에는 아무것도 구동하지 않는다(10/3 결정: 멈춘 동안은 아무것도 안 함).
            // 출격(④)은 냉각이 끝나 있으면 LaunchQueue.Tick(0)으로도 꺼내지므로 반드시 건너뛴다.
            // 최소 간격 경과는 Tick(0)이면 그대로라 함께 건너뛰어도 결과가 같다.
            float dt = Time.deltaTime;
            if (dt == 0f) return;

            // 경과 시간만 누적한다. 발사는 발사 버튼(OnFireNowRequested)으로만 한다(10/4 T42).
            cooldown.Tick(dt);
            LaunchNext(dt);
            StepMissiles(dt);

            // 최소 간격이 지나 발사 버튼이 가능해진 것 등 시간 흐름으로 생긴 변화를 알린다.
            NotifyFireNowIfChanged();
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            playing = to == GameState.Playing;
            if (to == GameState.Menu)
            {
                // 메뉴로 나가면 남은 대기 미사일을 비우고 날아가는 미사일을 모두 풀에 돌려준다.
                queue.Clear();
                ReleaseAllMissiles();
                NotifyQueueIfChanged();
            }
        }

        /// <summary>
        /// 새 라운드: 이월·치명타·대기 칸 강화 레벨 읽기(음수면 아무것도 바꾸기 전에 예외) → 대기열 비움·대기 상한 설정(maxWaiting + 대기 칸 레벨)·미사일 전부 반환 →
        /// 최소 간격 Restart(바로 발사 가능, 10/3 결정) → 이월 여부·치명타 확률 캐시 →
        /// 초기값 2종(MissileQueueChanged(0)·FireNowAvailabilityChanged(true))을 변화와 무관하게 재발행.
        /// UI는 RoundStarted를 구독하지 않고 이 2종으로 초기화한다. RoundStarted 다음에 StateChanged(→Playing)가 온다.
        /// </summary>
        /// <exception cref="InvalidOperationException">IUpgradeQuery.GetLevel(CarryOver·CritChance·WaitingSlots)가 음수</exception>
        private void OnRoundStarted()
        {
            bool carryOver = ReadCarryOverEnabled();
            float crit = ReadCritChance();
            int capacity = ReadWaitingCapacity();

            queue.Clear();
            queue.Capacity = capacity;
            ReleaseAllMissiles();
            cooldown.Restart();
            carryOverEnabled = carryOver;
            critChance = crit;

            notifiedWaiting = queue.Count;
            notifiedCanFireNow = cooldown.CanFireNow;
            EventManager.RaiseMissileQueueChanged(notifiedWaiting);
            EventManager.RaiseFireNowAvailabilityChanged(notifiedCanFireNow);
        }

        // 이월 여부 = CombatConfig 기본 켜짐(10/4) 또는 이월 강화 구매. upgrades를 비웠으면 강화 레벨 0.
        // 음수 레벨은 숨기지 않고 IUpgradeQuery 구현 오류로 막는다.
        private bool ReadCarryOverEnabled()
        {
            int level = upgradeQuery != null ? upgradeQuery.GetLevel(UpgradeId.CarryOver) : 0;
            if (level < 0)
                throw new InvalidOperationException(
                    $"[Combat] IUpgradeQuery.GetLevel(CarryOver)가 {level}입니다. 강화 레벨은 0 이상이어야 합니다(구매하지 않았으면 0). " +
                    "FireController의 upgrades에 연결한 구현(MetaService)을 확인하세요.");
            return config.CarryOverByDefault || level > 0;
        }

        // 치명타 확률 = CritChance 강화 레벨 × CombatConfig.critChancePerLevel(10/4 T38). upgrades를 비웠으면 0.
        private float ReadCritChance()
        {
            int level = upgradeQuery != null ? upgradeQuery.GetLevel(UpgradeId.CritChance) : 0;
            if (level < 0)
                throw new InvalidOperationException(
                    $"[Combat] IUpgradeQuery.GetLevel(CritChance)가 {level}입니다. 강화 레벨은 0 이상이어야 합니다(구매하지 않았으면 0). " +
                    "FireController의 upgrades에 연결한 구현(MetaService)을 확인하세요.");
            return CritRule.ChanceAt(level, config.CritChancePerLevel);
        }

        // 대기 미사일 상한 = maxWaiting + WaitingSlots 강화 레벨 × waitingSlotsPerLevel(10/4 T38). upgrades를 비웠으면 maxWaiting 그대로.
        // 포대는 대기 수(WaitingMissiles)로 슬롯·"+N"을 그리므로 상한이 늘어도 따로 할 일이 없다.
        private int ReadWaitingCapacity()
        {
            int level = upgradeQuery != null ? upgradeQuery.GetLevel(UpgradeId.WaitingSlots) : 0;
            if (level < 0)
                throw new InvalidOperationException(
                    $"[Combat] IUpgradeQuery.GetLevel(WaitingSlots)가 {level}입니다. 강화 레벨은 0 이상이어야 합니다(구매하지 않았으면 0). " +
                    "FireController의 upgrades에 연결한 구현(MetaService)을 확인하세요.");
            return WaitingSlots.CapacityAt(config.MaxWaiting, level, config.WaitingSlotsPerLevel);
        }

        // UI 발사 버튼(발사의 유일한 경로). Playing이 아니거나 최소 간격이 안 지났으면 무시한다.
        private void OnFireNowRequested()
        {
            if (!playing || !cooldown.TryFireNow()) return;
            Fire();
        }

        /// <summary>
        /// 발사 1회. 최소 간격은 호출 전에 이미 Reset됐다(TryFireNow).
        /// 탄약 소모 성공 → 위력 → 대기열(가득 차면 큰 쪽만 남음) / 실패 → 불발.
        /// 치명타(10/4 T38): 위력이 정해진 뒤 미사일 1발마다 CritRule로 판정해 배율을 곱한다(명중·이월 규칙은 그대로).
        /// 발행 순서: Fired 또는 Misfired → (CriticalHit) → (MissileDiscarded) → MissileQueueChanged(바뀐 때만) → FireNowAvailabilityChanged(바뀐 때만).
        /// </summary>
        /// <exception cref="InvalidOperationException">IPowerFormula.PowerOf가 1 미만을 돌려줌(IPowerFormula 계약 위반)</exception>
        private void Fire()
        {
            if (ammo.TryConsume(out int level))
            {
                int power = formula.PowerOf(level);
                // IPowerFormula 계약: level ≥ 1이면 1 이상. 잘못된 level(빈 칸)은 PowerOf가 먼저 예외로 막는다.
                if (power < 1)
                    throw new InvalidOperationException(
                        $"[Combat] IPowerFormula.PowerOf({level})가 {power}를 돌려줬습니다. level ≥ 1이면 1 이상이어야 합니다(IPowerFormula 계약). " +
                        "FireController의 powerFormula에 연결한 구현을 확인하세요.");
                bool critical = CritRule.Roll(critChance, critRandom);
                if (critical) power = CritRule.Apply(power, config.CritMultiplier);
                queue.TryEnqueue(power, out int discarded);
                EventManager.RaiseFired(power, level);
                if (critical) EventManager.RaiseCriticalHit(WaitingPosition, power);
                if (discarded > 0) EventManager.RaiseMissileDiscarded(discarded);
            }
            else
            {
                EventManager.RaiseMisfired();
            }

            NotifyQueueIfChanged();
            NotifyFireNowIfChanged();
        }

        /// <summary>
        /// 출격(④). 화면(전장) 안에 적이 있고 출격 간격이 지났으면 대기열 맨 앞을 꺼내
        /// 풀에서 받은 미사일을 WaitingPosition에서 Launch한다(Tick 1회에 최대 1발). 대기 수가 바뀌었으니 MissileQueueChanged.
        /// 화면 안의 적만 고르는 것은 ITargetProvider 구현(C)이 보장한다. 계약 위반(true인데 null·파괴·죽음)은 FrontmostTarget이 예외로 막는다.
        /// </summary>
        private void LaunchNext(float dt)
        {
            bool hasTarget = FrontmostTarget.TryGet(targetProvider, out _);
            if (!queue.Tick(dt, hasTarget, out int power)) return;

            Vector3 from = WaitingPosition;
            Missile missile = pool.Get(from, Quaternion.identity);
            // Launch한 미사일만 목록에 넣는다(Missile.Step은 출격 전 호출을 예외로 막는다).
            // power는 대기열이 1 이상으로 보장하고 host = this라 Launch 인자는 항상 유효하다.
            missile.Launch(this, power, from);
            flying.Add(missile);
            NotifyQueueIfChanged();
        }

        /// <summary>
        /// 미사일 일괄 구동(⑤). 역순으로 Step하고 false면 목록에서 빼고 풀에 반환한다(역순이라 빼도 남은 인덱스가 밀리지 않는다).
        /// Step 안의 이벤트(피격·Requeue)로 라운드가 다시 시작돼 목록이 비워지면 이미 반환된 것이므로 멈춘다.
        /// </summary>
        /// <exception cref="InvalidOperationException">날아가는 미사일이 풀로 반환되지 않고 파괴됨</exception>
        private void StepMissiles(float dt)
        {
            for (int i = flying.Count - 1; i >= 0 && i < flying.Count; i--)
            {
                Missile missile = flying[i];
                // 미사일은 이 풀로만 반환한다. 날아가는 중에 파괴됐으면 목록에서 조용히 빼지 않고 원인을 알린다.
                if (missile == null)
                    throw new InvalidOperationException(
                        "[Combat] 날아가는 미사일이 풀로 반환되지 않고 파괴됐습니다. 미사일은 FireController의 풀로만 반환해야 합니다. " +
                        "Missile(또는 poolRoot 등 부모 오브젝트)을 직접 Destroy한 코드를 확인하세요.");
                if (missile.Step(dt)) continue;
                if (i >= flying.Count || !ReferenceEquals(flying[i], missile)) continue;
                flying.RemoveAt(i);
                pool.Release(missile);
            }
        }

        // 라운드 시작·메뉴 진입. 각 미사일의 OnPoolRelease가 상태·목표를 비운다.
        private void ReleaseAllMissiles()
        {
            flying.Clear();
            pool.ReleaseAll();
        }

        /// <summary>
        /// (Missile용) 목표를 잃고 대기 위치로 돌아온 미사일을 대기열 뒤에 다시 넣는다.
        /// 대기 자리가 차 있으면(IsFull) 넣지 않고 소멸 → MissileDiscarded(power)(10/3 결정).
        /// 들어가면 MissileQueueChanged(바뀐 때만)로 포대 슬롯·HUD가 다시 그린다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">power가 1 미만(대기 자리가 차 있어도 먼저 검사)</exception>
        /// <exception cref="InvalidOperationException">FireController가 초기화되지 않음(미사일은 초기화된 FireController만 출격시킨다)</exception>
        internal void Requeue(int power)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power,
                    "[Combat] Requeue의 power는 1 이상이어야 합니다. 돌아온 Missile의 Power(출격·이월 뒤 1 이상)를 넘기는지 확인하세요.");
            RequireInitialized();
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
            bool canFire = cooldown.CanFireNow;
            if (canFire == notifiedCanFireNow) return;
            notifiedCanFireNow = canFire;
            EventManager.RaiseFireNowAvailabilityChanged(canFire);
        }

        // 초기화 여부 판정은 여기 한 곳. 초기화 전(다른 컴포넌트의 Awake에서 먼저 접근)이나
        // Awake 연결 검증 실패로 꺼진 상태에서의 접근은 대체값으로 넘기지 않고 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized) return;
            throw new InvalidOperationException(
                $"[Combat] FireController가 초기화되지 않았습니다({member}). Awake 전에 접근했거나 연결 검증에 실패해 꺼진 상태입니다. " +
                "Awake의 연결 오류 로그를 확인하세요.");
        }

        private bool Require(bool present, string fieldName)
        {
            if (!present) Debug.LogError($"[Combat] FireController: {fieldName}가 비어 있습니다.", this);
            return present;
        }
    }
}
