using System;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class SwipeScaleTests
    {
        [TestCase(0.4f, 2f, 0.01f, 80f)]     // 0.8유닛 ÷ 0.01유닛/px
        [TestCase(1f, 1.5f, 0.005f, 300f)]
        [TestCase(0.4f, 2f, 2f, 0.4f)]       // 1픽셀이 큰 화면
        public void MinDistancePixels_Valid_ReturnsWorldDistanceOverWorldPerPixel(float cells, float cell, float wpp, float expected)
        {
            Assert.That(SwipeScale.MinDistancePixels(cells, cell, wpp), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void MinDistancePixels_ZeroCells_ReturnsZero()
        {
            Assert.That(SwipeScale.MinDistancePixels(0f, 2f, 0.01f), Is.EqualTo(0f));
        }

        [Test]
        public void MinDistancePixels_SameWorldDistance_ScalesWithPixelDensity()
        {
            // 같은 월드 거리라도 해상도가 두 배면(1픽셀의 월드 길이가 절반) 픽셀 문턱은 두 배.
            float low = SwipeScale.MinDistancePixels(0.4f, 2f, 0.02f);
            float high = SwipeScale.MinDistancePixels(0.4f, 2f, 0.01f);

            Assert.That(high, Is.EqualTo(2f * low).Within(1e-4f));
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void MinDistancePixels_InvalidCells_ThrowsArgumentOutOfRange(float cells)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SwipeScale.MinDistancePixels(cells, 2f, 0.01f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void MinDistancePixels_InvalidCellSize_ThrowsArgumentOutOfRange(float cell)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SwipeScale.MinDistancePixels(0.4f, cell, 0.01f));
        }

        [TestCase(0f)]
        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void MinDistancePixels_InvalidWorldPerPixel_ThrowsArgumentOutOfRange(float wpp)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SwipeScale.MinDistancePixels(0.4f, 2f, wpp));
        }

        [Test]
        public void MinDistancePixels_ResultBeyondFloat_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SwipeScale.MinDistancePixels(1e20f, 1e20f, 1e-20f));
        }
    }
}
