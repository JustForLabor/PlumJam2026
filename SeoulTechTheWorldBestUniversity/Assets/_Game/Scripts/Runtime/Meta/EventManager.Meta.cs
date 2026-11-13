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

        /// <summary>세이브포인트 새로 해금(11/13). (해금된 시작 웨이브, 예 11). 그 웨이브의 WaveStarted 처리 중에 발행.</summary>
        public static event Action<int> CheckpointUnlocked;
        public static void RaiseCheckpointUnlocked(int startWave) => Invoke(CheckpointUnlocked, startWave);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMeta()
        {
            CurrencyChanged = null;
            UpgradesChanged = null;
            CheckpointUnlocked = null;
        }
    }
}
