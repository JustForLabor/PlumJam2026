using System;
using UnityEngine;

namespace Game.Core
{
    // 소유: C(UI). 발행은 UI 버튼만. 받는 쪽은 Playing(Resume은 Paused)이 아니면 무시한다.
    public static partial class EventManager
    {
        /// <summary>즉시 발사 버튼.</summary>
        public static event Action FireNowRequested;
        public static void RaiseFireNowRequested() => Invoke(FireNowRequested);

        /// <summary>스킬 버튼. slot은 0부터.</summary>
        public static event Action<int> SkillRequested;
        public static void RaiseSkillRequested(int slot) => Invoke(SkillRequested, slot);

        /// <summary>일시정지 버튼.</summary>
        public static event Action PauseRequested;
        public static void RaisePauseRequested() => Invoke(PauseRequested);

        /// <summary>계속하기 버튼.</summary>
        public static event Action ResumeRequested;
        public static void RaiseResumeRequested() => Invoke(ResumeRequested);

        /// <summary>시작 버튼.</summary>
        public static event Action StartRequested;
        public static void RaiseStartRequested() => Invoke(StartRequested);

        /// <summary>다시 하기 버튼.</summary>
        public static event Action RestartRequested;
        public static void RaiseRestartRequested() => Invoke(RestartRequested);

        /// <summary>메뉴로 버튼.</summary>
        public static event Action MenuRequested;
        public static void RaiseMenuRequested() => Invoke(MenuRequested);

        /// <summary>빠른 진행 토글 버튼(10/5 T44). on = 켜려는 값. 받는 쪽(EnemySpawner)은 Playing이 아니면 무시하고, 받아들이면 FastSpawnChanged를 발행한다.</summary>
        public static event Action<bool> FastSpawnToggleRequested;
        public static void RaiseFastSpawnToggleRequested(bool on) => Invoke(FastSpawnToggleRequested, on);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetUI()
        {
            FireNowRequested = null;
            SkillRequested = null;
            PauseRequested = null;
            ResumeRequested = null;
            StartRequested = null;
            RestartRequested = null;
            MenuRequested = null;
            FastSpawnToggleRequested = null;
        }
    }
}
