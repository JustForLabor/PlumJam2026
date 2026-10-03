using System;
using Game.Layout;
using UnityEngine;

namespace Game.Core
{
    // 소유: B(Layout). 발행은 ScreenLayout만.
    public static partial class EventManager
    {
        /// <summary>레이아웃이 바뀜(첫 계산·해상도·Safe Area 변경·Refresh). 값이 같으면 발행하지 않는다.</summary>
        public static event Action<LayoutResult> LayoutChanged;

        /// <summary>마지막 발행값. 늦게 켜진 구독자는 OnEnable에서 이 값으로 즉시 1회 적용한다. 아직 없으면 null.</summary>
        public static LayoutResult LastLayout { get; private set; }

        /// <summary>LastLayout을 갱신한 뒤 핸들러별로 격리해 발행한다.</summary>
        /// <exception cref="ArgumentNullException">layout이 null</exception>
        public static void RaiseLayoutChanged(LayoutResult layout)
        {
            LastLayout = layout ?? throw new ArgumentNullException(nameof(layout));
            Invoke(LayoutChanged, layout);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLayout()
        {
            LayoutChanged = null;
            LastLayout = null;
        }
    }
}
