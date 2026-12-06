// LEVEL 3 · SEEDS  (function, typed code)
// Story: the garden needs many flowers. The child's Level 1 flower is packed into a SEED,
//        def flower(n, size):  and a planting LABEL, flower(5, 30), says how to grow it.
// Step 1 Seed Packet : the seed is already filled with the Level 1 code (fixed numbers). Plant it.
// Step 2 Wind        : the wind blows in new labels (3 petals · 20, 8 petals · 40). Fixed numbers grow the
//                      wrong flowers, so the child swaps 5, 30, 72 for n, size, 360 / n.
// Step 3 Flower Bed  : five plots want 3 to 7 petals. Plant them line by line, then fold the lines into a loop.
// Step 4 My Garden   : plant anything, then Finish: the garden is shown alone and can be saved as a picture.
//
// The typed text is run by MiniPyScript. Use the menu: Garden of Laws > Create Level 3 Scene.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class Level3Game : MonoBehaviour
    {
        enum Step { Packet = 1, Wind = 2, Bed = 3, Free = 4 }

        [Header("Tuning (safe to change)")]
        public float askAfterIdleSeconds = 20f;
        public float nudgeAfterIdleSeconds = 40f;
        public float bigHintIdleSeconds = 70f;
        public int[] labelN = { 5, 3, 8 };
        public int[] labelSize = { 30, 20, 40 };
        public int[] bedWanted = { 3, 4, 5, 6, 7 };

        const float X = LevelShell.X, W = LevelShell.W;
        const string StarterSeed = "for i in range(5):\n    petal(30)\n    turn(72)";
        const string StarterBed = "flower(3, 30)\nnext_spot()\n";
        const string StarterFree = "for i in range(5):\n    flower(i + 3, 30)\n    next_spot()";

        // ---- UI ----
        LevelShell shell;
        TurtleView view;
        Kepler kepler;
        BookOfLaws book;
        RectTransform decoRoot, statusRoot, tokenRow;
        Text caption, callsText, tableText;
        InputField bodyField, mainField, lastField;
        int lastCaret;
        Image[] cardBg;
        Text[] spotStatus;
        GameObject showcaseButtons;

        // ---- state ----
        Step step;
        bool stepDone, busy, bigHintOffered;
        float lastAction, previewAt = -1f;
        int hintLevel, failCount;

        // =====================================================================
        // BUILD
        // =====================================================================
        void Awake()
        {
            shell = LevelShell.Build(this, "Level 3 · Seeds", new[] { "Seed Packet", "Wind", "Flower Bed", "My Garden" },
                OnHintButton, OnRun, OnNext);
            shell.StepClicked = n => { if (busy || shell.InShowcase) return; if (book.IsOpen) book.Close(); EnterMaybeRevisit((Step)n); };
            kepler = shell.Kepler;
            book = shell.Book;
            shell.RunBtn.GetComponentInChildren<Text>().text = "Plant";

            decoRoot = UIFactory.Stretch(shell.Garden, "Deco");
            view = TurtleView.Create(shell.Garden, new Vector2(0, 10));
            statusRoot = UIFactory.Stretch(shell.Garden, "Status");
            shell.BannerToFront();

            var code = UIFactory.Img(shell.Panel, "Code", X, 236, W, 562, Palette.CodeBg, UIFactory.Rounded).rectTransform;
            string green = Palette.Tag(Palette.LeafGreen), blue = Palette.Tag(Palette.LawBlue);
            UIFactory.Txt(code, "Header", 26, 12, W - 52, 40,
                "<color=" + green + "><b>def</b></color> <color=" + green + "><b>flower</b></color>(<color=" + blue + "><b>n</b></color>, <color=" + blue + "><b>size</b></color>):" +
                "   <color=" + Palette.Tag(Palette.Dim) + "><size=20># the seed</size></color>",
                28, Palette.Moonlight, TextAnchor.MiddleLeft);
            bodyField = CodeField(code, "Body", 62, 54, W - 88, 196, "type the seed's lines here");
            tokenRow = UIFactory.Rect(code, "Tokens", 26, 258, W - 52, 40);
            caption = UIFactory.Txt(code, "Caption", 26, 306, W - 52, 26, "", 20, Palette.Dim);
            callsText = UIFactory.Txt(code, "Calls", 26, 336, W - 52, 200, "", 26, Palette.Moonlight);
            mainField = CodeField(code, "Main", 26, 336, W - 52, 150, "type here");
            tableText = UIFactory.Txt(code, "Table", 26, 494, W - 52, 60, "", 21, Palette.Moonlight);
            lastField = bodyField;
        }

        /// <summary>A multi-line code box that scrolls with the caret and the mouse wheel,
        /// keeps the indent on Enter, closes brackets, and previews the drawing while typing.</summary>
        InputField CodeField(RectTransform parent, string name, float x, float y, float w, float h, string placeholder)
        {
            var f = UIFactory.InpMulti(parent, name, x, y, w, h, placeholder, 25);
            f.textComponent.verticalOverflow = VerticalWrapMode.Truncate;   // InputField then scrolls to keep the caret in view
            f.textComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
            f.gameObject.AddComponent<RectMask2D>();
            f.gameObject.AddComponent<WheelScroll>().Field = f;
            var helper = f.gameObject.AddComponent<CodeTyping>();
            helper.Field = f;
            f.onValueChanged.AddListener(_ => { Touch(); ResetFieldColours(); previewAt = Time.time + 0.6f; });
            return f;
        }

        // =====================================================================
        // FLOW
        // =====================================================================
        void Start()
        {
            int f = Mathf.Clamp(Progress.Furthest(3), 1, 4);
            shell.SetFurthest(f);
            Enter((Step)f);
        }

        void EnterMaybeRevisit(Step s)
        {
            Enter(s);
            if ((int)s < shell.Furthest && s != Step.Free)
            {
                stepDone = true;
                shell.NextBtn.gameObject.SetActive(true);
            }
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
            view.Clear();
            view.maxSeconds = 3f;
            ResetFieldColours();
            ClearChildren(decoRoot);
            ClearChildren(statusRoot);
            cardBg = null;
            spotStatus = null;
            tableText.text = "";
            if (showcaseButtons != null) Destroy(showcaseButtons);

            shell.RunBtn.gameObject.SetActive(true);
            shell.RunBtn.interactable = true;
            shell.HintBtn.gameObject.SetActive(s != Step.Free);
            shell.NextBtn.gameObject.SetActive(false);
            SetNextLabel("Next  >");
            bool typedMain = s == Step.Bed || s == Step.Free;
            mainField.gameObject.SetActive(typedMain);
            callsText.gameObject.SetActive(!typedMain);
            caption.text = typedMain ? "Your planting code:" : "The labels the game plants:";

            // the seed's text: saved, or the Level 1 flower with fixed numbers
            string savedBody = Progress.Get(3, "body", "");
            bodyField.SetTextWithoutNotify(savedBody.Length > 0 ? savedBody : StarterSeed);

            string g = Palette.Tag(Palette.LeafGreen), b = Palette.Tag(Palette.LawBlue);
            switch (s)
            {
                case Step.Packet:
                    shell.StepLabel.text = "STEP 1 · THE SEED PACKET";
                    shell.Title.text = "Your flower, in a seed";
                    shell.Instr.text = "Your Level 1 flower is packed into a seed called <color=" + g + "><b>flower</b></color>.\nThe label says how to plant it. Press <b>Plant</b>.";
                    if (!revisit && savedBody.Length == 0) bodyField.SetTextWithoutNotify(StarterSeed);
                    callsText.text = Label(0);
                    BuildTokens(new[] { "n", "size", "360 / n", "petal( )", "turn( )" });
                    BuildDeco();
                    kepler.Say("The garden needs lots of flowers! Here is your flower from Level 1, inside a seed. Press Plant and watch it grow.");
                    break;

                case Step.Wind:
                    shell.StepLabel.text = "STEP 2 · THE WIND";
                    shell.Title.text = "New labels in the wind";
                    shell.Instr.text = "Your seed always grows <b>5</b> petals of size <b>30</b>.\nChange it so it follows <b>every</b> label.";
                    callsText.text = Label(0) + "\nnext_spot()\n" + Label(1) + "\nnext_spot()\n" + Label(2);
                    BuildTokens(new[] { "n", "size", "360 / n", "petal( )", "turn( )" });
                    BuildDeco();
                    if (revisit) { Preview(); kepler.Say("Your seed follows every label. Press Next to go on."); }
                    else StartCoroutine(Wind());
                    break;

                case Step.Bed:
                    shell.StepLabel.text = "STEP 3 · THE FLOWER BED";
                    shell.Title.text = "Plant a flower bed";
                    shell.Instr.text = "Each plot has a label: 3, 4, 5, 6 and 7 petals, size 30.\nPlant them all. <color=" + b + "><b>next_spot()</b></color> moves Lumi to the next plot.";
                    mainField.SetTextWithoutNotify(Progress.Get(3, "main", StarterBed));
                    BuildTokens(new[] { "flower( , )", "next_spot()", "for i in range( ):", "i" });
                    BuildDeco();
                    kepler.Say(revisit ? "Here is your flower bed. Press Next to go on."
                                       : "I planted the first plot for you. Can you plant the other four?");
                    if (revisit) Preview();
                    break;

                case Step.Free:
                    shell.StepLabel.text = "MY GARDEN";
                    shell.Title.text = "Your garden";
                    shell.Instr.text = "Plant anything you like, up to 5 plots.\n<b>size</b> is up to you: about 30 fits a plot.";
                    string savedMain = Progress.Get(3, "main", "");
                    mainField.SetTextWithoutNotify(savedMain.Contains("for") ? savedMain : StarterFree);
                    BuildTokens(new[] { "flower( , )", "next_spot()", "for i in range( ):", "i", "n", "size", "360 / n" });
                    BuildDeco();
                    SetNextLabel("Finish my garden");
                    shell.NextBtn.gameObject.SetActive(true);
                    kepler.Say("Your garden, your rules. Try other petals and sizes, then press Finish my garden.");
                    Preview();
                    break;
            }
        }

        string Label(int i) => "<color=" + Palette.Tag(Palette.LeafGreen) + "><b>flower</b></color>(" + labelN[i] + ", " + labelSize[i] + ")";

        IEnumerator Wind()
        {
            busy = true;
            shell.RunBtn.interactable = false;
            yield return new WaitForSeconds(0.6f);
            shell.Banner("Whoosh!");
            shell.Gust();
            view.Shake();
            kepler.Say("Whoosh! The wind blew in two new labels. Plant again: does your seed still grow the right flowers?");
            shell.RunBtn.interactable = true;
            Touch();
            busy = false;
        }

        void Complete(string cheer)
        {
            stepDone = true;
            SaveTexts();
            Progress.Reach(3, (int)step + 1);
            shell.SetFurthest(Mathf.Max(shell.Furthest, (int)step + 1));
            shell.SetStep((int)step);
            shell.GlowHintButton(false);
            shell.NextBtn.gameObject.SetActive(true);
            kepler.Cheer(cheer);
        }

        void SetNextLabel(string s) => shell.SetNextLabel(s);

        void SaveTexts()
        {
            Progress.Set(3, "body", bodyField.text);
            if (mainField.gameObject.activeSelf) Progress.Set(3, "main", mainField.text);
        }

        void OnNext()
        {
            Touch();
            if (book.IsOpen) book.Close();
            if (step == Step.Free) { FinishGarden(); return; }
            EnterMaybeRevisit(step + 1);
        }

        // =====================================================================
        // MY GARDEN: showcase + save a picture
        // =====================================================================
        void FinishGarden()
        {
            if (shell.InShowcase) return;
            SaveTexts();
            shell.Showcase("My garden, grown with code!", 2.5f, ShowShowcaseButtons, keepOpen: true);
        }

        void ShowShowcaseButtons()
        {
            var root = UIFactory.Rect(shell.Canvas, "ShowcaseButtons", 560, 960, 800, 70);
            showcaseButtons = root.gameObject;
            UIFactory.Btn(root, "Save", 0, 0, 260, 64, "Save picture", Palette.PollenGold, Palette.NightSoil, () => StartCoroutine(SavePicture()));
            UIFactory.Btn(root, "Again", 280, 0, 240, 64, "Keep planting", Palette.Bubble, Palette.Moonlight, () =>
            {
                Destroy(showcaseButtons);
                shell.EndShowcase();
                Enter(Step.Free);
            });
            UIFactory.Btn(root, "Menu", 540, 0, 260, 64, GardenHub.Instance != null ? "Back to menu" : "Done", Palette.LeafGreen, Palette.NightSoil, () =>
            {
                if (!GardenHub.Back()) { Destroy(showcaseButtons); shell.EndShowcase(); Enter(Step.Free); }
            });
        }

        IEnumerator SavePicture()
        {
            showcaseButtons.SetActive(false);
            yield return new WaitForEndOfFrame();
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(folder) || !System.IO.Directory.Exists(folder)) folder = Application.persistentDataPath;
            string file = System.IO.Path.Combine(folder, "My garden " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(tex);
            yield return null;
            showcaseButtons.SetActive(true);
            Sfx.Play(Sfx.Unlock);
            shell.Banner("Saved!");
            var note = UIFactory.Txt(showcaseButtons.transform, "Saved", -200, -50, 1200, 40,
                "Saved on your " + (folder == Application.persistentDataPath ? "computer: " : "Desktop: ") + System.IO.Path.GetFileName(file),
                22, Palette.Moonlight, TextAnchor.MiddleCenter);
            note.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // =====================================================================
        // TOKEN BAR: click a word to put it where you are typing
        // =====================================================================
        void BuildTokens(string[] tokens)
        {
            ClearChildren(tokenRow);
            float x = 0;
            foreach (var t in tokens)
            {
                string tok = t;
                Color c = tok.StartsWith("for") ? Palette.LoopPurple
                        : tok.StartsWith("flower") ? Palette.LeafGreen
                        : tok == "n" || tok == "size" || tok == "i" || tok == "360 / n" ? Palette.LawBlue
                        : Palette.Bubble;
                Color tc = c == Palette.Bubble ? Palette.Moonlight : Palette.NightSoil;
                float w = Mathf.Max(48f, UIFactory.TextWidth(tok, 20, true) + 26);
                if (x + w > W - 52) break;
                var b = UIFactory.Btn(tokenRow, "Token", x, 0, w, 40, tok, c, tc, () => InsertToken(tok));
                b.GetComponentInChildren<Text>().fontSize = 20;
                x += w + 8;
            }
        }

        void InsertToken(string tok)
        {
            Touch();
            Sfx.Play(Sfx.Snap, 0.7f);
            var f = lastField != null && lastField.gameObject.activeInHierarchy ? lastField : bodyField;
            string text = f.text;
            int pos = Mathf.Clamp(lastCaret, 0, text.Length);
            string ins = tok;
            int caretInside = -1;
            if (tok == "petal( )" || tok == "turn( )") { ins = tok.Replace(" ", ""); caretInside = ins.Length - 1; }
            else if (tok == "flower( , )") { ins = "flower(, )"; caretInside = 7; }
            else if (tok == "for i in range( ):")
            {
                string indent = CodeTyping.LineIndent(text, pos);
                ins = "for i in range():\n" + indent + "    ";
                caretInside = "for i in range(".Length;
            }
            f.text = text.Insert(pos, ins);
            int caret = pos + (caretInside >= 0 ? caretInside : ins.Length);
            StartCoroutine(FocusAt(f, caret));
        }

        IEnumerator FocusAt(InputField f, int caret)
        {
            f.ActivateInputField();
            yield return null;
            f.caretPosition = caret;
            f.selectionAnchorPosition = caret;
            f.selectionFocusPosition = caret;
            lastField = f;
            lastCaret = caret;
        }

        // =====================================================================
        // GARDEN SET-UP
        // =====================================================================
        TurtleConfig Cfg()
        {
            var c = new TurtleConfig();
            c.Spots.Clear();
            switch (step)
            {
                case Step.Packet:
                    c.UnitPx = 4;
                    c.Spots.Add(new Vec(0, -20));
                    break;
                case Step.Wind:
                    c.UnitPx = 3.6;
                    for (int i = 0; i < 3; i++) c.Spots.Add(new Vec(-370 + i * 370, -30));
                    break;
                default:
                    c.UnitPx = 2.6;
                    for (int i = 0; i < 5; i++) c.Spots.Add(new Vec(-440 + i * 220, -60));
                    break;
            }
            return c;
        }

        // garden-local top-left coordinates of a spot (the view's centre is 10 px above the garden's)
        static Vector2 GardenPos(Vec s) => new Vector2(580f + (float)s.X, 490f - (float)s.Y);

        void BuildDeco()
        {
            var cfg = Cfg();
            var spots = cfg.Spots;
            if (step == Step.Packet || step == Step.Wind)
            {
                int n = step == Step.Packet ? 1 : 3;
                cardBg = new Image[n];
                spotStatus = new Text[n];
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = GardenPos(spots[i]);
                    // a seed label: a little tag with a hole and a seed
                    cardBg[i] = UIFactory.Img(decoRoot, "Label", p.x - 150, 70, 300, 96, Color.Lerp(Palette.MossShadow, Palette.LeafGreen, 0.12f), UIFactory.Rounded);
                    UIFactory.Img(cardBg[i].transform, "Hole", 16, 38, 20, 20, Palette.NightSoil, UIFactory.Circle);
                    UIFactory.Img(cardBg[i].transform, "Seed", 258, 34, 24, 30, Palette.PollenGold, UIFactory.Circle);
                    var t = UIFactory.Txt(cardBg[i].transform, "T", 40, 0, 216, 96,
                        "<size=20><color=" + Palette.Tag(Palette.Dim) + ">Label " + (i + 1) + "</color></size>\n" + labelN[i] + " petals · size " + labelSize[i],
                        25, Palette.Moonlight, TextAnchor.MiddleCenter, true);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    spotStatus[i] = UIFactory.Txt(statusRoot, "Status", p.x - 160, 850, 320, 40, "", 24, Palette.Moonlight, TextAnchor.MiddleCenter, true);
                }
            }
            else
            {
                spotStatus = new Text[spots.Count];
                for (int i = 0; i < spots.Count; i++)
                {
                    Vector2 p = GardenPos(spots[i]);
                    // soil and label sit UNDER the flower, so petals never cover the words
                    float below = (float)(30 * cfg.UnitPx) + 34;
                    UIFactory.Img(decoRoot, "Soil", p.x - 90, p.y + below, 180, 26, Palette.A(Palette.Dim, 0.35f), UIFactory.Circle);
                    string sign = step == Step.Bed ? bedWanted[i] + " petals" : "plot " + (i + 1);
                    spotStatus[i] = UIFactory.Txt(statusRoot, "Sign", p.x - 100, p.y + below + 30, 200, 34, sign, 24, Palette.Dim, TextAnchor.MiddleCenter, true);
                }
            }
        }

        static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        // =====================================================================
        // RUNNING
        // =====================================================================
        static string Indent(string body)
        {
            var lines = body.Replace("\r", "").Replace("\t", "    ").Split('\n');
            foreach (var l in lines)
            {
                if (l.Trim().Length == 0) continue;
                if (l[0] == ' ') return string.Join("\n", lines);
                break;
            }
            for (int i = 0; i < lines.Length; i++) lines[i] = lines[i].Length > 0 ? "    " + lines[i] : lines[i];
            return string.Join("\n", lines);
        }

        string MainText()
        {
            switch (step)
            {
                case Step.Packet: return "flower(" + labelN[0] + ", " + labelSize[0] + ")";
                case Step.Wind:
                    return "flower(" + labelN[0] + ", " + labelSize[0] + ")\nnext_spot()\nflower(" + labelN[1] + ", " + labelSize[1] +
                           ")\nnext_spot()\nflower(" + labelN[2] + ", " + labelSize[2] + ")";
                default: return mainField.text;
            }
        }

        string Map(MiniPyError e, int bodyLines, out bool inBody)
        {
            inBody = false;
            int l = e.Line;
            if (l <= 1) return e.Message;
            if (l <= 1 + bodyLines) { inBody = true; return "Line " + (l - 1) + " of your seed: " + e.Message; }
            string what = step == Step.Bed || step == Step.Free ? "your planting code" : "the labels";
            return "Line " + (l - 1 - bodyLines) + " of " + what + ": " + e.Message;
        }

        bool Build(out Trace t, out TurtleResult r, out int bodyLines, out MiniPyError err)
        {
            t = null; r = null; err = null;
            string indented = Indent(bodyField.text);
            bodyLines = indented.Split('\n').Length;
            string program = "def flower(n, size):\n" + indented + "\n" + MainText();
            try
            {
                t = MiniPyScript.Run(program);
                r = Turtle.Build(t, Cfg());
                return true;
            }
            catch (MiniPyError e) { err = e; return false; }
        }

        /// <summary>Draw what the code makes right now, quietly (no checking): the live preview while typing.</summary>
        void Preview()
        {
            if (busy || shell.InShowcase) return;
            if (bodyField.text.Trim().Length == 0) return;
            if (!Build(out var t, out var r, out _, out _)) return;
            view.ClearMarks();
            view.Show(r, p => Palette.A(Palette.PetalRose, step == Step.Free ? 1f : 0.55f), false);
        }

        void OnRun()
        {
            if (busy || shell.InShowcase) return;
            Touch();
            previewAt = -1f;
            ResetFieldColours();
            ClearStatus();
            view.ClearMarks();

            if (bodyField.text.Trim().Length == 0)
            {
                kepler.Oops("Your seed is empty. Lumi needs some lines under def flower(n, size):");
                SetFieldAlert(bodyField);
                Fail();
                return;
            }

            if (!Build(out var t, out var r, out int bodyLines, out var e))
            {
                string msg = Map(e, bodyLines, out bool inBody);
                kepler.Oops(msg);
                if (inBody) SetFieldAlert(bodyField);
                else if (e.Line > 1 + bodyLines && mainField.gameObject.activeSelf) SetFieldAlert(mainField);
                Fail();
                return;
            }
            SaveTexts();

            var callOk = new bool[t.Calls.Count];
            OrderReport[] orders = null;
            BedReport bed = null;
            switch (step)
            {
                case Step.Packet:
                    orders = new[] { t.Calls.Count > 0 ? FlowerRules.CheckOrder(t.Calls[0], labelN[0], labelSize[0]) : null };
                    if (orders[0] != null) callOk[0] = orders[0].Pass;
                    break;
                case Step.Wind:
                    orders = new OrderReport[3];
                    for (int i = 0; i < 3; i++)
                        if (i < t.Calls.Count) { orders[i] = FlowerRules.CheckOrder(t.Calls[i], labelN[i], labelSize[i]); callOk[i] = orders[i].Pass; }
                    break;
                case Step.Bed:
                    bed = FlowerRules.CheckBed(t, bedWanted);
                    for (int i = 0; i < t.Calls.Count; i++)
                        callOk[i] = t.Calls[i].Name == "flower" && t.Calls[i].Spot < bedWanted.Length && bed.PlotOk[t.Calls[i].Spot];
                    break;
                default:
                    for (int i = 0; i < callOk.Length; i++) callOk[i] = true;
                    break;
            }

            // red gap arcs for flowers that did not turn a full circle
            var cfg = Cfg();
            var arcs = new List<List<Vector2>>();
            if (step != Step.Free)
                foreach (var c in t.Calls)
                {
                    if (c.TurnSum >= 360 - 0.01 || c.Spot >= cfg.Spots.Count || c.Petals == 0) continue;
                    double maxLen = 0;
                    foreach (double s in c.PetalSizes) maxLen = Math.Max(maxLen, s);
                    arcs.Add(Arc(TurtleView.V(cfg.Spots[c.Spot]), (float)(maxLen * cfg.UnitPx + 20), 90f + (float)c.TurnSum, 90f + 360f));
                }

            Color bad = Color.Lerp(Palette.PetalRose, Palette.EmberRed, 0.6f);
            busy = true;
            shell.RunBtn.interactable = false;
            view.Show(r, p => p.Group < 0 || p.Group >= callOk.Length || callOk[p.Group] ? Palette.PetalRose : bad, true, () =>
            {
                busy = false;
                shell.RunBtn.interactable = true;
                if (arcs.Count > 0) view.SetMarks(arcs, Palette.EmberRed);
                Evaluate(t, orders, bed);
            });
        }

        static List<Vector2> Arc(Vector2 centre, float radius, float fromDeg, float toDeg)
        {
            var list = new List<Vector2>();
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(toDeg - fromDeg) / 3f));
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, (float)i / steps) * Mathf.Deg2Rad;
                list.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
            return list;
        }

        // =====================================================================
        // CHECKING
        // =====================================================================
        static string Num(double d) => d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        void Evaluate(Trace t, OrderReport[] orders, BedReport bed)
        {
            switch (step)
            {
                case Step.Packet:
                    ShowOrderStatus(t, orders);
                    if (orders[0] != null && orders[0].Pass)
                    {
                        Celebrate("It grew!");
                        Complete("It grew! One seed, one flower, exactly what the label says. But what happens when the labels change?");
                    }
                    else OrderFail(orders, new[] { 0 });
                    break;

                case Step.Wind:
                    ShowOrderStatus(t, orders);
                    var failed = new List<int>();
                    for (int i = 0; i < 3; i++) if (orders[i] == null || !orders[i].Pass) failed.Add(i);
                    if (failed.Count == 0)
                    {
                        Celebrate("Every label!");
                        Complete("One seed follows every label! The names n and size catch the numbers from the label.");
                    }
                    else OrderFail(orders, failed.ToArray());
                    break;

                case Step.Bed:
                    ShowBedSigns(bed);
                    bool hasFor = Regex.IsMatch(mainField.text, @"(?m)^\s*for\s");
                    if (bed.Pass && hasFor) StartCoroutine(Win());
                    else if (bed.Pass)
                    {
                        ShowTable();
                        kepler.Ask("All five are planted! These lines are almost the same: only one number changes. Can a loop plant them for you, in 3 lines?", Mathf.Max(1, hintLevel));
                        Fail();
                    }
                    else BedFail(bed);
                    break;
            }
        }

        /// <summary>The loop table: what i is in each turn of range(5), next to the petals each plot wants.</summary>
        void ShowTable()
        {
            string b = Palette.Tag(Palette.LawBlue), g = Palette.Tag(Palette.LeafGreen);
            tableText.text = "<color=" + b + "><b>i</b></color> in range(5):    0     1     2     3     4\n" +
                             "petals wanted:        <color=" + g + "><b>3     4     5     6     7</b></color>";
            tableText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        string OkPrefix(OrderReport[] orders)
        {
            var ok = new List<int>();
            for (int i = 0; i < orders.Length; i++) if (orders[i] != null && orders[i].Pass) ok.Add(i + 1);
            if (ok.Count == 0) return "";
            if (ok.Count == 1) return "Label " + ok[0] + " is right! ";
            return "Labels " + string.Join(" and ", ok) + " are right! ";
        }

        void OrderFail(OrderReport[] orders, int[] failed)
        {
            int k = failed[0];
            var o = orders[k];
            string head = OkPrefix(orders);
            string line;
            if (o == null) line = "Label " + (k + 1) + " grew nothing. Is the seed being planted?";
            else if (o.Why == "petals") line = "Label " + (k + 1) + " says " + labelN[k] + " petals, but the seed grew " + o.Petals + ". Where in your seed is the number of petals?";
            else if (o.Why == "size") line = "Label " + (k + 1) + " says size " + labelSize[k] + ". Which name in def flower(n, size) catches the size?";
            else line = "Label " + (k + 1) + " has a red mark. Does Lumi turn too far, or not far enough?";
            kepler.Oops(head + line);
            Fail();
        }

        void ShowOrderStatus(Trace t, OrderReport[] orders)
        {
            for (int i = 0; i < orders.Length && i < spotStatus.Length; i++)
            {
                var o = orders[i];
                if (o == null) { spotStatus[i].text = ""; continue; }
                bool ok = o.Pass;
                string s;
                if (ok) s = "OK · " + labelN[i] + " petals";
                else if (o.Why == "petals") s = o.Petals + " petals · label says " + labelN[i];
                else if (o.Why == "size") s = "size " + Num(t.Calls[i].PetalSizes.Count > 0 ? t.Calls[i].PetalSizes[0] : 0) + " · label says " + labelSize[i];
                else s = o.Why == "gap" ? "a gap" : "petals overlap";
                spotStatus[i].text = s;
                spotStatus[i].color = ok ? Palette.LeafGreen : Palette.EmberRed;
                cardBg[i].color = Color.Lerp(Palette.MossShadow, ok ? Palette.LeafGreen : Palette.EmberRed, 0.35f);
            }
        }

        void ShowBedSigns(BedReport bed)
        {
            for (int i = 0; i < spotStatus.Length; i++)
            {
                spotStatus[i].text = bedWanted[i] + " petals";
                spotStatus[i].color = bed.PlotOk[i] ? Palette.LeafGreen : Palette.EmberRed;
            }
        }

        void BedFail(BedReport bed)
        {
            var ok = new List<int>();
            int first = -1;
            for (int i = 0; i < bed.PlotOk.Length; i++)
            {
                if (bed.PlotOk[i]) ok.Add(i + 1);
                else if (first < 0) first = i;
            }
            string head = ok.Count > 0 ? "Plots " + string.Join(", ", ok) + " are right. " : "";
            if (first < 0)
                kepler.Oops("All the plots are right, but there are extra flowers. Count the flower lines in your code.");
            else
            {
                string got = bed.Got[first] < 0 ? "nothing yet" : bed.Got[first] + " petals";
                kepler.Oops(head + "Plot " + (first + 1) + " wants " + bedWanted[first] + " petals and has " + got + ".");
                if (Regex.IsMatch(mainField.text, @"(?m)^\s*for\s")) ShowTable();
            }
            Fail();
        }

        IEnumerator Win()
        {
            view.Flash(Palette.PollenGold);
            shell.Banner("You found a law!");
            kepler.Cheer("Hoo-hoo! One seed, one loop, a whole flower bed. A new page in the Book of Laws!");
            SaveTexts();
            yield return new WaitForSeconds(1.6f);
            book.Unlock(2);
            LawPages.MarkFound(2);
            Progress.Reach(3, (int)Step.Free);
            shell.SetFurthest((int)Step.Free);
            shell.SetStep((int)step);
            book.Open();
            stepDone = true;
            shell.NextBtn.gameObject.SetActive(true);
            shell.RunBtn.gameObject.SetActive(false);
            shell.HintBtn.gameObject.SetActive(false);
            kepler.Cheer("Your seed is now in the Book of Laws. Press Next to plant your own garden.");
        }

        // =====================================================================
        // KEPLER HINT LADDER (hints grow by themselves after a pause or a few tries)
        // =====================================================================
        void Update()
        {
            TrackCaret();
            if (previewAt > 0f && Time.time >= previewAt) { previewAt = -1f; Preview(); }

            if (step == Step.Free || busy || book.IsOpen || shell.InShowcase) return;
            if (stepDone) return;
            float idle = Time.time - lastAction;
            int want = 0;
            if (idle > askAfterIdleSeconds || failCount >= 2) want = 1;
            if (idle > nudgeAfterIdleSeconds || failCount >= 3) want = 2;
            if (want > hintLevel) GiveHint();
            if (!bigHintOffered && step != Step.Packet && hintLevel >= 2 && (idle > bigHintIdleSeconds || failCount >= 5))
            {
                bigHintOffered = true;
                shell.GlowHintButton(true);
                kepler.Ask("Stuck? Press the glowing Ask Kepler button for a bigger hint.", 3);
            }
        }

        void TrackCaret()
        {
            if (bodyField.isFocused) { lastField = bodyField; lastCaret = bodyField.caretPosition; }
            else if (mainField.isFocused) { lastField = mainField; lastCaret = mainField.caretPosition; }
        }

        void OnHintButton()
        {
            GiveHint(childAsked: true);
            Touch();
        }

        void Fail()
        {
            failCount++;
            lastAction = Time.time - 1f;
        }

        static bool Uses(string text, string name) => Regex.IsMatch(text, @"\b" + name + @"\b");

        void GiveHint(bool childAsked = false)
        {
            if (stepDone) { kepler.Say("You did it! Press Next when you are ready."); return; }
            if (childAsked && hintLevel >= 3) { OfferAnswer(); return; }   // hint 4: the answer, after asking
            int level = Mathf.Min(hintLevel + 1, childAsked ? 3 : 2);
            hintLevel = Mathf.Max(hintLevel, level);
            lastAction = Time.time;

            string body = bodyField.text;
            InputField target = bodyField;
            string q;
            switch (step)
            {
                case Step.Packet:
                    q = "Your seed is ready. Press the blue Plant button and watch Lumi.";
                    break;
                case Step.Wind:
                    if (!Uses(body, "n")) q = level == 1 ? "Label 2 says 3 petals, but your seed still says 5. Which word on the first line catches the number of petals?"
                                                         : "Look at the first line: def flower(n, size). Can you put n where the seed says 5?";
                    else if (!Uses(body, "size")) q = "The petals are all size 30. Which word on the first line catches the size?";
                    else q = "Look at the red marks. With n petals, how far should Lumi turn? Your Book of Laws, page 1, can help.";
                    break;
                default:
                    target = mainField;
                    q = level == 1 ? "flower(3, 30) planted 3 petals. What do the other plots need?"
                                   : "Which number changes from plot to plot? Can i from a loop make it change for you?";
                    break;
            }

            if (level == 3 && DoOnePart()) return;
            kepler.Ask(q, level);
            if (level >= 2) kepler.Nudge(target.GetComponent<RectTransform>());
        }

        /// <summary>Fill-in hint: Kepler fixes ONE part of the code (no blanks to delete) and says what he did.</summary>
        bool DoOnePart()
        {
            string body = bodyField.text;
            if (step == Step.Wind)
            {
                if (Regex.IsMatch(body, @"range\(\s*\d+\s*\)"))
                {
                    bodyField.text = Regex.Replace(body, @"range\(\s*\d+\s*\)", "range(n)", RegexOptions.None);
                    kepler.Ask("I changed range(5) to range(n), so the label decides the petals. Can you do the same for the size and the turn?", 3);
                    return true;
                }
                if (Regex.IsMatch(body, @"petal\(\s*\d+\s*\)"))
                {
                    bodyField.text = Regex.Replace(body, @"petal\(\s*\d+\s*\)", "petal(size)");
                    kepler.Ask("I changed the petal to petal(size). Now the turn: how far for n petals?", 3);
                    return true;
                }
                return false;
            }
            if (step == Step.Bed)
            {
                if (!Regex.IsMatch(mainField.text, @"(?m)^\s*for\s"))
                {
                    mainField.text = "for i in range(5):\n    flower(i, 30)\n    next_spot()";
                    kepler.Ask("I wrote a loop for you. Plant it: the plots get 0, 1, 2... petals. How many more does each one need?", 3);
                    return true;
                }
                return false;
            }
            return false;
        }

        /// <summary>Hint 4: Kepler first asks if the child wants the answer, then shows an example to copy.</summary>
        void OfferAnswer()
        {
            kepler.Ask("Still stuck? That's OK. Do you want to see the answer?", 4);
            shell.ConfirmAnswer(() =>
            {
                hintLevel = 4;
                switch (step)
                {
                    case Step.Packet:
                        shell.ShowAnswer("Your seed is already right. Just press the blue Plant button.", null);
                        break;
                    case Step.Wind:
                        shell.ShowAnswer("Copy this into your seed. n and size catch the numbers from each label:",
                            "for i in range(n):\n    petal(size)\n    turn(360 / n)");
                        kepler.Nudge(bodyField.GetComponent<RectTransform>());
                        break;
                    default:
                        shell.ShowAnswer("Copy this into your planting code. i is 0, 1, 2, 3, 4, so i + 3 is 3, 4, 5, 6, 7:",
                            "for i in range(5):\n    flower(i + 3, 30)\n    next_spot()");
                        kepler.Nudge(mainField.GetComponent<RectTransform>());
                        break;
                }
                kepler.Say("Here is the answer. Type it in yourself, then press Plant!");
            }, () => kepler.Say("Great, keep trying! Look at the red marks for a clue."));
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        void Touch() => lastAction = Time.time;

        void Celebrate(string text)
        {
            view.Flash(Palette.LeafGreen);
            shell.Banner(text);
        }

        void SetFieldAlert(InputField f) => ((Image)f.targetGraphic).color = Color.Lerp(Palette.Bubble, Palette.EmberRed, 0.5f);

        void ResetFieldColours()
        {
            if (bodyField == null || mainField == null) return;
            ((Image)bodyField.targetGraphic).color = Palette.Bubble;
            ((Image)mainField.targetGraphic).color = Palette.Bubble;
        }

        void ClearStatus()
        {
            if (spotStatus == null) return;
            if (step == Step.Packet || step == Step.Wind)
                for (int i = 0; i < spotStatus.Length; i++) { spotStatus[i].text = ""; cardBg[i].color = Color.Lerp(Palette.MossShadow, Palette.LeafGreen, 0.12f); }
            if (step == Step.Bed)
                for (int i = 0; i < spotStatus.Length; i++) spotStatus[i].color = Palette.Dim;
        }
    }

    /// <summary>Typing help for code boxes: Enter keeps the indent (and adds 4 spaces after a ':'),
    /// and Tab inserts 4 spaces.</summary>
    public class CodeTyping : MonoBehaviour
    {
        public InputField Field;
        string before = "";
        bool fixing;

        void Start()
        {
            before = Field.text;
            Field.onValueChanged.AddListener(OnChanged);
        }

        public static string LineIndent(string text, int pos)
        {
            int start = text.LastIndexOf('\n', Mathf.Clamp(pos - 1, 0, Mathf.Max(0, text.Length - 1)));
            start = pos == 0 ? 0 : start + 1;
            int i = start;
            while (i < text.Length && text[i] == ' ') i++;
            return new string(' ', i - start);
        }

        void OnChanged(string now)
        {
            if (fixing) { before = now; return; }
            int caret = Field.caretPosition;
            // exactly one character typed at the caret?
            if (now.Length == before.Length + 1 && caret > 0 && caret <= now.Length)
            {
                char c = now[caret - 1];
                string insert = null;
                int caretMove = 0;
                if (c == ')' && caret < now.Length && now[caret] == ')')
                {
                    // typing ")" over the ")" that was added automatically: step over it, don't double it
                    fixing = true;
                    string t2 = now.Remove(caret, 1);
                    Field.text = t2;
                    Field.caretPosition = caret;
                    Field.selectionAnchorPosition = caret;
                    Field.selectionFocusPosition = caret;
                    fixing = false;
                    before = t2;
                    return;
                }
                if (c == '\n')
                {
                    string prev = now.Substring(0, caret - 1);
                    int ls = prev.LastIndexOf('\n') + 1;
                    string line = prev.Substring(ls);
                    string indent = LineIndent(prev, prev.Length);
                    if (line.TrimEnd().EndsWith(":")) indent += "    ";
                    insert = indent;
                    caretMove = indent.Length;
                }
                else if (c == '\t') { now = now.Remove(caret - 1, 1); caret--; insert = "    "; caretMove = 4; }

                if (insert != null)
                {
                    fixing = true;
                    string fixedText = now.Insert(caret, insert);
                    Field.text = fixedText;
                    int nc = caret + caretMove;
                    Field.caretPosition = nc;
                    Field.selectionAnchorPosition = nc;
                    Field.selectionFocusPosition = nc;
                    fixing = false;
                    before = fixedText;
                    return;
                }
            }
            before = now;
        }
    }

    /// <summary>Mouse wheel over a code box moves the caret up/down a few lines; the box scrolls with it.</summary>
    public class WheelScroll : MonoBehaviour, IScrollHandler
    {
        public InputField Field;

        public void OnScroll(PointerEventData e)
        {
            string t = Field.text;
            if (t.Length == 0) return;
            int lines = e.scrollDelta.y > 0 ? -2 : 2;
            int pos = Mathf.Clamp(Field.caretPosition, 0, t.Length);
            for (int k = 0; k < Mathf.Abs(lines); k++)
            {
                if (lines < 0)
                {
                    int ls = t.LastIndexOf('\n', Mathf.Max(0, pos - 1));
                    if (ls < 0) { pos = 0; break; }
                    int prevStart = t.LastIndexOf('\n', Mathf.Max(0, ls - 1));
                    pos = prevStart < 0 ? 0 : prevStart + 1;
                }
                else
                {
                    int nl = t.IndexOf('\n', pos);
                    if (nl < 0) { pos = t.Length; break; }
                    pos = nl + 1;
                }
            }
            Field.caretPosition = pos;
            Field.selectionAnchorPosition = pos;
            Field.selectionFocusPosition = pos;
            Field.ForceLabelUpdate();
        }
    }
}
