using System;

namespace Game.UI
{
    /// <summary>메뉴 뒤로가기: 2초 안의 두 번째 입력만 종료하며, 화면 전환·오버레이에서 초기화한다.</summary>
    public sealed class DoubleBackExit
    {
        public const double WindowSeconds = 2;
        private bool armed;
        private double firstPress;

        public bool Press(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now) || now < 0)
                throw new ArgumentOutOfRangeException(nameof(now), now, "0 이상의 유한한 시간이어야 합니다. 메뉴 뒤로가기 입력의 시간을 확인하세요.");
            if (armed && now >= firstPress && now - firstPress <= WindowSeconds)
            { Reset(); return true; }
            firstPress = now; armed = true;
            return false;
        }
        public void Reset() { armed = false; }
    }
}
