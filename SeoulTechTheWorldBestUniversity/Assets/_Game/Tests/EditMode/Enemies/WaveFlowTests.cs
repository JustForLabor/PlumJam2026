using System;
using System.Collections.Generic;

using NUnit.Framework;

namespace Game.Enemies.Tests
{
    // 10/5 T44 웨이브 흐름: 소탕 조기 종료·쉬는 시간·빠른 진행. 기본값 = 적 10 고정, 30초, 쉬는 시간 3초, 빠른 진행 10초(3배), 10웨이브마다 보스.
    public class WaveFlowTests
    {
        // ⓐ 소탕하면 바로 WaveCleared, 정확히 IntermissionSeconds 뒤 다음 WaveStarted. 그 사이 남은 초가 정수를 지날 때 Countdown 2·1.
        [Test] public void Cleared_NextWaveStartsExactlyAfterIntermission()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(9f, false, true, o); // 빠른 진행: 10마리가 0·1·…·9초에 다 나옴
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.Spawn).Count, Is.EqualTo(10));
            Assert.That(s.AllSpawned, Is.True);
            o.Clear(); s.Tick(1f, true, true, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared)); Assert.That(o[0].Wave, Is.EqualTo(1)); Assert.That(o[0].IsBoss, Is.False);
            Assert.That(o[0].Seconds, Is.EqualTo(9d).Within(1e-9), "필드가 빈 Tick의 시작 시각에 소탕");
            Assert.That(s.IsIntermission, Is.True);
            Assert.That(o.Count, Is.EqualTo(2)); AssertCountdown(o[1], 2, 2, false, 10d);
            o.Clear(); s.Tick(1.5f, true, true, o);
            Assert.That(o.Count, Is.EqualTo(1)); AssertCountdown(o[0], 2, 1, false, 11d);
            o.Clear(); s.Tick(0.5f, true, true, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[0].Wave, Is.EqualTo(2));
            Assert.That(o[0].Seconds, Is.EqualTo(12d).Within(1e-9), "소탕 9초 + 쉬는 시간 3초");
            Assert.That(o[1].Kind, Is.EqualTo(WaveEventKind.Spawn), "다음 웨이브 첫 스폰");
            Assert.That(s.IsIntermission, Is.False); Assert.That(s.WaveClock, Is.EqualTo(0d));
        }

        // ⓑ 예정 스폰이 남았으면 필드가 비어도 소탕이 아니다.
        [Test] public void SpawnsRemaining_EmptyField_DoesNotClear()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            for (int i = 0; i < 53; i++) s.Tick(0.5f, true, false, o); // 26.5초: 9마리(0·3·…·24초)
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.WaveCleared), Is.Empty);
            Assert.That(s.AllSpawned, Is.False); Assert.That(s.Wave, Is.EqualTo(1));
            o.Clear(); s.Tick(0.5f, true, false, o); // 27초에 마지막 스폰 → 이번 Tick은 소탕 아님
            Assert.That(o.Count, Is.EqualTo(1)); Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.Spawn));
            o.Clear(); s.Tick(0.5f, true, false, o); // 다음 Tick에 필드가 비어 있으면 소탕
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared)); Assert.That(o[0].Seconds, Is.EqualTo(27d).Within(1e-9), "필드가 빈 Tick의 시작 시각");
        }

        // ⓒ 30초가 지나면 쉬는 시간 없이 바로 다음 웨이브(남은 적은 그대로).
        [Test] public void Timeout_NextWaveImmediately_NoIntermission()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(29.9f, false, false, o);
            o.Clear(); s.Tick(0.2f, false, false, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[0].Wave, Is.EqualTo(2));
            Assert.That(o[0].Seconds, Is.EqualTo(30d).Within(1e-6));
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.WaveCleared || e.Kind == WaveEventKind.Countdown), Is.Empty);
            Assert.That(s.IsIntermission, Is.False);
            Assert.That(s.WaveClock, Is.EqualTo(0.1d).Within(1e-5), "남은 0.1초는 새 웨이브로 이어짐");
        }

        [Test] public void Timeout_WithFastOn_StillThirtySeconds()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(29.5f, false, true, o);
            Assert.That(s.Wave, Is.EqualTo(1), "빠른 진행이어도 웨이브 제한 30초는 그대로");
            s.Tick(0.5f, false, true, o);
            Assert.That(s.Wave, Is.EqualTo(2));
        }

        // ⓓ 빠른 진행: 10초 안에 모두 스폰. 중간에 켜면 그 순간부터 3배, 끄면 그 순간부터 원래 간격.
        [Test] public void Fast_AllSpawnsWithinFastSpawnSeconds()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(10f, false, true, o);
            var spawns = o.FindAll(e => e.Kind == WaveEventKind.Spawn);
            Assert.That(spawns.Count, Is.EqualTo(10));
            for (int i = 0; i < 10; i++) Assert.That(spawns[i].Seconds, Is.EqualTo(i * 1d).Within(1e-9), "3초 간격 → 1초 간격");
            Assert.That(s.FastRate, Is.EqualTo(3d));
        }

        [Test] public void Fast_ToggledMidWave_ChangesOnlyRemainingSpawns()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(6f, false, false, o);                 // 0·3·6초 = 3마리
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.Spawn).Count, Is.EqualTo(3));
            o.Clear(); s.Tick(2.5f, false, true, o);     // 켬: 스폰 시계 6 → 13.5, 9·12 칸이 실제 7·8초
            var fast = o.FindAll(e => e.Kind == WaveEventKind.Spawn);
            Assert.That(fast.Count, Is.EqualTo(2));
            Assert.That(fast[0].Seconds, Is.EqualTo(7d).Within(1e-9)); Assert.That(fast[1].Seconds, Is.EqualTo(8d).Within(1e-9));
            o.Clear(); s.Tick(4.5f, false, false, o);    // 끔: 15 칸은 실제 8.5 + 1.5 = 10초, 18 칸은 13초
            var slow = o.FindAll(e => e.Kind == WaveEventKind.Spawn);
            Assert.That(slow.Count, Is.EqualTo(2));
            Assert.That(slow[0].Seconds, Is.EqualTo(10d).Within(1e-9)); Assert.That(slow[1].Seconds, Is.EqualTo(13d).Within(1e-9));
        }

        [Test] public void FastSpawnSecondsAboveWaveSeconds_NotSlower()
            => Assert.That(new WaveSchedule(Rules(), 0.08f, new[] { 1 }, new Random(1), 3f, 60f).FastRate, Is.EqualTo(1d));

        // ⓔ dt = 0이면 진행 중·쉬는 시간 모두 아무 일 없음.
        [Test] public void ZeroDt_DoesNothing_RunningAndIntermission()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            o.Clear();
            for (int i = 0; i < 100; i++) s.Tick(0f, true, true, o);
            Assert.That(o, Is.Empty); Assert.That(s.Elapsed, Is.EqualTo(0d));
            s.Tick(9f, false, true, o); s.Tick(0.1f, true, true, o); // 소탕 → 쉬는 시간
            Assert.That(s.IsIntermission, Is.True);
            o.Clear(); double at = s.Elapsed;
            for (int i = 0; i < 100; i++) s.Tick(0f, true, true, o);
            Assert.That(o, Is.Empty); Assert.That(s.Elapsed, Is.EqualTo(at));
        }

        // ⓕ 시작 웨이브 점프도 같은 흐름.
        [Test] public void StartWaveJump_ClearsToNextWave()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 5);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[0].Wave, Is.EqualTo(5));
            Assert.That(s.Elapsed, Is.EqualTo(120d));
            s.Tick(9f, false, true, o);
            o.Clear(); s.Tick(3.5f, true, false, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared)); Assert.That(o[0].Wave, Is.EqualTo(5));
            var started = o.Find(e => e.Kind == WaveEventKind.WaveStarted);
            Assert.That(started.Wave, Is.EqualTo(6)); Assert.That(started.Seconds, Is.EqualTo(132d).Within(1e-9));
        }

        // ⓖ 보스 웨이브: 소탕·카운트다운이 '다음이 보스'를 알리고, 보스 웨이브는 보스 먼저.
        [Test] public void BeforeBossWave_ClearedAndCountdownMarkBoss()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 9);
            s.Tick(9f, false, true, o);
            o.Clear(); s.Tick(3f, true, false, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared)); Assert.That(o[0].IsBoss, Is.True, "다음(10웨이브)이 보스");
            Assert.That(o[1].Kind, Is.EqualTo(WaveEventKind.Countdown)); Assert.That(o[1].IsBoss, Is.True); Assert.That(o[1].Wave, Is.EqualTo(10));
            Assert.That(o[2].Kind, Is.EqualTo(WaveEventKind.Countdown)); Assert.That(o[2].SecondsLeft, Is.EqualTo(1));
            Assert.That(o[3].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[3].Wave, Is.EqualTo(10)); Assert.That(o[3].IsBoss, Is.True);
            Assert.That(o[4].Kind, Is.EqualTo(WaveEventKind.Spawn)); Assert.That(o[4].IsBoss, Is.True, "보스가 웨이브 시작과 함께 먼저");
        }

        [Test] public void BossWave_FastSpawn_AllWithinTenSeconds()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.Tick(10f, false, true, o);
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.Spawn).Count, Is.EqualTo(11), "보스 1 + 일반 10");
        }

        // ⓗ 쉬는 시간 중 일시정지(dt 0)는 쉬는 시간을 멈추고, 쉬는 시간은 필드·빠른 진행과 무관하게 3초.
        [Test] public void Intermission_PausedThenResumed_StillThreeSeconds_IgnoresFieldAndFast()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(9f, false, true, o);
            o.Clear(); s.Tick(1f, true, true, o);   // 9초 소탕, 10초 Countdown 2
            for (int i = 0; i < 50; i++) s.Tick(0f, false, true, o);
            Assert.That(o.Count, Is.EqualTo(2));
            o.Clear(); s.Tick(1.5f, false, true, o); // 필드에 적이 생긴 것처럼 넘겨도 쉬는 시간은 이어짐
            Assert.That(o.Count, Is.EqualTo(1)); Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.Countdown));
            o.Clear(); s.Tick(0.5f, false, true, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[0].Seconds, Is.EqualTo(12d).Within(1e-9));
        }

        // 쉬는 시간이 끝나 새 웨이브가 같은 Tick에 스폰을 냈으면, 그 Tick의 '필드가 빔' 값으로 다시 소탕하지 않는다.
        [Test] public void SameTickSpawn_DoesNotClearAgain()
        {
            var s = new WaveSchedule(WaveRulesTests.Rules(baseCount: 1, step: 0, bossEvery: 0), 0.08f, new[] { 1 }, new Random(3), 3f, 10f);
            var o = new List<WaveEvent>(); s.Start(o);
            o.Clear(); s.Tick(5f, true, false, o); // 0초 소탕 → 3초 2웨이브 시작·스폰 → 남은 2초
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.WaveCleared).Count, Is.EqualTo(1));
            Assert.That(s.Wave, Is.EqualTo(2)); Assert.That(s.IsIntermission, Is.False);
            Assert.That(s.WaveClock, Is.EqualTo(2d).Within(1e-6));
        }

        [Test] public void NonIntegerIntermission_CountdownAtIntegerSecondsLeft()
        {
            var s = new WaveSchedule(Rules(), 0.08f, new[] { 1 }, new Random(3), 2.5f, 10f);
            var o = new List<WaveEvent>(); s.Start(o); s.Tick(9f, false, true, o);
            o.Clear(); s.Tick(5f, true, false, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared));
            AssertCountdown(o[1], 2, 2, false, 9.5d); AssertCountdown(o[2], 2, 1, false, 10.5d);
            Assert.That(o[3].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[3].Seconds, Is.EqualTo(11.5d).Within(1e-9));
        }

        [Test] public void ZeroIntermission_NextWaveSameTick_NoCountdown()
        {
            var s = new WaveSchedule(Rules(), 0.08f, new[] { 1 }, new Random(3), 0f, 10f);
            var o = new List<WaveEvent>(); s.Start(o); s.Tick(9f, false, true, o);
            o.Clear(); s.Tick(0.1f, true, false, o);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared));
            Assert.That(o[1].Kind, Is.EqualTo(WaveEventKind.WaveStarted)); Assert.That(o[1].Seconds, Is.EqualTo(9d).Within(1e-9));
        }

        [Test] public void OldTickOverload_NeverClears()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            for (int i = 0; i < 240; i++) s.Tick(0.5f, o);
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.WaveCleared), Is.Empty);
            Assert.That(s.Wave, Is.EqualTo(5), "120초 = 4웨이브 끝 → 5웨이브");
        }

        [TestCase(-1f, 10f)] [TestCase(float.NaN, 10f)] [TestCase(float.PositiveInfinity, 10f)]
        [TestCase(3f, 0f)] [TestCase(3f, -1f)] [TestCase(3f, float.NaN)] [TestCase(3f, float.PositiveInfinity)]
        public void InvalidIntermissionOrFast_Throws(float intermission, float fast)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(Rules(), 0.08f, new[] { 1 }, new Random(1), intermission, fast));

        [Test] public void Reset_ClearsIntermission()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o); s.Tick(9f, false, true, o); s.Tick(0.5f, true, false, o);
            Assert.That(s.IsIntermission, Is.True);
            s.Reset();
            Assert.That(s.IsIntermission, Is.False); Assert.That(s.IsRunning, Is.False); Assert.That(s.Wave, Is.EqualTo(0));
            o.Clear(); s.Tick(5f, true, true, o);
            Assert.That(o, Is.Empty);
        }

        private static WaveRules Rules() => WaveRulesTests.Rules(growth: 0.25f, step: 0);
        private static WaveSchedule Make() => new WaveSchedule(Rules(), 0.08f, new[] { 1 }, new Random(11), 3f, 10f);

        private static void AssertCountdown(WaveEvent e, int nextWave, int secondsLeft, bool boss, double seconds)
        {
            Assert.That(e.Kind, Is.EqualTo(WaveEventKind.Countdown), e.ToString());
            Assert.That(e.Wave, Is.EqualTo(nextWave), e.ToString());
            Assert.That(e.SecondsLeft, Is.EqualTo(secondsLeft), e.ToString());
            Assert.That(e.IsBoss, Is.EqualTo(boss), e.ToString());
            Assert.That(e.Seconds, Is.EqualTo(seconds).Within(1e-9), e.ToString());
        }
    }
}
