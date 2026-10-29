using Game.Core;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class KeyDirectionTests
    {
        [TestCase(true, false, false, false, Direction.Up)]
        [TestCase(false, true, false, false, Direction.Down)]
        [TestCase(false, false, true, false, Direction.Left)]
        [TestCase(false, false, false, true, Direction.Right)]
        public void TryResolve_OneKey_ReturnsThatDirection(bool up, bool down, bool left, bool right, Direction expected)
        {
            Assert.That(KeyDirection.TryResolve(up, down, left, right, out Direction direction), Is.True);
            Assert.That(direction, Is.EqualTo(expected));
        }

        [Test]
        public void TryResolve_NoKey_ReturnsFalse()
        {
            Assert.That(KeyDirection.TryResolve(false, false, false, false, out _), Is.False);
        }

        [TestCase(true, true, true, true, Direction.Up)]
        [TestCase(false, true, true, true, Direction.Down)]
        [TestCase(false, false, true, true, Direction.Left)]
        public void TryResolve_SeveralKeys_PicksUpDownLeftRightOrder(bool up, bool down, bool left, bool right, Direction expected)
        {
            Assert.That(KeyDirection.TryResolve(up, down, left, right, out Direction direction), Is.True);
            Assert.That(direction, Is.EqualTo(expected));
        }
    }
}
