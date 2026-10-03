using System;
using System.Runtime.CompilerServices;
using Game.Common;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>
    /// 데미지 숫자 하나(풀 항목, T25). 같은 GameObject의 월드 TextMeshPro에 약식 표기(NumberFormat.Compact) 숫자를 띄워
    /// 수명 동안 위로 올리고(ease-out) 후반에 투명하게 한 뒤, 수명이 끝나면 Finished를 1회 발행한다. 소유자(DamagePopupPlayer)가 받아 풀에 돌려준다.
    /// 곡선은 Logic의 DamagePopupMath. 시작 위치는 풀의 Get이 정하고(Player가 오프셋·흩뜨림을 더함), 매 프레임 '시작 위치 + 상승'으로 월드 위치를 쓴다.
    /// scaled 시간(Time.deltaTime): 일시정지·히트스톱(timeScale 0) 때 같이 멈췄다가 이어서 움직인다.
    /// 크기 = 프리팹 localScale(Awake 때) × Show의 scale, 색 = Show의 color × 알파 곡선. 폰트·정렬(Sorting Layer Popup)은 프리팹 몫.
    /// TextMeshPro가 없으면 LogError 후 꺼진다. 초기화 실패로 꺼진 뒤 다시 켜지거나 Show가 불리면 InvalidOperationException.
    /// 풀 훅(OnPoolGet·OnPoolRelease)은 ComponentPool 규약상 예외를 던지지 않는다.
    /// </summary>
    public sealed class DamagePopup : MonoBehaviour, IPoolable
    {
        private TextMeshPro label;
        private Vector3 baseScale;
        private Vector3 startPosition;
        private Color textColor;
        private float lifetime;
        private float rise;
        private float elapsed;
        private bool initialized;  // Awake 연결 검사를 통과했는지
        private bool playing;      // Show했고 아직 Finished를 발행하지도, 풀에 반환되지도 않았는지

        /// <summary>
        /// 수명이 끝나면 1회 발행한다. 소유자가 구독 해제 후 풀에 반환한다(구독 관리는 소유자 몫).
        /// 풀 반환·꺼내기로 끊긴 표시는 발행하지 않는다.
        /// </summary>
        public event Action<DamagePopup> Finished;

        /// <summary>
        /// damage를 약식 표기로 띄우고 처음부터 움직인다. 위치는 풀의 Get이 이미 정했다.
        /// 끝난 팝업을 풀에 돌려줄 곳이 있어야 하므로 Finished 구독자가 있어야 한다. 인자가 잘못되면 아무것도 바꾸지 않고 예외.
        /// </summary>
        /// <param name="damage">표시할 수(0 이상)</param>
        /// <param name="color">글자 색(알파는 곡선이 곱해진다)</param>
        /// <param name="scale">프리팹 크기에 곱할 배율(0보다 큼)</param>
        /// <param name="lifetime">떠 있는 시간(초, 0보다 큼)</param>
        /// <param name="rise">수명 동안 올라갈 거리(월드 유닛, 0 이상)</param>
        /// <param name="prefix">숫자 앞에 붙일 글자(치명타 "CRIT " 등). null이면 숫자만</param>
        /// <exception cref="ArgumentOutOfRangeException">damage 음수, scale·lifetime이 0 이하·NaN·무한대, rise가 음수·NaN·무한대</exception>
        /// <exception cref="InvalidOperationException">
        /// 초기화 전·실패, 이미 표시 중(Finished 발행·풀 반환 전), 비활성 계층(Update가 돌지 않아 Finished가 오지 않음), Finished 구독자 없음
        /// </exception>
        public void Show(int damage, Color color, float scale, float lifetime, float rise, string prefix = null)
        {
            RequireInitialized();
            if (playing)
                throw new InvalidOperationException(
                    $"[Feedback] 이미 표시 중인 DamagePopup {name}의 Show가 불렸습니다. 한 번 꺼낸 팝업은 한 번만 표시하고, " +
                    "Finished를 받아 풀에 반환한 뒤 다시 꺼내 쓰세요. 소유자(DamagePopupPlayer)의 Show 코드를 확인하세요.");
            if (!gameObject.activeInHierarchy)
                throw new InvalidOperationException(
                    $"[Feedback] 비활성 계층의 DamagePopup {name}의 Show가 불렸습니다. 꺼진 팝업은 움직이지 않아 Finished가 오지 않고 풀로 돌아오지 않습니다. " +
                    "풀에서 꺼낸 팝업인지, 풀 부모(DamagePopupPlayer의 poolRoot·DamagePopupPlayer 오브젝트)가 꺼져 있지 않은지 확인하세요.");
            if (Finished == null)
                throw new InvalidOperationException(
                    $"[Feedback] Finished 구독자 없이 DamagePopup {name}의 Show가 불렸습니다. 끝난 팝업을 풀에 돌려줄 곳이 없어 활성으로 남습니다. " +
                    "Show 전에 Finished를 구독하세요.");

            // 인자 검사를 상태 변경보다 먼저 한다(실패하면 아무것도 바뀌지 않음).
            string text = prefix + NumberFormat.Compact(damage);
            RequirePositive(scale, nameof(scale));
            RequirePositive(lifetime, nameof(lifetime));
            if (!(rise >= 0f) || float.IsInfinity(rise))
                throw new ArgumentOutOfRangeException(nameof(rise), rise, "[Feedback] DamagePopup.Show: rise는 0 이상의 유한한 값이어야 합니다.");

            textColor = color;
            this.lifetime = lifetime;
            this.rise = rise;
            elapsed = 0f;
            startPosition = transform.position;
            label.text = text;
            transform.localScale = baseScale * scale;
            playing = true;
            Apply();
        }

        public void OnPoolGet() => StopAndReset();

        public void OnPoolRelease() => StopAndReset();

        private void Awake()
        {
            label = GetComponent<TextMeshPro>();
            if (label == null)
            {
                Debug.LogError($"[Feedback] DamagePopup: 같은 GameObject({name})에 TextMeshPro(월드 텍스트)가 없습니다.", this);
                enabled = false;
                return;
            }

            baseScale = transform.localScale;
            initialized = true;
        }

        private void OnEnable()
        {
            // Awake가 연결 실패로 끈 뒤에는 Unity가 OnEnable을 부르지 않는다. 그런데도 누가 다시 켰으면 조용히 넘기지 않는다.
            RequireInitialized();
        }

        private void Update()
        {
            if (!playing)
                return;

            elapsed += Time.deltaTime;
            if (!DamagePopupMath.IsFinished(elapsed, lifetime))
            {
                Apply();
                return;
            }

            playing = false;
            Action<DamagePopup> handler = Finished;
            // 표시 중에 소유자가 구독을 풀었으면 이 팝업은 풀로 돌아가지 못하고 활성으로 남는다. 조용히 넘기지 않는다.
            if (handler == null)
                throw new InvalidOperationException(
                    $"[Feedback] DamagePopup {name}의 수명이 끝났는데 Finished 구독자가 없습니다. 팝업이 풀로 돌아가지 못하고 활성으로 남습니다. " +
                    "소유자가 풀에 반환하기 전에 구독을 풀지 않았는지 확인하세요.");
            handler(this);
        }

        // 지금 elapsed의 위치·알파를 적용한다. 절대 위치를 쓰므로 부모가 움직여도 시작 위치에서 벗어나지 않는다.
        private void Apply()
        {
            float y = DamagePopupMath.RiseOffset(elapsed, lifetime, rise);
            transform.position = new Vector3(startPosition.x, startPosition.y + y, startPosition.z);
            label.color = new Color(textColor.r, textColor.g, textColor.b, textColor.a * DamagePopupMath.Alpha(elapsed, lifetime));
        }

        // 꺼내기·반환 공통: 표시를 끊고 크기를 프리팹 값으로 되돌린다. 끊긴 표시는 끝난 것이 아니므로 Finished를 내지 않는다.
        private void StopAndReset()
        {
            playing = false;
            elapsed = 0f;
            // 초기화에 실패했으면 Show가 막혀 표시된 적이 없으므로 되돌릴 것도 없다(원인은 Awake 오류·Show 예외가 알린다).
            if (!initialized)
                return;
            transform.localScale = baseScale;
        }

        /// <exception cref="ArgumentOutOfRangeException">0 이하·NaN·무한대</exception>
        private static void RequirePositive(float value, string paramName)
        {
            if (!(value > 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(paramName, value, $"[Feedback] DamagePopup.Show: {paramName}는 0보다 큰 유한한 값이어야 합니다.");
        }

        // 초기화 여부 판정은 여기 한 곳. 초기화 전(풀에서 꺼내 활성화되기 전·프리팹 에셋)이나
        // TextMeshPro 연결 실패로 꺼진 상태에서의 표시·다시 켜기는 예외로 막는다.
        private void RequireInitialized([CallerMemberName] string member = "")
        {
            if (initialized)
                return;
            throw new InvalidOperationException(
                $"[Feedback] DamagePopup {name}가 초기화되지 않았습니다({member}). 풀에서 꺼내 활성화되기 전에 불렀거나 " +
                "TextMeshPro 연결에 실패해 꺼진 상태입니다. Awake의 오류 로그를 확인하세요.");
        }
    }
}
