using System;

namespace Game.Layout
{
    /// <summary>
    /// 레터박스 배경 타일 한 장의 무늬(10/29 피드백 7: 그림 없이 코드로 생성). 가운데에 그리드 빈칸 같은 둥근 사각형 하나를 그린다.
    /// 픽셀마다 0(바탕) ~ 1(테두리) 세기를 돌려주고, 색은 호출자(LetterboxBackground)가 섞는다. 좌하단 원점.
    /// </summary>
    public static class LetterboxPattern
    {
        /// <summary>사각형 안쪽 세기(바탕 0, 테두리 1 사이).</summary>
        public const float FillStrength = 0.35f;

        /// <summary>타일 가장자리에서 사각형까지의 여백(타일 크기 비율).</summary>
        public const float Inset = 0.16f;

        /// <summary>테두리 두께(타일 크기 비율).</summary>
        public const float Border = 0.06f;

        /// <summary>모서리 반지름(타일 크기 비율).</summary>
        public const float Corner = 0.12f;

        /// <summary>size×size 타일의 (x, y) 픽셀 세기. 0 = 바탕, FillStrength = 사각형 안, 1 = 테두리.</summary>
        /// <exception cref="ArgumentOutOfRangeException">size &lt; 8, x·y가 0 ~ size-1 밖</exception>
        public static float Strength(int x, int y, int size)
        {
            if (size < 8) throw new ArgumentOutOfRangeException(nameof(size), size, "타일 크기는 8 이상이어야 합니다.");
            if (x < 0 || x >= size) throw new ArgumentOutOfRangeException(nameof(x), x, "타일 안 좌표여야 합니다.");
            if (y < 0 || y >= size) throw new ArgumentOutOfRangeException(nameof(y), y, "타일 안 좌표여야 합니다.");

            // 픽셀 중심을 타일 중심 기준 정규화 좌표(-0.5 ~ 0.5)로 바꾼다.
            double px = (x + 0.5) / size - 0.5;
            double py = (y + 0.5) / size - 0.5;
            double half = 0.5 - Inset;
            double distance = RoundedBoxDistance(px, py, half, Corner);
            if (distance > 0) return 0f;
            return distance > -Border ? 1f : FillStrength;
        }

        /// <summary>중심 원점, 반너비 half, 모서리 반지름 r인 둥근 사각형까지의 부호 거리(안쪽 음수).</summary>
        private static double RoundedBoxDistance(double x, double y, double half, double r)
        {
            double qx = Math.Abs(x) - (half - r);
            double qy = Math.Abs(y) - (half - r);
            double outside = Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0));
            double inside = Math.Min(Math.Max(qx, qy), 0);
            return outside + inside - r;
        }
    }
}
