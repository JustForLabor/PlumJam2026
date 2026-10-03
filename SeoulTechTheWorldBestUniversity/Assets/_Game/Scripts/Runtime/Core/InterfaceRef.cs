using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 인스펙터에서 다른 모듈을 인터페이스로 연결하기 위한 참조.
    /// 컴포넌트나 GameObject(해당 인터페이스를 구현한 컴포넌트를 가진)를 끌어다 놓는다.
    /// 사용하는 쪽은 Awake에서 Value를 한 번 읽어 캐시하고 null이면 LogError + enabled = false.
    /// </summary>
    [Serializable]
    public struct InterfaceRef<T> where T : class
    {
#pragma warning disable 0649 // 인스펙터에서 할당
        [SerializeField] private UnityEngine.Object target;
#pragma warning restore 0649

        public T Value
        {
            get
            {
                if (target == null) return null;
                if (target is GameObject go) return go.GetComponent<T>();
                return target as T;
            }
        }

        public bool HasValue => Value != null;
    }
}
