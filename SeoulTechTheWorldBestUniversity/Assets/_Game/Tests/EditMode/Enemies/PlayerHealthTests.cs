using System;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    public sealed class PlayerHealthTests
    {
        [Test] public void Constructor_MaxZero_ThrowsArgumentException() => Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHealth(0));
        [Test] public void TryDamage_Alive_ReducesCurrentAndReturnsTrue() { var h = new PlayerHealth(5); Assert.That(h.TryDamage(2), Is.True); Assert.That(h.Current, Is.EqualTo(3)); }
        [Test] public void TryDamage_ExceedsCurrent_ClampsToZeroAndIsDead() { var h = new PlayerHealth(5); h.TryDamage(int.MaxValue); Assert.That(h.Current, Is.Zero); Assert.That(h.IsDead, Is.True); }
        [Test] public void TryDamage_AlreadyDead_ReturnsFalseAndNoEvent() { var h = new PlayerHealth(1); h.TryDamage(1); int events = 0; h.Changed += (_, __) => events++; h.Died += () => events++; Assert.That(h.TryDamage(1), Is.False); Assert.That(events, Is.Zero); }
        [Test] public void TryDamage_NonPositive_ThrowsArgumentException() { var h = new PlayerHealth(1); Assert.Throws<ArgumentOutOfRangeException>(() => h.TryDamage(0)); Assert.Throws<ArgumentOutOfRangeException>(() => h.TryDamage(-1)); h.TryDamage(1); Assert.Throws<ArgumentOutOfRangeException>(() => h.TryDamage(0)); }
        [Test] public void Heal_BelowMax_IncreasesCurrent() { var h = new PlayerHealth(5); h.TryDamage(3); Assert.That(h.Heal(1), Is.EqualTo(1)); Assert.That(h.Current, Is.EqualTo(3)); }
        [Test] public void Heal_NearMax_ClampsToMax() { var h = new PlayerHealth(int.MaxValue); h.TryDamage(1); Assert.That(h.Heal(int.MaxValue), Is.EqualTo(1)); Assert.That(h.Current, Is.EqualTo(int.MaxValue)); }
        [Test] public void Heal_WhenDead_ReturnsZero() { var h = new PlayerHealth(1); h.TryDamage(1); Assert.That(h.Heal(100), Is.Zero); Assert.That(h.IsDead, Is.True); }
        [Test] public void Changed_OnDamage_RaisedOnceWithNewValues() { var h = new PlayerHealth(5); int count = 0; h.Changed += (current, max) => { count++; Assert.That(current, Is.EqualTo(3)); Assert.That(max, Is.EqualTo(5)); }; h.TryDamage(2); Assert.That(count, Is.EqualTo(1)); }
        [Test] public void Died_ReachesZero_RaisedOnlyOnce() { var h = new PlayerHealth(5); int count = 0; h.Died += () => count++; h.TryDamage(5); h.TryDamage(1); Assert.That(count, Is.EqualTo(1)); }
        [Test] public void Reset_NewMax_RestoresFullAndRaisesChanged() { var h = new PlayerHealth(5); h.TryDamage(5); int count = 0; h.Changed += (current, max) => { count++; Assert.That(current, Is.EqualTo(7)); Assert.That(max, Is.EqualTo(7)); }; h.Reset(7); Assert.That(h.IsDead, Is.False); Assert.That(count, Is.EqualTo(1)); }
        [Test] public void Heal_Full_DoesNotRaiseChanged() { var h = new PlayerHealth(5); int count = 0; h.Changed += (_, __) => count++; Assert.That(h.Heal(1), Is.Zero); Assert.That(count, Is.Zero); }
        [Test] public void Heal_NonPositive_Throws() { var h = new PlayerHealth(5); Assert.Throws<ArgumentOutOfRangeException>(() => h.Heal(0)); Assert.Throws<ArgumentOutOfRangeException>(() => h.Heal(-1)); }
        [Test] public void Reset_Invalid_KeepsPreviousHealth() { var h = new PlayerHealth(5); h.TryDamage(2); Assert.Throws<ArgumentOutOfRangeException>(() => h.Reset(0)); Assert.That(h.Current, Is.EqualTo(3)); Assert.That(h.Max, Is.EqualTo(5)); }
        [Test] public void Death_ChangedIsRaisedBeforeDied()
        {
            var h = new PlayerHealth(1); string order = "";
            h.Changed += (current, max) => { Assert.That(current, Is.Zero); order += "changed,"; };
            h.Died += () => order += "died";
            h.TryDamage(1); Assert.That(order, Is.EqualTo("changed,died"));
        }
        [Test] public void Reset_AllowsAnotherSingleDeath() { var h = new PlayerHealth(1); int count = 0; h.Died += () => count++; h.TryDamage(1); h.Reset(2); h.TryDamage(2); h.TryDamage(1); Assert.That(count, Is.EqualTo(2)); }
    }
}
