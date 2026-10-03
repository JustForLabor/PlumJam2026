using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>
    /// 블록 1개 표시. 숫자 = IPowerFormula.PowerOf(Level)의 약식 표기(NumberFormat.Compact), 색은 레벨별.
    /// 이동·생성·병합 연출은 스스로 진행한다(scaled 시간이라 일시정지·히트스톱 때 함께 멈춤). 풀은 CraftGridView가 소유.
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

        private IPowerFormula _formula;
        private TileData _tile;
        private Vector3 _baseScale = Vector3.one;

        private Vector3 _moveFrom;
        private Vector3 _moveTo;
        private float _moveTime;
        private float _moveDuration;

        private enum ScaleAnim { None = 0, Spawn = 1, Pop = 2 }
        private ScaleAnim _scaleAnim;
        private float _scaleTime;
        private float _scaleDuration;

        public TileData Tile => _tile;

        private void Awake()
        {
            if (body == null)
            {
                Debug.LogError("[Craft] TileView: body(SpriteRenderer)가 비어 있습니다.", this);
                enabled = false;
                return;
            }
            _baseScale = transform.localScale;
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
        }

        private void OnEnable()
        {
            if (_formula != null)
                _formula.Changed += OnFormulaChanged;
        }

        private void OnDisable()
        {
            if (_formula != null)
                _formula.Changed -= OnFormulaChanged;
            StopAnimations();
        }

        /// <summary>숫자 = formula.PowerOf(Level)의 약식 표기, 색은 레벨별.</summary>
        public void SetTile(TileData tile)
        {
            _tile = tile;
            if (tile.IsEmpty)
                return;

            if (levelColors != null && levelColors.Length > 0)
                body.color = levelColors[(tile.Level - 1) % levelColors.Length];
            RefreshLabel();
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

        /// <summary>크기 1 → popScale → 1로 튐.</summary>
        public void PlayMergePop(float duration) => StartScale(ScaleAnim.Pop, duration);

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

        private void StopAnimations()
        {
            if (_moveDuration > 0f)
                transform.localPosition = _moveTo;
            _moveDuration = 0f;
            _scaleAnim = ScaleAnim.None;
            transform.localScale = _baseScale;
        }

        // IPowerFormula.Changed는 발행 쪽(PowerFormula)이 EventManager.Invoke로 핸들러를 격리한다.
        private void OnFormulaChanged() => RefreshLabel();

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
