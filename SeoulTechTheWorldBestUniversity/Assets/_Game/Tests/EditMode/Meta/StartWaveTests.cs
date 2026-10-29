using System;
using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Meta.Tests
{
    public sealed class StartWaveTests
    {
        private static MetaRules Rules(int every = 10) => new MetaRules(new[] { new UpgradeRule(UpgradeId.BaseDamage, 2, new[] { 10, 20 }) }, every);

        // ── StartWaveRules ──

        [TestCase(11, 11)]
        [TestCase(21, 21)]
        [TestCase(1, 0)]
        [TestCase(10, 0)]
        [TestCase(12, 0)]
        public void CheckpointAt_EveryTen_UnlocksOnlyWaveAfterBoss(int started, int expected)
        {
            Assert.That(StartWaveRules.CheckpointAt(started, 10), Is.EqualTo(expected));
        }

        [TestCase(0, 10)]
        [TestCase(11, 0)]
        public void CheckpointAt_InvalidArguments_Throws(int started, int interval)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StartWaveRules.CheckpointAt(started, interval));
        }

        [Test]
        public void Options_Unlocked31_ReturnsOneElevenTwentyOneThirtyOne()
        {
            Assert.That(StartWaveRules.Options(31, 10), Is.EqualTo(new List<int> { 1, 11, 21, 31 }));
        }

        [Test]
        public void Options_NothingUnlocked_ReturnsOnlyOne()
        {
            Assert.That(StartWaveRules.Options(1, 10), Is.EqualTo(new List<int> { 1 }));
        }

        [TestCase(1, 1, 11)]
        [TestCase(11, 1, 21)]
        [TestCase(21, 1, 21)]
        [TestCase(11, -1, 1)]
        [TestCase(1, -1, 1)]
        public void Step_MovesOneOptionAndStopsAtEnds(int current, int delta, int expected)
        {
            Assert.That(StartWaveRules.Step(current, delta, 21, 10), Is.EqualTo(expected));
        }

        [Test]
        public void Step_CurrentNotAnOption_StartsFromLowerOption()
        {
            Assert.That(StartWaveRules.Step(15, 1, 31, 10), Is.EqualTo(21));
        }

        [TestCase(1, 21, true)]
        [TestCase(21, 21, true)]
        [TestCase(31, 21, false)]
        [TestCase(15, 21, false)]
        [TestCase(0, 21, false)]
        public void IsOption_ChecksUnlockedCheckpoints(int wave, int unlocked, bool expected)
        {
            Assert.That(StartWaveRules.IsOption(wave, unlocked, 10), Is.EqualTo(expected));
        }

        [TestCase(1, 1)]
        [TestCase(10, 1)]
        [TestCase(11, 3)]
        [TestCase(21, 5)]
        [TestCase(31, 7)]
        public void StartBlockLevel_TwoLevelsPerCheckpoint_GrowsPerCheckpoint(int startWave, int expected)
        {
            Assert.That(StartWaveRules.StartBlockLevel(startWave, 10, 2), Is.EqualTo(expected));
        }

        [Test]
        public void StartBlockLevel_ZeroLevelsPerCheckpoint_AlwaysOne()
        {
            Assert.That(StartWaveRules.StartBlockLevel(31, 10, 0), Is.EqualTo(1));
        }

        [TestCase(0, 10, 2)]
        [TestCase(11, 0, 2)]
        [TestCase(11, 10, -1)]
        public void StartBlockLevel_InvalidArguments_Throws(int startWave, int interval, int perCheckpoint)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StartWaveRules.StartBlockLevel(startWave, interval, perCheckpoint));
        }

        [TestCase(1, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(21, 2)]
        [TestCase(31, 3)]
        public void SpawnLevelBonus_OneLevelPerCheckpoint_GrowsPerCheckpoint(int startWave, int expected)
        {
            Assert.That(StartWaveRules.SpawnLevelBonus(startWave, 10, 1), Is.EqualTo(expected));
        }

        [Test]
        public void SpawnLevelBonus_ZeroLevelsPerCheckpoint_AlwaysZero()
        {
            Assert.That(StartWaveRules.SpawnLevelBonus(31, 10, 0), Is.Zero);
        }

        [TestCase(0, 10, 1)]
        [TestCase(11, 0, 1)]
        [TestCase(11, 10, -1)]
        public void SpawnLevelBonus_InvalidArguments_Throws(int startWave, int interval, int perCheckpoint)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StartWaveRules.SpawnLevelBonus(startWave, interval, perCheckpoint));
        }

        [Test]
        public void StartBlockLevel_HugeLevelsPerCheckpoint_StopsAtIntMax()
        {
            Assert.That(StartWaveRules.StartBlockLevel(int.MaxValue, 1, int.MaxValue), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void MetaRules_CheckpointEveryBelowOne_Throws()
        {
            Assert.Throws<ArgumentException>(() => Rules(0));
        }

        // ── MetaProgress ──

        [Test]
        public void OnWaveStarted_CheckpointWave_UnlocksAndMarksDirty()
        {
            var p = new MetaProgress(Rules());
            Assert.That(p.OnWaveStarted(11), Is.True);
            Assert.That(p.UnlockedStartWave, Is.EqualTo(11));
            Assert.That(p.SelectedStartWave, Is.EqualTo(1));
            Assert.That(p.IsDirty, Is.True);
        }

        [Test]
        public void OnWaveStarted_LowerOrNonCheckpointWave_KeepsUnlocked()
        {
            var p = new MetaProgress(Rules());
            p.OnWaveStarted(21);
            p.MarkSaved();
            Assert.That(p.OnWaveStarted(11), Is.False);
            Assert.That(p.OnWaveStarted(25), Is.False);
            Assert.That(p.UnlockedStartWave, Is.EqualTo(21));
            Assert.That(p.IsDirty, Is.False);
        }

        [Test]
        public void SelectStartWave_UnlockedCheckpoint_Selects()
        {
            var p = new MetaProgress(Rules());
            p.OnWaveStarted(21);
            p.SelectStartWave(11);
            Assert.That(p.SelectedStartWave, Is.EqualTo(11));
        }

        [TestCase(31)]
        [TestCase(15)]
        [TestCase(0)]
        public void SelectStartWave_NotUnlockedCheckpoint_Throws(int wave)
        {
            var p = new MetaProgress(Rules());
            p.OnWaveStarted(21);
            Assert.Throws<ArgumentOutOfRangeException>(() => p.SelectStartWave(wave));
            Assert.That(p.SelectedStartWave, Is.EqualTo(1));
        }

        [Test]
        public void ToSaveData_ThenConstruct_RestoresStartWaves()
        {
            var p = new MetaProgress(Rules());
            p.OnWaveStarted(31);
            p.SelectStartWave(21);
            var q = new MetaProgress(Rules(), p.ToSaveData());
            Assert.That(q.UnlockedStartWave, Is.EqualTo(31));
            Assert.That(q.SelectedStartWave, Is.EqualTo(21));
            Assert.That(q.IsDirty, Is.False);
        }

        [Test]
        public void ResetAll_ClearsStartWaves()
        {
            var p = new MetaProgress(Rules());
            p.OnWaveStarted(11);
            p.SelectStartWave(11);
            p.ResetAll();
            Assert.That(p.UnlockedStartWave, Is.EqualTo(1));
            Assert.That(p.SelectedStartWave, Is.EqualTo(1));
        }

        // ── SaveDataRules ──

        [Test]
        public void Sanitize_OldSaveWithoutStartWaves_BecomesOne()
        {
            var d = new SaveData { UnlockedStartWave = 0, SelectedStartWave = 0 };
            Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.EqualTo(2));
            Assert.That(d.UnlockedStartWave, Is.EqualTo(1));
            Assert.That(d.SelectedStartWave, Is.EqualTo(1));
        }

        [Test]
        public void Sanitize_SelectedAboveUnlockedOrOffGrid_ResetsSelected()
        {
            var d = new SaveData { UnlockedStartWave = 21, SelectedStartWave = 31 };
            SaveDataRules.Sanitize(d, Rules());
            Assert.That(d.SelectedStartWave, Is.EqualTo(1));
            d = new SaveData { UnlockedStartWave = 15, SelectedStartWave = 1 };
            SaveDataRules.Sanitize(d, Rules());
            Assert.That(d.UnlockedStartWave, Is.EqualTo(1));
        }

        [Test]
        public void Sanitize_ValidStartWaves_NoFixes()
        {
            var d = new SaveData { UnlockedStartWave = 21, SelectedStartWave = 11 };
            Assert.That(SaveDataRules.Sanitize(d, Rules()), Is.Zero);
        }
    }
}
