using System;
using System.Collections.Generic;

namespace Game.Enemies
{
    public readonly struct SpawnRequest
    {
        public readonly int Wave, TypeIndex;
        public readonly bool IsBoss;
        public readonly float X01, SpeedScale, HpScale;
        public SpawnRequest(int wave, bool isBoss, int typeIndex, float x01, float speedScale, float hpScale)
        { Wave = wave; IsBoss = isBoss; TypeIndex = typeIndex; X01 = x01; SpeedScale = speedScale; HpScale = hpScale; }
    }

    public sealed class WaveSchedule
    {
        private readonly WaveRules rules;
        private readonly Random rng;
        private double elapsed, nextSpawn;
        private bool bossPending;
        public int Wave { get; private set; }
        public bool IsBossWave => Wave > 0 && rules.IsBossWave(Wave);
        public float WaveElapsed => (float)elapsed;
        public bool IsRunning { get; private set; }
        public event Action<int, bool> WaveStarted;
        public WaveSchedule(WaveRules rules, Random rng)
        {
            if (rules == null || rng == null) throw new ArgumentException("Rules and random source are required.");
            rules.Validate(); this.rules = rules.Copy(); this.rng = rng;
        }
        public void Start() { Reset(); IsRunning = true; BeginWave(); }
        public void Reset() { IsRunning = false; Wave = 0; elapsed = nextSpawn = 0; bossPending = false; }
        private void BeginWave()
        {
            Wave++; elapsed = nextSpawn = 0; bossPending = IsBossWave;
            WaveStarted?.Invoke(Wave, IsBossWave);
        }
        public void Tick(float dt, List<SpawnRequest> output)
        {
            if (!WaveRules.NonNegative(dt) || output == null) throw new ArgumentException("Finite nonnegative dt and output are required.");
            if (!IsRunning) return;
            double remaining = dt;
            while (IsRunning)
            {
                double slice = Math.Min(remaining, rules.WaveSeconds - elapsed);
                double end = elapsed + slice;
                if (bossPending)
                {
                    output.Add(new SpawnRequest(Wave, true, (Wave / rules.BossEvery - 1) % rules.BossTypeCount, X(), 1, 1));
                    bossPending = false;
                }
                // The wave endpoint belongs to the next wave, preventing duplicate boundary spawns.
                while (nextSpawn <= end && nextSpawn < rules.WaveSeconds)
                {
                    output.Add(new SpawnRequest(Wave, false, ChooseNormal(), X(), rules.SpeedScaleAt(Wave), rules.HpScaleAt(Wave)));
                    nextSpawn += rules.SpawnIntervalAt(Wave);
                }
                elapsed = end; remaining -= slice;
                if (elapsed >= rules.WaveSeconds) BeginWave();
                else break;
                // Continue even when remaining is zero to emit the new wave's immediate requests.
            }
        }
        private float X() => rules.XMargin01 + (float)rng.NextDouble() * (1 - 2 * rules.XMargin01);
        private int ChooseNormal()
        {
            int total = 0;
            foreach (var entry in rules.Normals) if (entry.FromWave <= Wave) total += entry.Weight;
            int roll = rng.Next(total);
            for (int i = 0; i < rules.Normals.Length; i++)
                if (rules.Normals[i].FromWave <= Wave && (roll -= rules.Normals[i].Weight) < 0) return i;
            throw new InvalidOperationException("No eligible spawn.");
        }
    }
}
