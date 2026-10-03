using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>
    /// 블록 1개 표시. 숫자 = IPowerFormula.PowerOf(Level)의 약식 표기(NumberFormat.Compact), 색은 실제 표시 숫자별.
    /// 이동·생성·병합 연출(병합 팝 + 숫자 펀치)은 스스로 진행한다(scaled 시간이라 일시정지·히트스톱 때 함께 멈춤). 풀은 CraftGridView가 소유.
    /// 장전(SetLoaded) 때도 숫자별 색을 유지하고 하단 표식으로 강조한다. 대상은 CraftGridView가 정한다.
    /// </summary>
    public sealed class TileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [Tooltip("숫자 표시(월드 TextMeshPro). 비어 있으면 숫자 없이 색만 표시")]
        [SerializeField] private TMP_Text label;
        [Tooltip("레벨 1부터 차례로 쓰는 색. 레벨이 더 높으면 처음부터 반복")]
        [SerializeField] private Color[] levelColors =
        {
            new Color(0.93f, 0.89f, 0.85f), new Color(0.93f, 0.88f, 0.78f), new Color(0.95f, 0.69f, 0.47f),
            new Color(0.96f, 0.58f, 0.39f), new Color(0.96f, 0.49f, 0.37f), new Color(0.96f, 0.37f, 0.23f),
            new Color(0.93f, 0.81f, 0.45f), new Color(0.93f, 0.80f, 0.38f), new Color(0.93f, 0.78f, 0.31f),
            new Color(0.93f, 0.77f, 0.25f), new Color(0.93f, 0.76f, 0.18f)
        };
        [Tooltip("병합 팝 때 최대 배율")]
        [SerializeField] private float popScale = 1.2f;
        [Tooltip("병합 팝과 함께 숫자만 더 튀는 최대 배율(블록 팝 배율에 곱해짐). 1이면 숫자 펀치 없음. 제안값, 튜닝 필요")]
        [Min(1f)] [SerializeField] private float labelPunchScale = 1.2f;

        [Header("장전 강조 (T23)")]
        [Tooltip("다음 발사로 소모될 블록의 바탕(T05 Sprites/TileLoaded, 테마 키 TileLoaded)")]
        [SerializeField] private Sprite loadedSprite = null;
        [Tooltip("장전 바탕 색. 흰색이면 스프라이트 색 그대로")]
        [SerializeField] private Color loadedBodyColor = Color.white;
        [Tooltip("장전 블록 숫자 색. 기본 = T05 글자색 #F4F2ED(어두운 빨강 바탕 위)")]
        [SerializeField] private Color loadedLabelColor = new Color(0.957f, 0.949f, 0.929f);
        [Tooltip("다음 발사 블록 하단의 표식. 바탕색과 대비되는 색으로 표시하며 테두리는 사용하지 않는다")]
        [SerializeField] private SpriteRenderer loadedMarker;

        private IPowerFormula _formula;
        private TileData _tile;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _labelBaseScale = Vector3.one;

        // 장전 강조를 끌 때 되돌릴 원래 모습(Awake에서 프리팹 값을 기억)
        private Sprite _baseSprite;
        private Color _baseBodyColor = Color.white;
        private Color _baseLabelColor = Color.white;
        private bool _loaded;

        private Vector3 _moveFrom;
        private Vector3 _moveTo;
        private float _moveTime;
        private float _moveDuration;

        private enum ScaleAnim { None = 0, Spawn = 1, Pop = 2 }
        private ScaleAnim _scaleAnim;
        private float _scaleTime;
        private float _scaleDuration;

        private float _punchTime;
        private float _punchDuration; // > 0이면 숫자 펀치 중

        public TileData Tile => _tile;

        /// <summary>장전 강조 중인지(SetLoaded).</summary>
        public bool IsLoaded => _loaded;

        private void Awake()
        {
            if (body == null)
            {
                Debug.LogError("[Craft] TileView: body(SpriteRenderer)가 비어 있습니다.", this);
                enabled = false;
                return;
            }
            _baseScale = transform.localScale;
            _baseSprite = body.sprite;
            _baseBodyColor = body.color;
            if (label != null)
            {
                _labelBaseScale = label.transform.localScale;
                _baseLabelColor = label.color;
            }

            if (loadedSprite == null)
            {
                Debug.LogError("[Craft] TileView: loadedSprite(T05 TileLoaded)가 비어 있습니다.", this);
                enabled = false;
            }
        }

        /// <summary>활성화 전에 호출. 구독은 OnEnable, 해제는 OnDisable.</summary>
        public void Bind(IPowerFormula formula)
        {
            if (_formula == formula)
                return;
            if (isActiveAndEnabled && _formula != null)
                _formula.Changed -= OnFormulaChanged;
            _formula = formula;
            if (isActiveAndEnabled && _formula != null)
                _formula.Changed += OnFormulaChanged;
            if (isActiveAndEnabled) OnFormulaChanged();
        }

        private void OnEnable()
        {
            if (_formula != null)
                _formula.Changed += OnFormulaChanged;
            if (body != null) OnFormulaChanged();
        }

        private void OnDisable()
        {
            if (_formula != null)
                _formula.Changed -= OnFormulaChanged;
            StopAnimations();
        }

        /// <summary>숫자 = formula.PowerOf(Level)의 약식 표기, 색은 실제 숫자별. 빈 칸이면 장전 표식도 숨긴다.</summary>
        public void SetTile(TileData tile)
        {
            _tile = tile;
            ApplyLook();
            RefreshLabel();
        }

        /// <summary>
        /// 장전 상태를 갱신하며 숫자별 바탕색은 유지한다. 하단 표식으로 다음 발사 대상을 강조한다.
        /// 어느 블록을 켤지는 CraftGridView가 AmmoProvider의 장전 칸으로 정하고, 풀에 돌려줄 때 끈다(비활성만으로는 끄지 않음).
        /// </summary>
        public void SetLoaded(bool loaded)
        {
            if (_loaded == loaded)
                return;
            _loaded = loaded;
            ApplyLook();
        }

        /// <summary>현재 위치에서 localTarget까지 이동. duration ≤ 0이면 즉시 이동(진행 중인 이동도 바로 끝냄).</summary>
        public void PlayMove(Vector3 localTarget, float duration)
        {
            if (duration <= 0f)
            {
                transform.localPosition = localTarget;
                _moveDuration = 0f;
                return;
            }

            _moveFrom = transform.localPosition;
            _moveTo = localTarget;
            _moveTime = 0f;
            _moveDuration = duration;
        }

        /// <summary>크기 0 → 1로 나타남.</summary>
        public void PlaySpawn(float duration) => StartScale(ScaleAnim.Spawn, duration);

        /// <summary>
        /// 크기 1 → popScale → 1로 튀고, 숫자는 같은 시간 동안 그 위에 labelPunchScale만큼 더 튄다(숫자 펀치).
        /// CraftGridView는 슬라이드가 끝난 뒤(SyncViews) 병합 결과 블록에만 부른다. duration ≤ 0이면 둘 다 즉시 원래 크기.
        /// </summary>
        public void PlayMergePop(float duration)
        {
            StartScale(ScaleAnim.Pop, duration);
            StartPunch(duration);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_moveDuration > 0f)
            {
                _moveTime += dt;
                float t = Mathf.Clamp01(_moveTime / _moveDuration);
                transform.localPosition = Vector3.LerpUnclamped(_moveFrom, _moveTo, EaseOutQuad(t));
                if (t >= 1f)
                    _moveDuration = 0f;
            }

            if (_scaleAnim != ScaleAnim.None)
            {
                _scaleTime += dt;
                float t = Mathf.Clamp01(_scaleTime / _scaleDuration);
                float factor = _scaleAnim == ScaleAnim.Spawn
                    ? EaseOutQuad(t)
                    : 1f + (popScale - 1f) * Mathf.Sin(t * Mathf.PI);
                transform.localScale = _baseScale * factor;
                if (t >= 1f)
                {
                    _scaleAnim = ScaleAnim.None;
                    transform.localScale = _baseScale;
                }
            }

            if (_punchDuration > 0f)
            {
                _punchTime += dt;
                float t = Mathf.Clamp01(_punchTime / _punchDuration);
                // 앞쪽 1/4 지점에서 최대 → 천천히 복귀(블록 팝보다 먼저 치고 빠지는 느낌)
                float factor = 1f + (labelPunchScale - 1f) * Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI);
                label.transform.localScale = _labelBaseScale * factor;
                if (t >= 1f)
                {
                    _punchDuration = 0f;
                    label.transform.localScale = _labelBaseScale;
                }
            }
        }

        private void StartScale(ScaleAnim anim, float duration)
        {
            if (duration <= 0f)
            {
                _scaleAnim = ScaleAnim.None;
                transform.localScale = _baseScale;
                return;
            }

            _scaleAnim = anim;
            _scaleTime = 0f;
            _scaleDuration = duration;
            transform.localScale = anim == ScaleAnim.Spawn ? Vector3.zero : _baseScale;
        }

        /// <summary>숫자 펀치 시작. 숫자가 없거나 duration ≤ 0이면 원래 크기로만 맞춘다.</summary>
        private void StartPunch(float duration)
        {
            if (label == null)
                return;

            label.transform.localScale = _labelBaseScale;
            _punchTime = 0f;
            _punchDuration = duration > 0f ? duration : 0f;
        }

        private void StopAnimations()
        {
            if (_moveDuration > 0f)
                transform.localPosition = _moveTo;
            _moveDuration = 0f;
            _scaleAnim = ScaleAnim.None;
            transform.localScale = _baseScale;
            _punchDuration = 0f;
            if (label != null)
                label.transform.localScale = _labelBaseScale;
        }

        /// <summary>바탕·숫자 색은 실제 표시 값을 따른다.</summary>
        private void ApplyLook()
        {
            if (loadedMarker != null) loadedMarker.enabled = _loaded && !_tile.IsEmpty;
            int number = _formula != null && !_tile.IsEmpty ? _formula.PowerOf(_tile.Level) : 0;
            if (number > 0)
            {
                int rgb = TilePalette.RgbFor(number);
                body.sprite = _baseSprite;
                body.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb,255);
                Color contrast = TilePalette.UseDarkText(rgb) ? new Color32(12,12,12,255) : new Color32(244,242,237,255);
                if (label != null) label.color = contrast;
                if (loadedMarker != null) loadedMarker.color = contrast;
                return;
            }
            // 공식에 연결되기 전의 이전 프리팹도 표시할 수 있게 기존 설정은 보존한다.
            if (_loaded)
            {
                body.sprite = loadedSprite;
                body.color = loadedBodyColor;
            }
            else
            {
                body.sprite = _baseSprite;
                body.color = !_tile.IsEmpty && levelColors != null && levelColors.Length > 0
                    ? levelColors[(_tile.Level - 1) % levelColors.Length]
                    : _baseBodyColor;
            }

            if (label != null)
                label.color = _loaded ? loadedLabelColor : _baseLabelColor;
            if (loadedMarker != null) loadedMarker.color = _loaded ? loadedLabelColor : _baseLabelColor;
        }

        // IPowerFormula.Changed는 발행 쪽(PowerFormula)이 EventManager.Invoke로 핸들러를 격리한다.
        private void OnFormulaChanged() { ApplyLook(); RefreshLabel(); }

        private void RefreshLabel()
        {
            if (label == null)
                return;
            if (_tile.IsEmpty || _formula == null)
            {
                label.text = string.Empty;
                return;
            }
            label.text = NumberFormat.Compact(_formula.PowerOf(_tile.Level));
        }

        private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
    }
}
