using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class TimeScaleRuleTests
    {
        [Test]
        public void For_PlayingFast_ReturnsFastScale() => Assert.That(TimeScaleRule.For(GameState.Playing, true, 2f), Is.EqualTo(2f));

        [Test]
        public void For_PlayingNormal_ReturnsOne() => Assert.That(TimeScaleRule.For(GameState.Playing, false, 2f), Is.EqualTo(1f));

        [Test]
        public void For_PausedFast_ReturnsZero() => Assert.That(TimeScaleRule.For(GameState.Paused, true, 2f), Is.EqualTo(0f));

        [TestCase(GameState.Menu)]
        [TestCase(GameState.GameOver)]
        [TestCase(GameState.Boot)]
        public void For_NotPlayingFast_ReturnsOne(GameState state) => Assert.That(TimeScaleRule.For(state, true, 2f), Is.EqualTo(1f));

        [TestCase(0.5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void For_InvalidFastScale_Throws(float scale) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeScaleRule.For(GameState.Playing, true, scale));
    }
}
