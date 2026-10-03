using System;
using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.Enemies
{
    public class WaveRulesTests
    {
        internal static WaveRules Rules() => new WaveRules { Normals = new[] { new SpawnEntry(1, 1) }, BossTypeCount = 2 };
        [Test] public void Validate_NoEntryForWaveOne_ThrowsArgumentException()
        { var r = Rules(); r.Normals = new[] { new SpawnEntry(2, 1) }; Assert.Throws<ArgumentException>(r.Validate); }
        [Test] public void SpawnIntervalAt_Wave1_EqualsStart() { var r = Rules(); Assert.AreEqual(r.StartSpawnInterval, r.SpawnIntervalAt(1)); }
        [Test] public void SpeedScaleAt_Wave1_IsOne() => Assert.AreEqual(1, Rules().SpeedScaleAt(1));
        [TestCase(5)] [TestCase(10)] public void IsBossWave_Wave5And10_True(int wave) => Assert.IsTrue(Rules().IsBossWave(wave));
        [Test] public void Validate_NonFiniteValues_Throws()
        { var r = Rules(); r.SpeedScaleStep = float.NaN; Assert.Throws<ArgumentException>(r.Validate); }
        [Test] public void Validate_WeightOverflow_Throws()
        { var r = Rules(); r.Normals = new[] { new SpawnEntry(1, int.MaxValue), new SpawnEntry(1, 1) }; Assert.Throws<ArgumentException>(r.Validate); }
    }
}
