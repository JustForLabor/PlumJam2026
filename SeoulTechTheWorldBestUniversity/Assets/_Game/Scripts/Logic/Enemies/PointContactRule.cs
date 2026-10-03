using System;

namespace Game.Enemies
{
    // Serialized values must stay fixed; use new numbers for new entries.
    public enum ContactPoint { Pivot = 0, BottomEdge = 1, TopEdge = 2 }
    public interface ILineContactRule { bool HasReached(float pivotY, float halfHeight, float defenseLineY); }
    public sealed class PointContactRule : ILineContactRule
    {
        private readonly ContactPoint point;
        public PointContactRule(ContactPoint point = ContactPoint.Pivot)
        {
            if (!Enum.IsDefined(typeof(ContactPoint), point)) throw new ArgumentOutOfRangeException(nameof(point));
            this.point = point;
        }
        public bool HasReached(float pivotY, float halfHeight, float defenseLineY)
        {
            FallRule.Finite(pivotY, nameof(pivotY)); FallRule.NonNegative(halfHeight, nameof(halfHeight));
            FallRule.Finite(defenseLineY, nameof(defenseLineY));
            float offset = point == ContactPoint.BottomEdge ? -halfHeight : point == ContactPoint.TopEdge ? halfHeight : 0f;
            return pivotY + offset <= defenseLineY;
        }
    }
}
