using System;
using Game.Combat;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public sealed class ImpactMathTests
    {
        [TestCase(1, 0.03f)]
        [TestCase(3, 0.06f)]
        [TestCase(15, 0.12f)]
        [TestCase(127, 0.21f)]
        public void HitTrauma_GrowsWithLogOfDamage(int damage, float expected)
        {
            Assert.That(ImpactMath.HitTrauma(damage, 0.03f, 0.4f), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void HitTrauma_HugeDamage_StopsAtMax()
        {
            Assert.That(ImpactMath.HitTrauma(int.MaxValue, 0.03f, 0.4f), Is.EqualTo(0.4f));
        }

        [Test]
        public void HitTrauma_ZeroPerDoubling_IsZero()
        {
            Assert.That(ImpactMath.HitTrauma(1000, 0f, 0.4f), Is.Zero);
        }

        [TestCase(0, 0.03f, 0.4f)]
        [TestCase(1, -0.1f, 0.4f)]
        [TestCase(1, float.NaN, 0.4f)]
        [TestCase(1, 0.03f, -1f)]
        public void HitTrauma_InvalidArguments_Throws(int damage, float perDoubling, float max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ImpactMath.HitTrauma(damage, perDoubling, max));
        }

        [TestCase(1, 1f)]
        [TestCase(2, 1.12f)]
        [TestCase(16, 1.48f)]
        [TestCase(128, 1.84f)]
        [TestCase(1024, 2.2f)]
        [TestCase(1048576, 2.2f)]
        public void VfxScale_For_GrowsWithLogOfDamageUpToMax(int damage, float expected)
        {
            Assert.That(VfxScale.For(damage, 0.12f, 2.2f), Is.EqualTo(expected).Within(1e-4f));
        }

        [TestCase(0, 0.12f, 2.2f)]
        [TestCase(1, -0.1f, 2.2f)]
        [TestCase(1, 0.12f, 0.5f)]
        [TestCase(1, 0.12f, float.PositiveInfinity)]
        public void VfxScale_For_InvalidArguments_Throws(int damage, float perDoubling, float max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VfxScale.For(damage, perDoubling, max));
        }
    }
}
