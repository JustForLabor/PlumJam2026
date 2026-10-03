using System;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>T05 visual assets only. Does not own input, layout or game rules.</summary>
    [CreateAssetMenu(menuName = "Game/UI/Art Theme")]
    public sealed class PlumJamArtTheme : ScriptableObject
    {
        [Serializable] public struct SpriteEntry { public string Key; public Sprite Sprite; }
        public Color Background = new Color32(9, 10, 10, 255);
        public Color Accent = new Color32(255, 43, 37, 255);
        public Color Text = new Color32(244, 242, 237, 255);
        public Color Muted = new Color32(157, 158, 157, 255);
        public TMP_FontAsset DisplayFont;
        public TMP_FontAsset KoreanFont;
        public SpriteEntry[] Sprites;
    }
}
