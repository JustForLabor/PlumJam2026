using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 게임 상태와 Time.timeScale의 유일한 소유자(허용된 싱글톤 2개 중 하나).
    /// RoundStats를 생성·소유해 라운드 결과를 집계한다(Seconds는 Playing일 때만 scaled dt로 늘어난다).
    /// 상태는 UI 요청 이벤트·PlayerDefeated·앱 일시정지로만 바뀌고 공개 전환 메서드는 없다. 전환 표(요청 → 발행):
    ///   Boot→Menu: Start 자동 → StateChanged
    ///   Menu→Playing: StartRequested, GameOver·Paused→Playing: RestartRequested → 새 라운드(RoundStarted → StateChanged)
    ///   Paused→Playing: ResumeRequested(이어하기) → StateChanged
    ///   Playing→Paused: PauseRequested·앱 일시정지·포커스 상실(에디터 제외) → StateChanged. 앱 복귀는 ResumeRequested를 기다린다.
    ///   Playing→GameOver: PlayerDefeated → StateChanged → RoundEnded(LastResult)
    ///   Paused·GameOver→Menu: MenuRequested → StateChanged
    /// Paused에서 Restart·Menu는 중도 포기라 RoundEnded가 없다(번 재화는 유지, 결과 화면 없음).
    /// 전환마다 히트스톱을 취소하고 timeScale을 맞춘다(Paused만 0, 나머지 1). 표에 없는 요청(같은 프레임 중복 포함)은 조용히 무시한다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        [Tooltip("히트스톱 한 번의 최대 길이(초). 잘못된 요청이 게임을 오래 멈추지 않게 한다.")]
        [SerializeField] private float maxHitStopSeconds = 0.3f;

        [Tooltip("히트스톱 중 Time.timeScale. 0 = 완전 정지.")]
        [SerializeField] private float hitStopTimeScale = 0f;

        private HitStopTimer hitStop;
        private RoundStats roundStats;

        /// <summary>씬의 GameManager. 개인 씬처럼 없으면 null이므로 호출하는 쪽이 null을 확인한다.</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>현재 상태. 늦게 켜진 구독자의 초기값 조회용이고, 그 외에는 StateChanged 이벤트를 쓴다.</summary>
        public GameState State { get; private set; } = GameState.Boot;

        /// <summary>직전 RoundEnded 값. 결과 화면이 늦게 켜질 때 조회용.</summary>
        public RoundResult LastResult { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Core] GameManager가 둘 이상입니다. 나중에 생긴 것을 제거합니다.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            hitStop = new HitStopTimer(Mathf.Max(0.01f, maxHitStopSeconds));
            roundStats = new RoundStats();
        }

        private void OnEnable()
        {
            // 중복 인스턴스는 Awake에서 Destroy를 예약해도 프레임 끝까지 살아 있어 OnEnable이 먼저 불린다. 구독하지 않는다.
            if (Instance != this) return;
            roundStats.Subscribe();
            EventManager.StartRequested += OnStartRequested;
            EventManager.PauseRequested += OnPauseRequested;
            EventManager.ResumeRequested += OnResumeRequested;
            EventManager.RestartRequested += OnRestartRequested;
            EventManager.MenuRequested += OnMenuRequested;
            EventManager.PlayerDefeated += OnPlayerDefeated;
        }

        private void OnDisable()
        {
            // 해제는 조건 없이 한다(구독하지 않은 이벤트를 빼도 무해). 중복 인스턴스는 roundStats가 없다.
            roundStats?.Unsubscribe();
            EventManager.StartRequested -= OnStartRequested;
            EventManager.PauseRequested -= OnPauseRequested;
            EventManager.ResumeRequested -= OnResumeRequested;
            EventManager.RestartRequested -= OnRestartRequested;
            EventManager.MenuRequested -= OnMenuRequested;
            EventManager.PlayerDefeated -= OnPlayerDefeated;
        }

        private void Start()
        {
            // 중복 인스턴스는 Destroy가 프레임 끝이라 Start가 불릴 수 있다.
            if (Instance != this || State != GameState.Boot) return;
            GameState from = EnterState(GameState.Menu);
            EventManager.RaiseStateChanged(from, GameState.Menu);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
        }

        // 앱이 백그라운드로 가면 Paused. 복귀(false)는 아무것도 하지 않고 Paused인 채 ResumeRequested를 기다린다(10/3 결정).
        private void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            // 포커스 상실도 Paused. 에디터에서는 다른 창을 누를 때마다 멈추지 않게 제외한다(10/3 결정).
            // OnApplicationPause와 함께 불려도 이미 Paused면 무시된다.
            if (!hasFocus) Pause();
