using System;
using System.Globalization;

namespace Game.UI
{
    public static class UiFormat
    {
        public static string Duration(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            double whole = Math.Floor(seconds);
            return Math.Floor(whole / 60d).ToString("0", CultureInfo.InvariantCulture)
                + ":" + (whole % 60d).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
