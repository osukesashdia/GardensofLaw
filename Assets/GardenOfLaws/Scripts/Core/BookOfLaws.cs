// Book of Laws: each law found unlocks a page with its Python name.
// The name of the law is shown only AFTER the child discovers it.
// A page = big playful title, a drawing, what it means, new words, and the code with notes.
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class BookOfLaws : MonoBehaviour
    {
        public class Page
        {
            public string lockedHint;   // what you see before discovery
            public string title;        // named only after discovery
            public string subtitle;     // the law in one sentence
            public string body;
            public string[] words;      // pairs: word, meaning
            public string python;
            public bool unlocked;
        }

        public Page[] pages;
        Button openButton;
        Text openLabel;
        GameObject overlay;
        RectTransform pageRt, stamp;
        Text pageTitle, pageSub, pageBody, pageWords, pageCode, pageNum;
        GameObject[] art;
        GameObject lockedArt;
        int shown, fresh = -1;
        float glowT = -1f, popT = -1f;
        Image openImg;

        public static BookOfLaws Create(Transform canvas, Transform topBar, float bx, float by, Page[] pages)
        {
            var go = new GameObject("BookOfLaws", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var b = go.AddComponent<BookOfLaws>();
            b.pages = pages;

            b.openButton = UIFactory.Btn(topBar, "BookButton", bx, by, 260, 50, "", Color.Lerp(Palette.MossShadow, Palette.PollenGold, 0.18f), Palette.PollenGold, b.Open);
            b.openImg = (Image)b.openButton.targetGraphic;
            b.openLabel = b.openButton.GetComponentInChildren<Text>();
            b.openLabel.fontSize = 24;

            // overlay
            var ov = UIFactory.Stretch(canvas, "BookOverlay");
            var dim = UIFactory.AddImage(ov.gameObject, new Color(0, 0, 0, 0.78f), null);
            dim.raycastTarget = true; // block clicks behind
            b.overlay = ov.gameObject;

            var page = UIFactory.Rect(ov, "Page", 0, 0, 1280, 800);
            page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = Vector2.zero;
            b.pageRt = page;
            UIFactory.AddImage(page.gameObject, Palette.MossShadow, UIFactory.Rounded);
            UIFactory.Img(page, "Spine", 618, 30, 4, 740, Palette.A(Palette.PollenGold, 0.35f));

            // ---- left page: number, title, the law in a sentence, a drawing ----
            b.pageNum = UIFactory.Txt(page, "PageNum", 50, 34, 540, 30, "", 20, Palette.Dim, TextAnchor.UpperLeft, true);
            b.pageTitle = UIFactory.Txt(page, "LawTitle", 46, 66, 560, 80, "", 50, Palette.PollenGold, TextAnchor.UpperLeft, true);
            b.pageTitle.font = UIFactory.Fun;
            b.pageSub = UIFactory.Txt(page, "LawSub", 50, 150, 540, 90, "", 27, Palette.Moonlight, TextAnchor.UpperLeft);
            b.pageSub.fontStyle = FontStyle.Italic;
            var artArea = UIFactory.Rect(page, "Art", 50, 250, 540, 440);
            b.art = new[] { ArtFlower(artArea), ArtSnowflake(artArea), ArtSeeds(artArea) };
            b.lockedArt = UIFactory.Txt(artArea, "Locked", 0, 0, 540, 440, "?", 160, Palette.A(Palette.Dim, 0.4f), TextAnchor.MiddleCenter, true).gameObject;

            // ---- right page: what it means, new words, the code ----
            b.pageBody = UIFactory.Txt(page, "LawBody", 660, 40, 570, 190, "", 25, Palette.Moonlight);
            b.pageBody.lineSpacing = 1.1f;
            UIFactory.Txt(page, "WordsLabel", 660, 238, 570, 30, "New words", 22, Palette.LeafGreen, TextAnchor.UpperLeft, true).font = UIFactory.Fun;
            b.pageWords = UIFactory.Txt(page, "Words", 660, 272, 570, 170, "", 23, Palette.Moonlight);
            b.pageWords.lineSpacing = 1.05f;
            UIFactory.Txt(page, "PyLabel", 660, 446, 570, 30, "In Python", 22, Palette.LawBlue, TextAnchor.UpperLeft, true).font = UIFactory.Fun;
            var codeBg = UIFactory.Img(page, "CodeBg", 660, 480, 570, 210, Palette.CodeBg, UIFactory.Rounded);
            b.pageCode = UIFactory.Txt(codeBg.transform, "Code", 22, 16, 530, 180, "", 23, Palette.Moonlight, TextAnchor.UpperLeft, false);
            b.pageCode.horizontalOverflow = HorizontalWrapMode.Overflow;
            b.pageCode.lineSpacing = 1.1f;

            // "NEW LAW!" stamp for a page just found
            var st = UIFactory.Img(page, "Stamp", 400, 26, 200, 60, Palette.A(Palette.LeafGreen, 0.9f), UIFactory.Rounded);
            var stt = UIFactory.Txt(st.transform, "T", 0, 0, 200, 60, "NEW LAW!", 28, Palette.NightSoil, TextAnchor.MiddleCenter, true);
            stt.font = UIFactory.Fun;
            UIFactory.Fill(stt.rectTransform);
            b.stamp = st.rectTransform;
            b.stamp.localRotation = Quaternion.Euler(0, 0, -8);

            UIFactory.Btn(page, "Close", 1070, 716, 160, 54, "Close", Palette.LawBlue, Palette.NightSoil, b.Close);
            if (pages.Length > 1)
            {
                UIFactory.Btn(page, "Prev", 50, 716, 70, 54, "<", Palette.Bubble, Palette.Moonlight, () => b.Turn(-1));
                UIFactory.Btn(page, "NextPage", 134, 716, 70, 54, ">", Palette.Bubble, Palette.Moonlight, () => b.Turn(1));
            }
            b.overlay.SetActive(false);
            b.Refresh();
            return b;
        }

        // ---------------- drawings ----------------
        static GameObject ArtFlower(RectTransform area)
        {
            var r = UIFactory.Rect(area, "ArtFlower", 0, 0, 540, 440);
            var d = FlowerDrawer.Create(r, Vector2.zero);
            d.petalLength = 150f;
            d.Show(6, 60f, false);
            return r.gameObject;
        }

        static GameObject ArtSnowflake(RectTransform area)
        {
            var r = UIFactory.Rect(area, "ArtSnowflake", 0, 0, 540, 440);
            var lg = UIFactory.Stretch(r, "Lines").gameObject.AddComponent<LineGraphic>();
            lg.raycastTarget = false;
            Color c = Color.Lerp(Palette.Moonlight, Palette.LawBlue, 0.25f);
            for (int a = 0; a < 6; a++)
            {
                float h = (90 + a * 60) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(h), Mathf.Sin(h));
                lg.AddGlowStroke(new[] { Vector2.zero, dir * 180 }, c, 5f, 0.8f);
                for (int b = 1; b <= 3; b++)
                {
                    Vector2 p = dir * (45 * b);
                    float len = 42 - b * 6;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float hb = h + side * 45 * Mathf.Deg2Rad;
                        lg.AddGlowStroke(new[] { p, p + new Vector2(Mathf.Cos(hb), Mathf.Sin(hb)) * len }, c, 4f, 0.6f);
                    }
                }
            }
            return r.gameObject;
        }

        static GameObject ArtSeeds(RectTransform area)
        {
            var r = UIFactory.Rect(area, "ArtSeeds", 0, 0, 540, 440);
            int[] ns = { 3, 5, 7 };
            for (int i = 0; i < 3; i++)
            {
                var cell = UIFactory.Rect(r, "Plot" + i, i * 180, 60, 180, 260);
                var d = FlowerDrawer.Create(cell, Vector2.zero);
                d.petalLength = 62f;
                d.lineWidth = 4f;
                d.Show(ns[i], 360f / ns[i], false);
                UIFactory.Img(r, "Soil", i * 180 + 30, 330, 120, 22, Palette.A(Palette.Dim, 0.35f), UIFactory.Circle);
                var t = UIFactory.Txt(r, "Label", i * 180, 360, 180, 40, "flower(" + ns[i] + ", 30)", 20, Palette.LeafGreen, TextAnchor.MiddleCenter, true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return r.gameObject;
        }

        // ---------------- open / turn pages ----------------
        public void Unlock(int index)
        {
            pages[index].unlocked = true;
            shown = index;
            fresh = index;
            glowT = 0f;
            Sfx.Play(Sfx.Unlock);
            Refresh();
        }

        public void Open()
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            ShowPage(shown);
            if (fresh == shown) { popT = 0f; Sfx.Play(Sfx.Unlock, 0.6f); }
            else Sfx.Play(Sfx.Click);
        }

        public void OpenPage(int i) { shown = Mathf.Clamp(i, 0, pages.Length - 1); Open(); }

        public void Close() { overlay.SetActive(false); fresh = -1; }

        void Turn(int d)
        {
            shown = Mathf.Clamp(shown + d, 0, pages.Length - 1);
            Sfx.Play(Sfx.Tick);
            ShowPage(shown);
        }
        public bool IsOpen => overlay != null && overlay.activeSelf;

        void ShowPage(int i)
        {
            var p = pages[i];
            pageNum.text = "BOOK OF LAWS  ·  PAGE " + (i + 1) + " OF " + pages.Length;
            for (int k = 0; k < art.Length; k++) art[k].SetActive(p.unlocked && k == i);
            lockedArt.SetActive(!p.unlocked);
            stamp.gameObject.SetActive(p.unlocked && i == fresh);
            pageTitle.font = UIFactory.Fun;
            if (p.unlocked)
            {
                pageTitle.text = p.title;
                pageSub.text = p.subtitle;
                pageBody.text = p.body;
                pageWords.text = Words(p.words);
                pageCode.text = p.python;
            }
            else
            {
                pageTitle.text = "? ? ?";
                pageSub.text = "";
                pageBody.text = "<color=" + Palette.Tag(Palette.Dim) + ">" + p.lockedHint + "</color>";
                pageWords.text = "";
                pageCode.text = "<color=" + Palette.Tag(Palette.Dim) + ">?</color>";
            }
            UIFactory.FitLabel(pageTitle, 550, 50);   // a long title shrinks instead of running into the line below
        }

        static string Words(string[] w)
        {
            if (w == null) return "";
            var sb = new System.Text.StringBuilder();
            string green = Palette.Tag(Palette.LeafGreen), dim = Palette.Tag(Palette.Dim);
            for (int i = 0; i + 1 < w.Length; i += 2)
                sb.Append("<color=" + green + "><b>" + w[i] + "</b></color>  <color=" + dim + ">·</color>  " + w[i + 1] + "\n");
            return sb.ToString().TrimEnd('\n');
        }

        void Refresh()
        {
            int found = 0;
            foreach (var p in pages) if (p.unlocked) found++;
            openLabel.text = "Book of Laws  " + found + "/" + pages.Length;
        }

        void Update()
        {
            if (glowT >= 0f)
            {
                glowT += Time.deltaTime;
                float k = Mathf.Abs(Mathf.Sin(glowT * 5f));
                openImg.color = Color.Lerp(Color.Lerp(Palette.MossShadow, Palette.PollenGold, 0.18f), Palette.PollenGold, k * 0.7f);
                openButton.transform.localScale = Vector3.one * (1f + 0.08f * k * Mathf.Clamp01(1f - glowT / 4f));
                if (glowT > 4f) { glowT = -1f; openImg.color = Color.Lerp(Palette.MossShadow, Palette.PollenGold, 0.18f); openButton.transform.localScale = Vector3.one; }
            }
            if (popT >= 0f)
            {
                popT += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(popT / 0.5f);
                // ease-out with a little overshoot
                float s = 1f + 0.12f * Mathf.Sin(t * Mathf.PI) - 0.3f * (1f - t) * (1f - t);
                pageRt.localScale = Vector3.one * s;
                stamp.localScale = Vector3.one * (1f + 1.5f * (1f - Mathf.Clamp01(popT / 0.35f)));
                if (popT > 0.5f) { popT = -1f; pageRt.localScale = Vector3.one; stamp.localScale = Vector3.one; }
            }
        }
    }
}
