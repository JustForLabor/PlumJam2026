using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 게임 상태와 Time.timeScale의 유일한 소유자(허용된 싱글톤 2개 중 하나).
    /// RoundStats를 생성·소유해 라운드 결과를 집계한다(Seconds는 Playing일 때만 scaled dt로 늘어난다).
    /// 상태 전환(UI 요청·PlayerDefeated·앱 일시정지)은 T06에서 이어서 채운다.
    /// 그 전까지 State는 Boot에 머물러 RequestHitStop은 호출해도 적용되지 않는다.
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
        }

        private void OnDisable()
        {
            // 해제는 조건 없이 한다(구독하지 않은 이벤트를 빼도 무해). 중복 인스턴스는 roundStats가 없다.
            roundStats?.Unsubscribe();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Time.timeScale = 1f;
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
        /// 겹치면 긴 쪽을 유지하고 maxHitStopSeconds를 넘지 않는다. 상태가 바뀌면 즉시 취소된다(T06).
        /// Time.timeScale은 GameManager만 바꾸므로 다른 모듈은 이 메서드만 호출한다.
        /// </summary>
        public void RequestHitStop(float seconds)
        {
            if (hitStop == null || State != GameState.Playing) return;
            if (hitStop.Request(seconds))
                Time.timeScale = hitStopTimeScale;
        }
    }
}
