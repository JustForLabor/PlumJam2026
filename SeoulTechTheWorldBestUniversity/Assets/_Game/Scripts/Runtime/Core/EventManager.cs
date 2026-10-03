using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 모듈 간 이벤트 허브(static partial).
    /// 이벤트 선언과 Raise 메서드는 각 모듈 폴더의 EventManager.(모듈).cs에 두고,
    /// 이 파일에는 핸들러별 예외 격리 호출(Invoke)만 둔다.
    /// 규칙: 발행은 소유 모듈만. 구독은 OnEnable, 해제는 OnDisable.
    /// 도메인 리로드가 꺼져 있으므로 각 모듈 파일은 SubsystemRegistration에서 자기 이벤트를 null로 초기화한다.
    /// </summary>
    public static partial class EventManager
    {
        internal static void Invoke(Action handlers)
        {
            if (handlers == null) return;
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try { ((Action)handler)(); }
                catch (Exception e) { Report(e, handler); }
            }
        }

        internal static void Invoke<T>(Action<T> handlers, T arg)
        {
            if (handlers == null) return;
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try { ((Action<T>)handler)(arg); }
                catch (Exception e) { Report(e, handler); }
            }
        }

        internal static void Invoke<T1, T2>(Action<T1, T2> handlers, T1 arg1, T2 arg2)
        {
            if (handlers == null) return;
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try { ((Action<T1, T2>)handler)(arg1, arg2); }
                catch (Exception e) { Report(e, handler); }
            }
        }

        internal static void Invoke<T1, T2, T3>(Action<T1, T2, T3> handlers, T1 arg1, T2 arg2, T3 arg3)
        {
            if (handlers == null) return;
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try { ((Action<T1, T2, T3>)handler)(arg1, arg2, arg3); }
                catch (Exception e) { Report(e, handler); }
            }
        }

        private static void Report(Exception e, Delegate handler)
        {
            Debug.LogException(e, handler.Target as UnityEngine.Object);
        }
    }
}
