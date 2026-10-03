using System;
using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.Enemies
{
    public class PlayerHealthTests
    {
        [Test] public void Constructor_MaxZero_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new PlayerHealth(0));
        [Test] public void TryDamage_Alive_ReducesCurrentAndReturnsTrue() { var h = new PlayerHealth(5); Assert.IsTrue(h.TryDamage(2)); Assert.AreEqual(3, h.Current); }
        [Test] public void TryDamage_ExceedsCurrent_ClampsToZeroAndIsDead() { var h = new PlayerHealth(5); h.TryDamage(99); Assert.AreEqual(0, h.Current); Assert.IsTrue(h.IsDead); }
        [Test] public void TryDamage_AlreadyDead_ReturnsFalseAndNoEvent() { var h = new PlayerHealth(1); h.TryDamage(1); int count = 0; h.Changed += (c, m) => count++; Assert.IsFalse(h.TryDamage(1)); Assert.AreEqual(0, count); }
        [TestCase(0)] [TestCase(-1)] public void TryDamage_NonPositive_ThrowsArgumentException(int amount) => Assert.Throws<ArgumentException>(() => new PlayerHealth(5).TryDamage(amount));
        [Test] public void Heal_BelowMax_IncreasesCurrent() { var h = new PlayerHealth(5); h.TryDamage(3); Assert.AreEqual(2, h.Heal(2)); Assert.AreEqual(4, h.Current); }
        [Test] public void Heal_NearMax_ClampsToMax() { var h = new PlayerHealth(5); h.TryDamage(1); Assert.AreEqual(1, h.Heal(int.MaxValue)); Assert.AreEqual(5, h.Current); }
        [Test] public void Heal_WhenDead_ReturnsZero() { var h = new PlayerHealth(1); h.TryDamage(1); Assert.AreEqual(0, h.Heal(2)); }
        [Test] public void Changed_OnDamage_RaisedOnceWithNewValues() { var h = new PlayerHealth(5); int count = 0; h.Changed += (c, m) => { Assert.AreEqual(3, c); Assert.AreEqual(5, m); count++; }; h.TryDamage(2); Assert.AreEqual(1, count); }
        [Test] public void Died_ReachesZero_RaisedOnlyOnce() { var h = new PlayerHealth(1); int count = 0; h.Died += () => count++; h.TryDamage(1); h.TryDamage(1); Assert.AreEqual(1, count); }
        [Test] public void Reset_NewMax_RestoresFullAndRaisesChanged() { var h = new PlayerHealth(1); h.TryDamage(1); int count = 0; h.Changed += (c, m) => { Assert.AreEqual(8, c); Assert.AreEqual(8, m); count++; }; h.Reset(8); Assert.IsFalse(h.IsDead); Assert.AreEqual(1, count); }
    }
}
