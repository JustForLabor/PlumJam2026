using System;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 전장 배경 세로 스크롤(T25). 같은 스프라이트의 타일 2장(이 오브젝트의 직계 자식 SpriteRenderer)을 위아래로 이어 붙여 아래로 흘리고,
    /// 아래로 빠진 타일을 다른 타일 바로 위로 옮긴다(교대). 위상·타일 위치 계산은 Logic의 ScrollMath.
    /// 크기 맞춤은 이 오브젝트의 WorldRegionAnchor(Battlefield, anchor 0.5/0.5, Cover, bleed Top|Left|Right, nativeSize = 타일 스프라이트 크기)가 한다:
    ///   Cover라 로컬에서 영역의 긴 변이 스프라이트 한 변이 되고, 여기서 타일을 coverMargin만큼 더 키워(ScrollMath.CoverScale)
    ///   변마다 긴 변 × coverMargin(열 폭 9유닛 → 0.45유닛)이 남게 한다. 카메라 셰이크(최대 0.3유닛)에 가장자리가 보이지 않게 하려는 여유(Layout 문서 5%).
    /// 타일의 localPosition·localScale은 이 컴포넌트가 정한다(인스펙터 값은 덮어씀). 정렬(Sorting Layer Background)·스프라이트는 씬 몫.
    /// 타일은 영역보다 커서(Cover + 교대로 아래로 빠짐) 전장 아래(포탑 줄·그리드)까지 내려온다. 그래서 씬에서 타일의 Mask Interaction을
    /// Visible Inside Mask로 두고, 전장 아래 경계에서 위쪽만 덮는 SpriteMask(MainScene Feedback/BackgroundMask)로 자른다.
    /// scaled 시간(Time.deltaTime): 일시정지·히트스톱 때 같이 멈춘다. 속도는 월드 유닛/초라 부모 크기(Cover 배율)로 나눠 로컬 거리로 바꾼다.
    /// 속도·켜기/끄기는 FeedbackDirector가 Bind한 FeedbackSettings에서 매 프레임 읽고, 묶이지 않았으면(개인 씬) 자기 인스펙터 값을 쓴다(끄기 없음).
    /// 타일 연결 누락·스프라이트 없음·잘못된 배치와 잘못된 인스펙터 수치는 Awake에서 LogError 후 꺼지고, 그 뒤 다시 켜지면 InvalidOperationException.
    /// </summary>
    public sealed class BackgroundScroller : MonoBehaviour
    {
        [Tooltip("타일 1. 이 오브젝트의 직계 자식 SpriteRenderer(T05 Starfield, Sorting Layer Background)")]
        [SerializeField] private SpriteRenderer tileA;
        [Tooltip("타일 2. tileA와 같은 높이의 스프라이트(보통 같은 Starfield)")]
        [SerializeField] private SpriteRenderer tileB;
        [Tooltip("변마다 더 키울 비율(덮을 영역의 긴 변 기준). 0.05 → 열 폭 9유닛에서 변마다 0.45유닛. 셰이크 최대 이동 × 세기보다 크게")]
        [Min(0f)] [SerializeField] private float coverMargin = 0.05f;

        [Header("Bind 전(개인 씬)에만 쓰는 값. 묶이면 FeedbackSettings 값")]
        [Tooltip("아래로 흐르는 속도(월드 유닛/초). 0 = 정지")]
        [Min(0f)] [SerializeField] private float scrollSpeed = 0.6f;

        private FeedbackSettings _settings;
        private float _tileHeight;  // 로컬 단위(스프라이트 높이 × 덮기 배율)
        private float _phase;       // ScrollMath 위상, 0 이상 2 × _tileHeight 미만

        /// <summary>
        /// 속도·켜기/끄기를 이 설정에서 읽게 한다(FeedbackDirector가 런타임 복사본을 넘김).
        /// 참조만 저장하므로 Awake 전에 불러도 된다(Director와의 Awake 순서는 보장되지 않음). 다시 부르면 새 설정으로 바꾼다.
        /// </summary>
        /// <exception cref="ArgumentNullException">settings가 null</exception>
        public void Bind(FeedbackSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings), "[Feedback] BackgroundScroller.Bind: settings가 null입니다.");
            _settings = settings;
        }

        private void Awake()
        {
            if (!ValidateTiles() || !ValidateNumbers(out float coverScale))
            {
                enabled = false;
                return;
            }

            _tileHeight = tileA.sprite.bounds.size.y * coverScale;
            SetScale(tileA.transform, coverScale);
            SetScale(tileB.transform, coverScale);
            _phase = 0f;
            ApplyTiles();
        }

        private void OnEnable()
        {
            // Awake가 검증 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면
            // 다시 끈 뒤(Update가 매 프레임 예외를 내지 않게) 여기서 한 번 드러낸다.
            if (_tileHeight > 0f)
                return;
            enabled = false;
            throw new InvalidOperationException(
                $"[Feedback] BackgroundScroller({name})가 초기화되지 않았습니다. 타일 연결·수치 검사에 실패해 꺼진 BackgroundScroller가 다시 켜졌습니다. " +
                "Awake의 오류 로그를 확인하세요.");
        }

        private void Update()
        {
            // 수치는 매 프레임 읽어 플레이 중 변경(설정 복사본)이 바로 반영된다. Unity null 비교라 설정 복사본이 파괴되면 자기 인스펙터 값으로 돌아간다.
            bool bound = _settings != null;
            if (bound && !_settings.BackgroundScrollEnabled)
                return;

            // 월드 속도 → 로컬 거리. 부모 크기는 WorldRegionAnchor가 LayoutChanged 때 바꾸므로 매 프레임 읽는다.
            // 크기 0이면 배경이 보이지 않으므로 흘릴 것도 없다(나눗셈을 피한다).
            float worldPerLocal = Mathf.Abs(transform.lossyScale.y);
            if (worldPerLocal <= 0f)
                return;

            float speed = bound ? _settings.ScrollSpeed : scrollSpeed;
            _phase = ScrollMath.Advance(_phase, speed * Time.deltaTime / worldPerLocal, _tileHeight);
            ApplyTiles();
        }

        private void ApplyTiles()
        {
            SetY(tileA.transform, ScrollMath.TileY(_phase, _tileHeight, 0));
            SetY(tileB.transform, ScrollMath.TileY(_phase, _tileHeight, 1));
        }

        // 가로는 가운데(0), 세로는 위상에서 나온 위치. z는 씬 값 유지.
        private static void SetY(Transform tile, float y) => tile.localPosition = new Vector3(0f, y, tile.localPosition.z);

        private static void SetScale(Transform tile, float scale) => tile.localScale = new Vector3(scale, scale, tile.localScale.z);

        // 연결 검사: 두 타일이 서로 다른 직계 자식이고 같은 높이의 스프라이트가 있어야 위치 계산(로컬 단위)이 맞는다.
        private bool ValidateTiles()
        {
            bool ok = RequireTile(tileA, "tileA") & RequireTile(tileB, "tileB");
            if (!ok)
                return false;
            if (tileA == tileB)
            {
                Debug.LogError("[Feedback] BackgroundScroller: tileA와 tileB가 같은 SpriteRenderer입니다. 서로 다른 타일 2장을 연결하세요.", this);
                return false;
            }

            float heightA = tileA.sprite.bounds.size.y;
            float heightB = tileB.sprite.bounds.size.y;
            if (!(heightA > 0f) || !Mathf.Approximately(heightA, heightB))
            {
                Debug.LogError(
                    $"[Feedback] BackgroundScroller: 두 타일 스프라이트의 높이가 다르거나 0입니다(tileA {heightA}, tileB {heightB}). " +
                    "같은 높이의 스프라이트(보통 같은 Starfield)를 쓰세요.", this);
                return false;
            }
            return true;
        }

        private bool RequireTile(SpriteRenderer tile, string field)
        {
            if (tile == null)
            {
                Debug.LogError($"[Feedback] BackgroundScroller: {field}가 비어 있습니다.", this);
                return false;
            }
            if (tile.transform.parent != transform)
            {
                Debug.LogError($"[Feedback] BackgroundScroller: {field}({tile.name})가 이 오브젝트의 직계 자식이 아닙니다. 타일 위치는 이 오브젝트 기준 로컬 좌표로 정합니다.", this);
                return false;
            }
            if (tile.sprite == null)
            {
                Debug.LogError($"[Feedback] BackgroundScroller: {field}({tile.name})에 스프라이트가 없습니다(T05 Starfield).", this);
                return false;
            }
            return true;
        }

        // 인스펙터 수치 검사. [Min]이 음수를 막지만 YAML 직접 수정·NaN은 그대로 들어와 매 프레임 예외가 나므로 여기서 한 번 알리고 꺼진다.
        private bool ValidateNumbers(out float coverScale)
        {
            coverScale = 0f;
            if (!(scrollSpeed >= 0f) || float.IsInfinity(scrollSpeed))
            {
                Debug.LogError($"[Feedback] BackgroundScroller: scrollSpeed({scrollSpeed})는 0 이상의 유한한 값이어야 합니다.", this);
                return false;
            }
            try
            {
                coverScale = ScrollMath.CoverScale(coverMargin);
            }
            catch (ArgumentOutOfRangeException e)
            {
                Debug.LogError($"[Feedback] BackgroundScroller: coverMargin이 잘못되었습니다. {e.Message}", this);
                return false;
            }
            return true;
        }
    }
}
