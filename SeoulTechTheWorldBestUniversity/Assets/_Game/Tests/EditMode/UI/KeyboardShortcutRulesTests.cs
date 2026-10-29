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
    }
}
