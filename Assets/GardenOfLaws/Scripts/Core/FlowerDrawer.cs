// Lumi the firefly draws the flower. Its glowing trail IS the drawing.
// Program that Lumi runs:
//     for i in range(n):
//         petal()
//         turn(angle)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class FlowerDrawer : MonoBehaviour
    {
        public enum Shape { Closed, Gap, Overlap, AroundAgain }

        // ---- settings ----
        public float petalLength = 290f;
        public float petalWidthRatio = 0.42f;
        public float lineWidth = 5f;
        public Color petalColor = Palette.PetalRose;
        public bool showGap = true;
        public float secondsPerPetal = 0.22f;

        // ---- state ----
        public int N { get; private set; } = 6;
        public float Angle { get; private set; } = 60f;
        public Shape Current => Classify(N, Angle);
        public bool IsAnimating => animating;

        const int PtsPerPetal = 48;
        const float StartHeading = 90f; // Lumi starts facing up

        RectTransform root;
        LineGraphic petals, gapLine;
        RectTransform lumi;
        Image lumiGlow;
        Vector2 lumiPos;
        bool animating;
        float animT;
        Action onDone;
        float flashT = -1f;
        Color flashColor;
        float shakeT = -1f;
        Vector2 rootHome;

        public static FlowerDrawer Create(RectTransform garden, Vector2 centerOffset)
        {
            var rootRt = UIFactory.Stretch(garden, "Flower");
            rootRt.anchoredPosition = centerOffset;
            var d = rootRt.gameObject.AddComponent<FlowerDrawer>();
            d.root = rootRt;
            d.rootHome = centerOffset;

            var gapGo = UIFactory.Stretch(rootRt, "GapMarks").gameObject;
            d.gapLine = gapGo.AddComponent<LineGraphic>();
            d.gapLine.raycastTarget = false;

            var petalGo = UIFactory.Stretch(rootRt, "Trail").gameObject;
            d.petals = petalGo.AddComponent<LineGraphic>();
            d.petals.raycastTarget = false;

            // Lumi: a gold light with a soft glow
            d.lumi = UIFactory.Rect(rootRt, "Lumi", 0, 0, 30, 30);
            d.lumi.anchorMin = d.lumi.anchorMax = new Vector2(0.5f, 0.5f);
            d.lumiGlow = UIFactory.Img(d.lumi, "Glow", -45, -45, 120, 120, Palette.A(Palette.PollenGold, 0.55f), UIFactory.Glow);
            UIFactory.Img(d.lumi, "Body", 0, 0, 30, 30, Palette.PollenGold, UIFactory.Circle);
            UIFactory.Img(d.lumi, "Core", 8, 8, 14, 14, Color.Lerp(Palette.PollenGold, Color.white, 0.7f), UIFactory.Circle);
            return d;
        }

        public static Shape Classify(int n, float angle)
        {
            float total = n * angle;
            if (Mathf.Abs(total - 360f) < 0.01f) return Shape.Closed;
            if (total < 360f) return Shape.Gap;
            float rem = Mathf.Repeat(total, 360f);
            if (rem < 0.01f || rem > 359.99f) return Shape.AroundAgain;
            return Shape.Overlap;
        }

        /// <summary>Run Lumi's program with these values.</summary>
        public void Show(int n, float angle, bool animate, Action done = null)
        {
            N = Mathf.Max(1, n);
            Angle = angle;
            onDone = done;
            animating = animate;
            animT = 0f;
            Redraw();
            if (!animate) { var cb = onDone; onDone = null; cb?.Invoke(); }
        }

        public void Flash(Color c) { flashColor = c; flashT = 0f; }
        public void Shake() { shakeT = 0f; }

        void Update()
        {
            bool dirty = false;
            if (animating)
            {
                animT += Time.deltaTime;
                if (animT >= secondsPerPetal * N + 0.05f)
                {
                    animating = false;
                    var cb = onDone; onDone = null;
                    Redraw();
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

            // gap marks pulse (Kepler's "Glow" hint)
            if (gapLine != null)
                gapLine.color = new Color(1f, 1f, 1f, 0.8f + 0.2f * Mathf.Sin(Time.time * 4f));

            // Lumi breathes and bobs a little
            float bob = animating ? 0f : Mathf.Sin(Time.time * 2.2f) * 4f;
            lumi.anchoredPosition = lumiPos + new Vector2(0, bob);
            float s = 1f + Mathf.Sin(Time.time * 3f) * 0.08f;
            lumiGlow.rectTransform.localScale = new Vector3(s, s, 1);

            // wind shake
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
            petals.Clear();
            gapLine.Clear();

            Color col = petalColor;
            if (flashT >= 0f)
            {
                float k = Mathf.Sin(Mathf.Clamp01(flashT / 1.4f) * Mathf.PI);
                col = Color.Lerp(petalColor, flashColor, k);
            }

            float L = petalLength;
            float W = L * petalWidthRatio;
            int totalPts = N * PtsPerPetal;
            int reveal = animating ? Mathf.FloorToInt(animT / secondsPerPetal * PtsPerPetal) : totalPts;

            float heading = StartHeading;
            lumiPos = Vector2.zero;
            var pts = new List<Vector2>(PtsPerPetal + 1);
            for (int i = 0; i < N; i++)
            {
                int left = reveal - i * PtsPerPetal;
                if (left <= 0) break;
                PetalPoints(heading, L, W, pts);
                int count = Mathf.Min(left + 1, pts.Count);
                // the newest petal (being drawn) is brighter: "current line" feel
                petals.AddGlowStroke(pts, col, lineWidth, 1f, count, count == pts.Count);
                lumiPos = pts[count - 1];
                heading += Angle; // turn(angle)
            }

            if (animating) return;
            lumiPos = Vector2.zero;

            float R = L + 36f;
            var shape = Current;
            if (shape == Shape.Closed)
            {
                // a faint full circle: "Lumi came all the way around"
                gapLine.AddStroke(Arc(0, 360, R), Palette.A(Palette.LeafGreen, 0.45f), 3f);
            }
            else if (showGap)
            {
                float total = N * Angle;
                if (shape == Shape.Gap)
                {
                    gapLine.AddGlowStroke(Arc(StartHeading + total, StartHeading + 360f, R), Palette.EmberRed, 6f, 1f);
                    // mark both edges of the gap
                    gapLine.AddGlowStroke(Ray(StartHeading + total, L * 0.15f, R + 14), Palette.EmberRed, 4f, 0.6f);
                    gapLine.AddGlowStroke(Ray(StartHeading, L * 0.15f, R + 14), Palette.EmberRed, 4f, 0.6f);
                }
                else
                {
                    // overlap: the part that went past a full turn
                    float extra = Mathf.Min(total - 360f, 360f);
                    if (shape == Shape.AroundAgain) extra = 360f;
                    gapLine.AddGlowStroke(Arc(StartHeading, StartHeading + extra, R + 14), Palette.EmberRed, 6f, 1f);
                    gapLine.AddStroke(Arc(StartHeading, StartHeading + extra, R - 2), Palette.A(Palette.EmberRed, 0.5f), 3f);
                }
            }
        }

        static void PetalPoints(float headingDeg, float L, float W, List<Vector2> outPts)
        {
            outPts.Clear();
            float h = headingDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(h), Mathf.Sin(h));
            Vector2 side = new Vector2(-dir.y, dir.x);
            int half = PtsPerPetal / 2;
            for (int k = 0; k <= half; k++)          // out along the left edge
            {
                float t = (float)k / half;
                outPts.Add(dir * (t * L) + side * (W * 0.5f * Mathf.Sin(Mathf.PI * t)));
            }
            for (int k = half - 1; k >= 0; k--)      // back along the right edge
            {
                float t = (float)k / half;
                outPts.Add(dir * (t * L) - side * (W * 0.5f * Mathf.Sin(Mathf.PI * t)));
            }
        }

        static List<Vector2> Arc(float fromDeg, float toDeg, float r)
        {
            var list = new List<Vector2>();
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(toDeg - fromDeg) / 2f));
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, (float)i / steps) * Mathf.Deg2Rad;
                list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return list;
        }

        static List<Vector2> Ray(float deg, float r0, float r1)
        {
            float a = deg * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return new List<Vector2> { d * r0, d * r1 };
        }
    }
}
