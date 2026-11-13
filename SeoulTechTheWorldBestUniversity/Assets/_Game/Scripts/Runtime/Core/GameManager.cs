using System;
using System.Collections.Generic;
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
    /// 전환마다 히트스톱을 취소하고 timeScale을 맞춘다(TimeScaleRule: Paused 0, 빠른 진행 중 Playing은 fastTimeScale, 나머지 1). 표에 없는 요청(같은 프레임 중복 포함)은 조용히 무시한다.
    /// 전환 이벤트를 보내는 도중에 구독자가 다시 요청하면, 현재 전환의 이벤트가 모두 나간 뒤 들어온 순서대로 처리한다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        [Tooltip("히트스톱 한 번의 최대 길이(초). 잘못된 요청이 게임을 오래 멈추지 않게 한다.")]
        [SerializeField] private float maxHitStopSeconds = 0.3f;

        [Tooltip("히트스톱 중 Time.timeScale. 0 = 완전 정지.")]
        [SerializeField] private float hitStopTimeScale = 0f;

        [Tooltip("빠른 진행(▶▶·F)일 때 Playing의 Time.timeScale(11/14: 게임 전체 배속). 1 이상.")]
        [SerializeField] private float fastTimeScale = 2f;

        private bool fast; // 빠른 진행 현재 값(FastSpawnChanged, EnemySpawner가 저장·발행)

        private enum FlowRequest { Boot, Start, Pause, Resume, Restart, Menu, Defeat }

        private readonly Queue<FlowRequest> pendingRequests = new Queue<FlowRequest>();
        private bool dispatching;
        private HitStopTimer hitStop;
        private RoundStats roundStats;

        /// <summary>씬의 GameManager. 개인 씬처럼 없으면 null이므로 호출하는 쪽이 null을 확인한다.</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>현재 상태. 늦게 켜진 구독자의 초기값 조회용이고, 그 외에는 StateChanged 이벤트를 쓴다.</summary>
        public GameState State { get; private set; } = GameState.Boot;

        /// <summary>직전 RoundEnded 값. 결과 화면이 늦게 켜질 때 조회용.</summary>
        public RoundResult LastResult { get; private set; }

        // 에디터에서 잘못 입력한 값을 바로 범위 안으로 돌린다. 런타임에는 Awake가 검사해 예외로 알린다.
        private void OnValidate()
        {
            if (!(maxHitStopSeconds > 0f) || float.IsInfinity(maxHitStopSeconds)) maxHitStopSeconds = 0.3f;
            if (!(hitStopTimeScale >= 0f && hitStopTimeScale < 1f)) hitStopTimeScale = 0f;
            if (!(fastTimeScale >= 1f) || float.IsInfinity(fastTimeScale)) fastTimeScale = 2f;
        }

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
            // 인스펙터 값이 잘못됐으면 조용히 바꾸지 않고 예외로 알린다(에디터에서는 OnValidate가 먼저 보정한다).
            // Instance를 정하기 전에 검사하므로, 실패하면 이 GameManager는 Instance가 되지 않고 OnEnable·Start·Update도
            // 아무것도 하지 않아 같은 원인으로 오류가 줄줄이 이어지지 않는다.
            if (!(hitStopTimeScale >= 0f && hitStopTimeScale < 1f))
                throw new InvalidOperationException(
                    $"[Core] hitStopTimeScale({hitStopTimeScale})은 0 이상 1 미만이어야 합니다(0 = 완전 정지). GameManager 인스펙터를 확인하세요.");
            TimeScaleRule.For(GameState.Playing, true, fastTimeScale); // fastTimeScale 검사(잘못되면 예외)
            var timer = new HitStopTimer(maxHitStopSeconds);

            Instance = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            hitStop = timer;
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
            EventManager.FastSpawnChanged += OnFastChanged;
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
            EventManager.FastSpawnChanged -= OnFastChanged;
        }

        private void Start()
        {
            // 중복 인스턴스는 Destroy가 프레임 끝이라 Start가 불릴 수 있다.
            if (Instance != this || State != GameState.Boot) return;
            Submit(FlowRequest.Boot);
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
            if (paused) Submit(FlowRequest.Pause);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            // 포커스 상실도 Paused. 에디터에서는 다른 창을 누를 때마다 멈추지 않게 제외한다(10/3 결정).
            // OnApplicationPause와 함께 불려도 이미 Paused면 무시된다.
            if (!hasFocus) Submit(FlowRequest.Pause);
#endif
        }

        private void Update()
        {
            if (State != GameState.Playing) return;
            roundStats.Tick(Time.deltaTime);
            if (hitStop.IsActive && hitStop.Tick(Time.unscaledDeltaTime))
                Time.timeScale = CurrentScale(State);
        }

        // 빠른 진행 토글. Playing이면 바로 반영하되 히트스톱 중이면 끝날 때 반영된다.
        private void OnFastChanged(bool on)
        {
            fast = on;
            if (State == GameState.Playing && !hitStop.IsActive) Time.timeScale = CurrentScale(State);
        }

        private float CurrentScale(GameState state) => TimeScaleRule.For(state, fast, fastTimeScale);

        /// <summary>
        /// 히트스톱 요청(초). 인자 검사는 상태와 관계없이 먼저 한다: 음수·NaN·무한대는 호출한 쪽 버그라 예외.
        /// 그다음 Playing이 아니면 무시한다(상태에 따른 정상 흐름). 0은 '히트스톱 끔' 설정값이라 무시한다.
        /// 양수는 겹치면 긴 쪽을 유지하고 maxHitStopSeconds를 넘지 않는다. 상태가 바뀌면 즉시 취소된다.
        /// Time.timeScale은 GameManager만 바꾸므로 다른 모듈은 이 메서드만 호출한다.
        /// </summary>
        /// <exception cref="System.ArgumentOutOfRangeException">seconds가 음수·NaN·무한대(상태와 관계없이)</exception>
        public void RequestHitStop(float seconds)
        {
            HitStopTimer.ValidateRequest(seconds);
            if (hitStop == null || State != GameState.Playing) return;
            if (hitStop.Request(seconds))
                Time.timeScale = hitStopTimeScale;
        }

        private void OnStartRequested() => Submit(FlowRequest.Start);
        private void OnPauseRequested() => Submit(FlowRequest.Pause);
        private void OnResumeRequested() => Submit(FlowRequest.Resume);
        private void OnRestartRequested() => Submit(FlowRequest.Restart);
        private void OnMenuRequested() => Submit(FlowRequest.Menu);
        private void OnPlayerDefeated() => Submit(FlowRequest.Defeat);

        /// <summary>
        /// 전환 요청 처리. 전환 이벤트를 보내는 도중(구독자가 그 자리에서 다시 요청한 경우)에 들어온 요청은 대기열에 넣고,
        /// 현재 전환의 이벤트가 모두 나간 뒤 들어온 순서대로 처리한다(10/3 결정). 허용 여부는 처리하는 시점의 State로 판단한다.
        /// </summary>
        private void Submit(FlowRequest request)
        {
            pendingRequests.Enqueue(request);
            if (dispatching) return;
            dispatching = true;
            try
            {
                while (pendingRequests.Count > 0) Apply(pendingRequests.Dequeue());
            }
            finally
            {
                dispatching = false;
                pendingRequests.Clear();
            }
        }

        private void Apply(FlowRequest request)
        {
            switch (request)
            {
                case FlowRequest.Boot:
                    if (State == GameState.Boot) Enter(GameState.Menu);
                    break;
                case FlowRequest.Start:
                    if (State == GameState.Menu) StartNewRound();
                    break;
                case FlowRequest.Restart:
                    // Paused에서 재시작은 중도 포기라 이전 라운드의 RoundEnded를 발행하지 않는다.
                    if (State == GameState.GameOver || State == GameState.Paused) StartNewRound();
                    break;
                case FlowRequest.Resume:
                    if (State == GameState.Paused) Enter(GameState.Playing);
                    break;
                case FlowRequest.Pause:
                    if (State == GameState.Playing) Enter(GameState.Paused);
                    break;
                case FlowRequest.Menu:
                    // Paused→Menu는 중도 포기라 RoundEnded를 발행하지 않는다.
                    if (State == GameState.Paused || State == GameState.GameOver) Enter(GameState.Menu);
                    break;
                case FlowRequest.Defeat:
                    if (State == GameState.Playing) EndRound();
                    break;
            }
        }

        /// <summary>StateChanged만 발행하는 전환(Boot→Menu, 이어하기, 일시정지, 메뉴).</summary>
        private void Enter(GameState next)
        {
            GameState from = EnterState(next);
            EventManager.RaiseStateChanged(from, next);
        }

        /// <summary>Playing→GameOver. 결과를 먼저 저장해 StateChanged(→GameOver) 구독자도 LastResult를 읽을 수 있게 한다.</summary>
        private void EndRound()
        {
            LastResult = roundStats.Build();
            GameState from = EnterState(GameState.GameOver);
            EventManager.RaiseStateChanged(from, GameState.GameOver);
            EventManager.RaiseRoundEnded(LastResult);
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
            Time.timeScale = CurrentScale(next);
            State = next;
            return from;
        }
    }
}
