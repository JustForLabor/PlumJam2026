using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// 방어선 위치 규칙 교체 지점(Craft의 MergeRuleAsset과 같은 방식). 새 규칙 = 서브클래스 + IDefenseLineRule 구현 + 에셋 하나.
    /// PlayfieldBounds 슬롯이 비면 기본(BattlefieldBottomRule).
    /// </summary>
    public abstract class DefenseLineRuleAsset : ScriptableObject
    {
        public abstract IDefenseLineRule Create();
    }
}
