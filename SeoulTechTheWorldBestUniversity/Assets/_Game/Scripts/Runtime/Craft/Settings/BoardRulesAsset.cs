using System;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>판 크기·최고 레벨 설정 SO. ToRules()는 매번 새 BoardRules를 만든다(플레이 중 변경은 복사본에만).</summary>
    [CreateAssetMenu(menuName = "Game/Craft/BoardRules", fileName = "BoardRules")]
    public sealed class BoardRulesAsset : ScriptableObject
    {
        [Tooltip("판 가로 칸 수")]
        [Min(1)] [SerializeField] private int width = 4;
        [Tooltip("판 세로 칸 수")]
        [Min(1)] [SerializeField] private int height = 4;
        [Tooltip("최고 레벨. 0 = 상한 없음(팀장 결정: 현 단계 무한 병합)")]
        [Min(0)] [SerializeField] private int maxLevel;

        /// <exception cref="ArgumentOutOfRangeException">잘못된 값(인스펙터 [Min]으로 막지만 스크립트로 바꾼 경우)</exception>
        public BoardRules ToRules() => new BoardRules(width, height, maxLevel);

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 인스펙터 입력 경계: 잘못된 값을 바로 알린다.
            try
            {
                ToRules();
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e, this);
            }
        }
#endif
    }
}
