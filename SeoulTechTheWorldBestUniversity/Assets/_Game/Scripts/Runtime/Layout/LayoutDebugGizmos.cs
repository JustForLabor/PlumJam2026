using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// 개인 씬 확인용. 플레이 중 마지막 레이아웃의 영역·방어선·포대 위치를 Scene/Game 뷰 Gizmos로 그린다. MainScene에는 넣지 않는다.
    /// </summary>
    public sealed class LayoutDebugGizmos : MonoBehaviour
    {
        [Tooltip("방어선·포대 위치를 함께 그릴 때 연결(선택)")]
        [SerializeField] private PlayfieldBounds playfield;

#if UNITY_EDITOR
        private static readonly Color HudColor = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color BattlefieldColor = new Color(0.3f, 0.8f, 0.3f);
        private static readonly Color TurretLineColor = new Color(0.9f, 0.6f, 0.2f);
        private static readonly Color GridColor = new Color(0.3f, 0.6f, 1f);
        private static readonly Color ActionBarColor = new Color(0.8f, 0.3f, 0.8f);

        private void OnDrawGizmos()
        {
            LayoutResult layout = EventManager.LastLayout;
            if (layout == null)
                return;

            DrawRegion(layout, LayoutRegion.Column, Color.white);
            DrawRegion(layout, LayoutRegion.Hud, HudColor);
            DrawRegion(layout, LayoutRegion.Battlefield, BattlefieldColor);
            DrawRegion(layout, LayoutRegion.TurretLine, TurretLineColor);
            DrawRegion(layout, LayoutRegion.Grid, GridColor);
            DrawRegion(layout, LayoutRegion.ActionBar, ActionBarColor);

            if (playfield == null || !playfield.HasLayout)
                return;

            Rect bf = playfield.BattlefieldWorld;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(bf.xMin, playfield.DefenseLineY), new Vector3(bf.xMax, playfield.DefenseLineY));
            Gizmos.DrawWireSphere(playfield.TurretPosition, 0.3f);
        }

        private static void DrawRegion(LayoutResult layout, LayoutRegion region, Color color)
        {
            RectF r = layout.Mapper.ToWorld(layout.Get(region));
            Gizmos.color = color;
            Gizmos.DrawWireCube(new Vector3(r.CenterX, r.CenterY), new Vector3(r.Width, r.Height));
        }
#endif
    }
}
