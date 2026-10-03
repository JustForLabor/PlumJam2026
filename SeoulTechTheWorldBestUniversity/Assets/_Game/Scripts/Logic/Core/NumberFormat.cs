using System;
using System.Globalization;

namespace Game.Core
{
    /// <summary>
    /// 화면 숫자 약식 표기. 블록 숫자(Craft)·HUD(UI)·적 HP(Enemies)·데미지 팝업(Feedback)이 같은 규칙을 쓴다(10/3 결정).
    /// 9999 이하는 그대로, 10000 이상은 K·M·B 단위로 소수 첫째 자리까지 쓴다(반올림 없이 버림, .0은 생략).
    /// 예: 9999 → "9999", 12345 → "12.3K", 19999 → "19.9K", 1500000 → "1.5M", 2000000 → "2M".
    /// </summary>
    public static class NumberFormat
    {
        /// <exception cref="ArgumentOutOfRangeException">value가 음수</exception>
        public static string Compact(int value)
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상이어야 합니다.");
            if (value < 10_000) return value.ToString(CultureInfo.InvariantCulture);
            if (value < 1_000_000) return WithUnit(value, 1_000, "K");
            if (value < 1_000_000_000) return WithUnit(value, 1_000_000, "M");
            return WithUnit(value, 1_000_000_000, "B");
        }

        private static string WithUnit(int value, int unit, string suffix)
        {
            int whole = value / unit;
            int tenth = value % unit / (unit / 10);
            string head = whole.ToString(CultureInfo.InvariantCulture);
            return tenth == 0
                ? head + suffix
                : head + "." + tenth.ToString(CultureInfo.InvariantCulture) + suffix;
        }
    }
}
