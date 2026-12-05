// LEVEL 1 · FLOWER  (variable, loop)
// Step 1 Petals : drag n, the number of petals follows.
// Step 2 Close  : drag the turn until the flower closes with no gap.
// Step 3 Wind   : the Shake changes n (5, then 8). The old turn breaks.
// Step 4 Law    : type ONE expression in turn( ) that closes every flower (n = 3, 5, 8, 12).
// Step 5 Free   : any petal count and colour, drawn with the child's own law.
//
// The whole screen is built from code in Awake(), so the scene only needs
// one GameObject with this component (use the menu: Garden of Laws > Create Level 1 Scene).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class Level1Game : MonoBehaviour
    {
        enum Step { Petals = 1, Close = 2, Wind = 3, Law = 4, Free = 5 }

        [Header("Tuning (safe to change)")]
        public float askAfterIdleSeconds = 30f;
        public float nudgeAfterIdleSeconds = 50f;
        public int[] windOrder = { 5, 8 };
        public int[] lawTests = { 3, 5, 8, 12 };

        // ---- UI refs ----
        Transform canvas;
        RectTransform garden, panel;
        FlowerDrawer drawer;
        Kepler kepler;
        BookOfLaws book;
        Text stepLabel, titleText, instrText, codeText, notesText, banner, nValue, turnValue, sizeValue;
        Text[] stepChips;
        Image[] stepChipBg;
        Slider nSlider, turnSlider, sizeSlider;
        RectTransform nRow, turnRow, sizeRow, colorRow, inputRow, chipsRow;
        InputField lawInput;
        Image lawInputBg;
        Image[] testChips;
        Text[] testChipText;
        Button hintBtn, runBtn, nextBtn;

        // ---- state ----
        Step step;
        bool stepDone;
        float lastAction;
        int hintLevel;      // 0 none, 1 asked, 2 nudged, 3 filled-in
        int failCount;
        readonly HashSet<int> triedN = new HashSet<int>();
        readonly List<Vector2Int> notes = new List<Vector2Int>();
        int windIndex;
        bool busy;
        string law = "360 / n";   // replaced by what the child typed
        float bannerT = -1f;

        // =====================================================================
        // BUILD
        // =====================================================================
        void Awake()
        {
            EnsureEventSystem();
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.NightSoil; }

            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvas = cgo.transform;

            UIFactory.AddImage(UIFactory.Stretch(canvas, "Background").gameObject, Palette.NightSoil, null);

            BuildGarden();
            BuildTopBar();
            BuildPanel();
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
            garden = UIFactory.Rect(canvas, "Garden", 0, 80, 1160, 1000);
            // stars / distant fireflies
            var rnd = new System.Random(7);
            for (int i = 0; i < 46; i++)
            {
                float s = 4 + (float)rnd.NextDouble() * 10;
                float a = 0.05f + (float)rnd.NextDouble() * 0.22f;
                Color col = i % 6 == 0 ? Palette.PollenGold : Palette.Moonlight;
                UIFactory.Img(garden, "Star", (float)rnd.NextDouble() * 1140, (float)rnd.NextDouble() * 980, s, s, Palette.A(col, a), UIFactory.Glow);
            }
            drawer = FlowerDrawer.Create(garden, new Vector2(0, 10));
            banner = UIFactory.Txt(garden, "Banner", 0, 24, 1160, 70, "", 46, Palette.PollenGold, TextAnchor.MiddleCenter, true);
            GardenHub.AddMenuButton(garden);
        }

        void BuildTopBar()
        {
            var bar = UIFactory.Rect(canvas, "TopBar", 0, 0, 1160, 80);
            UIFactory.Txt(bar, "Title", 40, 20, 520, 44,
                "<color=" + Palette.Tag(Palette.PollenGold) + ">Garden of Laws</color>  ·  Level 1: Flower", 30, Palette.Moonlight, TextAnchor.MiddleLeft, true);

            string[] names = { "Petals", "Close", "Wind", "Law", "Free" };
            stepChips = new Text[5];
            stepChipBg = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var bg = UIFactory.Img(bar, "Step" + (i + 1), 470 + i * 78, 22, 72, 40, Palette.MossShadow, UIFactory.Rounded);
                stepChipBg[i] = bg;
                stepChips[i] = UIFactory.Txt(bg.transform, "T", 0, 0, 72, 40, (i + 1) + " " + names[i], 15, Palette.Dim, TextAnchor.MiddleCenter, true);
                UIFactory.Fill(stepChips[i].rectTransform);
            }

            book = BookOfLaws.Create(canvas, bar, 880, 15, LawPages.Load());
        }

        void BuildPanel()
        {
            panel = UIFactory.Img(canvas, "Panel", 1180, 30, 710, 1020, Palette.MossShadow, UIFactory.Rounded).rectTransform;
            const float X = 36, W = 638;

            stepLabel = UIFactory.Txt(panel, "StepLabel", X, 30, W, 32, "", 22, Palette.LawBlue, TextAnchor.UpperLeft, true);
            titleText = UIFactory.Txt(panel, "Title", X, 62, W, 56, "", 40, Palette.Moonlight, TextAnchor.UpperLeft, true);
            instrText = UIFactory.Txt(panel, "Instruction", X, 124, W, 120, "", 26, Palette.Moonlight);
            instrText.lineSpacing = 1.1f;

            // n slider
            nRow = UIFactory.Rect(panel, "RowN", X, 262, W, 56);
            UIFactory.Txt(nRow, "Label", 0, 0, 90, 56, "n", 34, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            nSlider = UIFactory.Sld(nRow, "Slider", 100, 4, 420, 48, 3, 12, 3, Palette.LawBlue);
            nValue = UIFactory.Txt(nRow, "Value", 530, 0, 108, 56, "3", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            nSlider.onValueChanged.AddListener(v => OnN((int)v));

            // turn slider
            turnRow = UIFactory.Rect(panel, "RowTurn", X, 330, W, 56);
            UIFactory.Txt(turnRow, "Label", 0, 0, 90, 56, "turn", 30, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            turnSlider = UIFactory.Sld(turnRow, "Slider", 100, 4, 420, 48, 10, 120, 40, Palette.LawBlue);
            turnValue = UIFactory.Txt(turnRow, "Value", 530, 0, 108, 56, "40", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            turnSlider.onValueChanged.AddListener(v => OnTurn(v));

            // size slider (free stage)
            sizeRow = UIFactory.Rect(panel, "RowSize", X, 330, W, 56);
            UIFactory.Txt(sizeRow, "Label", 0, 0, 90, 56, "size", 30, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            sizeSlider = UIFactory.Sld(sizeRow, "Slider", 100, 4, 420, 48, 40, 100, 100, Palette.LawBlue);
            sizeValue = UIFactory.Txt(sizeRow, "Value", 530, 0, 108, 56, "100", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            sizeSlider.onValueChanged.AddListener(v => { Touch(); sizeValue.text = ((int)v).ToString(); drawer.petalLength = 290f * v / 100f; RedrawFree(); });

            // colour swatches (free stage)
            colorRow = UIFactory.Rect(panel, "RowColour", X, 400, W, 60);
            UIFactory.Txt(colorRow, "Label", 0, 0, 100, 60, "colour", 26, Palette.Dim, TextAnchor.MiddleLeft, true);
            Color[] swatches = { Palette.PetalRose, Palette.PollenGold, Palette.LawBlue, Palette.LoopPurple, Palette.LeafGreen, Palette.Moonlight };
            for (int i = 0; i < swatches.Length; i++)
            {
                Color sc = swatches[i];
                var b = UIFactory.Btn(colorRow, "Swatch", 110 + i * 74, 4, 52, 52, "", sc, Color.clear, () => { Touch(); drawer.petalColor = sc; RedrawFree(); });
                ((Image)b.targetGraphic).sprite = UIFactory.Circle;
                ((Image)b.targetGraphic).type = Image.Type.Simple;
            }

            // notes (wind / law)
            notesText = UIFactory.Txt(panel, "Notes", X, 404, W, 90, "", 24, Palette.Moonlight);

            // code panel
            var code = UIFactory.Img(panel, "Code", X, 500, W, 240, Palette.CodeBg, UIFactory.Rounded).rectTransform;
            UIFactory.Txt(code, "Lang", W - 120, 12, 100, 24, "python", 18, Palette.Dim, TextAnchor.UpperRight);
            codeText = UIFactory.Txt(code, "CodeText", 26, 20, W - 52, 210, "", 30, Palette.Moonlight);
            codeText.lineSpacing = 1.15f;

            inputRow = UIFactory.Rect(code, "InputRow", 26, 154, W - 52, 60);
            UIFactory.Txt(inputRow, "Turn", 0, 4, 140, 52, "    turn(", 30, Palette.Moonlight, TextAnchor.MiddleLeft);
            lawInput = UIFactory.Inp(inputRow, "LawInput", 128, 2, 340, 56, "type here", 30);
            lawInputBg = (Image)lawInput.targetGraphic;
            UIFactory.Txt(inputRow, "Close", 476, 4, 40, 52, ")", 30, Palette.Moonlight, TextAnchor.MiddleLeft);
            lawInput.onValueChanged.AddListener(_ => { Touch(); lawInputBg.color = Palette.Bubble; });

            // test chips (law step)
            chipsRow = UIFactory.Rect(panel, "Tests", X, 752, W, 48);
            testChips = new Image[lawTests.Length];
            testChipText = new Text[lawTests.Length];
            float cw = (W - 12 * (lawTests.Length - 1)) / lawTests.Length;
            for (int i = 0; i < lawTests.Length; i++)
            {
                testChips[i] = UIFactory.Img(chipsRow, "Test", i * (cw + 12), 0, cw, 48, Palette.CodeBg, UIFactory.Rounded);
                testChipText[i] = UIFactory.Txt(testChips[i].transform, "T", 0, 0, cw, 48, "n = " + lawTests[i], 24, Palette.Dim, TextAnchor.MiddleCenter, true);
                UIFactory.Fill(testChipText[i].rectTransform);
            }

            kepler = Kepler.Create(panel, X, 812, W, 140);

            hintBtn = UIFactory.Btn(panel, "Hint", X, 966, 196, 58, "Ask Kepler", Palette.Bubble, Palette.Moonlight, OnHintButton);
            runBtn = UIFactory.Btn(panel, "Run", X + 214, 966, 196, 58, "Run", Palette.LawBlue, Palette.NightSoil, OnRun);
            nextBtn = UIFactory.Btn(panel, "Next", X + 428, 966, 210, 58, "Next  >", Palette.LeafGreen, Palette.NightSoil, OnNext);
        }

        // =====================================================================
        // FLOW
        // =====================================================================
        void Start() => Enter(Step.Petals);

        void Enter(Step s)
        {
            StopAllCoroutines();
            busy = false;
            step = s;
            stepDone = false;
            hintLevel = 0;
            failCount = 0;
            Touch();

            for (int i = 0; i < 5; i++)
            {
                bool cur = i + 1 == (int)s, done = i + 1 < (int)s;
                stepChipBg[i].color = cur ? Palette.LawBlue : Palette.MossShadow;
                stepChips[i].color = cur ? Palette.NightSoil : done ? Palette.LeafGreen : Palette.Dim;
            }

            // default visibility
            nRow.gameObject.SetActive(false);
            turnRow.gameObject.SetActive(false);
            sizeRow.gameObject.SetActive(false);
            colorRow.gameObject.SetActive(false);
            notesText.gameObject.SetActive(false);
            inputRow.gameObject.SetActive(false);
            chipsRow.gameObject.SetActive(false);
            runBtn.gameObject.SetActive(false);
            hintBtn.gameObject.SetActive(true);
            nextBtn.gameObject.SetActive(false);
            nextBtn.GetComponentInChildren<Text>().text = "Next  >";
            nSlider.interactable = true;
            turnSlider.interactable = true;
            drawer.showGap = true;

            switch (s)
            {
                case Step.Petals:
                    stepLabel.text = "STEP 1 · PETALS";
                    titleText.text = "How many petals?";
                    instrText.text = "Lumi the firefly draws a flower with its light.\nDrag <color=" + Palette.Tag(Palette.LawBlue) + "><b>n</b></color> and watch. What does n change?";
                    nRow.gameObject.SetActive(true);
                    SetSlider(nSlider, 3, 12, 3);
                    triedN.Clear();
                    triedN.Add(3);
                    drawer.Show(3, 120f, true);
                    kepler.Say("Hoo! Lumi follows the code on the right. Move the n slider and see what happens.");
                    break;

                case Step.Close:
                    stepLabel.text = "STEP 2 · CLOSE THE FLOWER";
                    titleText.text = "Close the flower";
                    instrText.text = "After each petal Lumi turns. Now <b>you</b> choose the turn.\nDrag <color=" + Palette.Tag(Palette.LawBlue) + "><b>turn</b></color> until the flower closes with no gap.";
                    nRow.gameObject.SetActive(true);
                    turnRow.gameObject.SetActive(true);
                    SetSlider(nSlider, 3, 12, 6);
                    nSlider.interactable = false;
                    SetSlider(turnSlider, 10, 120, 40);
                    notes.Clear();
                    drawer.Show(6, 40f, true);
                    kepler.Say("This flower has 6 petals. See the red part? Something is missing.");
                    break;

                case Step.Wind:
                    stepLabel.text = "STEP 3 · THE WIND";
                    titleText.text = "The wind is coming...";
                    instrText.text = "The wind changes the flowers. Close each new flower.";
                    nRow.gameObject.SetActive(true);
                    turnRow.gameObject.SetActive(true);
                    notesText.gameObject.SetActive(true);
                    nSlider.interactable = false;
                    windIndex = 0;
                    StartCoroutine(Wind());
                    break;

                case Step.Law:
                    stepLabel.text = "STEP 4 · THE LAW";
                    titleText.text = "One turn for every flower";
                    instrText.text = "The wind will keep changing n. Write <b>one</b> turn that closes the flower for <b>every</b> n.\nLumi will test it on 4 flowers.";
                    notesText.gameObject.SetActive(true);
                    inputRow.gameObject.SetActive(true);
                    chipsRow.gameObject.SetActive(true);
                    runBtn.gameObject.SetActive(true);
                    lawInput.text = "";
                    ResetChips();
                    kepler.Say("You closed three flowers. But the wind never stops! Can you write a turn that works for any n?");
                    break;

                case Step.Free:
                    stepLabel.text = "FREE GARDEN";
                    titleText.text = "Grow your own flowers";
                    instrText.text = "Your law works for any flower. Make anything you like: lots of petals, new colours.";
                    nRow.gameObject.SetActive(true);
                    sizeRow.gameObject.SetActive(true);
                    colorRow.gameObject.SetActive(true);
                    hintBtn.gameObject.SetActive(false);
                    nextBtn.gameObject.SetActive(true);
                    nextBtn.GetComponentInChildren<Text>().text = "Next level  >";
                    SetSlider(nSlider, 3, 36, 7);
                    SetSlider(sizeSlider, 40, 100, 100);
                    sizeValue.text = "100";
                    drawer.petalLength = 290f;
                    drawer.showGap = true;
                    RedrawFree(true);
                    kepler.Say("There is no right answer here. Every flower you make uses your law.");
                    break;
            }
            nValue.text = ((int)nSlider.value).ToString();
            turnValue.text = ((int)turnSlider.value).ToString();
            sizeValue.text = ((int)sizeSlider.value).ToString();
            UpdateCode();
        }

        void Complete(string cheer)
        {
            stepDone = true;
            nextBtn.gameObject.SetActive(true);
            kepler.Cheer(cheer);
        }

        void OnNext()
        {
            Touch();
            if (book.IsOpen) book.Close();
            if (step == Step.Free)
            {
                if (GardenHub.Go(2)) return;
                if (Application.CanStreamedLevelBeLoaded("Level2_Snowflake")) SceneManager.LoadScene("Level2_Snowflake");
                else kepler.Say("Level 2 is not in the build yet. Use Garden of Laws > Create Level 2 Scene.");
                return;
            }
            Enter(step + 1);
        }

        // =====================================================================
        // INPUT HANDLERS
        // =====================================================================
        void OnN(int n)
        {
            Touch();
            nValue.text = n.ToString();
            switch (step)
            {
                case Step.Petals:
                    drawer.Show(n, 360f / n, false);
                    triedN.Add(n);
                    if (!stepDone && triedN.Count >= 4)
                        Complete("Did you see it? Count the petals, then look at n. Press Next when you are ready.");
                    break;
                case Step.Free:
                    RedrawFree();
                    break;
            }
            UpdateCode();
        }

        void OnTurn(float t)
        {
            Touch();
            int a = Mathf.RoundToInt(t);
            turnValue.text = a.ToString();
            int n = (int)nSlider.value;
            drawer.Show(n, a, false);
            UpdateCode();
            if (busy) return;

            if (FlowerDrawer.Classify(n, a) == FlowerDrawer.Shape.Closed)
            {
                if (step == Step.Close && !stepDone)
                {
                    Celebrate("Closed!");
                    AddNote(n, a);
                    Complete("It closed! Lumi came all the way around. Remember this number...");
                }
                else if (step == Step.Wind && !stepDone)
                {
                    Celebrate("Closed again!");
                    AddNote(n, a);
                    windIndex++;
                    if (windIndex < windOrder.Length)
                    {
                        kepler.Cheer("Closed again! But listen... the wind is coming back.");
                        StartCoroutine(Wind());
                    }
                    else
                        Complete("You closed every flower! Look at your notes. Do you see a pattern?");
                }
            }
        }

        IEnumerator Wind()
        {
            busy = true;
            turnSlider.interactable = false;
            yield return new WaitForSeconds(windIndex == 0 ? 0.6f : 1.6f);
            int n = windOrder[windIndex];
            int oldTurn = (int)turnSlider.value;
            Banner("Whoosh!");
            drawer.Shake();
            SetSlider(nSlider, 3, 12, n);
            nValue.text = n.ToString();
            drawer.Show(n, oldTurn, true);
            UpdateCode();
            titleText.text = "A flower with " + n + " petals";
            kepler.Say("The wind brought a flower with " + n + " petals. Your old turn (" + oldTurn + ") doesn't close it any more!");
            yield return new WaitForSeconds(0.4f);
            turnSlider.interactable = true;
            hintLevel = 0;
            Touch();
            busy = false;
        }

        void OnRun()
        {
            if (busy || step != Step.Law) return;
            Touch();
            string src = MiniPy.StripTurn(lawInput.text);
            // syntax check once with a sample n
            try { MiniPy.Eval(src, Vars(6)); }
            catch (MiniPyError e)
            {
                lawInputBg.color = Color.Lerp(Palette.Bubble, Palette.EmberRed, 0.5f);
                kepler.Oops(e.Message);
                Fail();
                return;
            }
            StartCoroutine(RunTests(src));
        }

        IEnumerator RunTests(string src)
        {
            busy = true;
            runBtn.interactable = false;
            ResetChips();
            kepler.Say("Lumi is testing your turn on every flower...");
            int passed = 0, around = 0;
            var passedN = new List<int>();
            for (int i = 0; i < lawTests.Length; i++)
            {
                int n = lawTests[i];
                float a = (float)MiniPy.Eval(src, Vars(n));
                testChips[i].color = Palette.A(Palette.LawBlue, 0.5f);
                bool done = false;
                drawer.secondsPerPetal = Mathf.Clamp(1.1f / n, 0.06f, 0.2f);
                drawer.Show(n, a, true, () => done = true);
                while (!done) yield return null;
                var shape = FlowerDrawer.Classify(n, a);
                bool ok = shape == FlowerDrawer.Shape.Closed;
                if (shape == FlowerDrawer.Shape.AroundAgain) around++;
                if (ok) { passed++; passedN.Add(n); }
                testChips[i].color = ok ? Palette.LeafGreen : Palette.EmberRed;
                testChipText[i].color = Palette.NightSoil;
                yield return new WaitForSeconds(ok ? 0.35f : 0.9f);
            }
            drawer.secondsPerPetal = 0.22f;
            busy = false;
            runBtn.interactable = true;

            if (passed == lawTests.Length)
            {
                law = src.Trim();
                StartCoroutine(Win());
                yield break;
            }

            // first show what already works, then what differs
            if (around == lawTests.Length)
                kepler.Oops("Every flower closed... but Lumi went around more than once! Can Lumi go around exactly once?");
            else if (passed > 0 && !MiniPy.Uses(src, "n"))
                kepler.Oops("It works for n = " + string.Join(", ", passedN) + ". The others have red marks. Your turn is always the same number, but n changes. Can your turn change too?");
            else if (passed > 0)
                kepler.Oops("It works for n = " + string.Join(", ", passedN) + "! Look at the red marks on the others. Too far, or not far enough?");
            else
                kepler.Oops("No flower closed yet. Look at the red marks: does Lumi turn too much or too little?");
            Fail();
        }

        IEnumerator Win()
        {
            drawer.Flash(Palette.PollenGold);
            Banner("You found a law!");
            kepler.Cheer("Hoo-hoo! One turn for every flower. That is a law of nature, and you found it!");
            var page = book.pages[0];
            string norm = law.Replace(" ", "");
            page.python = norm == "360/n" ? "turn(360 / n)" : "turn(360 / n)\n<size=22><color=" + Palette.Tag(Palette.Dim) + ">you wrote: turn(" + law + ")</color></size>";
            yield return new WaitForSeconds(1.6f);
            book.Unlock(0);
            LawPages.MarkFound(0);
            book.Open();
            stepDone = true;
            nextBtn.gameObject.SetActive(true);
            runBtn.gameObject.SetActive(false);
            hintBtn.gameObject.SetActive(false);
            kepler.Cheer("Your law is now in the Book of Laws. Press Next to plant your own garden.");
        }

        void RedrawFree(bool animate = false)
        {
            if (step != Step.Free) return;
            int n = (int)nSlider.value;
            float a;
            try { a = (float)MiniPy.Eval(law, Vars(n)); }
            catch (MiniPyError) { a = 360f / n; }
            drawer.secondsPerPetal = 0.08f;
            drawer.Show(n, a, animate);
        }

        // =====================================================================
        // KEPLER HINT LADDER
        // =====================================================================
        void Update()
        {
            // banner fade
            if (bannerT >= 0f)
            {
                bannerT += Time.deltaTime;
                float a = bannerT < 0.2f ? bannerT / 0.2f : Mathf.Clamp01(1f - (bannerT - 1.4f) / 0.6f);
                banner.color = Palette.A(Palette.PollenGold, a);
                banner.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0, 0.2f - bannerT) * 1.5f);
                if (bannerT > 2f) bannerT = -1f;
            }

            if (step == Step.Free || busy || book.IsOpen) return;
            float idle = Time.time - lastAction;
            if (stepDone) return;
            if (hintLevel == 0 && idle > askAfterIdleSeconds) GiveHint();
            else if (hintLevel == 1 && idle > nudgeAfterIdleSeconds) GiveHint();
        }

        void OnHintButton()
        {
            // The child asked: go one step up the ladder (Fill-in only happens here).
            GiveHint(childAsked: true);
            Touch();
        }

        void Fail()
        {
            failCount++;
            if (failCount >= 2 && hintLevel == 0) GiveHint();
        }

        void GiveHint(bool childAsked = false)
        {
            if (stepDone) { kepler.Say("You did it! Press Next when you are ready."); return; }
            int level = Mathf.Min(hintLevel + 1, childAsked && step == Step.Law ? 3 : 2);
            hintLevel = Mathf.Max(hintLevel, level);
            lastAction = Time.time; // restart idle clock

            int n = (int)nSlider.value;
            var shape = drawer.Current;
            switch (step)
            {
                case Step.Petals:
                    if (level == 1) kepler.Ask("Count the petals. Now look at n. What do you notice?");
                    else { kepler.Ask("Try a very small n, then a very big n. What changes in the flower?"); kepler.Nudge(nSlider.GetComponent<RectTransform>()); }
                    break;

                case Step.Close:
                case Step.Wind:
                    if (level == 1)
                    {
                        if (shape == FlowerDrawer.Shape.Gap) kepler.Ask("The red line shows a gap. Should Lumi turn a little more, or a little less?");
                        else kepler.Ask("The red line shows petals going past the start. Should Lumi turn more, or less?");
                    }
                    else
                    {
                        kepler.Ask(step == Step.Close
                            ? "Lumi turns " + n + " times. After the last turn, where should Lumi be facing?"
                            : "Fewer petals than before, or more? Should each turn be bigger or smaller?");
                        kepler.Nudge(turnSlider.GetComponent<RectTransform>());
                    }
                    break;

                case Step.Law:
                    if (level == 1) kepler.Ask("Look at your notes. Multiply n by its turn each time. What do you get?");
                    else if (level == 2)
                    {
                        kepler.Ask("Which name in the code holds the number of petals? Can you use it inside turn( )?");
                        kepler.Nudge(lawInput.GetComponent<RectTransform>());
                    }
                    else
                    {
                        lawInput.text = "360 / ";
                        kepler.Ask("I wrote the start for you: 360 / ___. What should go in the blank?");
                    }
                    break;
            }
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        void Touch() => lastAction = Time.time;

        static Dictionary<string, double> Vars(int n) => new Dictionary<string, double> { { "n", n } };

        static void SetSlider(Slider s, float min, float max, float v)
        {
            s.minValue = min;
            s.maxValue = max;
            s.SetValueWithoutNotify(v);
        }

        void AddNote(int n, int a)
        {
            foreach (var x in notes) if (x.x == n) return;
            notes.Add(new Vector2Int(n, a));
            UpdateNotes();
        }

        void UpdateNotes()
        {
            if (notes.Count == 0) { notesText.text = ""; return; }
            string blue = Palette.Tag(Palette.LawBlue);
            var parts = new List<string>();
            foreach (var x in notes)
                parts.Add("n = <color=" + blue + "><b>" + x.x + "</b></color>  turn <color=" + blue + "><b>" + x.y + "</b></color>");
            notesText.text = "<color=" + Palette.Tag(Palette.Dim) + ">Your notes</color>\n" + string.Join("     ·     ", parts);
        }

        void ResetChips()
        {
            for (int i = 0; i < testChips.Length; i++)
            {
                testChips[i].color = Palette.CodeBg;
                testChipText[i].color = Palette.Dim;
                testChipText[i].text = "n = " + lawTests[i];
            }
        }

        void Celebrate(string text)
        {
            drawer.Flash(Palette.LeafGreen);
            Banner(text);
        }

        void Banner(string text)
        {
            banner.text = text;
            bannerT = 0f;
        }

        static string V(string s) => "<color=" + Palette.Tag(Palette.LawBlue) + "><b>" + s + "</b></color>";
        static string K(string s) => "<color=" + Palette.Tag(Palette.LoopPurple) + "><b>" + s + "</b></color>";

        void UpdateCode()
        {
            if (codeText == null) return;
            string dim = Palette.Tag(Palette.Dim);

            string nStr = ((int)nSlider.value).ToString();
            string turnArg;
            switch (step)
            {
                case Step.Petals: turnArg = "<color=" + dim + ">?</color>"; break;
                case Step.Law: turnArg = null; nStr = "<color=" + dim + ">(the wind decides)</color>"; break;
                case Step.Free: turnArg = V(law); break;
                default: turnArg = V(((int)turnSlider.value).ToString()); break;
            }

            string s = "n = " + (step == Step.Law ? nStr : V(nStr)) + "\n" +
                       K("for") + " i " + K("in") + " range(n):\n" +
                       "    petal()";
            if (turnArg != null) s += "\n    turn(" + turnArg + ")";
            codeText.text = s;
        }
    }
}
