// The screen frame shared by Levels 2 and 3: canvas, garden, top bar with step chips,
// side panel, owl Kepler, three buttons and a banner. (Level 1 keeps its own copy.)
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class LevelShell : MonoBehaviour
    {
        public Transform Canvas;
        public RectTransform Garden, Panel, TopBar;
        public Text StepLabel, Title, Instr;
        public Kepler Kepler;
        public BookOfLaws Book;
        public Button HintBtn, RunBtn, NextBtn;
        public const float X = 36, W = 638;

        Text banner;
        Text[] chips;
        Image[] chipBg;
        float bannerT = -1f;

        public static LevelShell Build(MonoBehaviour host, string levelTitle, string[] stepNames,
                                       UnityAction onHint, UnityAction onRun, UnityAction onNext)
        {
            EnsureEventSystem();
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.NightSoil; }

            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(host.transform, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var s = cgo.AddComponent<LevelShell>();
            s.Canvas = cgo.transform;
            UIFactory.AddImage(UIFactory.Stretch(s.Canvas, "Background").gameObject, Palette.NightSoil, null);

            s.BuildGarden();
            s.BuildTopBar(levelTitle, stepNames);
            s.BuildPanel(onHint, onRun, onNext);
            s.gustRoot = UIFactory.Stretch(s.Garden, "Gust");
            Sfx.StartMusic();
            return s;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var m = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            m.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildGarden()
        {
            Garden = UIFactory.Rect(Canvas, "Garden", 0, 80, 1160, 1000);
            var rnd = new System.Random(7);
            for (int i = 0; i < 46; i++)
            {
                float sz = 4 + (float)rnd.NextDouble() * 10;
                float a = 0.05f + (float)rnd.NextDouble() * 0.22f;
                Color col = i % 6 == 0 ? Palette.PollenGold : Palette.Moonlight;
                UIFactory.Img(Garden, "Star", (float)rnd.NextDouble() * 1140, (float)rnd.NextDouble() * 980, sz, sz, Palette.A(col, a), UIFactory.Glow);
            }
            banner = UIFactory.Txt(Garden, "Banner", 0, 24, 1160, 70, "", 46, Palette.PollenGold, TextAnchor.MiddleCenter, true);
            GardenHub.AddMenuButton(Garden);
        }

        void BuildTopBar(string levelTitle, string[] names)
        {
            TopBar = UIFactory.Rect(Canvas, "TopBar", 0, 0, 1160, 80);
            // Line 1: game name. Line 2: level name. The step chips sit to the right, so nothing overlaps.
            var game = UIFactory.Txt(TopBar, "Game", 40, 6, 300, 36, "Garden of Laws", 28, Palette.PollenGold, TextAnchor.MiddleLeft, true);
            game.horizontalOverflow = HorizontalWrapMode.Overflow;
            var lvl = UIFactory.Txt(TopBar, "Level", 40, 40, 300, 34, levelTitle, 24, Palette.Moonlight, TextAnchor.MiddleLeft, true);
            lvl.horizontalOverflow = HorizontalWrapMode.Overflow;

            chips = new Text[names.Length];
            chipBg = new Image[names.Length];
            chipBtn = new Button[names.Length];
            // chips are as wide as their words (never split a word over two lines)
            const float gap = 8, startX = 320, endX = 868;
            var widths = new float[names.Length];
            float total = 0;
            for (int i = 0; i < names.Length; i++)
            {
                widths[i] = UIFactory.TextWidth((i + 1) + " " + names[i], 17, true) + 26;
                total += widths[i];
            }
            total += gap * (names.Length - 1);
            float scale = total > endX - startX ? (endX - startX) / total : 1f;
            float x = startX;
            for (int i = 0; i < names.Length; i++)
            {
                int stepNo = i + 1;
                float w = widths[i] * scale;
                var b = UIFactory.Btn(TopBar, "Step" + stepNo, x, 20, w, 40, (i + 1) + " " + names[i], Palette.MossShadow, Palette.Dim, () => OnChip(stepNo));
                chipBtn[i] = b;
                chipBg[i] = (Image)b.targetGraphic;
                chips[i] = b.GetComponentInChildren<Text>();
                chips[i].fontSize = 17;
                chips[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                var cb = b.colors; cb.disabledColor = Color.white; b.colors = cb; // a locked chip looks normal, it just can't be clicked
                b.interactable = false;
                x += w + gap * scale;
            }
            Book = BookOfLaws.Create(Canvas, TopBar, 880, 15, LawPages.Load());
        }

        /// <summary>Called when the child clicks a step chip that was already reached (go back / forward).</summary>
        public System.Action<int> StepClicked;
        Button[] chipBtn;
        int furthest = 1, current = 1;

        void OnChip(int stepNo)
        {
            if (stepNo == current || stepNo > furthest) return;
            StepClicked?.Invoke(stepNo);
        }

        /// <summary>The furthest step the child has reached (chips up to it can be clicked).</summary>
        public int Furthest => furthest;

        /// <summary>Restore saved progress: chips up to this step can be clicked.</summary>
        public void SetFurthest(int step) => furthest = Mathf.Clamp(step, 1, chips.Length);

        /// <summary>Small "Music on/off" button (used by the menu and the levels).</summary>
        public static Button AddMusicButton(Transform parent, float x, float y)
        {
            Button b = null;
            b = UIFactory.Btn(parent, "Music", x, y, 220, 50, Sfx.MusicOn ? "Music: on" : "Music: off", Palette.Bubble, Palette.Dim, () =>
            {
                Sfx.MusicOn = !Sfx.MusicOn;
                b.GetComponentInChildren<Text>().text = Sfx.MusicOn ? "Music: on" : "Music: off";
            });
            b.GetComponentInChildren<Text>().fontSize = 22;
            return b;
        }

        // ---------------- wind gust: streaks blow across the garden ----------------
        RectTransform gustRoot;
        class Streak { public RectTransform rt; public Image img; public float speed, y, len, phase; }
        readonly System.Collections.Generic.List<Streak> streaks = new System.Collections.Generic.List<Streak>();
        float gustT = -1f;

        /// <summary>The Shake as a visible wind: white streaks and drifting stars, with a soft whoosh.</summary>
        public void Gust()
        {
            Sfx.Play(Sfx.Whoosh);
            for (int i = gustRoot.childCount - 1; i >= 0; i--) Destroy(gustRoot.GetChild(i).gameObject);
            streaks.Clear();
            var rnd = new System.Random();
            for (int i = 0; i < 28; i++)
            {
                float len = 80 + (float)rnd.NextDouble() * 220;
                var img = UIFactory.Img(gustRoot, "Streak", 0, 0, len, 3 + (float)rnd.NextDouble() * 3, Palette.A(Palette.Moonlight, 0f), UIFactory.Rounded);
                streaks.Add(new Streak
                {
                    rt = img.rectTransform, img = img, len = len,
                    speed = 1300 + (float)rnd.NextDouble() * 900,
                    y = 60 + (float)rnd.NextDouble() * 860,
                    phase = (float)rnd.NextDouble() * 0.5f
                });
            }
            gustRoot.SetAsLastSibling();
            gustT = 0f;
        }

        void UpdateGust()
        {
            if (gustT < 0f) return;
            gustT += Time.deltaTime;
            foreach (var st in streaks)
            {
                float t = gustT - st.phase;
                float x = -st.len + t * st.speed;
                float wave = Mathf.Sin(t * 6f + st.y) * 18f;
                UIFactory.Place(st.rt, x, st.y + wave, st.len, st.rt.sizeDelta.y);
                float a = t < 0 ? 0 : Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(x / 1300f) * Mathf.PI)) * 0.45f;
                st.img.color = Palette.A(Palette.Moonlight, a);
            }
            if (gustT > 2.2f)
            {
                gustT = -1f;
                for (int i = gustRoot.childCount - 1; i >= 0; i--) Destroy(gustRoot.GetChild(i).gameObject);
                streaks.Clear();
            }
        }

        // ---------------- hint 4: the answer, after the child confirms ----------------
        GameObject card;

        public void CloseCard() { if (card != null) Destroy(card); card = null; }
        public bool CardOpen => card != null;

        RectTransform NewCard(float h)
        {
            CloseCard();
            var c = UIFactory.Img(Garden, "AnswerCard", 170, 960 - h - 70, 820, h, Color.Lerp(Palette.MossShadow, Palette.PollenGold, 0.12f), UIFactory.Rounded);
            c.raycastTarget = true;
            UIFactory.Img(c.transform, "Edge", 0, 0, 820, 6, Palette.PollenGold, UIFactory.Rounded);
            card = c.gameObject;
            card.transform.SetAsLastSibling();
            return c.rectTransform;
        }

        /// <summary>Hint 4, step 1: ask first. "Let me think" closes the card; "Show me" calls onShow.</summary>
        public void ConfirmAnswer(System.Action onShow, System.Action onThink = null)
        {
            Sfx.Play(Sfx.Tick);
            string q = "<b>Do you want to see the answer?</b>\nYou can think a little more, or I can show you an example to copy.";
            float qh = Mathf.Ceil(UIFactory.TextHeight(q, 26, 748)) + 6;
            var c = NewCard(26 + qh + 16 + 60 + 24);
            UIFactory.Txt(c, "Q", 36, 26, 748, qh, q, 26, Palette.Moonlight);
            float by = 26 + qh + 16;
            UIFactory.Btn(c, "Think", 36, by, 300, 60, "Let me think more", Palette.LeafGreen, Palette.NightSoil, () => { Sfx.Play(Sfx.Click); CloseCard(); onThink?.Invoke(); });
            UIFactory.Btn(c, "Show", 356, by, 260, 60, "Show me", Palette.PollenGold, Palette.NightSoil, () => { Sfx.Play(Sfx.Click); CloseCard(); onShow?.Invoke(); });
        }

        /// <summary>Hint 4, step 2: the answer as an example. The child copies it in by themselves.</summary>
        public void ShowAnswer(string how, string code)
        {
            Sfx.Play(Sfx.Unlock, 0.5f);
            // everything is stacked top to bottom, each part as tall as its text, so nothing can overlap
            const float pad = 36, innerW = 820 - 2 * pad;
            float howH = Mathf.Ceil(UIFactory.TextHeight(how, 24, innerW)) + 6;
            int lines = string.IsNullOrEmpty(code) ? 0 : code.Split('\n').Length;
            float codeH = lines > 0 ? lines * 34 + 24 : 0;
            float y = 22;
            float yHead = y; y += 40;
            float yHow = y; y += howH + 12;
            float yCode = y; if (lines > 0) y += codeH + 16;
            float yBtn = y; y += 56 + 22;

            var c = NewCard(y);
            var head = UIFactory.Txt(c, "Head", pad, yHead, innerW, 36, "Kepler's answer", 26, Palette.PollenGold, TextAnchor.UpperLeft, true);
            head.font = UIFactory.Fun;
            UIFactory.Txt(c, "How", pad, yHow, innerW, howH, how, 24, Palette.Moonlight);
            if (lines > 0)
            {
                var bg = UIFactory.Img(c, "CodeBg", pad, yCode, innerW, codeH, Palette.CodeBg, UIFactory.Rounded);
                var code2 = UIFactory.Txt(bg.transform, "Code", 20, 12, innerW - 40, codeH - 24, code, 26, Palette.LawBlue, TextAnchor.UpperLeft, true);
                code2.horizontalOverflow = HorizontalWrapMode.Overflow;
                code2.lineSpacing = 1.05f;
            }
            UIFactory.Btn(c, "Ok", 820 - pad - 160, yBtn, 160, 56, "Got it", Palette.LeafGreen, Palette.NightSoil, () => { Sfx.Play(Sfx.Click); CloseCard(); });
        }

        // ---------------- hint button glow: "a bigger hint is waiting" ----------------
        float hintGlowT = -1f;
        public void GlowHintButton(bool on) { hintGlowT = on ? 0f : -1f; if (!on) ((Image)HintBtn.targetGraphic).color = Palette.Bubble; }

        // ---------------- showcase: everything fades except the child's art ----------------
        public bool InShowcase { get; private set; }

        /// <summary>Hide the panel and top bar, show the child's art alone with a title, then call done.</summary>
        public void Showcase(string title, float seconds, System.Action done, bool keepOpen = false)
        {
            StartCoroutine(ShowcaseRoutine(title, seconds, done, keepOpen));
        }

        System.Collections.IEnumerator ShowcaseRoutine(string title, float seconds, System.Action done, bool keepOpen)
        {
            InShowcase = true;
            var fadeGroups = new[] { Panel, TopBar };
            var groups = new System.Collections.Generic.List<CanvasGroup>();
            foreach (var g in fadeGroups)
            {
                var cg = g.GetComponent<CanvasGroup>();
                if (cg == null) cg = g.gameObject.AddComponent<CanvasGroup>();
                groups.Add(cg);
            }
            var menu = Garden.Find("MenuBtn");
            if (menu != null) menu.gameObject.SetActive(false);
            Sfx.Play(Sfx.Success);
            float t = 0;
            Vector2 home = Garden.anchoredPosition;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, t / 0.8f);
                foreach (var cg in groups) cg.alpha = 1f - k;
                Garden.anchoredPosition = Vector2.Lerp(home, home + new Vector2(380, 0), k); // the art moves to the middle of the screen
                yield return null;
            }
            foreach (var cg in groups) { cg.blocksRaycasts = false; }
            banner.text = title;
            banner.color = Palette.PollenGold;
            banner.rectTransform.localScale = Vector3.one;
            bannerT = -1f;
            BannerToFront();
            yield return new WaitForSeconds(seconds);
            if (keepOpen) { done?.Invoke(); yield break; }
            t = 0;
            var gcg = Garden.GetComponent<CanvasGroup>();
            if (gcg == null) gcg = Garden.gameObject.AddComponent<CanvasGroup>();
            while (t < 0.8f) { t += Time.deltaTime; gcg.alpha = 1f - t / 0.8f; yield return null; }
            done?.Invoke();
        }

        /// <summary>Undo Showcase (used when the child stays in the level).</summary>
        public void EndShowcase()
        {
            StopAllCoroutines();
            InShowcase = false;
            foreach (var g in new[] { Panel, TopBar })
            {
                var cg = g.GetComponent<CanvasGroup>();
                if (cg != null) { cg.alpha = 1; cg.blocksRaycasts = true; }
            }
            var gcg = Garden.GetComponent<CanvasGroup>();
            if (gcg != null) gcg.alpha = 1;
            Garden.anchoredPosition = new Vector2(580, -580);
            var menu = Garden.Find("MenuBtn");
            if (menu != null) menu.gameObject.SetActive(true);
            banner.text = "";
        }

        void BuildPanel(UnityAction onHint, UnityAction onRun, UnityAction onNext)
        {
            Panel = UIFactory.Img(Canvas, "Panel", 1180, 30, 710, 1020, Palette.MossShadow, UIFactory.Rounded).rectTransform;
            StepLabel = UIFactory.Txt(Panel, "StepLabel", X, 30, W, 32, "", 22, Palette.LawBlue, TextAnchor.UpperLeft, true);
            Title = UIFactory.Txt(Panel, "Title", X, 62, W, 56, "", 40, Palette.Moonlight, TextAnchor.UpperLeft, true);
            Instr = UIFactory.Txt(Panel, "Instruction", X, 124, W, 120, "", 26, Palette.Moonlight);
            Instr.lineSpacing = 1.1f;
            // long instructions shrink to fit their box instead of running into the code below
            Instr.resizeTextForBestFit = true;
            Instr.resizeTextMinSize = 18;
            Instr.resizeTextMaxSize = 26;
            Instr.verticalOverflow = VerticalWrapMode.Truncate;

            Kepler = Kepler.Create(Panel, X, 812, W, 140);
            HintBtn = UIFactory.Btn(Panel, "Hint", X, 966, 196, 58, "Ask Kepler", Palette.Bubble, Palette.Moonlight, onHint);
            RunBtn = UIFactory.Btn(Panel, "Run", X + 214, 966, 196, 58, "Run", Palette.LawBlue, Palette.NightSoil, onRun);
            NextBtn = UIFactory.Btn(Panel, "Next", X + 428, 966, 210, 58, "Next  >", Palette.LeafGreen, Palette.NightSoil, onNext);
            HintBtn.onClick.AddListener(() => { GlowHintButton(false); Sfx.Play(Sfx.Click); });
            RunBtn.onClick.AddListener(() => Sfx.Play(Sfx.Click));
            NextBtn.onClick.AddListener(() => Sfx.Play(Sfx.Click));
        }

        /// <summary>Set the green button's text, shrinking it so it stays on one line.</summary>
        public void SetNextLabel(string text)
        {
            var t = NextBtn.GetComponentInChildren<Text>();
            t.text = text;
            UIFactory.FitLabel(t, 210 - 18, 26);
        }

        /// <summary>Highlights step chips: current = blue, reached = green (clickable to look back).</summary>
        public void SetStep(int oneBased)
        {
            current = oneBased;
            furthest = Mathf.Max(furthest, oneBased);
            for (int i = 0; i < chips.Length; i++)
            {
                bool cur = i + 1 == oneBased, reached = i + 1 <= furthest;
                chipBg[i].color = cur ? Palette.LawBlue : reached ? Color.Lerp(Palette.MossShadow, Palette.LeafGreen, 0.18f) : Palette.MossShadow;
                chips[i].color = cur ? Palette.NightSoil : reached ? Palette.LeafGreen : Palette.Dim;
                chipBtn[i].interactable = reached && !cur;
            }
        }

        /// <summary>True when the step was already passed once (the child came back to look at it).</summary>
        public bool IsRevisit(int oneBased) => oneBased < furthest;

        /// <summary>Call after adding drawings to the garden so the banner stays on top.</summary>
        public void BannerToFront() => banner.transform.SetAsLastSibling();

        public void Banner(string text)
        {
            banner.text = text;
            bannerT = 0f;
        }

        void Update()
        {
            UpdateGust();
            if (hintGlowT >= 0f)
            {
                hintGlowT += Time.deltaTime;
                float k = 0.5f + 0.5f * Mathf.Sin(hintGlowT * 5f);
                ((Image)HintBtn.targetGraphic).color = Color.Lerp(Palette.Bubble, Palette.PollenGold, 0.65f * k);
            }
            if (bannerT >= 0f)
            {
                bannerT += Time.deltaTime;
                float a = bannerT < 0.2f ? bannerT / 0.2f : Mathf.Clamp01(1f - (bannerT - 1.4f) / 0.6f);
                banner.color = Palette.A(Palette.PollenGold, a);
                banner.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0, 0.2f - bannerT) * 1.5f);
                if (bannerT > 2f) bannerT = -1f;
            }
        }
    }
}
