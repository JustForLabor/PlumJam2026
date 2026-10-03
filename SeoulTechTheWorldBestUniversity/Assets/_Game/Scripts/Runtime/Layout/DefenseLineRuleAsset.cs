using UnityEngine;

namespace Game.Layout
{
    /// <summary>방어선 위치 규칙 교체 지점. 새 규칙 = 서브클래스 + IDefenseLineRule 구현 + 에셋 하나. PlayfieldBounds 슬롯이 비면 기본(전장 아래 끝).</summary>
    public abstract class DefenseLineRuleAsset : ScriptableObject
    {
        public abstract IDefenseLineRule Create();
    }
}
