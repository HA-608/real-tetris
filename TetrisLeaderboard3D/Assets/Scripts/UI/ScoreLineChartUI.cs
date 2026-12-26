using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Custom vector line-and-area chart rendered directly via Unity UI's VertexHelper.
    /// Zero third-party charting libraries required.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ScoreLineChartUI : MaskableGraphic
    {
        [SerializeField] private Color lineColor = new Color(0.0f, 0.90f, 1.0f, 1.0f);
        [SerializeField] private Color areaColor = new Color(0.0f, 0.90f, 1.0f, 0.16f);
        [SerializeField] private Color dotColor = new Color(1.0f, 0.84f, 0.0f, 1.0f);
        [SerializeField] private Color gridColor = new Color(0.55f, 0.65f, 0.85f, 0.18f);
        [SerializeField] private float lineThickness = 3.0f;
        [SerializeField] private float dotRadius = 5.0f;

        private readonly List<float> values = new List<float>();

        public void SetValues(IList<int> scores)
        {
            values.Clear();
            if (scores != null)
            {
                for (int i = 0; i < scores.Count; i++)
                {
                    values.Add(Mathf.Max(0, scores[i]));
                }
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float w = rect.width;
            float h = rect.height;
            float padX = 16f;
            float padY = 14f;
            float innerW = Mathf.Max(1f, w - padX * 2f);
            float innerH = Mathf.Max(1f, h - padY * 2f);

            // Subtle horizontal grid lines
            for (int g = 0; g <= 3; g++)
            {
                float gy = rect.yMin + padY + (innerH * g / 3f);
                DrawLine(vh, new Vector2(rect.xMin + padX, gy), new Vector2(rect.xMax - padX, gy), 1f, gridColor);
            }

            if (values.Count == 0) return;

            float maxVal = 1f;
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] > maxVal) maxVal = values[i];
            }

            Vector2[] pts = new Vector2[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                float tx = values.Count == 1 ? 0.5f : (float)i / (values.Count - 1);
                float ty = values[i] / maxVal;
                pts[i] = new Vector2(
                    rect.xMin + padX + tx * innerW,
                    rect.yMin + padY + ty * innerH
                );
            }

            float baseY = rect.yMin + padY;

            // Area fill quads
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 p0 = pts[i];
                Vector2 p1 = pts[i + 1];
                int start = vh.currentVertCount;
                vh.AddVert(new Vector3(p0.x, baseY), areaColor, Vector2.zero);
                vh.AddVert(new Vector3(p0.x, p0.y), areaColor, Vector2.zero);
                vh.AddVert(new Vector3(p1.x, p1.y), areaColor, Vector2.zero);
                vh.AddVert(new Vector3(p1.x, baseY), areaColor, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }

            // Crisp line segments
            for (int i = 0; i < pts.Length - 1; i++)
            {
                DrawLine(vh, pts[i], pts[i + 1], lineThickness, lineColor);
            }

            // Data point markers
            for (int i = 0; i < pts.Length; i++)
            {
                DrawCircle(vh, pts[i], dotRadius, dotColor, 10);
            }
        }

        private static void DrawLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color c)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            int start = vh.currentVertCount;
            vh.AddVert(a - normal, c, Vector2.zero);
            vh.AddVert(a + normal, c, Vector2.zero);
            vh.AddVert(b + normal, c, Vector2.zero);
            vh.AddVert(b - normal, c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void DrawCircle(VertexHelper vh, Vector2 center, float radius, Color c, int segments)
        {
            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                Vector2 v = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vh.AddVert(v, c, Vector2.zero);
                if (i > 0)
                {
                    vh.AddTriangle(centerIdx, centerIdx + i, centerIdx + i + 1);
                }
            }
        }
    }
}
