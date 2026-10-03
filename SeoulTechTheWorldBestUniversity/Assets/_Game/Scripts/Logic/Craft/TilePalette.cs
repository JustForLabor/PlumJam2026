using System;

namespace Game.Craft
{
    /// <summary>표시 숫자에 따른 색. 레벨·장전 여부가 달라도 같은 숫자는 같은 색을 쓴다.</summary>
    public static class TilePalette
    {
        public static int RgbFor(int value)
        {
            if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), "표시 숫자는 1 이상이어야 합니다.");
            switch (value)
            {
                case 1: return 0x484B51;
                case 2: return 0x697280;
                case 4: return 0xF22E29;
                case 8: return 0xEEE8D9;
                case 16: return 0xB52D42;
                case 32: return 0xD77D32;
                case 64: return 0xD6AB43;
                case 128: return 0x318A88;
                case 256: return 0x4268C2;
                case 512: return 0x7B52BD;
                case 1024: return 0xBC4C88;
                case 2048: return 0x86BCA5;
                default:
                    // 강화로 생기는 3·6 등의 숫자도 고정 색을 가진다. 큰 값에서 팔레트를 순환하지 않는다.
                    uint hash = unchecked((uint)value * 2654435761u);
                    hash ^= hash >> 16;
                    int r = 48 + (int)(hash & 255) * 160 / 255;
                    int g = 48 + (int)((hash >> 8) & 255) * 160 / 255;
                    int b = 48 + (int)((hash >> 16) & 255) * 160 / 255;
                    return (r << 16) | (g << 8) | b;
            }
        }

        public static bool UseDarkText(int rgb)
        {
            int r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255;
            return 299 * r + 587 * g + 114 * b >= 160000;
        }
    }
}
