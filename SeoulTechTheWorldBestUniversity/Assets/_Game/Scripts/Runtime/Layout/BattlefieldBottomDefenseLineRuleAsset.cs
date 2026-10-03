using UnityEngine;

namespace Game.Layout
{
    /// <summary>기본 방어선 규칙 에셋: 방어선 = 전장 아래 끝.</summary>
    [CreateAssetMenu(menuName = "Game/Layout/DefenseLine/BattlefieldBottom", fileName = "DefenseLine_BattlefieldBottom")]
    public sealed class BattlefieldBottomDefenseLineRuleAsset : DefenseLineRuleAsset
    {
        public override IDefenseLineRule Create() => new BattlefieldBottomDefenseLineRule();
    }
}
