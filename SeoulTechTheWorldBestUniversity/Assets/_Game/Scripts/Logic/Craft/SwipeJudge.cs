using System;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 판정(T10). 제스처 시작점에서의 변위 (dx, dy)를 Direction으로 바꾼다. 순수 함수(상태 없음).
    /// 좌표는 y 위쪽 +(Up = +Y, MergeGrid와 같음), dx·dy·minDistance는 같은 단위로 넘긴다(SwipeInput은 화면 픽셀, Issue #55).
    /// 규칙:
    /// 1. 이동 길이 sqrt(dx² + dy²) &lt; minDistance → false(아직 스와이프 아님). 정확히 minDistance면 통과.
    /// 2. 큰 축 |값| ≥ dominanceRatio × 작은 축 |값|이면 큰 축 방향(+x Right, −x Left, +y Up, −y Down). 정확히 비율이면 통과.
    /// 3. 그 밖(대각선에 가까움)은 false. |dx| == |dy|(변위 0 포함)는 큰 축이 없으므로 비율과 관계없이 false.
    /// 4. 인자가 잘못되면(dx·dy가 NaN·무한대, 문턱값이 범위 밖·NaN·무한대) 판정하지 않고 ArgumentOutOfRangeException.
    ///    잘못된 좌표를 false(스와이프 아님)로 삼키면 입력이 조용히 사라져 원인을 찾을 수 없으므로 호출 쪽 버그로 드러낸다.
    /// 기본값 제안(SwipeInput 인스펙터): minDistanceCells = 0.4(셀 크기 비율, minDistance = 0.4 × CellWorldSize), dominanceRatio = 1.5.
    /// </summary>
    public static class SwipeJudge
    {
        /// <summary>판정에 성공하면 true와 방향, 실패하면 false와 default(Direction).</summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// dx·dy가 NaN·무한대, minDistance &lt; 0 또는 NaN·무한대, dominanceRatio &lt; 1 또는 NaN·무한대
        /// </exception>
        public static bool TryJudge(float dx, float dy, float minDistance, float dominanceRatio, out Direction dir)
        {
            dir = default;
            if (float.IsNaN(dx) || float.IsInfinity(dx))
                throw new ArgumentOutOfRangeException(nameof(dx), dx,
                    "유한한 값이어야 합니다. 변위를 만든 좌표(포인터 위치·화면→월드 변환)가 NaN·무한대인지 호출 쪽을 확인하세요.");
            if (float.IsNaN(dy) || float.IsInfinity(dy))
                throw new ArgumentOutOfRangeException(nameof(dy), dy,
                    "유한한 값이어야 합니다. 변위를 만든 좌표(포인터 위치·화면→월드 변환)가 NaN·무한대인지 호출 쪽을 확인하세요.");
            if (!(minDistance >= 0f) || float.IsInfinity(minDistance))
                throw new ArgumentOutOfRangeException(nameof(minDistance), minDistance,
                    "0 이상의 유한한 값이어야 합니다. 호출 쪽 최소 거리 설정(SwipeInput 인스펙터 값 × 칸 크기)을 확인하세요.");
            if (!(dominanceRatio >= 1f) || float.IsInfinity(dominanceRatio))
                throw new ArgumentOutOfRangeException(nameof(dominanceRatio), dominanceRatio,
                    "1 이상의 유한한 값이어야 합니다. 호출 쪽 방향 우세 비율 설정(SwipeInput 인스펙터)을 확인하세요.");

            // double로 제곱끼리 비교: float 값의 제곱·곱은 double에서 반올림 없이 표현돼 경계값(정확히 minDistance·비율)이 흔들리지 않는다.
            double ax = Math.Abs((double)dx);
            double ay = Math.Abs((double)dy);
            double min = minDistance;
            if (ax * ax + ay * ay < min * min) return false;

            if (ax == ay) return false;
            bool horizontal = ax > ay;
            double major = horizontal ? ax : ay;
            double minor = horizontal ? ay : ax;
            if (major < dominanceRatio * minor) return false;   // minor 0(순수 축 이동)이면 우변 0이라 통과

            dir = horizontal
                ? (dx > 0f ? Direction.Right : Direction.Left)
                : (dy > 0f ? Direction.Up : Direction.Down);
            return true;
        }
    }
}
