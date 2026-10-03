using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: C(Meta). 발행은 MetaService만.
    public static partial class EventManager
    {
        /// <summary>보유 재화 변경.</summary>
        public static event Action<int> CurrencyChanged;
        public static void RaiseCurrencyChanged(int total) => Invoke(CurrencyChanged, total);

        /// <summary>업그레이드 레벨 변경.</summary>
        public static event Action UpgradesChanged;
        public static void RaiseUpgradesChanged() => Invoke(UpgradesChanged);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMeta()
        {
            CurrencyChanged = null;
            UpgradesChanged = null;
        }
    }
}
