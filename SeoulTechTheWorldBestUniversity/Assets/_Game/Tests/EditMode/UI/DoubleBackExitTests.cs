using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class DoubleBackExitTests
    {
        [Test]
        public void FirstPressAtZeroDoesNotQuitAndSecondWithinWindowDoes()
        { var exit = new DoubleBackExit(); Assert.That(exit.Press(0), Is.False); Assert.That(exit.Press(1), Is.True); }
        [Test]
        public void ExpiredWindowNeedsTwoFreshPresses()
        { var exit = new DoubleBackExit(); exit.Press(0); Assert.That(exit.Press(2.01), Is.False); Assert.That(exit.Press(3), Is.True); }
        [Test]
        public void ExactDeadlineIsIncluded()
        { var exit = new DoubleBackExit(); exit.Press(10); Assert.That(exit.Press(12), Is.True); }
        [Test]
        public void OverlayOrStateResetDiscardsPreviousPress()
        { var exit = new DoubleBackExit(); exit.Press(10); exit.Reset(); Assert.That(exit.Press(10.1), Is.False); }
        [Test]
        public void QuitConsumesTheArmedPress()
        { var exit = new DoubleBackExit(); exit.Press(1); exit.Press(2); Assert.That(exit.Press(2.1), Is.False); }
        [Test]
        public void ClockReversalDoesNotQuit()
        { var exit = new DoubleBackExit(); exit.Press(5); Assert.That(exit.Press(4), Is.False); }
    }
}
