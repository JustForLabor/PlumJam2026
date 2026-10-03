using System.Collections.Generic;
using Game.Layout;
using NUnit.Framework;

namespace Game.Tests.LayoutTests
{
    /// <summary>Layout 문서의 TestCase 기기 목록.</summary>
    internal static class LayoutTestDevices
    {
        public const float Tolerance = 0.01f;

        public static ScreenInfo Screen(float width, float height, float topInset = 0f, float bottomInset = 0f)
        {
            return new ScreenInfo(width, height, new RectF(0f, bottomInset, width, height - topInset - bottomInset));
        }

        public static ScreenInfo Phone916 => Screen(1080, 1920);
        public static ScreenInfo PhoneNotch1080x2400 => Screen(1080, 2400, 128, 63);
        public static ScreenInfo Phone1440x3200 => Screen(1440, 3200);
        public static ScreenInfo Tablet1536x2048 => Screen(1536, 2048);
        public static ScreenInfo Phone21by9 => Screen(1080, 2520);
        public static ScreenInfo Extreme1080x3000 => Screen(1080, 3000);

        public static IEnumerable<TestCaseData> All()
        {
            yield return new TestCaseData(Phone916).SetName("{m}(1080x1920)");
            yield return new TestCaseData(PhoneNotch1080x2400).SetName("{m}(1080x2400 notch)");
            yield return new TestCaseData(Phone1440x3200).SetName("{m}(1440x3200)");
            yield return new TestCaseData(Tablet1536x2048).SetName("{m}(1536x2048 tablet)");
            yield return new TestCaseData(Phone21by9).SetName("{m}(1080x2520 21to9)");
            yield return new TestCaseData(Extreme1080x3000).SetName("{m}(1080x3000 extreme)");
        }
    }
}
