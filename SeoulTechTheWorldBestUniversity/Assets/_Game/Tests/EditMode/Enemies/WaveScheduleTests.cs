using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    public sealed class WaveScheduleTests
    {
        [Test] public void BeforeStart_NothingHappens()
        {
            var s = Make(); var o = new List<WaveEvent>();
            s.Tick(100f, o);
            Assert.That(o, Is.Empty); Assert.That(s.Wave, Is.EqualTo(0)); Assert.That(s.IsRunning, Is.False);
        }

        [Test] public void Start_IsWave1_StartedThenFirstSpawn()
        {
            var s = Make(); var o = new List<WaveEvent>();
            s.Start(o);
            Assert.That(o.Count, Is.EqualTo(2));
            AssertStarted(o[0], 1, false, 0d);
            AssertNormal(o[1], 1, 4, 0d);
            Assert.That(s.Wave, Is.EqualTo(1)); Assert.That(s.IsBossWave, Is.False); Assert.That(s.Elapsed, Is.EqualTo(0d));
        }

        [Test] public void StartAtWave10_SkipsEarlierWaves_BossFirst()
        {
            var s = Make(); var o = new List<WaveEvent>();
            s.Start(o, 10);
            Assert.That(o.Count, Is.EqualTo(2), "10웨이브 시작 + 보스");
            AssertStarted(o[0], 10, true, 270d);
            Assert.That(o[1].Kind, Is.EqualTo(WaveEventKind.Spawn)); Assert.That(o[1].IsBoss, Is.True);
            Assert.That(s.Wave, Is.EqualTo(10)); Assert.That(s.IsBossWave, Is.True); Assert.That(s.Elapsed, Is.EqualTo(270d));
            o.Clear(); s.Tick(30f, o);
            Assert.That(o.FindAll(e => e.Kind == WaveEventKind.Spawn && !e.IsBoss && e.Wave == 10).Count, Is.EqualTo(15), "보스 웨이브도 일반 15(보스는 추가)");
            Assert.That(s.Wave, Is.EqualTo(10), "10/30: 보스 웨이브는 시간 초과 없음");
            s.BossDefeated(o); s.Tick(3f, o);
            Assert.That(s.Wave, Is.EqualTo(11));
        }

        [Test] public void StartAtWave500_CompoundHp_SaturatesWithoutOverflow()
        {
            // 복리 10%면 기본 HP 1도 약 233웨이브에서 int를 넘는다. 일반 적 HP와 보스 HP(30마리 합) 모두 int 상한에서 멈춘다.
            var s = Make(new[] { 1 }); var o = new List<WaveEvent>();
            s.Start(o, 500);
            Assert.That(o.Count, Is.EqualTo(2), "500웨이브 시작 + 보스");
            AssertStarted(o[0], 500, true, 499d * 30d);
            AssertBoss(o[1], 500, int.MaxValue, 499d * 30d);
            o.Clear(); s.Tick(29.6f, o); // 일반 60마리는 i × 30/61초(i = 1..60, 마지막 ≈ 29.51초)
            Assert.That(o.Count, Is.EqualTo(60), "일반 60(보스는 추가)");
            foreach (WaveEvent e in o) AssertNormal(e, 500, int.MaxValue, e.Seconds);
        }

        [Test] public void FixedCount10_BossWave_IsTenNormalsPlusOneBoss()
        {
            // 10/4 기본(WaveDefault): 적 수 10 고정(CountStep 0), HP ×1.25, 보스 웨이브 = 일반 10 + 보스 1(HP = 일반 HP × 5).
            var s = new WaveSchedule(WaveRulesTests.Rules(growth: 0.25f, step: 0), 0.08f, new[] { 1 }, new Random(7), 0f);
            var o = new List<WaveEvent>(); s.Start(o);
            for (int i = 0; i < 1200; i++) TickBeatingBossAtWaveEnd(s, 0.5f, o); // 600초 = 20웨이브 끝(보스는 30초에 처치)
            for (int wave = 1; wave <= 20; wave++)
            {
                var spawns = o.FindAll(e => e.Wave == wave && e.Kind == WaveEventKind.Spawn);
                Assert.That(spawns.FindAll(e => !e.IsBoss).Count, Is.EqualTo(10), "웨이브 " + wave);
                Assert.That(spawns.FindAll(e => e.IsBoss).Count, Is.EqualTo(wave % 10 == 0 ? 1 : 0), "웨이브 " + wave);
            }
            Assert.That(o.Find(e => e.Wave == 10 && e.IsBoss && e.Kind == WaveEventKind.Spawn).Hp, Is.EqualTo(35), "HP 7 × 5");
            Assert.That(o.Find(e => e.Wave == 20 && e.IsBoss && e.Kind == WaveEventKind.Spawn).Hp, Is.EqualTo(345), "HP 69 × 5");
        }

        [Test] public void StartAtWave1_SameAsStart()
        {
            var a = Make(); var b = Make(); var oa = new List<WaveEvent>(); var ob = new List<WaveEvent>();
            a.Start(oa); b.Start(ob, 1);
            a.Tick(45f, oa); b.Tick(45f, ob);
            Assert.That(ob, Is.EqualTo(oa));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void StartAtWave_BelowOne_ThrowsAndStaysStopped(int wave)
        {
            var s = Make(); var o = new List<WaveEvent>();
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Start(o, wave));
            Assert.That(s.IsRunning, Is.False); Assert.That(o, Is.Empty);
        }

        [Test] public void ZeroDt_NothingHappens()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o); o.Clear();
            for (int i = 0; i < 10; i++) s.Tick(0f, o);
            Assert.That(o, Is.Empty); Assert.That(s.Elapsed, Is.EqualTo(0d)); Assert.That(s.Wave, Is.EqualTo(1));
            s.Tick(2.5f, o); o.Clear(); s.Tick(0f, o);
            Assert.That(o, Is.Empty); Assert.That(s.Elapsed, Is.EqualTo(2.5d));
        }

        [Test] public void NormalWave_SpacedEvenlyFromWaveStart()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(2.5f, o); Assert.That(o.Count, Is.EqualTo(2), "3초 전에는 두 번째 스폰 없음");
            s.Tick(0.5f, o); Assert.That(o.Count, Is.EqualTo(3), "3초 정각에 두 번째 스폰");
            s.Tick(26.5f, o);
            Assert.That(o.Count, Is.EqualTo(11), "1웨이브 = 시작 1 + 적 10");
            for (int i = 0; i < 10; i++) AssertNormal(o[i + 1], 1, 4, 3d * i);
        }

        [Test] public void BoundaryTime_BelongsToNextWave()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(29.5f, o);
            Assert.That(s.Wave, Is.EqualTo(1)); Assert.That(o.FindIndex(e => e.Wave == 2), Is.EqualTo(-1));
            o.Clear(); s.Tick(0.5f, o);
            Assert.That(s.Wave, Is.EqualTo(2)); Assert.That(o.Count, Is.EqualTo(2));
            AssertStarted(o[0], 2, false, 30d);
            AssertNormal(o[1], 2, 4, 30d); // round(4 × 1.1) = 4
        }

        [Test] public void BossWave10_BossFirstThenFifteenNormals()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(270f, o);
            Assert.That(s.Wave, Is.EqualTo(10)); Assert.That(s.IsBossWave, Is.True);
            AssertStarted(o[o.Count - 2], 10, true, 270d);
            AssertBoss(o[o.Count - 1], 10, 63, 270d); // HP 9 × 배율 7(floor(15 × 0.5))
            o.Clear(); s.Tick(30f, o);
            Assert.That(o.Count, Is.EqualTo(15), "일반 15(보스 추가라 줄지 않음). 10/30: 30초가 지나도 11웨이브로 넘어가지 않음");
            for (int i = 1; i <= 15; i++) AssertNormal(o[i - 1], 10, 9, 270d + i * 30d / 16);
            Assert.That(s.Wave, Is.EqualTo(10)); Assert.That(s.IsBossWave, Is.True);
        }

        [Test] public void BossWave_PastWaveSeconds_StaysWithoutExtraSpawns()
        {
            // 10/30: 보스를 잡을 때까지 웨이브가 끝나지 않고, 예정된 일반 적 뒤로는 더 나오지 않는다.
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.Tick(30f, o); o.Clear();
            s.Tick(300f, o);
            Assert.That(o, Is.Empty);
            Assert.That(s.Wave, Is.EqualTo(10)); Assert.That(s.AllSpawned, Is.True);
            Assert.That(s.WaveClock, Is.EqualTo(330d).Within(1e-9));
        }

        [Test] public void BossWave_FieldEmptyAfterAllSpawned_DoesNotSweep()
        {
            // 10/30: 보스 웨이브는 소탕으로 끝나지 않는다(보스 처치만).
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.Tick(30f, true, false, o); o.Clear();
            s.Tick(5f, true, false, o);
            Assert.That(o, Is.Empty);
            Assert.That(s.IsIntermission, Is.False); Assert.That(s.Wave, Is.EqualTo(10));
        }

        [Test] public void BossWave_DefeatedAfterWaveSeconds_StillClears()
        {
            // 10/30: 시간 초과가 없으므로 30초가 지나도 보스를 잡으면 그 웨이브가 끝난다.
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 10);
            s.Tick(45f, false, false, o);
            Assert.That(s.Wave, Is.EqualTo(10));
            o.Clear();
            Assert.That(s.BossDefeated(o), Is.True);
            Assert.That(o[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared));
            Assert.That(o[0].Wave, Is.EqualTo(10));
        }

        [Test] public void NormalWave_StillTimesOutAndSweeps()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 9);
            s.Tick(30f, o);
            Assert.That(s.Wave, Is.EqualTo(10), "일반 웨이브는 30초면 다음 웨이브");
            var t = Make(); var p = new List<WaveEvent>(); t.Start(p, 9);
            t.Tick(29.9f, p); p.Clear(); t.Tick(0.01f, true, false, p);
            Assert.That(p[0].Kind, Is.EqualTo(WaveEventKind.WaveCleared), "일반 웨이브는 소탕도 그대로");
        }

        [Test] public void BossWave20_BossThenTwentyFiveNormals()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o, 20);
            AssertStarted(o[o.Count - 2], 20, true, 570d);
            AssertBoss(o[o.Count - 1], 20, 288, 570d); // HP 24 × 배율 12(floor(25 × 0.5))
            o.Clear(); s.Tick(29.5f, o);
            Assert.That(o.Count, Is.EqualTo(25));
            for (int i = 1; i <= 25; i++) AssertNormal(o[i - 1], 20, 24, 570d + i * 30d / 26);
        }

        [Test] public void EveryWave_OneStartAndExpectedSpawns_For60Waves()
        {
            // 보스는 웨이브 시계 30초에 처치하고 쉬는 시간 0이면 웨이브 경계가 시간 초과와 같아진다(10/30 보스 웨이브는 시간 초과 없음).
            var s = new WaveSchedule(WaveRulesTests.Rules(), 0.08f, new[] { 4 }, new Random(123), 0f); var o = new List<WaveEvent>(); s.Start(o);
            for (int i = 0; i < 3600; i++) TickBeatingBossAtWaveEnd(s, 0.5f, o); // 1800초 = 60웨이브 끝(61웨이브 시작 포함)
            var rules = s.Rules;
            for (int wave = 1; wave <= 60; wave++)
            {
                var items = o.FindAll(e => e.Wave == wave);
                Assert.That(items[0].Kind, Is.EqualTo(WaveEventKind.WaveStarted), "웨이브 " + wave);
                Assert.That(items[0].IsBoss, Is.EqualTo(rules.IsBossWave(wave)));
                Assert.That(items.FindAll(e => e.Kind == WaveEventKind.WaveStarted).Count, Is.EqualTo(1));
                Assert.That(items.FindAll(e => e.Kind == WaveEventKind.Spawn && !e.IsBoss).Count, Is.EqualTo(rules.NormalCountAt(wave)));
                Assert.That(items.FindAll(e => e.IsBoss && e.Kind == WaveEventKind.Spawn).Count, Is.EqualTo(rules.IsBossWave(wave) ? 1 : 0));
                foreach (var item in items) Assert.That(item.Seconds, Is.InRange(rules.WaveStartSeconds(wave), rules.WaveStartSeconds(wave + 1)));
            }
        }

        [Test] public void LargeDt_CatchesUpInOrder_SameAsSmallSteps()
        {
            var a = Make(); var b = Make(); var big = new List<WaveEvent>(); var small = new List<WaveEvent>();
            a.Start(big); b.Start(small);
            a.Tick(65f, big);
            for (int i = 0; i < 130; i++) b.Tick(0.5f, small);
            Assert.That(a.Wave, Is.EqualTo(3)); Assert.That(b.Wave, Is.EqualTo(3));
            // 시작 1 + 적 10 (W1) · 시작 1 + 적 10 (W2) · 시작 1 + 적 2 (W3: 60초, 63초)
            Assert.That(big.Count, Is.EqualTo(11 + 11 + 3));
            AssertStarted(big[11], 2, false, 30d); AssertStarted(big[22], 3, false, 60d);
            Assert.That(small.Count, Is.EqualTo(big.Count));
            for (int i = 0; i < big.Count; i++)
            {
                Assert.That(Same(big[i], small[i]), Is.True, $"{i}: {big[i]} / {small[i]}");
                if (i > 0) Assert.That(big[i].Seconds, Is.GreaterThanOrEqualTo(big[i - 1].Seconds));
            }
        }

        [Test] public void LargeDt_AcrossBossWave_KeepsOrder()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o);
            s.Tick(320f, o);
            int bossStart = o.FindIndex(e => e.Kind == WaveEventKind.WaveStarted && e.Wave == 10);
            Assert.That(o[bossStart].IsBoss, Is.True);
            Assert.That(o[bossStart + 1].IsBoss && o[bossStart + 1].Kind == WaveEventKind.Spawn, Is.True, "보스가 웨이브 시작 바로 다음");
            Assert.That(o.Count, Is.EqualTo(bossStart + 17), "보스 + 일반 15에서 멈춤(10/30: 보스 웨이브는 시간 초과 없음)");
            Assert.That(s.Wave, Is.EqualTo(10));
            s.BossDefeated(o); s.Tick(3f, o);
            Assert.That(o[bossStart + 17].Kind, Is.EqualTo(WaveEventKind.WaveCleared), "보스 처치 뒤 소탕");
            Assert.That(o.FindLast(e => e.Kind == WaveEventKind.WaveStarted).Wave, Is.EqualTo(11));
            for (int i = 1; i < o.Count; i++)
            {
                Assert.That(o[i].Seconds, Is.GreaterThanOrEqualTo(o[i - 1].Seconds));
                Assert.That(o[i].Wave, Is.GreaterThanOrEqualTo(o[i - 1].Wave));
            }
        }

        [Test] public void AfterAnyTick_WaveMatchesRules_AndNothingIsEarly()
        {
            // 시간 초과 경계 검사라 보스 없는 규칙으로 본다(10/30: 보스 웨이브는 시간으로 끝나지 않음).
            var s = new WaveSchedule(WaveRulesTests.Rules(bossEvery: 0), 0.08f, new[] { 4 }, new Random(123)); var o = new List<WaveEvent>(); s.Start(o);
            var dts = new Random(7);
            for (int i = 0; i < 3000; i++)
            {
                o.Clear();
                s.Tick((float)(dts.NextDouble() * (i % 50 == 0 ? 45d : 0.4d)), o);
                Assert.That(s.Wave, Is.EqualTo(s.Rules.WaveAt(s.Elapsed)), "Elapsed " + s.Elapsed);
                foreach (var item in o) Assert.That(item.Seconds, Is.LessThanOrEqualTo(s.Elapsed));
            }
        }

        [Test] public void SameSeed_Reproducible_WithinMargin_TypesAndHpMatch()
        {
            int[] hps = { 4, 6, 10 };
            var a = Make(hps, 123); var b = Make(hps, 123); var x = new List<WaveEvent>(); var y = new List<WaveEvent>();
            a.Start(x); b.Start(y); a.Tick(600f, x); b.Tick(600f, y);
            Assert.That(x.Count, Is.EqualTo(y.Count));
            var seen = new bool[hps.Length];
            for (int i = 0; i < x.Count; i++)
            {
                Assert.That(Same(x[i], y[i]), Is.True, $"{i}: {x[i]} / {y[i]}");
                var e = x[i]; if (e.Kind != WaveEventKind.Spawn) continue;
                Assert.That(e.X01, Is.InRange(0.08f, 0.92f));
                if (e.IsBoss)
                {
                    int k = a.Rules.BossHpMultiplier(e.Wave);
                    Assert.That(e.Hp, Is.InRange(k * a.Rules.HpAt(4, e.Wave), k * a.Rules.HpAt(10, e.Wave)), "보스 HP = 일반 적 k(보스 HP 배율)마리 HP 합");
                    continue;
                }
                seen[e.TypeIndex] = true;
                Assert.That(e.Hp, Is.EqualTo(a.Rules.HpAt(hps[e.TypeIndex], e.Wave)));
            }
            Assert.That(seen, Is.All.True, "모든 일반 적 종류가 나옴");
        }

        [Test] public void DifferentSeed_DifferentPositions()
        {
            var a = Make(seed: 1); var b = Make(seed: 2); var x = new List<WaveEvent>(); var y = new List<WaveEvent>();
            a.Start(x); b.Start(y); a.Tick(30f, x); b.Tick(30f, y);
            Assert.That(x.Count, Is.EqualTo(y.Count), "개수·시각은 seed와 관계없음");
            bool differs = false;
            for (int i = 0; i < x.Count; i++) { Assert.That(x[i].Seconds, Is.EqualTo(y[i].Seconds)); differs |= x[i].X01 != y[i].X01; }
            Assert.That(differs, Is.True);
        }

        [Test] public void BossEveryZero_NoBoss()
        {
            var s = new WaveSchedule(WaveRulesTests.Rules(bossEvery: 0), 0.08f, new[] { 4 }, new Random(5));
            var o = new List<WaveEvent>(); s.Start(o); s.Tick(900f, o);
            Assert.That(o.FindIndex(e => e.IsBoss), Is.EqualTo(-1));
            Assert.That(o.FindAll(e => e.Wave == 10 && e.Kind == WaveEventKind.Spawn).Count, Is.EqualTo(15));
        }

        [Test] public void BossEveryOne_Wave1IsBossWave()
        {
            var s = new WaveSchedule(WaveRulesTests.Rules(bossEvery: 1), 0f, new[] { 4 }, new Random(5));
            var o = new List<WaveEvent>(); s.Start(o);
            Assert.That(o.Count, Is.EqualTo(2));
            AssertStarted(o[0], 1, true, 0d);
            AssertBoss(o[1], 1, 20, 0d); // HP 4 × 배율 5
        }

        [Test] public void Reset_Stops_AndStartBeginsFromZero()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o); s.Tick(100f, o);
            s.Reset(); o.Clear(); s.Tick(10f, o);
            Assert.That(o, Is.Empty); Assert.That(s.Wave, Is.EqualTo(0)); Assert.That(s.IsBossWave, Is.False); Assert.That(s.Elapsed, Is.EqualTo(0d));
            s.Start(o);
            Assert.That(o.Count, Is.EqualTo(2)); AssertStarted(o[0], 1, false, 0d);
        }

        [Test] public void StartWhileRunning_RestartsFromZero()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o); s.Tick(280f, o);
            o.Clear(); s.Start(o);
            Assert.That(s.Wave, Is.EqualTo(1)); Assert.That(s.IsBossWave, Is.False); Assert.That(s.Elapsed, Is.EqualTo(0d));
            Assert.That(o.Count, Is.EqualTo(2)); AssertStarted(o[0], 1, false, 0d);
        }

        [Test] public void Tick_AppendsWithoutClearingOutput()
        {
            var s = Make(); var o = new List<WaveEvent>(); s.Start(o); s.Tick(3f, o);
            Assert.That(o.Count, Is.EqualTo(3));
        }

        [TestCase(-1f)] [TestCase(-0.0001f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(float.NegativeInfinity)]
        public void BadDt_Throws_EvenBeforeStart(float dt)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Make().Tick(dt, new List<WaveEvent>()));
            var s = Make(); s.Start(new List<WaveEvent>());
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Tick(dt, new List<WaveEvent>()));
            Assert.That(s.Elapsed, Is.EqualTo(0d));
        }

        [Test] public void InvalidArguments_Throw()
        {
            var rules = WaveRulesTests.Rules();
            Assert.Throws<ArgumentNullException>(() => new WaveSchedule(null, 0.08f, new[] { 4 }, new Random()));
            Assert.Throws<ArgumentNullException>(() => new WaveSchedule(rules, 0.08f, null, new Random()));
            Assert.Throws<ArgumentNullException>(() => new WaveSchedule(rules, 0.08f, new[] { 4 }, null));
            Assert.Throws<ArgumentException>(() => new WaveSchedule(rules, 0.08f, new int[0], new Random()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(rules, 0.08f, new[] { 4, 0 }, new Random()));
            foreach (float bad in new[] { -0.01f, 0.5f, float.NaN, float.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => new WaveSchedule(rules, bad, new[] { 4 }, new Random()), "margin " + bad);
            Assert.Throws<ArgumentNullException>(() => Make().Start(null));
            Assert.Throws<ArgumentNullException>(() => Make().Tick(0f, null));
        }

        [Test] public void NormalHps_AreCopied()
        {
            int[] hps = { 4 };
            var s = Make(hps, 3); hps[0] = 100;
            var o = new List<WaveEvent>(); s.Start(o);
            Assert.That(o[1].Hp, Is.EqualTo(4));
        }

        private static WaveSchedule Make(int[] hps = null, int seed = 123)
            => new WaveSchedule(WaveRulesTests.Rules(), 0.08f, hps ?? new[] { 4 }, new Random(seed));

        // 여러 웨이브를 지나는 테스트용: 보스 웨이브는 웨이브 시계가 WaveSeconds가 되는 순간 보스를 처치한다(10/30 보스 웨이브는 시간 초과 없음).
        private static void TickBeatingBossAtWaveEnd(WaveSchedule s, float dt, List<WaveEvent> o)
        {
            s.Tick(dt, o);
            if (s.IsBossWave && !s.IsIntermission && s.WaveClock >= s.Rules.WaveSeconds) s.BossDefeated(o);
        }

        private static bool Same(WaveEvent a, WaveEvent b) => a.Kind == b.Kind && a.Wave == b.Wave && a.IsBoss == b.IsBoss &&
            a.TypeIndex == b.TypeIndex && a.X01 == b.X01 && a.Hp == b.Hp && a.Seconds == b.Seconds;

        private static void AssertStarted(WaveEvent e, int wave, bool boss, double seconds)
        {
            Assert.That(e.Kind, Is.EqualTo(WaveEventKind.WaveStarted), e.ToString());
            Assert.That(e.Wave, Is.EqualTo(wave), e.ToString()); Assert.That(e.IsBoss, Is.EqualTo(boss), e.ToString());
            Assert.That(e.Seconds, Is.EqualTo(seconds).Within(1e-9), e.ToString());
        }

        private static void AssertNormal(WaveEvent e, int wave, int hp, double seconds)
        {
            Assert.That(e.Kind, Is.EqualTo(WaveEventKind.Spawn), e.ToString()); Assert.That(e.IsBoss, Is.False, e.ToString());
            Assert.That(e.Wave, Is.EqualTo(wave), e.ToString()); Assert.That(e.TypeIndex, Is.EqualTo(0), e.ToString());
            Assert.That(e.Hp, Is.EqualTo(hp), e.ToString()); Assert.That(e.Seconds, Is.EqualTo(seconds).Within(1e-9), e.ToString());
        }

        private static void AssertBoss(WaveEvent e, int wave, int hp, double seconds)
        {
            Assert.That(e.Kind, Is.EqualTo(WaveEventKind.Spawn), e.ToString()); Assert.That(e.IsBoss, Is.True, e.ToString());
            Assert.That(e.Wave, Is.EqualTo(wave), e.ToString()); Assert.That(e.TypeIndex, Is.EqualTo(-1), e.ToString());
            Assert.That(e.Hp, Is.EqualTo(hp), e.ToString()); Assert.That(e.Seconds, Is.EqualTo(seconds).Within(1e-9), e.ToString());
        }
    }
}
