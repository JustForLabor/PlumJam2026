using System;
using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// ITargetProvider.TryGetFrontmost를 계약 검사와 함께 부른다(Missile·Turret·FireController 공통).
    /// 계약: true면 target은 살아 있는 적이다(null·파괴된 오브젝트·IsAlive false가 아님). 어기면 구현(C) 오류라 숨기지 않고 예외.
    /// false면 target은 null로 돌려준다.
    /// </summary>
    internal static class FrontmostTarget
    {
        /// <exception cref="ArgumentNullException">provider가 null</exception>
        /// <exception cref="InvalidOperationException">TryGetFrontmost가 true인데 target이 null·파괴됨·죽음(ITargetProvider 계약 위반)</exception>
        public static bool TryGet(ITargetProvider provider, out ITarget target)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            if (!provider.TryGetFrontmost(out target))
            {
                target = null;
                return false;
            }

            string problem =
                target == null ? "null" :
                target is UnityEngine.Object unityObject && unityObject == null ? "파괴된 오브젝트" :
                !target.IsAlive ? "죽은 적(IsAlive false)" :
                null;
            if (problem != null)
                throw new InvalidOperationException(
                    $"[Combat] ITargetProvider.TryGetFrontmost가 true인데 대상이 {problem}입니다. true면 살아 있는 적을 돌려줘야 합니다(ITargetProvider 계약). " +
                    $"연결한 구현({provider.GetType().Name})이 null·파괴·죽은 적을 거르는지 확인하세요.");
            return true;
        }
    }
}
