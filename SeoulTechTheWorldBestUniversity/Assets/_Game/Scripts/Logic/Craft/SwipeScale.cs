using System;

namespace Game.Craft
{
    /// <summary>
    /// 스와이프 최소 거리 단위 변환(Issue #55). SwipeInput은 제스처를 화면 픽셀로 판정하므로
    /// 월드 기준 최소 거리(minDistanceCells × 칸 월드 크기)를 화면 픽셀로 바꾼다. 순수 함수(상태 없음).
    /// 화면 좌표로 판정하는 이유: 카메라 셰이크가 카메라를 평행이동하면 같은 화면 지점의 월드 좌표가 바뀌어,
    /// 시작점·현재점을 서로 다른 프레임의 카메라로 월드 변환하면 손가락이 가만히 있어도 이동한 것으로 판정된다.
    /// 화면 좌표의 차이는 카메라 평행이동과 무관하다.
    /// 인자가 잘못되면 ArgumentOutOfRangeException(최소 거리가 없으면 스와이프가 조용히 안 먹으므로 호출 쪽 설정 오류로 드러낸다).
    /// </summary>
    public static class SwipeScale
    {
        /// <summary>최소 거리(화면 픽셀) = minDistanceCells × cellWorldSize ÷ worldPerPixel.</summary>
        /// <param name="minDistanceCells">칸 크기 비율(SwipeInput 인스펙터, 0 = 최소 거리 없음)</param>
        /// <param name="cellWorldSize">칸 한 변의 월드 크기(ISwipeArea.CellWorldSize)</param>
        /// <param name="worldPerPixel">화면 1픽셀의 월드 길이(같은 프레임의 카메라로 잰 값)</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// minDistanceCells &lt; 0 또는 NaN·무한대, cellWorldSize·worldPerPixel이 0 이하·NaN·무한대, 결과가 무한대(float 범위 초과)
        /// </exception>
        public static float MinDistancePixels(float minDistanceCells, float cellWorldSize, float worldPerPixel)
        {
            if (!(minDistanceCells >= 0f) || float.IsInfinity(minDistanceCells))
                throw new ArgumentOutOfRangeException(nameof(minDistanceCells), minDistanceCells,
                    "0 이상의 유한한 값이어야 합니다. SwipeInput 인스펙터의 minDistanceCells를 확인하세요.");
            if (!(cellWorldSize > 0f) || float.IsInfinity(cellWorldSize))
                throw new ArgumentOutOfRangeException(nameof(cellWorldSize), cellWorldSize,
                    "0보다 큰 유한한 값이어야 합니다. ISwipeArea.CellWorldSize(CraftGridView)를 확인하세요.");
            if (!(worldPerPixel > 0f) || float.IsInfinity(worldPerPixel))
                throw new ArgumentOutOfRangeException(nameof(worldPerPixel), worldPerPixel,
                    "0보다 큰 유한한 값이어야 합니다. SwipeInput.worldCamera 설정(Orthographic Size·Viewport Rect)을 확인하세요.");

            // double로 계산해 중간 곱이 float 범위를 넘지 않게 한다. 결과가 float 범위를 넘으면(사실상 판정 불가) 예외로 드러낸다.
            double pixels = (double)minDistanceCells * cellWorldSize / worldPerPixel;
            if (pixels > float.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(worldPerPixel), worldPerPixel,
                    $"최소 거리가 화면 픽셀로 {pixels}이라 float 범위를 넘습니다. 칸 크기({cellWorldSize})에 비해 화면 1픽셀의 월드 길이가 너무 작습니다.");
            return (float)pixels;
        }
    }
}
