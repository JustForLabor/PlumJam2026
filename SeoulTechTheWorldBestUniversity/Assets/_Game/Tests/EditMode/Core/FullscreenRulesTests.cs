using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class FullscreenRulesTests
    {
        private const float Ratio = 0.85f;

        [Test]
        public void TryToggle_Windowed_GoesFullScreenAtMonitorSize()
        {
            Assert.That(FullscreenRules.TryToggle(false, 1920, 1080, Ratio, 450, 960, out bool next, out int w, out int h), Is.True);
            Assert.That(next, Is.True);
            Assert.That((w, h), Is.EqualTo((1920, 1080)));
        }

        [Test]
        public void TryToggle_FullScreen_GoesWindowedAtFitSize()
        {
            Assert.That(FullscreenRules.TryToggle(true, 1920, 1080, Ratio, 450, 960, out bool next, out int w, out int h), Is.True);
            Assert.That(next, Is.False);
            Assert.That((w, h), Is.EqualTo((430, 918)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TryToggle_InvalidMonitor_ReturnsFalse(bool fullScreen)
        {
            Assert.That(FullscreenRules.TryToggle(fullScreen, 0, 1080, Ratio, 450, 960, out _, out _, out _), Is.False);
        }

        [Test]
        public void TryToggle_InvalidAspect_ThrowsEvenGoingFullScreen()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FullscreenRules.TryToggle(false, 1920, 1080, Ratio, 0, 960, out _, out _, out _));
        }

        [Test]
        public void TryCorrect_FullScreenAtWindowSize_UsesMonitorSize()
        {
            // Alt+Enter: 창 해상도(430×918) 그대로 전체화면이 된 경우.
            Assert.That(FullscreenRules.TryCorrect(true, 430, 918, 1920, 1080, Ratio, 450, 960, out int w, out int h), Is.True);
            Assert.That((w, h), Is.EqualTo((1920, 1080)));
        }

        [Test]
        public void TryCorrect_WindowedAtMonitorSize_UsesFitSize()
        {
            Assert.That(FullscreenRules.TryCorrect(false, 1920, 1080, 1920, 1080, Ratio, 450, 960, out int w, out int h), Is.True);
            Assert.That((w, h), Is.EqualTo((430, 918)));
        }

        [TestCase(true, 1920, 1080)]
        [TestCase(false, 430, 918)]
        [TestCase(false, 600, 900)]
        public void TryCorrect_AlreadyRight_ReturnsFalse(bool fullScreen, int currentW, int currentH)
        {
            Assert.That(FullscreenRules.TryCorrect(fullScreen, currentW, currentH, 1920, 1080, Ratio, 450, 960, out _, out _), Is.False);
        }

        [Test]
        public void TryCorrect_InvalidMonitor_ReturnsFalse()
        {
            Assert.That(FullscreenRules.TryCorrect(true, 430, 918, 0, 0, Ratio, 450, 960, out int w, out int h), Is.False);
            Assert.That((w, h), Is.EqualTo((0, 0)));
        }
    }
}
