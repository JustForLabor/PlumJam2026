using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: A(Core). 발행은 GameManager만.
    public static partial class EventManager
    {
        /// <summary>게임 상태 전이 (이전, 다음). 첫 발행(Boot→Menu)은 GameManager.Start.</summary>
        public static event Action<GameState, GameState> StateChanged;
        public static void RaiseStateChanged(GameState from, GameState to) => Invoke(StateChanged, from, to);

        /// <summary>새 라운드 시작. 각 모듈은 자기 상태만 초기화한다. 순서: RoundStarted → StateChanged(→Playing).</summary>
        public static event Action RoundStarted;
        public static void RaiseRoundStarted() => Invoke(RoundStarted);

        /// <summary>라운드 결과. StateChanged(→GameOver) 다음에 발행한다.</summary>
        public static event Action<RoundResult> RoundEnded;
        public static void RaiseRoundEnded(RoundResult result) => Invoke(RoundEnded, result);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCore()
        {
            StateChanged = null;
            RoundStarted = null;
            RoundEnded = null;
        }
    }
}