#endif
        }

        private void Update()
        {
            if (State != GameState.Playing) return;
            roundStats.Tick(Time.deltaTime);
            if (hitStop.IsActive && hitStop.Tick(Time.unscaledDeltaTime))
                Time.timeScale = 1f;
        }

        /// <summary>
        /// 히트스톱 요청(초). Playing일 때만 적용하고 그 외 상태·0 이하는 무시한다.
        /// 겹치면 긴 쪽을 유지하고 maxHitStopSeconds를 넘지 않는다. 상태가 바뀌면 즉시 취소된다.
        /// Time.timeScale은 GameManager만 바꾸므로 다른 모듈은 이 메서드만 호출한다.
        /// </summary>
        public void RequestHitStop(float seconds)
        {
            if (hitStop == null || State != GameState.Playing) return;
            if (hitStop.Request(seconds))
                Time.timeScale = hitStopTimeScale;
        }

        private void OnStartRequested()
        {
            if (State == GameState.Menu) StartNewRound();
        }

        private void OnRestartRequested()
        {
            // Paused에서 재시작은 중도 포기라 이전 라운드의 RoundEnded를 발행하지 않는다.
            if (State == GameState.GameOver || State == GameState.Paused) StartNewRound();
        }

        private void OnResumeRequested()
        {
            if (State != GameState.Paused) return;
            GameState from = EnterState(GameState.Playing);
            EventManager.RaiseStateChanged(from, GameState.Playing);
        }

        private void OnPauseRequested() => Pause();

        private void OnMenuRequested()
        {
            // Paused→Menu는 중도 포기라 RoundEnded를 발행하지 않는다.
            if (State != GameState.Paused && State != GameState.GameOver) return;
            GameState from = EnterState(GameState.Menu);
            EventManager.RaiseStateChanged(from, GameState.Menu);
        }

        private void OnPlayerDefeated()
        {
            if (State != GameState.Playing) return;
            // 결과를 먼저 저장해 StateChanged(→GameOver) 구독자도 LastResult를 읽을 수 있게 한다.
            LastResult = roundStats.Build();
            GameState from = EnterState(GameState.GameOver);
            EventManager.RaiseStateChanged(from, GameState.GameOver);
            EventManager.RaiseRoundEnded(LastResult);
        }

        /// <summary>Playing→Paused. 그 외 상태(이미 Paused 포함)에서는 무시한다.</summary>
        private void Pause()
        {
            if (State != GameState.Playing) return;
            GameState from = EnterState(GameState.Paused);
            EventManager.RaiseStateChanged(from, GameState.Paused);
        }

        /// <summary>새 라운드: Playing 진입 → 집계 리셋 → RoundStarted → StateChanged(→Playing).</summary>
        private void StartNewRound()
        {
            GameState from = EnterState(GameState.Playing);
            roundStats.Begin();
            EventManager.RaiseRoundStarted();
            EventManager.RaiseStateChanged(from, GameState.Playing);
        }

        /// <summary>전환 공통: 히트스톱 취소 → timeScale을 상태 값으로 → State 변경. 이전 상태를 돌려주고 발행은 호출한 쪽이 한다.</summary>
        private GameState EnterState(GameState next)
        {
            GameState from = State;
            hitStop.Cancel();
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            State = next;
            return from;
        }
    }
}
