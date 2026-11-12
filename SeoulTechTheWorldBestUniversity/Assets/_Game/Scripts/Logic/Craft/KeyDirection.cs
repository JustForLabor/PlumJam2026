using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 키보드 이동(10/29 피드백): 이번 프레임에 눌린 방향 키(방향키·WASD 합친 값)를 이동 방향 하나로 바꾼다.
    /// 한 프레임에 여러 방향이 눌리면 위·아래·왼쪽·오른쪽 순으로 하나만 고른다(키 1번 = 이동 1회).
    /// </summary>
    public static class KeyDirection
    {
        public static bool TryResolve(bool up, bool down, bool left, bool right, out Direction direction)
        {
            if (up) { direction = Direction.Up; return true; }
            if (down) { direction = Direction.Down; return true; }
            if (left) { direction = Direction.Left; return true; }
            if (right) { direction = Direction.Right; return true; }
            direction = default;
            return false;
        }
    }
}
