using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: B(Craft). 발행은 CraftGridView만.
    public static partial class EventManager
    {
        /// <summary>다음에 소모될 블록 레벨이 바뀜. 0 = 빈 그리드. 라운드 시작 때도 현재 값을 발행.</summary>
        public static event Action<int> LoadedLevelChanged;
        public static void RaiseLoadedLevelChanged(int level) => Invoke(LoadedLevelChanged, level);

        /// <summary>병합 1건. level = 결과 레벨.</summary>
        public static event Action<int> Merged;
        public static void RaiseMerged(int level) => Invoke(Merged, level);

        /// <summary>연속 병합 수가 바뀜. 0 = 콤보 종료.</summary>
        public static event Action<int> ComboChanged;
        public static void RaiseComboChanged(int combo) => Invoke(ComboChanged, combo);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCraft()
        {
            LoadedLevelChanged = null;
            Merged = null;
            ComboChanged = null;
        }
    }
}
