using UnityEngine;

namespace Game.Craft
{
    /// <summary>기본 병합 규칙 에셋: 같은 레벨 2개 → +1, 블록은 한 이동에 한 번만 병합.</summary>
    [CreateAssetMenu(menuName = "Game/Craft/MergeRule/Classic2048", fileName = "MergeRule_Classic2048")]
    public sealed class Classic2048MergeRuleAsset : MergeRuleAsset
    {
        public override IMergeRule Create() => new Classic2048MergeRule();
    }
}
