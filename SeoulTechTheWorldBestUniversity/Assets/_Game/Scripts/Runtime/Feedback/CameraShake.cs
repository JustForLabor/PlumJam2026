using System;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 카메라 셰이크. Main Camera(CameraRig 자식)에 붙이고 자기 localPosition의 x·y만 기준 위치 둘레로 움직인다(z·회전·줌은 그대로).
    /// CameraFitter는 부모 CameraRig만 쓰므로 충돌하지 않는다(Layout 문서). 기준 위치 = Awake 때의 localPosition.
    /// 오프셋 = Perlin(-1~1) × trauma² × shakeMaxOffset × shakeIntensity, x·y는 서로 다른 노이즈 줄에서 샘플한다.
    /// unscaled 시간이라 히트스톱(timeScale 0) 중에도 흔들림·감쇠가 이어진다. 일시정지·메뉴에서 멈추려면 Clear를 부른다(FeedbackDirector 몫).
    /// trauma 계산은 Logic의 TraumaShake가 하고, 여기서는 노이즈 샘플과 transform 적용만 한다.
    /// 수치 4개는 FeedbackDirector가 Bind한 FeedbackSettings에서 매 프레임 읽고, 묶이지 않았으면(개인 씬) 자기 인스펙터 값을 쓴다.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        // x·y용 Perlin 줄(정수 격자를 피한 임의 값). 같은 줄을 쓰면 x·y가 똑같이 움직여 대각선으로만 흔들린다.
        private const float NoiseRowX = 0.37f;
        private const float NoiseRowY = 9.71f;

        [Header("Bind 전(개인 씬)에만 쓰는 값. 묶이면 FeedbackSettings 값")]
        [Tooltip("trauma 1일 때 최대 이동(월드 유닛). Layout 배경 여유 5%(0.45유닛)보다 작게")]
        [Min(0f)] [SerializeField] private float shakeMaxOffset = 0.3f;
        [Tooltip("세기 배율. 0 = 끔과 같음, 2 이하 권장")]
        [Min(0f)] [SerializeField] private float shakeIntensity = 1f;
        [Tooltip("노이즈 진행 속도(1/초). 클수록 잘게 떨린다")]
        [Min(0f)] [SerializeField] private float shakeFrequency = 25f;
        [Tooltip("초당 trauma 감소량(선형). 1.6이면 trauma 1이 0.625초 만에 멈춘다")]
        [Min(0f)] [SerializeField] private float traumaDecayPerSec = 1.6f;

        private TraumaShake _shake;
        private readonly RecoilKick _kick = new RecoilKick();   // 큰 한 발 반동(10/29). 노이즈 셰이크에 더한다
        private FeedbackSettings _settings;
        private Vector3 _restPosition;
        private bool _offsetApplied;

        /// <summary>지금 trauma(0~1).</summary>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public float Trauma
        {
            get
            {
                RequireInitialized();
                return _shake.Trauma;
            }
        }

        /// <summary>
        /// 최대 이동·세기·노이즈 속도·감쇠를 이 설정에서 읽게 한다(FeedbackDirector가 런타임 복사본을 넘김).
        /// 참조만 저장하므로 Awake 전에 불러도 된다(Director와의 Awake 순서는 보장되지 않음). 다시 부르면 새 설정으로 바꾼다.
        /// </summary>
        /// <exception cref="ArgumentNullException">settings가 null</exception>
        public void Bind(FeedbackSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings), "[Feedback] CameraShake.Bind: settings가 null입니다.");
            _settings = settings;
        }

        /// <summary>
        /// trauma를 더한다(합산 후 1로 클램프). 처치 0.12 · 보스 처치 0.7 · 방어선 0.45 · 보스 경고 0.3 · 큰 머지 0.08(Feedback 문서 기본값).
        /// 꺼져 있는 동안 더한 trauma는 다시 켤 때 버린다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">amount가 음수·NaN·무한대</exception>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public void AddTrauma(float amount)
        {
            RequireInitialized();
            _shake.Add(amount);
        }

        /// <summary>
        /// 반동(10/29: 큰 한 발). 카메라를 (dirX, dirY) 방향으로 amplitude(월드 유닛)만큼 밀었다가 seconds 동안 돌아온다(RecoilKick).
        /// 노이즈 셰이크와 더해지므로 amplitude + 셰이크 최대 이동이 Layout 배경 여유(0.45유닛)를 넘지 않게 둔다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">amplitude·seconds·방향이 잘못됨(RecoilKick.Kick)</exception>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public void Kick(float dirX, float dirY, float amplitude, float seconds)
        {
            RequireInitialized();
            _kick.Kick(dirX, dirY, amplitude, seconds);
        }

        /// <summary>trauma·반동을 0으로 하고 카메라를 즉시 정확한 기준 위치로 되돌린다(일시정지·메뉴·라운드 시작용).</summary>
        /// <exception cref="InvalidOperationException">Awake 전</exception>
        public void Clear()
        {
            RequireInitialized();
            _shake.Clear();
            _kick.Clear();
            RestorePosition();
        }

        private void Awake()
        {
            _restPosition = transform.localPosition;
            _shake = new TraumaShake(traumaDecayPerSec);
        }

        private void OnEnable()
        {
            // 꺼져 있는 동안 쌓인 trauma가 다시 켜는 순간 튀지 않게 버린다(위치는 OnDisable에서 이미 원위치).
            _shake.Clear();
            _kick.Clear();
        }

        private void OnDisable()
        {
            // 흔들리던 중에 꺼져도 카메라가 어긋난 채 남지 않게 한다.
            _shake.Clear();
            _kick.Clear();
            RestorePosition();
        }

        private void LateUpdate()
        {
            // 수치는 매 프레임 읽어 플레이 중 변경(인스펙터·설정 복사본)이 바로 반영된다.
            // Unity null 비교라 Director가 파괴돼 설정 복사본이 사라지면 자기 인스펙터 값으로 돌아간다.
            bool bound = _settings != null;
            _shake.DecayPerSecond = bound ? _settings.TraumaDecayPerSec : traumaDecayPerSec;
            _shake.Tick(Time.unscaledDeltaTime);
            _kick.Tick(Time.unscaledDeltaTime);
            if (_shake.Trauma <= 0f && !_kick.IsActive)
            {
                if (_offsetApplied)
                    RestorePosition();
                return;
            }

            // 세기 배율은 trauma가 아니라 최대 이동에 곱한다(trauma² 곡선과 1 클램프는 그대로). 반동은 세기 배율과 무관하게 더한다.
            float x = _kick.OffsetX, y = _kick.OffsetY;
            if (_shake.Trauma > 0f)
            {
                float t = _shake.NoiseTime * (bound ? _settings.ShakeFrequency : shakeFrequency);
                float maxOffset = bound ? _settings.ShakeMaxOffset * _settings.ShakeIntensity : shakeMaxOffset * shakeIntensity;
                x += _shake.Offset(SampleNoise(NoiseRowX, t), maxOffset);
                y += _shake.Offset(SampleNoise(NoiseRowY, t), maxOffset);
            }
            transform.localPosition = new Vector3(_restPosition.x + x, _restPosition.y + y, _restPosition.z);
            _offsetApplied = true;
        }

        // Mathf.PerlinNoise는 0~1을 살짝 벗어날 수 있어(Unity 문서) 0~1로 자른 뒤 -1~1로 옮긴다.
        private static float SampleNoise(float row, float t) => Mathf.Clamp01(Mathf.PerlinNoise(row, t)) * 2f - 1f;

        private void RestorePosition()
        {
            transform.localPosition = _restPosition;
            _offsetApplied = false;
        }

        /// <exception cref="InvalidOperationException">Awake 전(비활성 오브젝트 등)</exception>
        private void RequireInitialized()
        {
            if (_shake == null)
                throw new InvalidOperationException(
                    $"[Feedback] CameraShake({name})가 초기화되지 않았습니다. Awake 전 호출(비활성 오브젝트 등)입니다.");
        }
    }
}
