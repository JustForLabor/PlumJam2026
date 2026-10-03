using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class LaunchQueueTests
    {
        [TestCase(-0.1f, 0)]
        [TestCase(float.NaN, 0)]
        [TestCase(0.1f, -1)]
        public void Ctor_InvalidArguments_ThrowsArgumentOutOfRange(float launchInterval, int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LaunchQueue(launchInterval, capacity));
        }

        [Test]
        public void Tick_NoTarget_ReturnsFalseAndKeepsQueue()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(4, out _);

            Assert.That(queue.Tick(1f, false, out int power), Is.False);
            Assert.That(power, Is.EqualTo(0));
            Assert.That(queue.Count, Is.EqualTo(1));
        }

        [Test]
        public void Tick_EmptyQueue_ReturnsFalse()
        {
            var queue = new LaunchQueue(0.5f);

            Assert.That(queue.Tick(1f, true, out _), Is.False);
        }

        [Test]
        public void Tick_TargetAppears_ReleasesFirstImmediately()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(4, out _);
            queue.Tick(1f, false, out _);

            Assert.That(queue.Tick(0f, true, out int power), Is.True);
            Assert.That(power, Is.EqualTo(4));
            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tick_MultiplePowers_ReleasesInFifoOrderWithInterval()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(8, out _);
            queue.TryEnqueue(2, out _);

            Assert.That(queue.Tick(0f, true, out int first), Is.True);
            Assert.That(queue.Tick(0.25f, true, out _), Is.False);
            Assert.That(queue.Tick(0.25f, true, out int second), Is.True);
            Assert.That(queue.Tick(0.5f, true, out int third), Is.True);

            Assert.That(new[] { first, second, third }, Is.EqualTo(new[] { 1, 8, 2 }));
        }

        [Test]
        public void Tick_LargeDt_ReleasesOnlyOnePerCall()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(2, out _);

            Assert.That(queue.Tick(10f, true, out _), Is.True);
            Assert.That(queue.Count, Is.EqualTo(1));
        }

        [Test]
        public void Tick_IdleForLongTime_DoesNotBankLaunches()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(2, out _);
            queue.Tick(30f, false, out _);

            Assert.That(queue.Tick(0f, true, out _), Is.True);
            Assert.That(queue.Tick(0f, true, out _), Is.False);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void Tick_NegativeOrNaNDt_ThrowsArgumentOutOfRange(float dt)
        {
            var queue = new LaunchQueue(0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Tick(dt, true, out _));
        }

        [Test]
        public void TryEnqueue_CapacityZero_NeverRefuses()
        {
            var queue = new LaunchQueue(0.5f, 0);

            for (int i = 1; i <= 100; i++)
            {
                Assert.That(queue.TryEnqueue(i, out int discarded), Is.True);
                Assert.That(discarded, Is.EqualTo(0));
            }
            Assert.That(queue.Count, Is.EqualTo(100));
            Assert.That(queue.IsFull, Is.False);
        }

        [TestCase(3)]
        [TestCase(5)]
        public void TryEnqueue_AtCapacityWeakerOrEqual_DiscardsNewAndReturnsFalse(int power)
        {
            var queue = new LaunchQueue(0.5f, 1);
            queue.TryEnqueue(5, out _);

            Assert.That(queue.TryEnqueue(power, out int discarded), Is.False);
            Assert.That(discarded, Is.EqualTo(power));
            queue.Tick(0f, true, out int released);
            Assert.That(released, Is.EqualTo(5));
        }

        [Test]
        public void TryEnqueue_AtCapacityStronger_ReplacesWaitingAndReturnsTrue()
        {
            var queue = new LaunchQueue(0.5f, 1);
            queue.TryEnqueue(5, out _);

            Assert.That(queue.TryEnqueue(8, out int discarded), Is.True);
            Assert.That(discarded, Is.EqualTo(5));
            Assert.That(queue.Count, Is.EqualTo(1));
            queue.Tick(0f, true, out int released);
            Assert.That(released, Is.EqualTo(8));
        }

        [Test]
        public void TryEnqueue_AtCapacityTwo_ReplacesOnlyWeakest()
        {
            var queue = new LaunchQueue(0f, 2);
            queue.TryEnqueue(4, out _);
            queue.TryEnqueue(2, out _);

            Assert.That(queue.TryEnqueue(3, out int discarded), Is.True);
            Assert.That(discarded, Is.EqualTo(2));
            queue.Tick(0f, true, out int first);
            queue.Tick(0f, true, out int second);
            Assert.That(new[] { first, second }, Is.EqualTo(new[] { 4, 3 }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void TryEnqueue_NonPositivePower_ThrowsArgumentOutOfRange(int power)
        {
            var queue = new LaunchQueue(0.5f, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.TryEnqueue(power, out _));
        }

        [Test]
        public void Capacity_LoweredBelowCount_KeepsWaitingMissiles()
        {
            var queue = new LaunchQueue(0.5f, 0);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(2, out _);

            queue.Capacity = 1;

            Assert.That(queue.Count, Is.EqualTo(2));
            Assert.That(queue.IsFull, Is.True);
        }

        [Test]
        public void Capacity_Negative_ThrowsArgumentOutOfRange()
        {
            var queue = new LaunchQueue(0.5f, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Capacity = -1);
        }

        [Test]
        public void PowerAt_AfterEnqueue_ReturnsInFifoOrder()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(8, out _);
            queue.TryEnqueue(2, out _);

            Assert.That(new[] { queue.PowerAt(0), queue.PowerAt(1), queue.PowerAt(2) }, Is.EqualTo(new[] { 1, 8, 2 }));
        }

        [Test]
        public void PowerAt_AfterReplacingWeakest_ReflectsNewOrder()
        {
            var queue = new LaunchQueue(0f, 2);
            queue.TryEnqueue(4, out _);
            queue.TryEnqueue(2, out _);
            queue.TryEnqueue(3, out _);

            Assert.That(new[] { queue.PowerAt(0), queue.PowerAt(1) }, Is.EqualTo(new[] { 4, 3 }));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void PowerAt_OutOfRange_ThrowsArgumentOutOfRange(int index)
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(4, out _);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.PowerAt(index));
        }

        [Test]
        public void Clear_WithItems_EmptiesQueueAndCooldown()
        {
            var queue = new LaunchQueue(0.5f);
            queue.TryEnqueue(1, out _);
            queue.TryEnqueue(2, out _);
            queue.Tick(0f, true, out _);

            queue.Clear();
            queue.TryEnqueue(3, out _);

            Assert.That(queue.Tick(0f, true, out int power), Is.True);
            Assert.That(power, Is.EqualTo(3));
        }
    }
}
