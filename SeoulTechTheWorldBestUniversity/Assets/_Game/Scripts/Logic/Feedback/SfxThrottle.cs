using System;
using System.Collections.Generic;

namespace Game.Feedback
{
    /// <summary>
    /// 소리별 최소 간격·동시 재생 수 제한 판정. 시계는 Tick(dt)으로만 흐른다(AudioManager가 unscaled dt를 넣어 일시정지 중에도 동작).
    /// id는 0 ~ idCount−1 정수(SfxId를 int로 바꿔 넣는다).
    /// </summary>
    public sealed class SfxThrottle
    {
        private readonly double[] _lastStart;
        private readonly List<double>[] _activeEnds;
        private double _now;

        /// <exception cref="ArgumentOutOfRangeException">idCount ≤ 0</exception>
        public SfxThrottle(int idCount)
        {
            if (idCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(idCount), idCount, "id 개수는 1 이상이어야 합니다.");

            _lastStart = new double[idCount];
            _activeEnds = new List<double>[idCount];
            for (int i = 0; i < idCount; i++)
                _activeEnds[i] = new List<double>(4);
            Reset();
        }

        /// <summary>시계를 dt초 진행한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN·무한대</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt는 0 이상의 유한한 값이어야 합니다.");
            _now += dt;
        }

        /// <summary>
        /// 지금 id 소리를 내도 되는지 판정하고, 통과하면 재생으로 기록한다(duration초 동안 동시 재생 1개를 차지).
        /// minInterval 0 = 간격 제한 없음, maxVoices 0 = 동시 재생 무제한.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">id 범위 밖, duration·minInterval이 음수·NaN·무한대, maxVoices 음수</exception>
        public bool TryAcquire(int id, float duration, float minInterval, int maxVoices)
        {
            if (id < 0 || id >= _lastStart.Length)
                throw new ArgumentOutOfRangeException(nameof(id), id, $"id는 0 ~ {_lastStart.Length - 1}이어야 합니다.");
            if (!(duration >= 0f) || float.IsInfinity(duration))
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "duration은 0 이상의 유한한 값이어야 합니다.");
            if (!(minInterval >= 0f) || float.IsInfinity(minInterval))
                throw new ArgumentOutOfRangeException(nameof(minInterval), minInterval, "minInterval은 0 이상의 유한한 값이어야 합니다.");
            if (maxVoices < 0)
                throw new ArgumentOutOfRangeException(nameof(maxVoices), maxVoices, "maxVoices는 0 이상이어야 합니다.");

            if (minInterval > 0f && _now - _lastStart[id] < minInterval)
                return false;

            List<double> ends = _activeEnds[id];
            for (int i = ends.Count - 1; i >= 0; i--)
            {
                if (ends[i] <= _now)
                    ends.RemoveAt(i);
            }
            if (maxVoices > 0 && ends.Count >= maxVoices)
                return false;

            _lastStart[id] = _now;
            ends.Add(_now + duration);
            return true;
        }

        /// <summary>모든 기록을 지운다(시계는 그대로). 바로 다시 재생할 수 있다.</summary>
        public void Reset()
        {
            for (int i = 0; i < _lastStart.Length; i++)
            {
                _lastStart[i] = double.NegativeInfinity;
                _activeEnds[i].Clear();
            }
        }
    }
}
