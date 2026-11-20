// Draws thick polylines inside a UI Canvas.
// Works in any render pipeline (Built-in / URP) because it is plain uGUI.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    // This uGUI version no longer requires CanvasRenderer on Graphic, so without it nothing renders.
    [RequireComponent(typeof(CanvasRenderer))]
    public class LineGraphic : MaskableGraphic
    {
        class Stroke
        {
            public Vector2[] pts;
            public int count;
            public Color color;
            public float width;
            public bool closed;
        }

        readonly List<Stroke> strokes = new List<Stroke>();

        public void Clear()
        {
            strokes.Clear();
            SetVerticesDirty();
        }

        /// <summary>Add a polyline. count = how many points to draw (for animation); -1 = all.</summary>
        public void AddStroke(IList<Vector2> pts, Color c, float width, int count = -1, bool closed = false)
        {
            if (pts == null || pts.Count < 2) return;
            var arr = new Vector2[pts.Count];
            pts.CopyTo(arr, 0);
            int n = count < 0 ? arr.Length : Mathf.Min(count, arr.Length);
            if (n < 2) return;
            strokes.Add(new Stroke { pts = arr, count = n, color = c, width = width, closed = closed && n == arr.Length });
            SetVerticesDirty();
        }

        /// <summary>Add a stroke with a soft glow underneath (two wide transparent passes).</summary>
        public void AddGlowStroke(IList<Vector2> pts, Color c, float width, float glow = 1f, int count = -1, bool closed = false)
        {
            if (glow > 0f)
            {
                AddStroke(pts, Palette.A(c, 0.10f * glow), width * 5f, count, closed);
                AddStroke(pts, Palette.A(c, 0.22f * glow), width * 2.4f, count, closed);
            }
            AddStroke(pts, c, width, count, closed);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in strokes) Build(vh, s, color);
        }

        static void Build(VertexHelper vh, Stroke s, Color tint)
        {
            int n = s.count;
            float hw = s.width * 0.5f;
            Color32 col = new Color(s.color.r * tint.r, s.color.g * tint.g, s.color.b * tint.b, s.color.a * tint.a);
            int start = vh.currentVertCount;

            for (int i = 0; i < n; i++)
            {
                Vector2 p = s.pts[i];
                Vector2 dPrev, dNext;
                if (s.closed)
                {
                    // closed: first and last point are the same position
                    Vector2 prev = i == 0 ? s.pts[n - 2] : s.pts[i - 1];
                    Vector2 next = i == n - 1 ? s.pts[1] : s.pts[i + 1];
                    dPrev = (p - prev).normalized;
                    dNext = (next - p).normalized;
                }
                else
                {
                    dPrev = i > 0 ? (p - s.pts[i - 1]).normalized : (s.pts[1] - p).normalized;
                    dNext = i < n - 1 ? (s.pts[i + 1] - p).normalized : dPrev;
                }
                if (dPrev == Vector2.zero) dPrev = dNext;
                if (dNext == Vector2.zero) dNext = dPrev;

                Vector2 nPrev = new Vector2(-dPrev.y, dPrev.x);
                Vector2 nNext = new Vector2(-dNext.y, dNext.x);
                Vector2 miter = (nPrev + nNext);
                float len;
                if (miter.sqrMagnitude < 1e-6f) { miter = nNext; len = hw; }
                else
                {
                    miter.Normalize();
                    float dot = Vector2.Dot(miter, nNext);
                    len = dot > 0.05f ? hw / dot : hw;
                    len = Mathf.Min(len, hw * 2.5f);
                }

                var v = UIVertex.simpleVert;
                v.color = col;
                v.position = p + miter * len; vh.AddVert(v);
                v.position = p - miter * len; vh.AddVert(v);
            }

            for (int i = 0; i < n - 1; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
