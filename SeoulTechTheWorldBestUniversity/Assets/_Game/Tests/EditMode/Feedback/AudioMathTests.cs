using System;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class AudioMathTests
    {
        [Test]
        public void LinearToDecibel_OneAndHalf_ReturnsZeroAndAboutMinusSix()
        {
            Assert.That(AudioMath.LinearToDecibel(1f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(AudioMath.LinearToDecibel(0.5f), Is.EqualTo(-6.0206f).Within(1e-3f));
        }

        [TestCase(0f)]
        [TestCase(0.0001f)]
        [TestCase(-1f)]
        public void LinearToDecibel_Zero_ReturnsFloor(float linear)
        {
            Assert.That(AudioMath.LinearToDecibel(linear), Is.EqualTo(AudioMath.MinDecibel));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void LinearToDecibel_NonFinite_ThrowsArgumentOutOfRange(float linear)
        {
            Assert.That(() => AudioMath.LinearToDecibel(linear), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
