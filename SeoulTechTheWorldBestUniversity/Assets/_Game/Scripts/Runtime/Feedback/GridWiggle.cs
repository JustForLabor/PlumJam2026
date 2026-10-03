using System;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 불발 그리드 흔들림. CraftGrid 프리팹의 ShakeRoot(Board·Tiles의 부모)에 붙이고 자기 localPosition의 x만 움직인다.
    /// WorldRegionAnchor는 프리팹 루트만 쓰고 CraftGridView의 입력 좌표 변환도 루트 기준이라 흔들림과 충돌하지 않는다.
    /// 곡선은 Logic의 Wiggle.Evaluate(감쇠 사인): wiggleDuration 동안 wiggleCycles번 왕복하고 끝나면 정확히 기준 위치(Awake 때의 localPosition).
    /// 매 프레임 '기준 위치 + 곡선값'으로 절대 위치를 쓰므로, 흔들리는 중에 다시 Play해도 어긋남이 쌓이지 않고 기준 위치에서 처음부터 다시 흔든다.
    /// scaled 시간(Time.deltaTime): 그리드는 게임 화면의 일부라 일시정지·히트스톱 동안 함께 멈춘다(불발은 일시정지 중에 생기지 않고,
    /// 멈춘 화면에서 그리드만 흔들리면 어색하다). 일시정지 중에 Play되면 elapsed 0(기준 위치)에서 기다렸다가 재개 때 흔든다.
    /// 수치 3개는 FeedbackDirector가 Bind한 FeedbackSettings에서 매 프레임 읽고, 묶이지 않았으면(개인 씬) 자기 인스펙터 값을 쓴다.
    /// </summary>
    public sealed class GridWiggle : MonoBehaviour
    {
        [Header("Bind 전(개인 씬)에만 쓰는 값. 묶이면 FeedbackSettings 값")]
        [Tooltip("최대 좌우 이동(월드 유닛)")]
        [Min(0f)] [SerializeField] private float wiggleAmplitude = 0.12f;
        [Tooltip("흔들림 시간(초)")]
        [Min(0.01f)] [SerializeField] private float wiggleDuration = 0.25f;
        [Tooltip("왕복 횟수")]
        [Min(1)] [SerializeField] private int wiggleCycles = 3;

        private FeedbackSettings _settings;
        private Vector3 _restPosition;
        private float _elapsed;
        private bool _initialized;

        /// <summary>흔드는 중인지.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>
        /// 이동·시간·왕복 횟수를 이 설정에서 읽게 한다(FeedbackDirector가 런타임 복사본을 넘김).
        /// 참조만 저장하므로 Awake 전에 불러도 된다(Director와의 Awake 순서는 보장되지 않음). 다시 부르면 새 설정으로 바꾼다.
        /// </summary>
        /// <exception cref="ArgumentNullException">settings가 null</exception>
        public void Bind(FeedbackSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings), "[Feedback] GridWiggle.Bind: settings가 null입니다.");
            _settings = settings;
        }

        /// <summary>
        /// 처음부터 흔든다. 흔드는 중이면 기준 위치로 되돌리고 다시 시작한다.
        /// 꺼져 있는 동안 부른 Play는 다시 켤 때 버린다.
        /// </summary>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public void Play()
        {
            RequireInitialized();
            _elapsed = 0f;
            IsPlaying = true;
            transform.localPosition = _restPosition;
        }

        /// <summary>멈추고 즉시 정확한 기준 위치로 되돌린다(라운드 시작용).</summary>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public void Cancel()
        {
            RequireInitialized();
            Stop();
        }

        private void Awake()
        {
            _restPosition = transform.localPosition;
            _initialized = true;
        }

        private void OnEnable()
        {
            // 꺼져 있는 동안 받은 Play가 다시 켜는 순간 뒤늦게 재생되지 않게 버린다(위치는 OnDisable에서 이미 원위치).
            IsPlaying = false;
            _elapsed = 0f;
        }

        private void OnDisable()
        {
            // 흔들리던 중에 꺼져도 그리드가 어긋난 채 남지 않게 한다.
            Stop();
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            // 수치는 매 프레임 읽어 플레이 중 변경이 바로 반영된다. Unity null 비교라 설정 복사본이 파괴되면 자기 인스펙터 값으로 돌아간다.
            bool bound = _settings != null;
            float duration = bound ? _settings.WiggleDuration : wiggleDuration;
            _elapsed += Time.deltaTime;
            if (_elapsed >= duration)
            {
                Stop();
                return;
            }

            int cycles = bound ? _settings.WiggleCycles : wiggleCycles;
            float amplitude = bound ? _settings.WiggleAmplitude : wiggleAmplitude;
            float x = Wiggle.Evaluate(_elapsed, duration, cycles) * amplitude;
            transform.localPosition = new Vector3(_restPosition.x + x, _restPosition.y, _restPosition.z);
        }

        private void Stop()
        {
            IsPlaying = false;
            _elapsed = 0f;
            transform.localPosition = _restPosition;
        }

        /// <exception cref="InvalidOperationException">Awake 전(비활성 오브젝트 등)</exception>
        private void RequireInitialized()
        {
            if (!_initialized)
                throw new InvalidOperationException(
                    $"[Feedback] GridWiggle({name})가 초기화되지 않았습니다. Awake 전 호출(비활성 오브젝트 등)입니다.");
        }
    }
}
