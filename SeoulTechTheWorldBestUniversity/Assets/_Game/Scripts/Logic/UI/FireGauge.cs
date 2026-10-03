using System;

namespace Game.UI
{
    public sealed class FireGauge
    {
        public float Interval { get; private set; }
        public float Remaining { get; private set; }
        public float Remaining01 => IsRunning ? Remaining/Interval : 0f;
        public bool IsRunning => Remaining>0f;
        public bool TryBegin(float interval)
        {
            if(interval<=0f||float.IsNaN(interval)||float.IsInfinity(interval))return false;
            Interval=Remaining=interval;return true;
        }
        public void Tick(float dt)
        {
            if(dt<0f||float.IsNaN(dt)||float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));
            Remaining=Math.Max(0f,Remaining-dt);
        }
        public void Stop()=>Remaining=0f;
    }
}
