using UnityEngine;

namespace Game.Layout
{
    /// <summary>방어선 = 전장 아래 끝 + 전장 높이 × ratio. ratio는 튜닝 값(A 승인 후 변경).</summary>
    [CreateAssetMenu(menuName = "Game/Layout/DefenseLine/Offset", fileName = "DefenseLine_Offset")]
    public sealed class OffsetDefenseLineRuleAsset : DefenseLineRuleAsset
    {
        [Tooltip("전장 높이 대비 이동 비율(−1~1). 음수면 포대선 쪽으로 내려감")]
        [Range(-1f, 1f)]
        [SerializeField] private float ratioOfBattlefieldHeight;

        public override IDefenseLineRule Create() => new OffsetDefenseLineRule(ratioOfBattlefieldHeight);
    }
}
