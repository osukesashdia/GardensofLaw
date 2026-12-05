// One scene for the whole game: a menu with the three levels. Levels are created on demand
// and destroyed when the child goes back to the menu. Levels also work alone in their own scene
// (then GardenHub.Instance is null and the menu button / level links fall back).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class GardenHub : MonoBehaviour
    {
        public static GardenHub Instance { get; private set; }

        GameObject menuRoot, current;
        Text[] pageState;

        static readonly string[] Names = { "Flower", "Snowflake", "Flower Tool" };
        static readonly string[] Teasers =
        {
            "Lumi the firefly draws with light.\nDrag the numbers and watch.",
            "Build a snowflake from\ncode blocks.",
            "Write your own recipe\nand plant a whole garden."
        };

        void Awake()
        {
            Instance = this;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.NightSoil; }
            EnsureEventSystem();

            var cgo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            menuRoot = cgo;

            UIFactory.AddImage(UIFactory.Stretch(cgo.transform, "Background").gameObject, Palette.NightSoil, null);
            var rnd = new System.Random(11);
            for (int i = 0; i < 60; i++)
            {
                float s = 4 + (float)rnd.NextDouble() * 12;
                Color col = i % 6 == 0 ? Palette.PollenGold : Palette.Moonlight;
                UIFactory.Img(cgo.transform, "Star", (float)rnd.NextDouble() * 1900, (float)rnd.NextDouble() * 1060, s, s,
                    Palette.A(col, 0.05f + (float)rnd.NextDouble() * 0.22f), UIFactory.Glow);
            }

            UIFactory.Txt(cgo.transform, "Title", 0, 90, 1920, 100, "Garden of Laws", 84, Palette.PollenGold, TextAnchor.MiddleCenter, true);
            UIFactory.Txt(cgo.transform, "Sub", 0, 200, 1920, 50, "Find the laws hidden in nature. Then write them in Python.", 30, Palette.Moonlight, TextAnchor.MiddleCenter);

            pageState = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int level = i + 1;
                float x = 180 + i * 520;
                var card = UIFactory.Img(cgo.transform, "Card" + level, x, 320, 480, 520, Palette.MossShadow, UIFactory.Rounded);
                card.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => Launch(level));
                UIFactory.Txt(card.transform, "Num", 0, 40, 480, 40, "LEVEL " + level, 28, Palette.LawBlue, TextAnchor.MiddleCenter, true);
                UIFactory.Txt(card.transform, "Name", 0, 90, 480, 70, Names[i], 52, Palette.Moonlight, TextAnchor.MiddleCenter, true);
                UIFactory.Txt(card.transform, "Teaser", 30, 200, 420, 120, Teasers[i], 28, Palette.Moonlight, TextAnchor.UpperCenter);
                pageState[i] = UIFactory.Txt(card.transform, "Page", 0, 360, 480, 40, "", 26, Palette.Dim, TextAnchor.MiddleCenter, true);
                UIFactory.Txt(card.transform, "Play", 0, 440, 480, 50, "Play", 34, Palette.PollenGold, TextAnchor.MiddleCenter, true);
            }

            UIFactory.Btn(cgo.transform, "Reset", 1660, 1000, 220, 50, "Reset progress", Palette.Bubble, Palette.Dim, () => { LawPages.ResetAll(); RefreshCards(); });
            RefreshCards();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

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

        void RefreshCards()
        {
            var pages = LawPages.Load();
            for (int i = 0; i < 3; i++)
            {
                bool found = pages[i].unlocked;
                pageState[i].text = found ? "Law found: " + pages[i].title : "Law not found yet";
                pageState[i].color = found ? Palette.LeafGreen : Palette.Dim;
                pageState[i].fontSize = found ? 22 : 26;
            }
        }

        public void Launch(int level)
        {
            if (current != null) Destroy(current);
            menuRoot.SetActive(false);
            current = new GameObject("Level" + level);
            current.transform.SetParent(transform, false);
            switch (level)
            {
                case 1: current.AddComponent<Level1Game>(); break;
                case 2: current.AddComponent<Level2Game>(); break;
                default: current.AddComponent<Level3Game>(); break;
            }
        }

        public void ShowMenu()
        {
            if (current != null) Destroy(current);
            current = null;
            RefreshCards();
            menuRoot.SetActive(true);
        }

        /// <summary>Go to level 1-3 inside the hub. Returns false when there is no hub (single-level scene).</summary>
        public static bool Go(int level)
        {
            if (Instance == null) return false;
            Instance.Launch(level);
            return true;
        }

        public static bool Back()
        {
            if (Instance == null) return false;
            Instance.ShowMenu();
            return true;
        }

        /// <summary>Adds a small "Menu" button to a level's garden when running inside the hub.</summary>
        public static void AddMenuButton(Transform garden)
        {
            if (Instance == null) return;
            UIFactory.Btn(garden, "MenuBtn", 20, 940, 130, 44, "Menu", Palette.Bubble, Palette.Moonlight, () => Back());
        }
    }
}
