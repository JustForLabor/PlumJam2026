using System;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class FireGaugeTests
    {
        [Test]public void TryBegin_NonPositiveInterval_ReturnsFalseAndKeepsState()
        {var g=Make();Assert.That(g.TryBegin(0),Is.False);Assert.That(g.TryBegin(-1),Is.False);Assert.That(g.Remaining,Is.EqualTo(3));}
        [Test]public void TryBegin_NaN_ReturnsFalse(){var g=Make();Assert.That(g.TryBegin(float.NaN),Is.False);Assert.That(g.Remaining,Is.EqualTo(3));}
        [Test]public void TryBegin_Valid_RemainingEqualsInterval(){var g=Make();Assert.That(g.Remaining,Is.EqualTo(g.Interval));}
        [Test]public void TryBegin_WhileRunning_RestartsFromFull(){var g=Make();g.Tick(2);g.TryBegin(5);Assert.That(g.Remaining,Is.EqualTo(5));}
        [Test]public void Tick_PartialDt_ReducesRemaining(){var g=Make();g.Tick(1);Assert.That(g.Remaining,Is.EqualTo(2));}
        [Test]public void Tick_PastInterval_StopsAtZero(){var g=Make();g.Tick(10);Assert.That(g.Remaining,Is.Zero);Assert.That(g.IsRunning,Is.False);}
        [Test]public void Tick_ZeroDt_NoChange(){var g=Make();g.Tick(0);Assert.That(g.Remaining,Is.EqualTo(3));}
        [Test]public void Tick_NegativeDt_ThrowsArgumentException()=>Assert.Throws<ArgumentOutOfRangeException>(()=>Make().Tick(-1));
        [Test]public void Tick_BeforeBegin_RemainingZero(){var g=new FireGauge();g.Tick(1);Assert.That(g.Remaining,Is.Zero);}
        [Test]public void Remaining01_Halfway_IsHalf(){var g=Make();g.Tick(1.5f);Assert.That(g.Remaining01,Is.EqualTo(0.5f));}
        [Test]public void Stop_WhileRunning_RemainingZeroAndNotRunning(){var g=Make();g.Stop();Assert.That(g.Remaining01,Is.Zero);Assert.That(g.IsRunning,Is.False);}
        private static FireGauge Make(){var g=new FireGauge();g.TryBegin(3);return g;}
    }
}
