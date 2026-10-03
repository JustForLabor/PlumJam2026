using System;

namespace Game.Enemies
{
    public static class FallRule
    {
        public static float Step(float y, float speedRatioPerSec, float travelDistance, float dt)
        {
            if (float.IsNaN(y) || float.IsInfinity(y) || !WaveRules.NonNegative(speedRatioPerSec)
                || !WaveRules.NonNegative(travelDistance) || !WaveRules.NonNegative(dt)) throw new ArgumentException("Invalid fall input.");
            return y - speedRatioPerSec * travelDistance * dt;
        }
    }
    public enum ContactPoint { Pivot, BottomEdge, TopEdge }
    public interface ILineContactRule { bool HasReached(float pivotY, float halfHeight, float defenseLineY); }
    public sealed class PointContactRule : ILineContactRule
    {
        private readonly ContactPoint point;
        public PointContactRule(ContactPoint point = ContactPoint.Pivot)
        {
            if (!Enum.IsDefined(typeof(ContactPoint), point)) throw new ArgumentException("Invalid contact point.");
            this.point = point;
        }
        public bool HasReached(float pivotY, float halfHeight, float defenseLineY)
            => pivotY + (point == ContactPoint.BottomEdge ? -halfHeight : point == ContactPoint.TopEdge ? halfHeight : 0) <= defenseLineY;
    }
}
