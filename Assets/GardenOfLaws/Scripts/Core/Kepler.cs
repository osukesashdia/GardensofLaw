// Owl Kepler: the guide. Never gives the answer, only asks.
// Hint ladder (driven by the level script):
//   Glow   -> the drawing marks the gap (FlowerDrawer does this)
//   Ask    -> a short question after 2 failed runs or 30 s idle
//   Nudge  -> wiggles the slider / line to change
//   Fill-in-> partial code, only when the child asks
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class Kepler : MonoBehaviour
    {
        RectTransform owl, bubble;
        Image bubbleImg;
        Text text, label;
        RectTransform[] eyes = new RectTransform[2];
        float blinkTimer = 3f, bounceT = -1f, pulseT = -1f;

        class Wiggle { public RectTransform rt; public float t; public Vector2 home; }
        readonly List<Wiggle> wiggles = new List<Wiggle>();

        public static Kepler Create(Transform parent, float x, float y, float w, float h)
        {
            var root = UIFactory.Rect(parent, "Kepler", x, y, w, h);
            var k = root.gameObject.AddComponent<Kepler>();

            // --- the owl, made from circles (replace with a sprite later) ---
            k.owl = UIFactory.Rect(root, "Owl", 0, h / 2f - 60, 110, 120);
            UIFactory.Img(k.owl, "EarL", 12, 0, 30, 40, Palette.OwlBody, UIFactory.Circle).rectTransform.localRotation = Quaternion.Euler(0, 0, 25);
            UIFactory.Img(k.owl, "EarR", 68, 0, 30, 40, Palette.OwlBody, UIFactory.Circle).rectTransform.localRotation = Quaternion.Euler(0, 0, -25);
            UIFactory.Img(k.owl, "Body", 5, 12, 100, 106, Palette.OwlBody, UIFactory.Circle);
            UIFactory.Img(k.owl, "Belly", 27, 58, 56, 56, Color.Lerp(Palette.OwlBody, Palette.Moonlight, 0.25f), UIFactory.Circle);
            for (int i = 0; i < 2; i++)
            {
                float ex = i == 0 ? 17 : 57;
                var eye = UIFactory.Img(k.owl, "Eye" + i, ex, 28, 36, 36, Palette.Moonlight, UIFactory.Circle).rectTransform;
                UIFactory.Img(eye, "Pupil", 9, 9, 18, 18, Palette.PollenGold, UIFactory.Circle);
                UIFactory.Img(eye, "Dot", 14, 14, 8, 8, Palette.NightSoil, UIFactory.Circle);
                k.eyes[i] = eye;
            }
            UIFactory.Img(k.owl, "Beak", 48, 62, 14, 14, Palette.PollenGold, UIFactory.Circle);

            // --- speech bubble ---
            k.bubbleImg = UIFactory.Img(root, "Bubble", 125, 0, w - 125, h, Palette.Bubble, UIFactory.Rounded);
            k.bubble = k.bubbleImg.rectTransform;
            k.label = UIFactory.Txt(k.bubble, "Name", 22, 12, 480, 26, "Owl Kepler", 20, Palette.LoopPurple, TextAnchor.UpperLeft, true);
            k.text = UIFactory.Txt(k.bubble, "Text", 22, 40, w - 125 - 44, h - 50, "", 25, Palette.Moonlight);
            return k;
        }

        /// <summary>Normal talk.</summary>
        public void Say(string msg)
        {
            text.text = msg;
            label.text = "Owl Kepler";
            label.color = Palette.LoopPurple;
            bubbleImg.color = Palette.Bubble;
            bounceT = 0f;
        }

        /// <summary>A question (hint level "Ask"): bubble pulses so the child notices.
        /// level 1-3 shows which hint this is, so the child sees that hints get bigger.</summary>
        public void Ask(string question, int level = 0)
        {
            text.text = question;
            label.text = level > 0 ? "Owl Kepler asks...   " + Dots(level) : "Owl Kepler asks...";
            Sfx.Play(Sfx.Tick);
            label.color = Palette.PollenGold;
            bounceT = 0f;
            pulseT = 0f;
        }

        /// <summary>Something went wrong in the code (friendly).</summary>
        static string Dots(int level)
        {
            string s = "";
            for (int i = 1; i <= 4; i++) s += i <= level ? "<color=" + Palette.Tag(Palette.PollenGold) + ">●</color> " : "<color=" + Palette.Tag(Palette.Dim) + ">○</color> ";
            return "<size=16>hint " + level + "/4  " + s + "</size>";
        }

        public void Oops(string msg)
        {
            Sfx.Play(Sfx.Oops, 0.7f);
            text.text = msg;
            label.text = "Hmm...";
            label.color = Palette.EmberRed;
            bubbleImg.color = Palette.Bubble;
            bounceT = 0f;
        }

        public void Cheer(string msg)
        {
            Sfx.Play(Sfx.Success, 0.8f);
            text.text = msg;
            label.text = "Hoo-hoo!";
            label.color = Palette.LeafGreen;
            bounceT = 0f;
            pulseT = 0f;
        }

        /// <summary>Hint level "Nudge": wiggle the control the child should change.</summary>
        public void Nudge(RectTransform target)
        {
            if (target == null) return;
            foreach (var w in wiggles) if (w.rt == target) { w.t = 0f; return; }
            wiggles.Add(new Wiggle { rt = target, t = 0f, home = target.anchoredPosition });
        }

        void Update()
        {
            // blink
            blinkTimer -= Time.deltaTime;
            float eyeY = 1f;
            if (blinkTimer < 0f)
            {
                eyeY = 0.1f;
                if (blinkTimer < -0.12f) blinkTimer = Random.Range(2.5f, 5f);
            }
            foreach (var e in eyes) e.localScale = new Vector3(1, eyeY, 1);

            // little hop when talking
            if (bounceT >= 0f)
            {
                bounceT += Time.deltaTime;
                float hop = Mathf.Abs(Mathf.Sin(bounceT * 12f)) * 10f * Mathf.Clamp01(1f - bounceT / 0.6f);
                owl.localPosition = new Vector3(owl.localPosition.x, owl.localPosition.y, 0);
                owl.localScale = Vector3.one * (1f + hop * 0.01f);
                if (bounceT > 0.6f) { bounceT = -1f; owl.localScale = Vector3.one; }
            }

            // bubble pulse for questions
            if (pulseT >= 0f)
            {
                pulseT += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(pulseT / 1.2f) * Mathf.PI * 3f);
                bubbleImg.color = Color.Lerp(Palette.Bubble, Palette.A(Color.Lerp(Palette.Bubble, Palette.PollenGold, 0.35f), 1f), Mathf.Abs(k));
                if (pulseT > 1.2f) { pulseT = -1f; bubbleImg.color = Palette.Bubble; }
            }

            // nudges
            for (int i = wiggles.Count - 1; i >= 0; i--)
            {
                var w = wiggles[i];
                w.t += Time.deltaTime;
                float k = Mathf.Clamp01(1f - w.t / 1.2f);
                w.rt.anchoredPosition = w.home + new Vector2(Mathf.Sin(w.t * 28f) * 10f * k, 0);
                if (w.t > 1.2f) { w.rt.anchoredPosition = w.home; wiggles.RemoveAt(i); }
            }
        }
    }
}
