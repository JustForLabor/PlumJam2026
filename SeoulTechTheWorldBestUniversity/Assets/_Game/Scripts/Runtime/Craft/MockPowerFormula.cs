using System;
using Game.Core;
using UnityEngine;

namespace Game.Craft
{
    /// <summary>
    /// [가짜 목업 · 개인 씬 전용] IPowerFormula 임시 구현. 위력 = 2^(level − 1) (CombatConfig 기본값 baseDamage 1·배율 ×2와 같은 모양).
    /// A의 PowerFormula가 쓰는 Data/Combat/CombatConfig.asset이 아직 main에 없어서, CraftGrid를 개인 씬에 배치·확인하려고 둔다.
    /// CombatConfig.asset이 main에 들어오면 개인 씬의 CraftGridView.powerFormula를 진짜 PowerFormula로 바꾸고 이 파일은 삭제한다.
    /// MainScene에는 두지 않는다(진짜 PowerFormula 연결은 T17).
    /// </summary>
    public sealed class MockPowerFormula : MonoBehaviour, IPowerFormula
    {
        // 목업은 강화가 없어 값이 바뀌지 않으므로 Changed를 발행하지 않는다.
        event Action IPowerFormula.Changed
        {
            add { }
            remove { }
        }

        public int PowerOf(int level)
        {
            if (level < 1)
            {
                Debug.LogError($"[Craft] MockPowerFormula.PowerOf({level}): level은 1 이상이어야 합니다.", this);
                return 0;
            }
            return level > 31 ? int.MaxValue : 1 << (level - 1);
        }
    }
}
