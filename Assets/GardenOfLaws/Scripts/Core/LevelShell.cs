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
            UIFactory.Txt(TopBar, "Title", 40, 20, 520, 44,
                "<color=" + Palette.Tag(Palette.PollenGold) + ">Garden of Laws</color>  ·  " + levelTitle, 30, Palette.Moonlight, TextAnchor.MiddleLeft, true);

            chips = new Text[names.Length];
            chipBg = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var bg = UIFactory.Img(TopBar, "Step" + (i + 1), 470 + i * 78, 22, 72, 40, Palette.MossShadow, UIFactory.Rounded);
                chipBg[i] = bg;
                chips[i] = UIFactory.Txt(bg.transform, "T", 0, 0, 72, 40, (i + 1) + " " + names[i], 15, Palette.Dim, TextAnchor.MiddleCenter, true);
                UIFactory.Fill(chips[i].rectTransform);
            }
            Book = BookOfLaws.Create(Canvas, TopBar, 880, 15, LawPages.Load());
        }

        void BuildPanel(UnityAction onHint, UnityAction onRun, UnityAction onNext)
        {
            Panel = UIFactory.Img(Canvas, "Panel", 1180, 30, 710, 1020, Palette.MossShadow, UIFactory.Rounded).rectTransform;
            StepLabel = UIFactory.Txt(Panel, "StepLabel", X, 30, W, 32, "", 22, Palette.LawBlue, TextAnchor.UpperLeft, true);
            Title = UIFactory.Txt(Panel, "Title", X, 62, W, 56, "", 40, Palette.Moonlight, TextAnchor.UpperLeft, true);
            Instr = UIFactory.Txt(Panel, "Instruction", X, 124, W, 120, "", 26, Palette.Moonlight);
            Instr.lineSpacing = 1.1f;

            Kepler = Kepler.Create(Panel, X, 812, W, 140);
            HintBtn = UIFactory.Btn(Panel, "Hint", X, 966, 196, 58, "Ask Kepler", Palette.Bubble, Palette.Moonlight, onHint);
            RunBtn = UIFactory.Btn(Panel, "Run", X + 214, 966, 196, 58, "Run", Palette.LawBlue, Palette.NightSoil, onRun);
            NextBtn = UIFactory.Btn(Panel, "Next", X + 428, 966, 210, 58, "Next  >", Palette.LeafGreen, Palette.NightSoil, onNext);
        }

        /// <summary>Highlights step chips like Level 1: current = blue, done = green.</summary>
        public void SetStep(int oneBased)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                bool cur = i + 1 == oneBased, done = i + 1 < oneBased;
                chipBg[i].color = cur ? Palette.LawBlue : Palette.MossShadow;
                chips[i].color = cur ? Palette.NightSoil : done ? Palette.LeafGreen : Palette.Dim;
            }
        }

        /// <summary>Call after adding drawings to the garden so the banner stays on top.</summary>
        public void BannerToFront() => banner.transform.SetAsLastSibling();

        public void Banner(string text)
        {
            banner.text = text;
            bannerT = 0f;
        }

        void Update()
        {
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
