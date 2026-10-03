using UnityEngine;

namespace Game.Craft
{
    /// <summary>병합 규칙 교체 지점. 새 규칙 = 서브클래스 + IMergeRule 구현 + 에셋 하나(코드 수정 없이 인스펙터에서 교체).</summary>
    public abstract class MergeRuleAsset : ScriptableObject
    {
        public abstract IMergeRule Create();
    }
}
