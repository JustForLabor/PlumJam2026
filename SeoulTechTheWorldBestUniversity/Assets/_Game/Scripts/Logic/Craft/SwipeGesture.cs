using System;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 제스처 1회의 상태(T04). 누른 지점에서 현재 지점까지의 변위를 SwipeJudge로 판정해 제스처 1회당 방향을 최대 1번 낸다.
    /// 좌표·문턱값 단위는 SwipeJudge와 같다(호출 쪽이 정함, y 위쪽 +. SwipeInput은 화면 픽셀, Issue #55). 입력 장치는 모른다(SwipeInput이 포인터를 읽어 넘긴다).
    /// 규칙:
    /// 1. Begin(x, y): 시작점을 기록하고 추적을 시작한다. 추적 중에 다시 부르면 이전 제스처를 버리고 새 시작점에서 다시 시작(판정 기록도 지움).
    /// 2. TryUpdate(x, y, …): 변위는 항상 시작점 기준(직전 위치 아님). SwipeJudge.TryJudge를 처음 통과한 호출만 true와 방향.
    ///    통과 전(최소 거리 미만·대각선)에는 false로 계속 기다리고, 한 번 통과한 제스처는 End·Cancel·Begin 전까지
    ///    어떻게 움직여도 false(방향을 바꿔도 다시 나가지 않음). 추적 중이 아니면 false.
    /// 3. End(): 손을 뗌. Cancel(): 진행 중 제스처 취소(잠금·비활성). 둘 다 추적을 끝내고 다음 Begin 전까지 TryUpdate는 false.
    ///    동작은 같고 호출하는 쪽의 의미만 다르다. 추적 중이 아닐 때 불러도 된다.
    /// 4. 인자가 잘못되면 추적·판정 여부와 관계없이 상태를 바꾸지 않고 ArgumentOutOfRangeException.
    ///    좌표(Begin·TryUpdate의 x, y)가 NaN·무한대, 문턱값이 SwipeJudge와 같은 조건(minDistance 0 이상 유한, dominanceRatio 1 이상 유한)을 벗어날 때.
    ///    잘못된 좌표를 판정 안 함(false)으로 넘기면 스와이프가 조용히 사라지므로 호출 쪽(SwipeInput의 포인터 위치) 버그로 드러낸다.
    /// </summary>
    public sealed class SwipeGesture
    {
        private float _startX;
        private float _startY;
        private bool _judged;

        /// <summary>Begin 뒤 End·Cancel 전까지 true(방향 판정이 끝난 뒤에도 손을 뗄 때까지 true).</summary>
        public bool IsTracking { get; private set; }

        /// <summary>새 제스처 시작. 추적 중이면 이전 제스처를 버린다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">x·y가 NaN·무한대(이전 제스처는 그대로 남는다)</exception>
        public void Begin(float x, float y)
        {
            RequireFiniteCoordinate(x, nameof(x));
            RequireFiniteCoordinate(y, nameof(y));

            _startX = x;
            _startY = y;
            _judged = false;
            IsTracking = true;
        }

        /// <summary>현재 지점으로 판정. 이 제스처에서 처음 방향이 정해진 호출만 true와 방향, 그 밖은 false와 default(Direction).</summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// x·y가 NaN·무한대, minDistance &lt; 0 또는 NaN·무한대, dominanceRatio &lt; 1 또는 NaN·무한대
        /// </exception>
        public bool TryUpdate(float x, float y, float minDistance, float dominanceRatio, out Direction dir)
        {
            dir = default;
            // SwipeJudge는 추적 중·판정 전에만 불리므로, 추적 전·판정 뒤에도 잘못된 입력이 드러나게 여기서 먼저 검사한다.
            RequireFiniteCoordinate(x, nameof(x));
            RequireFiniteCoordinate(y, nameof(y));
            if (!(minDistance >= 0f) || float.IsInfinity(minDistance))
                throw new ArgumentOutOfRangeException(nameof(minDistance), minDistance,
                    "0 이상의 유한한 값이어야 합니다. 호출 쪽 최소 거리 설정(SwipeInput 인스펙터 minDistanceCells × 칸 크기)을 확인하세요.");
            if (!(dominanceRatio >= 1f) || float.IsInfinity(dominanceRatio))
                throw new ArgumentOutOfRangeException(nameof(dominanceRatio), dominanceRatio,
                    "1 이상의 유한한 값이어야 합니다. 호출 쪽 방향 우세 비율 설정(SwipeInput 인스펙터 dominanceRatio)을 확인하세요.");

            if (!IsTracking || _judged) return false;
            if (!SwipeJudge.TryJudge(x - _startX, y - _startY, minDistance, dominanceRatio, out dir)) return false;

            _judged = true;
            return true;
        }

        /// <summary>손을 뗌. 다음 Begin 전까지 TryUpdate는 false.</summary>
        public void End() => Stop();

        /// <summary>진행 중 제스처 취소(잠금·비활성). 동작은 End와 같다.</summary>
        public void Cancel() => Stop();

        private void Stop()
        {
            IsTracking = false;
            _judged = false;
        }

        private static void RequireFiniteCoordinate(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(paramName, value,
                    "좌표는 유한한 값이어야 합니다. 호출 쪽의 포인터 위치·화면→월드 변환(SwipeInput.worldCamera 설정)을 확인하세요.");
        }
    }
}
