using System;
using System.Collections.Generic;

namespace Game.Combat
{
    /// <summary>
    /// 포대 위 대기 미사일(위력) FIFO와 출격 간격. 상한 기본값은 CombatConfig.maxWaiting(1)이고 상점 강화로 늘릴 수 있다.
    /// 새로 쏜 미사일은 가득 차면 대기 미사일과 비교해 위력이 큰 쪽만 남는다(10/3 결정).
    /// 목표를 잃고 돌아온 미사일은 가득 차 있으면 넣지 않고 소멸한다(10/3 결정). 이 판단은 호출하는 쪽이 IsFull로 한다.
    /// </summary>
    public sealed class LaunchQueue
    {
        private readonly List<int> powers = new List<int>();
        private float launchInterval;
        private int capacity;
        private float cooldown;

        /// <exception cref="ArgumentOutOfRangeException">launchInterval 또는 capacity가 0 미만, 또는 launchInterval이 NaN</exception>
        public LaunchQueue(float launchInterval, int capacity = 0)
        {
            LaunchInterval = launchInterval;
            Capacity = capacity;
        }

        /// <summary>출격 간격(초).</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 미만 또는 NaN</exception>
        public float LaunchInterval
        {
            get => launchInterval;
            set
            {
                if (!(value >= 0f))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상이어야 합니다.");
                launchInterval = value;
            }
        }

        /// <summary>대기 최대 수. 0 = 상한 없음. 줄여도 이미 대기 중인 미사일은 버리지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">0 미만</exception>
        public int Capacity
        {
            get => capacity;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value), value, "0 이상이어야 합니다.");
                capacity = value;
            }
        }

        public int Count => powers.Count;
        public bool IsFull => capacity > 0 && powers.Count >= capacity;

        /// <summary>index번째 대기 위력. 0 = 맨 앞(다음에 출격할 미사일). 포대 위 대기 슬롯 표시용.</summary>
        /// <exception cref="ArgumentOutOfRangeException">index가 0 미만이거나 Count 이상</exception>
        public int PowerAt(int index)
        {
            if (index < 0 || index >= powers.Count)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"0 이상 {powers.Count} 미만이어야 합니다.");
            return powers[index];
        }

        /// <summary>
        /// 미사일을 넣는다. 들어갔으면 true.
        /// 가득 찼으면 대기 중 가장 약한 것보다 강할 때만 그것을 빼고 넣는다(true). 같거나 약하면 넣지 않는다(false).
        /// discarded = 이번에 사라진 위력(뺀 대기 미사일 또는 못 들어간 새 미사일). 사라진 것이 없으면 0.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">power가 1 미만</exception>
        public bool TryEnqueue(int power, out int discarded)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "1 이상이어야 합니다.");
            if (!IsFull)
            {
                powers.Add(power);
                discarded = 0;
                return true;
            }
            int weakest = IndexOfWeakest();
            if (power <= powers[weakest])
            {
                discarded = power;
                return false;
            }
            discarded = powers[weakest];
            powers.RemoveAt(weakest);
            powers.Add(power);
            return true;
        }

        /// <summary>
        /// 냉각을 dt만큼 줄인다(0 미만으로 쌓지 않음). 목표가 있고 대기 중이며 냉각이 끝났으면
        /// 맨 앞 위력을 꺼내 true, 냉각 = LaunchInterval. Tick 1회에 최대 1개.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 0 미만이거나 NaN</exception>
        public bool Tick(float dt, bool hasTarget, out int power)
        {
            if (!(dt >= 0f))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상이어야 합니다.");
            cooldown = Math.Max(0f, cooldown - dt);
            if (hasTarget && powers.Count > 0 && cooldown <= 0f)
            {
                power = powers[0];
                powers.RemoveAt(0);
                cooldown = launchInterval;
                return true;
            }
            power = 0;
            return false;
        }

        /// <summary>대기열과 냉각을 비운다(라운드 시작·메뉴 진입).</summary>
        public void Clear()
        {
            powers.Clear();
            cooldown = 0f;
        }

        // 가장 약한 대기 미사일. 같으면 먼저 들어온 것.
        private int IndexOfWeakest()
        {
            int index = 0;
            for (int i = 1; i < powers.Count; i++)
            {
                if (powers[i] < powers[index]) index = i;
            }
            return index;
        }
    }
}
