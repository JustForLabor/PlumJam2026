using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>슈팅·Craft 경계의 고정 레일과 사선 장식. 입력을 받지 않는 표시 전용 Graphic.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BattleCraftDivider : MaskableGraphic
    {
        public BattleCraftDivider() { useLegacyMeshGeneration = false; }

        private float lastScale;
        private void LateUpdate()
        {
            // TurretLine의 아래쪽에 놓아 방어선 실드와 겹치지 않는다.
            if (rectTransform.parent is RectTransform parent)
            {
                var position = rectTransform.anchoredPosition;
                float y = Mathf.Min(10f, parent.rect.height - rectTransform.rect.height - 8f);
                if (!Mathf.Approximately(position.y, y))
                    rectTransform.anchoredPosition = new Vector2(position.x, y);
            }
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            if (!Mathf.Approximately(lastScale, scale)) { lastScale = scale; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float thickness = Mathf.Max(3f, 1.5f / Mathf.Max(.01f, canvas != null ? canvas.scaleFactor : 1f));
            Vector2 Point(float x, float y) => new Vector2(rect.xMin + rect.width * x, rect.yMin + rect.height * y);
            void Line(float ax, float ay, float bx, float by)
                => Quad(mesh, Point(ax, ay), Point(bx, by), thickness, color);

            Line(0, .75f, .22f, .75f);
            Line(.22f, .75f, .24f, .40f);
            Line(.24f, .40f, .38f, .40f);
            Line(.62f, .40f, .76f, .40f);
            Line(.76f, .40f, .78f, .75f);
            Line(.78f, .75f, 1, .75f);
            var stripe = color; stripe.a *= .45f;
            for (int i = 0; i < 7; i++)
            {
                float x = .024f + .018f * i;
                Quad(mesh, Point(x, .08f), Point(x + .012f, .38f), 6f, stripe);
                Quad(mesh, Point(1 - x, .08f), Point(1 - x - .012f, .38f), 6f, stripe);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 direction = to - from;
            if (direction.sqrMagnitude < .0001f) return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * (width * .5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(from - normal, tint, Vector2.zero);
            mesh.AddVert(from + normal, tint, Vector2.zero);
            mesh.AddVert(to + normal, tint, Vector2.zero);
            mesh.AddVert(to - normal, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
