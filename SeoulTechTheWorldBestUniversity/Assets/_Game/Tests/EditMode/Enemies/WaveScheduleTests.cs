using System;
using System.Collections.Generic;
using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.Enemies
{
    public class WaveScheduleTests
    {
        private List<SpawnRequest> output;
        private WaveSchedule schedule;
        [SetUp] public void Setup() { output = new List<SpawnRequest>(); schedule = new WaveSchedule(WaveRulesTests.Rules(), new Random(123)); }
        [Test] public void Constructor_NullRules_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new WaveSchedule(null, new Random()));
        [Test] public void Constructor_NullRandom_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => new WaveSchedule(WaveRulesTests.Rules(), null));
        [Test] public void Constructor_NonPositiveWaveSeconds_ThrowsArgumentException()
        { var r = WaveRulesTests.Rules(); r.WaveSeconds = 0; Assert.Throws<ArgumentException>(() => new WaveSchedule(r, new Random())); }
        [Test] public void Tick_NegativeDt_ThrowsArgumentException() => Assert.Throws<ArgumentException>(() => schedule.Tick(-1, output));
        [Test] public void Tick_BeforeStart_ReturnsNoRequests() { schedule.Tick(60, output); Assert.IsEmpty(output); }
        [Test] public void Start_Called_WaveIsOneAndRaisesWaveStarted()
        { int count = 0; schedule.WaveStarted += (w, b) => { Assert.AreEqual(1, w); Assert.IsFalse(b); count++; }; schedule.Start(); Assert.AreEqual(1, schedule.Wave); Assert.AreEqual(1, count); schedule.Tick(0, output); Assert.AreEqual(1, output.Count); }
        [Test] public void Tick_ThirtySecondsElapsed_WaveIncrements() { schedule.Start(); schedule.Tick(30, output); Assert.AreEqual(2, schedule.Wave); Assert.AreEqual(0, schedule.WaveElapsed); }
        [Test] public void Tick_LargeDtSpansWaves_RaisesWaveStartedForEachInOrder()
        { var waves = new List<int>(); schedule.WaveStarted += (w, b) => waves.Add(w); schedule.Start(); schedule.Tick(95, output); CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, waves); Assert.AreEqual(5, schedule.WaveElapsed); }
        [Test] public void Tick_BossWave_EmitsExactlyOneBossRequest()
        { schedule.Start(); schedule.Tick(150, output); Assert.AreEqual(1, output.FindAll(r => r.IsBoss && r.Wave == 5).Count); Assert.AreEqual(1, output.Find(r => r.IsBoss).SpeedScale); }
        [Test] public void Tick_NonBossWave_EmitsNoBossRequest() { schedule.Start(); schedule.Tick(90, output); Assert.IsFalse(output.Exists(r => r.IsBoss)); }
        [Test] public void Tick_BossEveryZero_NeverBoss()
        { var r = WaveRulesTests.Rules(); r.BossEvery = 0; schedule = new WaveSchedule(r, new Random()); schedule.Start(); schedule.Tick(330, output); Assert.IsFalse(output.Exists(x => x.IsBoss)); }
        [Test] public void Tick_SameSeed_ProducesSameRequests()
        { var other = new WaveSchedule(WaveRulesTests.Rules(), new Random(123)); var expected = new List<SpawnRequest>(); schedule.Start(); other.Start(); schedule.Tick(160, output); other.Tick(160, expected); CollectionAssert.AreEqual(expected, output); }
        [Test] public void Tick_LaterWave_SpawnIntervalShorter()
        { schedule.Start(); schedule.Tick(120, output); Assert.Greater(output.FindAll(r => r.Wave == 4 && !r.IsBoss).Count, output.FindAll(r => r.Wave == 1).Count); }
        [Test] public void Tick_ManyWaves_IntervalNotBelowMin()
        { var r = WaveRulesTests.Rules(); for (int w = 1; w <= 1000; w++) Assert.GreaterOrEqual(r.SpawnIntervalAt(w), r.MinSpawnInterval); }
        [Test] public void Tick_ManyWaves_SpeedScaleCappedAtMax()
        { schedule.Start(); schedule.Tick(3000, output); foreach (var r in output) Assert.LessOrEqual(r.SpeedScale, 2.5f); }
        [Test] public void Tick_EntryFromWaveNotReached_NeverChosen()
        { var r = WaveRulesTests.Rules(); r.Normals = new[] { new SpawnEntry(1, 1), new SpawnEntry(10, 999) }; schedule = new WaveSchedule(r, new Random(3)); schedule.Start(); schedule.Tick(120, output); Assert.IsFalse(output.Exists(x => !x.IsBoss && x.TypeIndex == 1)); }
        [Test] public void Tick_AnyRequest_X01WithinMargin()
        { schedule.Start(); schedule.Tick(600, output); foreach (var r in output) Assert.That(r.X01, Is.InRange(.08f, .92f)); }
        [Test] public void Reset_AfterProgress_WaveBackToZero()
        { schedule.Start(); schedule.Tick(99, output); schedule.Reset(); Assert.AreEqual(0, schedule.Wave); Assert.AreEqual(0, schedule.WaveElapsed); Assert.IsFalse(schedule.IsRunning); }
        [Test] public void Tick_SplitAtBoundary_MatchesSingleTick()
        { var other = new WaveSchedule(WaveRulesTests.Rules(), new Random(123)); var split = new List<SpawnRequest>(); schedule.Start(); other.Start(); schedule.Tick(60, output); other.Tick(30, split); other.Tick(30, split); CollectionAssert.AreEqual(output, split); }
        [Test] public void Constructor_SnapshotsRules()
        { var r = WaveRulesTests.Rules(); schedule = new WaveSchedule(r, new Random()); r.Normals[0] = new SpawnEntry(99, 1); r.WaveSeconds = 1; schedule.Start(); schedule.Tick(2, output); Assert.AreEqual(1, schedule.Wave); Assert.AreEqual(2, output.Count); }
        [Test] public void Tick_BossTypesRotate()
        { schedule.Start(); schedule.Tick(450, output); CollectionAssert.AreEqual(new[] { 0, 1, 0 }, output.FindAll(r => r.IsBoss).ConvertAll(r => r.TypeIndex)); }
    }
}
