using System;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 판정(T10). 제스처 시작점에서의 변위 (dx, dy)를 Direction으로 바꾼다. 순수 함수(상태 없음).
    /// 좌표는 y 위쪽 +(Up = +Y, MergeGrid와 같음), dx·dy·minDistance는 같은 단위(월드)로 넘긴다.
    /// 규칙:
    /// 1. 이동 길이 sqrt(dx² + dy²) &lt; minDistance → false(아직 스와이프 아님). 정확히 minDistance면 통과.
    /// 2. 큰 축 |값| ≥ dominanceRatio × 작은 축 |값|이면 큰 축 방향(+x Right, −x Left, +y Up, −y Down). 정확히 비율이면 통과.
    /// 3. 그 밖(대각선에 가까움)은 false. |dx| == |dy|(변위 0 포함)는 큰 축이 없으므로 비율과 관계없이 false.
    /// 4. dx·dy가 NaN이면 false. 문턱값이 잘못되면 ArgumentOutOfRangeException(변위 검사보다 먼저).
    /// 기본값 제안(SwipeInput 인스펙터): minDistanceCells = 0.4(셀 크기 비율, minDistance = 0.4 × CellWorldSize), dominanceRatio = 1.5.
    /// </summary>
    public static class SwipeJudge
    {
        /// <summary>판정에 성공하면 true와 방향, 실패하면 false와 default(Direction).</summary>
        /// <exception cref="ArgumentOutOfRangeException">minDistance &lt; 0 또는 NaN, dominanceRatio &lt; 1 또는 NaN</exception>
        public static bool TryJudge(float dx, float dy, float minDistance, float dominanceRatio, out Direction dir)
        {
            dir = default;
            if (!(minDistance >= 0f))
                throw new ArgumentOutOfRangeException(nameof(minDistance), minDistance, "0 이상이어야 합니다.");
            if (!(dominanceRatio >= 1f))
                throw new ArgumentOutOfRangeException(nameof(dominanceRatio), dominanceRatio, "1 이상이어야 합니다.");

            if (float.IsNaN(dx) || float.IsNaN(dy)) return false;

            // double로 제곱끼리 비교: float 값의 제곱·곱은 double에서 반올림 없이 표현돼 경계값(정확히 minDistance·비율)이 흔들리지 않는다.
            double ax = Math.Abs((double)dx);
            double ay = Math.Abs((double)dy);
            double min = minDistance;
            if (ax * ax + ay * ay < min * min) return false;

            if (ax == ay) return false;
            bool horizontal = ax > ay;
            double major = horizontal ? ax : ay;
            double minor = horizontal ? ay : ax;
            if (minor > 0d && major < dominanceRatio * minor) return false;   // minor 0이면 순수 축 이동(∞ × 0 = NaN 회피)

            dir = horizontal
                ? (dx > 0f ? Direction.Right : Direction.Left)
                : (dy > 0f ? Direction.Up : Direction.Down);
            return true;
        }
    }
}
