using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Game/Enemies/LineContact/Point")]
    public sealed class PointContactRuleAsset : LineContactRuleAsset
    {
        [SerializeField] private ContactPoint point = ContactPoint.Pivot;
        public override ILineContactRule Create() => new PointContactRule(point);
    }
}
