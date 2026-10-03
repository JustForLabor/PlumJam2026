using System;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class UiFormatTests
    {
        [Test] public void Duration_90Seconds_Returns1m30s() => Assert.That(UiFormat.Duration(90), Is.EqualTo("1:30"));
        [Test] public void Duration_Zero_Returns0m00s() => Assert.That(UiFormat.Duration(0), Is.EqualTo("0:00"));
        [Test] public void Duration_Fraction_Truncates() => Assert.That(UiFormat.Duration(119.99f), Is.EqualTo("1:59"));
        [Test] public void Duration_Over60Minutes_KeepsMinutes() => Assert.That(UiFormat.Duration(3661), Is.EqualTo("61:01"));
        [Test] public void Duration_Negative_ThrowsArgumentException()
        {
            foreach (var value in new[] { -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => UiFormat.Duration(value));
        }
    }
}
