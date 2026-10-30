using System;
using System.Globalization;

namespace Game.UI
{
    /// <summary>
    /// HUD 하트 표시 방식(10/29 피드백). 최대 하트가 IconLimit(10) 이하면 아이콘을 한 줄에 Columns(5)개씩 최대 두 줄로 늘어놓고,
    /// 그보다 많으면 하트 1개 + "× 현재/최대" 글자로 보여 준다(TopBar 하트 자리가 약 300px이라 48px 하트는 한 줄에 5개까지 들어감).
    /// </summary>
    public static class HeartDisplayRules
    {
        /// <summary>아이콘으로 보여 줄 최대 하트 수. 이보다 많으면 숫자 표시.</summary>
        public const int IconLimit = 10;

        /// <summary>아이콘 한 줄의 개수(그리드 열 수).</summary>
        public const int Columns = 5;

        /// <exception cref="ArgumentOutOfRangeException">max &lt; 0</exception>
        public static bool UseCount(int max)
        {
            if (max < 0) throw new ArgumentOutOfRangeException(nameof(max), max, "최대 하트 수는 0 이상이어야 합니다.");
            return max > IconLimit;
        }

        /// <summary>숫자 표시 글자. 예: "× 18/25".</summary>
        /// <exception cref="ArgumentOutOfRangeException">max &lt; 0 또는 current가 0~max 밖</exception>
        public static string CountLabel(int current, int max)
        {
            if (max < 0) throw new ArgumentOutOfRangeException(nameof(max), max, "최대 하트 수는 0 이상이어야 합니다.");
            if (current < 0 || current > max)
                throw new ArgumentOutOfRangeException(nameof(current), current, $"현재 하트 수는 0~{max}이어야 합니다.");
            return "× " + current.ToString(CultureInfo.InvariantCulture) + "/" + max.ToString(CultureInfo.InvariantCulture);
        }
    }
}
