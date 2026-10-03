using System;
using System.Collections.Generic;

namespace Game.Enemies
{
    public readonly struct BasicSpawn
    {
        public readonly int TypeIndex;
        public readonly float X01;
        public BasicSpawn(int typeIndex, float x01) { TypeIndex = typeIndex; X01 = x01; }
    }
    // T14 fixed-interval spawning. T19 replaces this with wave-aware rules.
    public sealed class SpawnSchedule
    {
        private readonly float interval, margin;
        private readonly int count;
        private readonly Random random;
        private double remaining;
        public bool IsRunning { get; private set; }
        public SpawnSchedule(float interval, float margin, int count, Random random)
        {
            FallRule.Finite(interval, nameof(interval)); FallRule.NonNegative(margin, nameof(margin));
            if (interval <= 0f) throw new ArgumentOutOfRangeException(nameof(interval));
            if (margin >= 0.5f) throw new ArgumentOutOfRangeException(nameof(margin));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (random == null) throw new ArgumentNullException(nameof(random));
            this.interval = interval; this.margin = margin; this.count = count; this.random = random;
        }
        public void Start() { IsRunning = true; remaining = 0d; }
        public void Reset() { IsRunning = false; remaining = 0d; }
        public void Tick(float dt, List<BasicSpawn> output)
        {
            FallRule.NonNegative(dt, nameof(dt)); if (output == null) throw new ArgumentNullException(nameof(output));
            if (!IsRunning) return;
            remaining -= dt;
            while (remaining <= 0d)
            {
                output.Add(new BasicSpawn(random.Next(count), margin + (float)random.NextDouble() * (1f - 2f * margin)));
                remaining += interval;
            }
        }
    }
}
