using System;

namespace Game.Feedback
{
    /// <summary>
    /// 카메라 반동(10/29 피드백: 큰 한 발). 셰이크 노이즈와 따로, 한 방향으로 확 밀렸다가 duration 동안 돌아온다.
    /// 오프셋 = 방향 × amplitude × (1 − t)², t = 지난 시간 / duration(0~1). 처음 순간이 가장 크고 빠르게 줄어든다.
    /// 새 반동이 오면 남은 반동보다 크면 덮어쓴다(겹쳐 더하지 않아 배경 여유를 넘지 않게).
    /// 시계는 Tick(dt)으로만 흐른다(CameraShake가 unscaled dt를 넣어 히트스톱 중에도 이어짐).
    /// </summary>
    public sealed class RecoilKick
    {
        private float _x, _y, _amplitude, _duration, _elapsed;

        /// <summary>지금 오프셋(월드 유닛). 반동이 없으면 0.</summary>
        public float OffsetX => _x * Strength;
        public float OffsetY => _y * Strength;
        public bool IsActive => _duration > 0f && _elapsed < _duration;

        private float Strength
        {
            get
            {
                if (!IsActive) return 0f;
                float remaining = 1f - _elapsed / _duration;
                return _amplitude * remaining * remaining;
            }
        }

        /// <summary>방향(dirX, dirY, 정규화해 씀)으로 amplitude만큼 밀었다가 duration초 동안 돌아온다. 남은 반동이 더 크면 무시한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">amplitude가 음수·NaN·무한대, duration이 0 이하·NaN·무한대, 방향이 0·NaN</exception>
        public void Kick(float dirX, float dirY, float amplitude, float duration)
        {
            if (!(amplitude >= 0f) || float.IsInfinity(amplitude))
                throw new ArgumentOutOfRangeException(nameof(amplitude), amplitude, "반동 크기는 0 이상의 유한한 값이어야 합니다.");
            if (!(duration > 0f) || float.IsInfinity(duration))
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "반동 시간은 0보다 큰 유한한 값이어야 합니다.");
            float length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (!(length > 0f) || float.IsInfinity(length))
                throw new ArgumentOutOfRangeException(nameof(dirX), $"({dirX}, {dirY})", "반동 방향은 0이 아닌 유한한 벡터여야 합니다.");
            if (amplitude <= Strength) return;
            _x = dirX / length;
            _y = dirY / length;
            _amplitude = amplitude;
            _duration = duration;
            _elapsed = 0f;
        }

        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN·무한대</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "dt는 0 이상의 유한한 값이어야 합니다.");
            if (IsActive) _elapsed = Math.Min(_duration, _elapsed + dt);
        }

        public void Clear()
        {
            _x = _y = _amplitude = _duration = _elapsed = 0f;
        }
    }
}
