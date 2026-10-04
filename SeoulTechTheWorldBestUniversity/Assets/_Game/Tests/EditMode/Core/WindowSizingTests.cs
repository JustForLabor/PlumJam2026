using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class WindowSizingTests
    {
        private const float Ratio = 0.85f;

        [TestCase(2880, 1800, 717, 1530)]
        [TestCase(1920, 1080, 430, 918)]
        [TestCase(2560, 1440, 574, 1224)]
        public void TryFit_LandscapeMonitor_UsesHeightRatioAndKeepsAspect(int monitorW, int monitorH, int expectedW, int expectedH)
        {
            Assert.That(WindowSizing.TryFit(monitorW, monitorH, Ratio, 450, 960, out int w, out int h), Is.True);
            Assert.That(w, Is.EqualTo(expectedW));
            Assert.That(h, Is.EqualTo(expectedH));
        }

        [Test]
        public void TryFit_NarrowMonitor_FitsWidthInstead()
        {
            // 너비 400의 85% = 340, 높이 = 340 × 960/450 = 725.33
            Assert.That(WindowSizing.TryFit(400, 2000, Ratio, 450, 960, out int w, out int h), Is.True);
            Assert.That(w, Is.EqualTo(340));
            Assert.That(h, Is.EqualTo(725));
        }

        [TestCase(0, 1080)]
        [TestCase(1920, 0)]
        [TestCase(-1, 1080)]
        [TestCase(1920, -1)]
        public void TryFit_InvalidMonitor_ReturnsFalse(int monitorW, int monitorH)
        {
            Assert.That(WindowSizing.TryFit(monitorW, monitorH, Ratio, 450, 960, out int w, out int h), Is.False);
            Assert.That(w, Is.EqualTo(0));
            Assert.That(h, Is.EqualTo(0));
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(1.01f)]
        [TestCase(float.NaN)]
        public void TryFit_InvalidHeightRatio_Throws(float ratio)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WindowSizing.TryFit(1920, 1080, ratio, 450, 960, out _, out _));
        }

        [TestCase(0, 960)]
        [TestCase(450, 0)]
        [TestCase(-450, 960)]
        public void TryFit_InvalidAspect_Throws(int aspectW, int aspectH)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WindowSizing.TryFit(1920, 1080, Ratio, aspectW, aspectH, out _, out _));
        }

        [Test]
        public void TryFit_FullRatio_UsesWholeMonitorHeight()
        {
            Assert.That(WindowSizing.TryFit(1920, 1080, 1f, 450, 960, out int w, out int h), Is.True);
            Assert.That(h, Is.EqualTo(1080));
            Assert.That(w, Is.EqualTo(506));
        }
    }
}
