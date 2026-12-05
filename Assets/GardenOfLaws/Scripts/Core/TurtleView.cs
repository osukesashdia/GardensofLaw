// Draws a TurtleResult (polylines) as Lumi's glowing trail. Visual twin of FlowerDrawer:
// Lumi glow + bob, flash, wind shake, red/green mark overlays.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class TurtleView : MonoBehaviour
    {
        public float lineWidth = 5f;
        public float pointsPerSecond = 260f;   // animation speed
        public float maxSeconds = 3f;          // the whole animation is never longer than this
        public bool IsAnimating => animating;

        RectTransform root, lumi;
        LineGraphic trail, marks;
        Image lumiGlow;
        Vector2 lumiPos, rootHome;

        TurtleResult result;
        Func<TurtlePath, Color> colourOf;
        bool animating;
        float animT, animSpeed, totalCost;
        Action onDone;
        float flashT = -1f, shakeT = -1f;
        Color flashColor;
        readonly List<float> costs = new List<float>();

        public static Vector2 V(Vec v) => new Vector2((float)v.X, (float)v.Y);

        public static TurtleView Create(RectTransform garden, Vector2 centreOffset)
        {
            var rootRt = UIFactory.Stretch(garden, "Turtle");
            rootRt.anchoredPosition = centreOffset;
            var v = rootRt.gameObject.AddComponent<TurtleView>();
            v.root = rootRt;
            v.rootHome = centreOffset;

            v.marks = UIFactory.Stretch(rootRt, "Marks").gameObject.AddComponent<LineGraphic>();
            v.marks.raycastTarget = false;
            v.trail = UIFactory.Stretch(rootRt, "Trail").gameObject.AddComponent<LineGraphic>();
            v.trail.raycastTarget = false;

            v.lumi = UIFactory.Rect(rootRt, "Lumi", 0, 0, 30, 30);
            v.lumi.anchorMin = v.lumi.anchorMax = new Vector2(0.5f, 0.5f);
            v.lumiGlow = UIFactory.Img(v.lumi, "Glow", -45, -45, 120, 120, Palette.A(Palette.PollenGold, 0.55f), UIFactory.Glow);
            UIFactory.Img(v.lumi, "Body", 0, 0, 30, 30, Palette.PollenGold, UIFactory.Circle);
            UIFactory.Img(v.lumi, "Core", 8, 8, 14, 14, Color.Lerp(Palette.PollenGold, Color.white, 0.7f), UIFactory.Circle);
            return v;
        }

        /// <summary>Draw a run. colourOf gives each path's colour. done is called when the animation ends.</summary>
        public void Show(TurtleResult r, Func<TurtlePath, Color> colour, bool animate, Action done = null)
        {
            result = r;
            colourOf = colour;
            onDone = done;
            costs.Clear();
            totalCost = 0f;
            foreach (var p in r.Paths) { float c = Cost(p); costs.Add(c); totalCost += c; }
            animSpeed = Mathf.Max(pointsPerSecond, totalCost / Mathf.Max(0.2f, maxSeconds));
            animating = animate && totalCost > 0f;
            animT = 0f;
            lumiPos = V(r.Origin);
            Redraw();
            if (!animating) { var cb = onDone; onDone = null; cb?.Invoke(); }
        }

        public void Clear()
        {
            result = null;
            animating = false;
            onDone = null;
            trail.Clear();
            marks.Clear();
            lumiPos = Vector2.zero;
        }

        /// <summary>Red or green overlays (like the gap marks of Level 1).</summary>
        public void SetMarks(List<List<Vector2>> strokes, Color c)
        {
            marks.Clear();
            foreach (var s in strokes) marks.AddGlowStroke(s, c, 6f, 1f);
        }

        public void ClearMarks() => marks.Clear();
        public void Flash(Color c) { flashColor = c; flashT = 0f; }
        public void Shake() { shakeT = 0f; }

        static float Cost(TurtlePath p)
        {
            if (p.Kind == PathKind.Branch) return 2f;
            float cost = 0f;
            for (int i = 1; i < p.Pts.Count; i++)
            {
                float len = (V(p.Pts[i]) - V(p.Pts[i - 1])).magnitude;
                cost += Mathf.Max(1f, len / 20f);
            }
            return cost;
        }

        void Update()
        {
            bool dirty = false;
            if (animating)
            {
                animT += Time.deltaTime;
                if (animT * animSpeed >= totalCost)
                {
                    animating = false;
                    Redraw();
                    var cb = onDone; onDone = null;
                    cb?.Invoke();
                }
                else dirty = true;
            }
            if (flashT >= 0f)
            {
                flashT += Time.deltaTime;
                if (flashT > 1.4f) flashT = -1f;
                dirty = true;
            }
            if (dirty) Redraw();

            marks.color = new Color(1f, 1f, 1f, 0.8f + 0.2f * Mathf.Sin(Time.time * 4f));

            float bob = animating ? 0f : Mathf.Sin(Time.time * 2.2f) * 4f;
            lumi.anchoredPosition = lumiPos + new Vector2(0, bob);
            float s = 1f + Mathf.Sin(Time.time * 3f) * 0.08f;
            lumiGlow.rectTransform.localScale = new Vector3(s, s, 1);

            if (shakeT >= 0f)
            {
                shakeT += Time.deltaTime;
                float k = Mathf.Clamp01(1f - shakeT / 0.8f);
                root.anchoredPosition = rootHome + new Vector2(Mathf.Sin(shakeT * 55f) * 22f * k, Mathf.Cos(shakeT * 41f) * 8f * k);
                root.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(shakeT * 30f) * 6f * k);
                if (shakeT > 0.8f) { shakeT = -1f; root.anchoredPosition = rootHome; root.localRotation = Quaternion.identity; }
            }
        }

        void Redraw()
        {
            trail.Clear();
            if (result == null) return;

            float flashK = flashT >= 0f ? Mathf.Sin(Mathf.Clamp01(flashT / 1.4f) * Mathf.PI) : 0f;
            float budget = animating ? animT * animSpeed : float.MaxValue;
            lumiPos = V(result.Origin);

            for (int i = 0; i < result.Paths.Count; i++)
            {
                if (budget <= 0f) break;
                var p = result.Paths[i];
                Color col = colourOf != null ? colourOf(p) : Palette.PetalRose;
                if (flashK > 0f) col = Color.Lerp(col, flashColor, flashK);

                var pts = new List<Vector2>(p.Pts.Count);
                foreach (var v in p.Pts) pts.Add(V(v));

                float cost = costs[i];
                if (budget >= cost)
                {
                    trail.AddGlowStroke(pts, col, lineWidth, p.Kind == PathKind.Branch ? 0.5f : 1f, -1, p.Closed);
                    lumiPos = pts[pts.Count - 1];
                    budget -= cost;
                    // petals end where they began: keep Lumi at the tip of the petal instead
                    if (p.Closed) lumiPos = pts[PetalTip(pts)];
                }
                else
                {
                    // partial path: reveal segments by cost
                    var part = new List<Vector2> { pts[0] };
                    float left = budget;
                    for (int k = 1; k < pts.Count && left > 0f; k++)
                    {
                        float segCost = Mathf.Max(1f, (pts[k] - pts[k - 1]).magnitude / 20f);
                        if (p.Kind == PathKind.Branch) segCost = 2f;
                        if (left >= segCost) { part.Add(pts[k]); left -= segCost; }
                        else { part.Add(Vector2.Lerp(pts[k - 1], pts[k], left / segCost)); left = 0f; }
                    }
                    trail.AddGlowStroke(part, col, lineWidth, 1f);
                    lumiPos = part[part.Count - 1];
                    budget = 0f;
                }
            }
            if (!animating && result.Paths.Count > 0) lumiPos = V(result.Origin);
        }

        // for a closed petal outline, the farthest point from the start is its tip
        static int PetalTip(List<Vector2> pts)
        {
            int best = 0; float d = -1f;
            for (int i = 0; i < pts.Count; i++)
            {
                float m = (pts[i] - pts[0]).sqrMagnitude;
                if (m > d) { d = m; best = i; }
            }
            return best;
        }
    }
}
