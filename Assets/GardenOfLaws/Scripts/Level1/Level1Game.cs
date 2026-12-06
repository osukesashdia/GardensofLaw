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
        public float askAfterIdleSeconds = 20f;
        public float nudgeAfterIdleSeconds = 40f;
        public float bigHintIdleSeconds = 70f;
        public int[] windOrder = { 5, 8 };
        public int[] lawTests = { 3, 5, 8, 12 };

        // ---- UI refs ----
        Transform canvas;
        RectTransform garden, panel;
        FlowerDrawer drawer;
        Kepler kepler;
        BookOfLaws book;
        LevelShell shell;
        Text stepLabel, titleText, instrText, codeText, notesText, nValue, turnValue, sizeValue;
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
        bool bigHintOffered;
        float turnUnit = 20f;          // the turn slider moves in steps of this many degrees
        RectTransform tickRoot;
        Image notesCard;
        RectTransform notesRow;
        int popIndex = -1;
        float popT = -1f;
        readonly HashSet<int> triedN = new HashSet<int>();
        readonly List<Vector2Int> notes = new List<Vector2Int>();
        int windIndex;
        bool busy;
        string law = "360 / n";   // replaced by what the child typed

        // =====================================================================
        // BUILD
        // =====================================================================
        void Awake()
        {
            shell = LevelShell.Build(this, "Level 1 · Flower", new[] { "Petals", "Close", "Wind", "Law", "Free" },
                OnHintButton, OnRun, OnNext);
            shell.StepClicked = GoBack;
            canvas = shell.Canvas;
            garden = shell.Garden;
            panel = shell.Panel;
            kepler = shell.Kepler;
            book = shell.Book;
            stepLabel = shell.StepLabel;
            titleText = shell.Title;
            instrText = shell.Instr;
            hintBtn = shell.HintBtn;
            runBtn = shell.RunBtn;
            nextBtn = shell.NextBtn;

            drawer = FlowerDrawer.Create(garden, new Vector2(0, 10));
            shell.BannerToFront();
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

        void BuildPanel()
        {
            const float X = LevelShell.X, W = LevelShell.W;

            // n slider
            nRow = UIFactory.Rect(panel, "RowN", X, 262, W, 56);
            UIFactory.Txt(nRow, "Label", 0, 0, 90, 56, "n", 34, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            nSlider = UIFactory.Sld(nRow, "Slider", 100, 4, 420, 48, 3, 12, 3, Palette.LawBlue);
            nValue = UIFactory.Txt(nRow, "Value", 530, 0, 108, 56, "3", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            nSlider.onValueChanged.AddListener(v => OnN((int)v));

            // turn slider
            turnRow = UIFactory.Rect(panel, "RowTurn", X, 330, W, 56);
            UIFactory.Txt(turnRow, "Label", 0, 0, 90, 56, "turn", 30, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            turnSlider = UIFactory.Sld(turnRow, "Slider", 100, 0, 420, 44, 1, 6, 2, Palette.LawBlue);
            tickRoot = UIFactory.Rect(turnRow, "Ticks", 100, 44, 420, 12);
            turnValue = UIFactory.Txt(turnRow, "Value", 530, 0, 108, 56, "40°", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            turnSlider.onValueChanged.AddListener(v => { Sfx.Play(Sfx.Tick, 0.7f); OnTurn(Turn); });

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
            notesCard = UIFactory.Img(panel, "Notes", X, 404, W, 90, Color.Lerp(Palette.CodeBg, Palette.PollenGold, 0.10f), UIFactory.Rounded);
            var nl = UIFactory.Txt(notesCard.transform, "Label", 18, 6, 400, 30, "Lumi's notebook", 22, Palette.PollenGold, TextAnchor.UpperLeft, true);
            nl.font = UIFactory.Fun;
            notesRow = UIFactory.Rect(notesCard.transform, "Entries", 18, 38, W - 36, 44);
            notesText = nl; // kept so older code that shows / hides the notes still works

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

        }

        // =====================================================================
        // FLOW
        // =====================================================================
        void Start()
        {
            int f = Mathf.Clamp(Progress.Furthest(1), 1, 5);
            shell.SetFurthest(f);
            LoadSaved();
            Enter((Step)f);
        }

        void LoadSaved()
        {
            law = Progress.Get(1, "law", law);
            notes.Clear();
            foreach (var part in Progress.Get(1, "notes").Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length == 2 && int.TryParse(kv[0], out int n) && int.TryParse(kv[1], out int a)) notes.Add(new Vector2Int(n, a));
            }
        }

        void SaveNotes()
        {
            var parts = new List<string>();
            foreach (var x in notes) parts.Add(x.x + ":" + x.y);
            Progress.Set(1, "notes", string.Join(",", parts));
        }

        /// <summary>Turn angle shown by the slider (the slider moves in notches of turnUnit degrees).</summary>
        int Turn => Mathf.RoundToInt(turnSlider.value * turnUnit);

        /// <summary>Notches for a flower with n petals: thirds of the closing turn, from about 10 to 120 degrees.
        /// The answer is one notch among several, so the child still has to find it, but needs no fine mouse control.</summary>
        void SetTurnScale(int n, int angle, bool avoidAnswer)
        {
            turnUnit = 360f / n / 3f;
            int max = Mathf.FloorToInt(120f / turnUnit + 0.001f);
            int idx = Mathf.Clamp(Mathf.RoundToInt(angle / turnUnit), 1, max);
            if (avoidAnswer && idx == 3) idx = angle > 360f / n ? 4 : 2;
            turnSlider.minValue = 1;
            turnSlider.maxValue = max;
            turnSlider.SetValueWithoutNotify(idx);
            for (int i = tickRoot.childCount - 1; i >= 0; i--) Destroy(tickRoot.GetChild(i).gameObject);
            float inset = 44 * 0.4f, usable = 420 - 2 * inset;
            for (int i = 1; i <= max; i++)
            {
                float x = inset + (i - 1f) / (max - 1f) * usable;
                UIFactory.Img(tickRoot, "Tick", x - 3, 2, 6, 6, Palette.A(Palette.Moonlight, 0.5f), UIFactory.Circle);
            }
            turnValue.text = Deg(Turn);
        }

        void Enter(Step s)
        {
            StopAllCoroutines();
            busy = false;
            step = s;
            stepDone = false;
            hintLevel = 0;
            failCount = 0;
            bigHintOffered = false;
            shell.GlowHintButton(false);
            shell.CloseCard();
            Touch();

            shell.SetStep((int)s);
            bool revisit = shell.IsRevisit((int)s);

            // default visibility
            nRow.gameObject.SetActive(false);
            turnRow.gameObject.SetActive(false);
            notesCard.gameObject.SetActive(false);
            drawer.secondsPerPetal = 0.07f;
            sizeRow.gameObject.SetActive(false);
            colorRow.gameObject.SetActive(false);

            inputRow.gameObject.SetActive(false);
            chipsRow.gameObject.SetActive(false);
            runBtn.gameObject.SetActive(false);
            hintBtn.gameObject.SetActive(true);
            nextBtn.gameObject.SetActive(false);
            shell.SetNextLabel("Next  >");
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
                    int startN = revisit ? Progress.GetInt(1, "petalsN", 6) : 3;
                    SetSlider(nSlider, 3, 12, startN);
                    triedN.Clear();
                    triedN.Add(startN);
                    drawer.Show(startN, 360f / startN, true);
                    kepler.Say(revisit ? "Here is the last flower you made. Press Next to go on."
                                       : "Hoo! Lumi follows the code on the right. Move the n slider and watch Lumi fly.");
                    break;

                case Step.Close:
                    stepLabel.text = "STEP 2 · CLOSE THE FLOWER";
                    titleText.text = "Close the flower";
                    instrText.text = "After each petal, Lumi turns. <b>You</b> choose how far, in degrees (°).\nDrag <color=" + Palette.Tag(Palette.LawBlue) + "><b>turn</b></color> until the flower closes with no gap.";
                    nRow.gameObject.SetActive(true);
                    turnRow.gameObject.SetActive(true);
                    SetSlider(nSlider, 3, 12, 6);
                    nSlider.interactable = false;
                    RebuildNotes();
                    if (revisit)
                    {
                        SetTurnScale(6, 60, false);
                        drawer.Show(6, 60f, true);
                        kepler.Say("Here is the flower you closed. Press Next to go on.");
                    }
                    else
                    {
                        SetTurnScale(6, 40, false);
                        notes.Clear();
                        SaveNotes();
                        drawer.Show(6, 40f, true);
                        kepler.Say("This flower has 6 petals. See the red part? Something is missing.");
                    }
                    break;

                case Step.Wind:
                    stepLabel.text = "STEP 3 · THE WIND";
                    titleText.text = "The wind is coming...";
                    instrText.text = "The wind changes the flowers. Close each new flower.";
                    nRow.gameObject.SetActive(true);
                    turnRow.gameObject.SetActive(true);
                    notesCard.gameObject.SetActive(true);
                    nSlider.interactable = false;
                    if (revisit)
                    {
                        int last = windOrder[windOrder.Length - 1];
                        SetSlider(nSlider, 3, 12, last);
                        SetTurnScale(last, 360 / last, false);
                        drawer.Show(last, 360f / last, true);
                        RebuildNotes();
                        windIndex = windOrder.Length;
                        kepler.Say("These are the flowers the wind brought. Look at your notes, then press Next.");
                    }
                    else
                    {
                        windIndex = 0;
                        StartCoroutine(Wind());
                    }
                    break;

                case Step.Law:
                    stepLabel.text = "STEP 4 · THE LAW";
                    titleText.text = "One turn for every flower";
                    instrText.text = "The wind will keep changing n. Write <b>one</b> turn that closes the flower for <b>every</b> n.\nLumi will test it on 4 flowers.";
                    notesCard.gameObject.SetActive(true);
                    inputRow.gameObject.SetActive(true);
                    chipsRow.gameObject.SetActive(true);
                    runBtn.gameObject.SetActive(true);
                    lawInput.text = revisit ? law : "";
                    ResetChips();
                    RebuildNotes();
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
                    shell.SetNextLabel("Finish my flower");
                    SetSlider(nSlider, 3, 36, 7);
                    SetSlider(sizeSlider, 40, 100, 100);
                    sizeValue.text = "100";
                    drawer.petalLength = 290f;
                    drawer.showGap = true;
                    RedrawFree(true);
                    kepler.Say("There is no right answer here. When your flower is just right, press Finish my flower.");
                    break;
            }
            if (revisit && s != Step.Free)
            {
                stepDone = true;
                nextBtn.gameObject.SetActive(true);
            }
            nValue.text = ((int)nSlider.value).ToString();
            turnValue.text = Deg(Turn);
            sizeValue.text = ((int)sizeSlider.value).ToString();
            UpdateCode();
        }

        /// <summary>The child clicked an earlier step chip to look back at it.</summary>
        void GoBack(int stepNo)
        {
            if (busy) return;
            if (book.IsOpen) book.Close();
            Enter((Step)stepNo);
        }

        static string Deg(int a) => a + "°";

        void Complete(string cheer)
        {
            stepDone = true;
            Progress.Reach(1, (int)step + 1);
            shell.SetFurthest(Mathf.Max(shell.Furthest, (int)step + 1));
            shell.SetStep((int)step);
            shell.GlowHintButton(false);
            nextBtn.gameObject.SetActive(true);
            kepler.Cheer(cheer);
        }

        void OnNext()
        {
            Touch();
            if (book.IsOpen) book.Close();
            if (step == Step.Free)
            {
                if (shell.InShowcase) return;
                shell.Showcase("Your flower!", 3.5f, GoToLevel2);
                return;
            }
            Enter(step + 1);
        }

        void GoToLevel2()
        {
            {
                if (GardenHub.Go(2)) return;
                if (Application.CanStreamedLevelBeLoaded("Level2_Snowflake")) SceneManager.LoadScene("Level2_Snowflake");
                else { shell.EndShowcase(); kepler.Say("Level 2 is not in the build yet. Use Garden of Laws > Create Level 2 Scene."); }
            }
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
                    drawer.Show(n, 360f / n, true);
                    triedN.Add(n);
                    Progress.SetInt(1, "petalsN", n);
                    if (!stepDone && triedN.Count >= 4)
                        Complete("Did you see it? Count the petals, then look at n. Press Next when you are ready.");
                    break;
                case Step.Free:
                    RedrawFree();
                    break;
            }
            UpdateCode();
        }

        void OnTurn(int a)
        {
            Touch();
            turnValue.text = Deg(a);
            int n = (int)nSlider.value;
            drawer.Show(n, a, true);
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
            Banner("Whoosh!");
            shell.Gust();
            drawer.Shake();
            SetSlider(nSlider, 3, 12, n);
            nValue.text = n.ToString();
            SetTurnScale(n, Turn, true);
            int oldTurn = Turn;
            drawer.Show(n, oldTurn, true);
            UpdateCode();
            titleText.text = "A flower with " + n + " petals";
            kepler.Say("The wind brought a flower with " + n + " petals. A turn of " + oldTurn + "° doesn't close it. Drag turn again!");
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
            if (norm != "360/n") page.python += "\n<color=" + Palette.Tag(Palette.Dim) + "># you wrote: turn(" + law + ")</color>";
            Progress.Set(1, "law", law);
            Progress.Reach(1, (int)Step.Free);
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
            UpdateNotePop();
            if (step == Step.Free || busy || book.IsOpen || shell.InShowcase) return;
            if (stepDone) return;
            float idle = Time.time - lastAction;
            // hints get bigger by themselves: after a pause or a few failed tries
            int want = 0;
            if (idle > askAfterIdleSeconds || failCount >= 2) want = 1;
            if (idle > nudgeAfterIdleSeconds || failCount >= 3) want = 2;
            if (want > hintLevel) GiveHint();
            if (!bigHintOffered && hintLevel >= 2 && (idle > bigHintIdleSeconds || failCount >= 5))
            {
                bigHintOffered = true;
                shell.GlowHintButton(true);
                kepler.Ask("Stuck? Press the glowing Ask Kepler button for a bigger hint.", 3);
            }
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
            lastAction = Time.time - 1f;
        }

        void GiveHint(bool childAsked = false)
        {
            if (stepDone) { kepler.Say("You did it! Press Next when you are ready."); return; }
            int cap = step == Step.Law ? 3 : 2;
            if (childAsked && hintLevel >= cap) { OfferAnswer(); return; }   // hint 4: the answer, after asking
            int level = Mathf.Min(hintLevel + 1, childAsked ? cap : 2);
            hintLevel = Mathf.Max(hintLevel, level);
            lastAction = Time.time; // restart idle clock

            int n = (int)nSlider.value;
            var shape = drawer.Current;
            switch (step)
            {
                case Step.Petals:
                    if (level == 1) kepler.Ask("Count the petals. Now look at n. What do you notice?", level);
                    else { kepler.Ask("Try a very small n, then a very big n. What changes in the flower?", level); kepler.Nudge(nSlider.GetComponent<RectTransform>()); }
                    break;

                case Step.Close:
                case Step.Wind:
                    if (level == 1)
                    {
                        if (shape == FlowerDrawer.Shape.Gap) kepler.Ask("The red line shows a gap. Should Lumi turn a little more, or a little less?", level);
                        else kepler.Ask("The red line shows petals going past the start. Should Lumi turn more, or less?", level);
                    }
                    else
                    {
                        kepler.Ask(step == Step.Close
                            ? "Lumi turns " + n + " times. After the last turn, Lumi should face up again. Bigger turns, or smaller?"
                            : "Fewer petals than before, or more? Should each turn be bigger or smaller?", level);
                        kepler.Nudge(turnSlider.GetComponent<RectTransform>());
                    }
                    break;

                case Step.Law:
                    if (level == 1) kepler.Ask("Look at your notes. Multiply n by its turn each time. What do you get?", level);
                    else if (level == 2)
                    {
                        kepler.Ask("Which name in the code holds the number of petals? Can you use it inside turn( )?", level);
                        kepler.Nudge(lawInput.GetComponent<RectTransform>());
                    }
                    else
                    {
                        lawInput.text = "360 / ";
                        kepler.Ask("I wrote the start for you: 360 / ___. What should go in the blank?", level);
                    }
                    break;
            }
        }

        /// <summary>Hint 4: Kepler first asks if the child wants the answer, then shows an example to copy.</summary>
        void OfferAnswer()
        {
            kepler.Ask("Still stuck? That's OK. Do you want to see the answer?", 4);
            shell.ConfirmAnswer(() =>
            {
                hintLevel = 4;
                int n = (int)nSlider.value;
                switch (step)
                {
                    case Step.Petals:
                        shell.ShowAnswer("Drag n and count the petals each time. n is the number of petals: n = 5 draws 5 petals.", null);
                        break;
                    case Step.Close:
                    case Step.Wind:
                        int a = Mathf.RoundToInt(360f / n);
                        shell.ShowAnswer("Drag turn to " + a + "°. " + n + " petals × " + a + "° = 360°, one full turn, so the flower closes.", null);
                        kepler.Nudge(turnSlider.GetComponent<RectTransform>());
                        break;
                    case Step.Law:
                        shell.ShowAnswer("Type this inside turn( ). A full turn is 360°, shared equally among n petals:", "turn(360 / n)");
                        kepler.Nudge(lawInput.GetComponent<RectTransform>());
                        break;
                }
                kepler.Say("Here is the answer. Copy it in yourself, then see it work!");
            }, () => kepler.Say("Great, keep trying! Look at the red marks for a clue."));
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
            SaveNotes();
            RebuildNotes();
            popIndex = notes.Count - 1;
            popT = 0f;
            Sfx.Play(Sfx.Snap);
        }

        Text[] noteChips = new Text[0];

        void RebuildNotes()
        {
            for (int i = notesRow.childCount - 1; i >= 0; i--) Destroy(notesRow.GetChild(i).gameObject);
            string blue = Palette.Tag(Palette.LawBlue);
            noteChips = new Text[notes.Count];
            float w = (LevelShell.W - 36 - 12 * 2) / 3f;
            for (int i = 0; i < notes.Count; i++)
            {
                var bg = UIFactory.Img(notesRow, "Note", i * (w + 12), 0, w, 44, Palette.Bubble, UIFactory.Rounded);
                var t = UIFactory.Txt(bg.transform, "T", 0, 0, w, 44,
                    "n = <color=" + blue + "><b>" + notes[i].x + "</b></color>   turn <color=" + blue + "><b>" + notes[i].y + "°</b></color>",
                    24, Palette.Moonlight, TextAnchor.MiddleCenter);
                UIFactory.Fill(t.rectTransform);
                noteChips[i] = t;
            }
            if (notes.Count == 0)
            {
                var t = UIFactory.Txt(notesRow, "Empty", 0, 0, LevelShell.W - 36, 44, "Every flower you close is written here.", 22, Palette.Dim, TextAnchor.MiddleLeft);
                t.fontStyle = FontStyle.Italic;
            }
        }

        void UpdateNotePop()
        {
            if (popT < 0f || popIndex < 0 || popIndex >= noteChips.Length) return;
            popT += Time.deltaTime;
            float k = Mathf.Clamp01(popT / 0.6f);
            var chip = noteChips[popIndex].transform.parent;
            chip.localScale = Vector3.one * (1f + 0.5f * (1f - k) * (1f - k));
            chip.GetComponent<Image>().color = Color.Lerp(Palette.PollenGold, Palette.Bubble, k);
            notesCard.color = Color.Lerp(Color.Lerp(Palette.CodeBg, Palette.PollenGold, 0.35f), Color.Lerp(Palette.CodeBg, Palette.PollenGold, 0.10f), k);
            if (k >= 1f) popT = -1f;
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

        void Banner(string text) => shell.Banner(text);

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
                default: turnArg = V(Turn.ToString()); break;
            }

            string s = "n = " + (step == Step.Law ? nStr : V(nStr)) + "\n" +
                       K("for") + " i " + K("in") + " range(n):\n" +
                       "    petal()";
            if (turnArg != null) s += "\n    turn(" + turnArg + ")";
            codeText.text = s;
        }
    }
}
