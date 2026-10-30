using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    // 10/29 보스 클리어: 보스 웨이브에서 보스를 잡으면 남은 예정 스폰을 버리고 바로 소탕(WaveCleared → 쉬는 시간 → 다음 웨이브).
    public class BossClearTests
    {
        private static WaveSchedule Make() => new WaveSchedule(WaveRulesTests.Rules(growth: 0.25f, step: 0), 0.08f, new[] { 1 }, new Random(11), 3f, 10f);

        [Test]
        public void BossDefeated_DuringBossWave_ClearsWaveAndStopsSpawns()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            Assert.That(s.IsBossWave, Is.True);
            s.Tick(5f, false, false, o);
            Assert.That(s.AllSpawned, Is.False);
            o.Clear();
            Assert.That(s.BossDefeated(o), Is.True);
            Assert.That(o.Count, Is.EqualTo(1));
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared));
            Assert.That(o[0].Wave, Is.EqualTo(10));
            Assert.That(s.IsIntermission, Is.True);

            o.Clear(); s.Tick(3f, false, false, o);
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.Spawn && e.Wave == 10), Is.Empty, "보스 웨이브의 남은 스폰은 나오지 않는다");
            var started = o.Find(e => e.Kind == WaveEventKind.WaveStarted);
            Assert.That(started.Wave, Is.EqualTo(11));
        }

        [Test]
        public void BossDefeated_NotBossWave_DoesNothing()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 9);
            o.Clear();
            Assert.That(s.BossDefeated(o), Is.False);
            Assert.That(o, Is.Empty);
            Assert.That(s.IsIntermission, Is.False);
        }

        [Test]
        public void BossDefeated_DuringIntermission_DoesNothing()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.BossDefeated(o);
            o.Clear();
            Assert.That(s.BossDefeated(o), Is.False);
            Assert.That(o, Is.Empty);
        }

        [Test]
        public void BossDefeated_NotRunning_DoesNothing()
        {
            var o = new List<WaveEvent>();
            Assert.That(Make().BossDefeated(o), Is.False);
            Assert.That(o, Is.Empty);
        }

        [Test]
        public void BossDefeated_AfterWaveSeconds_StillClearsBossWave()
        {
            // 10/30: 보스 웨이브는 시간 초과가 없어 30초가 지나도 보스를 잡으면 그 웨이브가 끝난다.
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.Tick(45f, false, false, o);
            Assert.That(s.Wave, Is.EqualTo(10));
            o.Clear();
            Assert.That(s.BossDefeated(o), Is.True);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared));
            Assert.That(o[0].Wave, Is.EqualTo(10));
        }

        [Test]
        public void BossDefeated_NullOutput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Make().BossDefeated(null));
        }
    }
}
