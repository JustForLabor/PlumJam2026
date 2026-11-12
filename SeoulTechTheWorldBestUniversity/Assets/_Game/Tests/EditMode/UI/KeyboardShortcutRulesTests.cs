using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class KeyboardShortcutRulesTests
    {
        [Test]
        public void Resolve_PausePressedWhilePlaying_ReturnsPause()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, false, true), Is.EqualTo(KeyboardCommand.Pause));
        }

        [Test]
        public void Resolve_PausePressedWhilePaused_ReturnsResume()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Paused, false, true), Is.EqualTo(KeyboardCommand.Resume));
        }

        [Test]
        public void Resolve_FirePressedWhilePlaying_ReturnsFireNow()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, true, false), Is.EqualTo(KeyboardCommand.FireNow));
        }

        [Test]
        public void Resolve_BothPressedWhilePlaying_PauseWins()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, true, true), Is.EqualTo(KeyboardCommand.Pause));
        }

        [Test]
        public void Resolve_FirePressedWhilePaused_ReturnsNone()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Paused, true, false), Is.EqualTo(KeyboardCommand.None));
        }

        [TestCase(GameState.Boot)]
        [TestCase(GameState.Menu)]
        [TestCase(GameState.GameOver)]
        public void Resolve_AnyKeyOutsidePlayingOrPaused_ReturnsNone(GameState state)
        {
            Assert.That(KeyboardShortcutRules.Resolve(state, true, true), Is.EqualTo(KeyboardCommand.None));
            Assert.That(KeyboardShortcutRules.Resolve(state, true, false), Is.EqualTo(KeyboardCommand.None));
        }

        [Test]
        public void Resolve_NoKey_ReturnsNone()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, false, false), Is.EqualTo(KeyboardCommand.None));
        }

        [Test]
        public void Resolve_FastPressedWhilePlaying_ReturnsToggleFast()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, false, false, true), Is.EqualTo(KeyboardCommand.ToggleFast));
        }

        [TestCase(GameState.Boot)]
        [TestCase(GameState.Menu)]
        [TestCase(GameState.Paused)]
        [TestCase(GameState.GameOver)]
        public void Resolve_FastPressedOutsidePlaying_ReturnsNone(GameState state)
        {
            Assert.That(KeyboardShortcutRules.Resolve(state, false, false, true), Is.EqualTo(KeyboardCommand.None));
        }

        [Test]
        public void Resolve_FireAndFastPressedWhilePlaying_FireWins()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, true, false, true), Is.EqualTo(KeyboardCommand.FireNow));
        }

        [Test]
        public void Resolve_PauseAndFastPressedWhilePlaying_PauseWins()
        {
            Assert.That(KeyboardShortcutRules.Resolve(GameState.Playing, false, true, true), Is.EqualTo(KeyboardCommand.Pause));
        }

        [Test]
        public void Resolve_ThreeArgs_SameAsFastNotPressed()
        {
            foreach (GameState state in new[] { GameState.Boot, GameState.Menu, GameState.Playing, GameState.Paused, GameState.GameOver })
            foreach (bool fire in new[] { false, true })
            foreach (bool pause in new[] { false, true })
                Assert.That(KeyboardShortcutRules.Resolve(state, fire, pause), Is.EqualTo(KeyboardShortcutRules.Resolve(state, fire, pause, false)));
        }
    }
}
