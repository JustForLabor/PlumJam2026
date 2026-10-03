using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    public sealed class SpawnScheduleTests
    {
        [Test] public void BeforeStart_NoSpawns() { var s=Make(); var o=new List<BasicSpawn>(); s.Tick(10,o); Assert.That(o,Is.Empty); }
        [Test] public void FirstTick_Immediate_ThenInterval()
        {
            var s=Make(); var o=new List<BasicSpawn>(); s.Start(); s.Tick(0,o); Assert.That(o.Count,Is.EqualTo(1));
            s.Tick(1,o); Assert.That(o.Count,Is.EqualTo(1)); s.Tick(1,o); Assert.That(o.Count,Is.EqualTo(2));
        }
        [Test] public void SameSeed_Reproducible_WithinMargin()
        {
            var a=Make(); var b=Make(); a.Start(); b.Start(); var x=new List<BasicSpawn>(); var y=new List<BasicSpawn>(); a.Tick(100,x); b.Tick(100,y);
            Assert.That(x.Count,Is.EqualTo(y.Count));
            for(int i=0;i<x.Count;i++) { Assert.That(x[i].X01,Is.EqualTo(y[i].X01)); Assert.That(x[i].TypeIndex,Is.EqualTo(y[i].TypeIndex)); Assert.That(x[i].X01,Is.InRange(0.08f,0.92f)); }
        }
        [Test] public void Reset_Stops() { var s=Make(); s.Start(); s.Reset(); var o=new List<BasicSpawn>(); s.Tick(10,o); Assert.That(o,Is.Empty); }
        [TestCase(-1f)] [TestCase(float.NaN)] public void BadDt_Throws(float dt) => Assert.Throws<ArgumentOutOfRangeException>(()=>Make().Tick(dt,new List<BasicSpawn>()));
        [Test] public void InvalidSettings_RejectBeforeSpawning()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SpawnSchedule(0,0.08f,3,new Random()));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SpawnSchedule(2,0.5f,3,new Random()));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SpawnSchedule(2,0.08f,0,new Random()));
            Assert.Throws<ArgumentNullException>(()=>new SpawnSchedule(2,0.08f,3,null));
            Assert.Throws<ArgumentNullException>(()=>Make().Tick(0,null));
        }
        private static SpawnSchedule Make() => new SpawnSchedule(2,0.08f,3,new Random(123));
    }
}
