// Book of Laws: each law found unlocks a page with its Python name.
// The name of the law is shown only AFTER the child discovers it.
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
            public string body;
            public string python;
            public bool unlocked;
        }

        public Page[] pages;
        Button openButton;
        Text openLabel;
        GameObject overlay;
        Text pageTitle, pageBody, pageCode, pageNum;
        int shown;
        float glowT = -1f;
        Image openImg;

        public static BookOfLaws Create(Transform canvas, Transform topBar, float bx, float by, Page[] pages)
        {
            var go = new GameObject("BookOfLaws", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var b = go.AddComponent<BookOfLaws>();
            b.pages = pages;

            b.openButton = UIFactory.Btn(topBar, "BookButton", bx, by, 260, 50, "", Palette.MossShadow, Palette.PollenGold, b.Open);
            b.openImg = (Image)b.openButton.targetGraphic;
            b.openLabel = b.openButton.GetComponentInChildren<Text>();
            b.openLabel.fontSize = 22;

            // overlay
            var ov = UIFactory.Stretch(canvas, "BookOverlay");
            var dim = UIFactory.AddImage(ov.gameObject, new Color(0, 0, 0, 0.72f), null);
            dim.raycastTarget = true; // block clicks behind
            b.overlay = ov.gameObject;

            var page = UIFactory.Rect(ov, "Page", 0, 0, 980, 640);
            page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = Vector2.zero;
            UIFactory.AddImage(page.gameObject, Palette.MossShadow, UIFactory.Rounded);
            UIFactory.Img(page, "Spine", 488, 30, 4, 580, Palette.A(Palette.PollenGold, 0.4f));

            UIFactory.Txt(page, "BookTitle", 50, 34, 420, 40, "Book of Laws", 34, Palette.PollenGold, TextAnchor.UpperLeft, true);
            b.pageNum = UIFactory.Txt(page, "PageNum", 50, 84, 420, 30, "", 22, Palette.Dim);
            b.pageTitle = UIFactory.Txt(page, "LawTitle", 50, 140, 410, 120, "", 40, Palette.Moonlight, TextAnchor.UpperLeft, true);
            b.pageBody = UIFactory.Txt(page, "LawBody", 530, 50, 400, 330, "", 26, Palette.Moonlight);
            UIFactory.Txt(page, "PyLabel", 530, 400, 400, 30, "In Python", 22, Palette.Dim);
            var codeBg = UIFactory.Img(page, "CodeBg", 530, 436, 400, 80, Palette.CodeBg, UIFactory.Rounded);
            b.pageCode = UIFactory.Txt(codeBg.transform, "Code", 0, 0, 400, 80, "", 32, Palette.LawBlue, TextAnchor.MiddleCenter, true);
            UIFactory.Fill(b.pageCode.rectTransform);

            UIFactory.Btn(page, "Close", 780, 560, 160, 54, "Close", Palette.LawBlue, Palette.NightSoil, b.Close);
            if (pages.Length > 1)
            {
                UIFactory.Btn(page, "Prev", 50, 560, 70, 54, "<", Palette.Bubble, Palette.Moonlight, () => b.Turn(-1));
                UIFactory.Btn(page, "NextPage", 134, 560, 70, 54, ">", Palette.Bubble, Palette.Moonlight, () => b.Turn(1));
            }
            b.overlay.SetActive(false);
            b.Refresh();
            return b;
        }

        public void Unlock(int index)
        {
            pages[index].unlocked = true;
            shown = index;
            glowT = 0f;
            Refresh();
        }

        public void Open()
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            ShowPage(shown);
        }

        public void Close() => overlay.SetActive(false);

        void Turn(int d)
        {
            shown = Mathf.Clamp(shown + d, 0, pages.Length - 1);
            ShowPage(shown);
        }
        public bool IsOpen => overlay != null && overlay.activeSelf;

        void ShowPage(int i)
        {
            var p = pages[i];
            pageNum.text = "Page " + (i + 1) + " of " + pages.Length;
            if (p.unlocked)
            {
                pageTitle.text = p.title;
                pageBody.text = p.body;
                pageCode.text = p.python;
            }
            else
            {
                pageTitle.text = "? ? ?";
                pageBody.text = "<color=" + Palette.Tag(Palette.Dim) + ">" + p.lockedHint + "</color>";
                pageCode.text = "?";
            }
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
                openImg.color = Color.Lerp(Palette.MossShadow, Palette.A(Palette.PollenGold, 1f), k * 0.6f);
                if (glowT > 4f) { glowT = -1f; openImg.color = Palette.MossShadow; }
            }
        }
    }
}
