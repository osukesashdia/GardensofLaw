// LEVEL 3 · FLOWER TOOL  (function, typed code)
// Step 1 Order: write the recipe under  def flower(n, size):  for one order (5 petals, size 30).
// Step 2 Wind : three orders arrive. A hard-coded recipe breaks.
// Step 3 Bed  : plant 5 plots (3 to 7 petals) with a short garden code.
// Step 4 Free : plant anything.
//
// The typed text is run by MiniPyScript. Use the menu: Garden of Laws > Create Level 3 Scene.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class Level3Game : MonoBehaviour
    {
        enum Step { Order = 1, Wind = 2, Bed = 3, Free = 4 }

        [Header("Tuning (safe to change)")]
        public float askAfterIdleSeconds = 30f;
        public float nudgeAfterIdleSeconds = 50f;
        public int[] orderN = { 5, 3, 8 };
        public int[] orderSize = { 30, 20, 40 };
        public int[] bedWanted = { 3, 4, 5, 6, 7 };

        const float X = LevelShell.X, W = LevelShell.W;

        // ---- UI ----
        LevelShell shell;
        TurtleView view;
        Kepler kepler;
        BookOfLaws book;
        RectTransform decoRoot, statusRoot;
        Text caption, callsText;
        InputField bodyField, mainField;
        GameObject toolbox;
        Image[] cardBg;
        Text[] spotStatus;   // order status (step 2) or plot sign (steps 3-4)

        // ---- state ----
        Step step;
        bool stepDone, busy;
        float lastAction;
        int hintLevel, failCount;

        // =====================================================================
        // BUILD
        // =====================================================================
        void Awake()
        {
            shell = LevelShell.Build(this, "Level 3: Flower Tool", new[] { "Order", "Wind", "Bed", "Free" },
                OnHintButton, OnRun, OnNext);
            kepler = shell.Kepler;
            book = shell.Book;

            decoRoot = UIFactory.Stretch(shell.Garden, "Deco");
            view = TurtleView.Create(shell.Garden, new Vector2(0, 10));
            statusRoot = UIFactory.Stretch(shell.Garden, "Status");
            shell.BannerToFront();

            var code = UIFactory.Img(shell.Panel, "Code", X, 230, W, 560, Palette.CodeBg, UIFactory.Rounded).rectTransform;
            string green = Palette.Tag(Palette.LeafGreen), blue = Palette.Tag(Palette.LawBlue);
            UIFactory.Txt(code, "Header", 26, 16, W - 52, 40,
                "<color=" + green + "><b>def</b></color> <color=" + green + "><b>flower</b></color>(<color=" + blue + "><b>n</b></color>, <color=" + blue + "><b>size</b></color>):",
                28, Palette.Moonlight, TextAnchor.MiddleLeft);
            bodyField = UIFactory.InpMulti(code, "Body", 62, 60, W - 88, 250, "type the recipe here", 26);
            caption = UIFactory.Txt(code, "Caption", 26, 322, W - 52, 26, "", 20, Palette.Dim);
            callsText = UIFactory.Txt(code, "Calls", 26, 352, W - 52, 180, "", 26, Palette.Moonlight);
            mainField = UIFactory.InpMulti(code, "Main", 26, 352, W - 52, 190, "type here", 26);
            UIFactory.Btn(shell.Panel, "ToolboxBtn", X + W - 170, 24, 170, 44, "Toolbox", Palette.Bubble, Palette.PollenGold, OpenToolbox);
            BuildToolbox();
            bodyField.onValueChanged.AddListener(_ => { Touch(); ResetFieldColours(); });
            mainField.onValueChanged.AddListener(_ => { Touch(); ResetFieldColours(); });
        }

        // =====================================================================
        // FLOW
        // =====================================================================
        void Start() => Enter(Step.Order);

        void Enter(Step s)
        {
            StopAllCoroutines();
            busy = false;
            step = s;
            stepDone = false;
            hintLevel = 0;
            failCount = 0;
            Touch();
            shell.SetStep((int)s);
            view.Clear();
            view.maxSeconds = 3f;
            ResetFieldColours();
            ClearChildren(decoRoot);
            ClearChildren(statusRoot);
            cardBg = null;
            spotStatus = null;

            shell.RunBtn.gameObject.SetActive(true);
            shell.RunBtn.interactable = true;
            shell.HintBtn.gameObject.SetActive(s != Step.Free);
            shell.NextBtn.gameObject.SetActive(false);
            shell.NextBtn.GetComponentInChildren<Text>().text = "Next  >";
            bool typedMain = s == Step.Bed || s == Step.Free;
            mainField.gameObject.SetActive(typedMain);
            callsText.gameObject.SetActive(!typedMain);
            caption.text = typedMain ? "Your garden code:" : "The game runs your function:";

            switch (s)
            {
                case Step.Order:
                    shell.StepLabel.text = "STEP 1 · AN ORDER";
                    shell.Title.text = "Take an order";
                    shell.Instr.text = "A customer wants a flower. Write the recipe under the first line, then press Run.\nNeed a reminder? Open the Toolbox.";
                    callsText.text = "flower(" + orderN[0] + ", " + orderSize[0] + ")";
                    BuildDeco();
                    kepler.Say("No blocks this time! Lumi has an order: 5 petals, size 30. Write the recipe under def flower(n, size): and press Run.");
                    break;

                case Step.Wind:
                    shell.StepLabel.text = "STEP 2 · THE WIND";
                    shell.Title.text = "The wind is coming...";
                    shell.Instr.text = "New orders are arriving. Does your recipe still work for every one of them?";
                    callsText.text = "flower(" + orderN[0] + ", " + orderSize[0] + ")\nnext_spot()\nflower(" + orderN[1] + ", " + orderSize[1] +
                                     ")\nnext_spot()\nflower(" + orderN[2] + ", " + orderSize[2] + ")";
                    BuildDeco();
                    StartCoroutine(Wind());
                    break;

                case Step.Bed:
                    shell.StepLabel.text = "STEP 3 · THE FLOWER BED";
                    shell.Title.text = "Plant a flower bed";
                    shell.Instr.text = "Each plot has a sign. Write the garden code under your recipe to plant them all.";
                    mainField.text = "";
                    BuildDeco();
                    kepler.Say("Time to plant a flower bed! Each plot has a sign. Write the garden code below. next_spot() moves Lumi to the next plot.");
                    break;

                case Step.Free:
                    shell.StepLabel.text = "FREE GARDEN";
                    shell.Title.text = "Your garden";
                    shell.Instr.text = "Your recipe is ready. Plant any flowers you like, up to 5 plots.";
                    BuildDeco();
                    if (GardenHub.Instance != null)
                    {
                        shell.NextBtn.gameObject.SetActive(true);
                        shell.NextBtn.GetComponentInChildren<Text>().text = "Back to garden";
                    }
                    kepler.Say("Your garden, your rules. Try any flowers you like.");
                    break;
            }
        }

        IEnumerator Wind()
        {
            busy = true;
            shell.RunBtn.interactable = false;
            yield return new WaitForSeconds(0.6f);
            shell.Banner("Whoosh!");
            view.Shake();
            kepler.Say("Whoosh! The wind brought new orders. Run your recipe again. Does it still work?");
            shell.RunBtn.interactable = true;
            Touch();
            busy = false;
        }

        void Complete(string cheer)
        {
            stepDone = true;
            shell.NextBtn.gameObject.SetActive(true);
            kepler.Cheer(cheer);
        }

        void OnNext()
        {
            Touch();
            if (book.IsOpen) book.Close();
            if (step == Step.Free) { GardenHub.Back(); return; }
            Enter(step + 1);
        }

        // =====================================================================
        // TOOLBOX: what the child found in earlier levels, to look back at
        // =====================================================================
        void BuildToolbox()
        {
            var ov = UIFactory.Stretch(shell.Canvas, "Toolbox");
            var dim = UIFactory.AddImage(ov.gameObject, new Color(0, 0, 0, 0.75f), null);
            dim.raycastTarget = true;
            toolbox = ov.gameObject;

            var page = UIFactory.Rect(ov, "Page", 0, 0, 1180, 760);
            page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = Vector2.zero;
            UIFactory.AddImage(page.gameObject, Palette.MossShadow, UIFactory.Rounded);
            UIFactory.Txt(page, "T", 40, 28, 600, 50, "Your toolbox", 38, Palette.PollenGold, TextAnchor.UpperLeft, true);

            UIFactory.Txt(page, "MovesLabel", 40, 90, 600, 28, "Lumi's moves", 22, Palette.Dim, TextAnchor.UpperLeft, true);
            UIFactory.Txt(page, "Moves", 40, 122, 1100, 190,
                "forward(30)      Lumi walks 30 steps\n" +
                "turn(60)         Lumi turns 60 degrees\n" +
                "petal(30)        draws a petal of size 30\n" +
                "branch(20)       draws a little branch\n" +
                "go_home()        back to the start of this plot\n" +
                "next_spot()      jump to the next plot", 24, Palette.Moonlight);

            string blue = Palette.Tag(Palette.LawBlue);
            CodeBox(page, 40, "From Level 1", LawPages.ToolboxCode(1), "Not found yet.\nPlay Level 1.");
            CodeBox(page, 420, "From Level 2", LawPages.ToolboxCode(2), "Not found yet.\nPlay Level 2.");
            CodeBox(page, 800, "A recipe with a name (example)",
                "def line(length):\n    forward(length)\n    go_home()\n\nline(50)\nline(80)", null);

            UIFactory.Btn(page, "Close", 980, 690, 160, 54, "Close", Palette.LawBlue, Palette.NightSoil, () => toolbox.SetActive(false));
            toolbox.SetActive(false);
        }

        static void CodeBox(RectTransform page, float x, string label, string code, string locked)
        {
            UIFactory.Txt(page, "Label", x, 330, 340, 28, label, 22, Palette.Dim, TextAnchor.UpperLeft, true);
            var bg = UIFactory.Img(page, "Box", x, 366, 340, 300, Palette.CodeBg, UIFactory.Rounded);
            string text = code ?? locked;
            Color col = code != null ? Palette.Moonlight : Palette.Dim;
            var t = UIFactory.Txt(bg.transform, "Code", 16, 14, 310, 272, text, 22, col, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void OpenToolbox()
        {
            Touch();
            toolbox.SetActive(true);
            toolbox.transform.SetAsLastSibling();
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
                case Step.Order:
                    c.UnitPx = 4;
                    c.Spots.Add(new Vec(0, -20));
                    break;
                case Step.Wind:
                    c.UnitPx = 4;
                    for (int i = 0; i < 3; i++) c.Spots.Add(new Vec(-360 + i * 360, -20));
                    break;
                default:
                    c.UnitPx = 2.8;
                    for (int i = 0; i < 5; i++) c.Spots.Add(new Vec(-440 + i * 220, -120));
                    break;
            }
            return c;
        }

        // garden-local top-left coordinates of a spot (the view's centre is 10 px above the garden's)
        static Vector2 GardenPos(Vec s) => new Vector2(580f + (float)s.X, 490f - (float)s.Y);

        void BuildDeco()
        {
            var spots = Cfg().Spots;
            if (step == Step.Order || step == Step.Wind)
            {
                int n = step == Step.Order ? 1 : 3;
                cardBg = new Image[n];
                spotStatus = new Text[n];
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = GardenPos(spots[i]);
                    cardBg[i] = UIFactory.Img(decoRoot, "Card", p.x - 140, 100, 280, 90, Palette.MossShadow, UIFactory.Rounded);
                    var t = UIFactory.Txt(cardBg[i].transform, "T", 0, 0, 280, 90,
                        "Order " + (i + 1) + "\n" + orderN[i] + " petals · size " + orderSize[i], 26, Palette.Moonlight, TextAnchor.MiddleCenter, true);
                    UIFactory.Fill(t.rectTransform);
                    spotStatus[i] = UIFactory.Txt(statusRoot, "Status", p.x - 140, 800, 280, 40, "", 24, Palette.Moonlight, TextAnchor.MiddleCenter, true);
                }
            }
            else
            {
                spotStatus = new Text[spots.Count];
                for (int i = 0; i < spots.Count; i++)
                {
                    Vector2 p = GardenPos(spots[i]);
                    UIFactory.Img(decoRoot, "Soil", p.x - 100, p.y - 18, 200, 36, Palette.A(Palette.Dim, 0.35f), UIFactory.Circle);
                    string sign = step == Step.Bed ? bedWanted[i] + " petals" : "plot " + (i + 1);
                    spotStatus[i] = UIFactory.Txt(statusRoot, "Sign", p.x - 100, p.y + 24, 200, 34, sign, 24, Palette.Dim, TextAnchor.MiddleCenter, true);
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
                case Step.Order: return "flower(" + orderN[0] + ", " + orderSize[0] + ")";
                case Step.Wind:
                    return "flower(" + orderN[0] + ", " + orderSize[0] + ")\nnext_spot()\nflower(" + orderN[1] + ", " + orderSize[1] +
                           ")\nnext_spot()\nflower(" + orderN[2] + ", " + orderSize[2] + ")";
                default: return mainField.text;
            }
        }

        string Map(MiniPyError e, int bodyLines, out bool inBody)
        {
            inBody = false;
            int l = e.Line;
            if (l <= 1) return e.Message;
            if (l <= 1 + bodyLines) { inBody = true; return "Line " + (l - 1) + " of your recipe: " + e.Message; }
            string what = step == Step.Bed || step == Step.Free ? "your garden code" : "the order list";
            return "Line " + (l - 1 - bodyLines) + " of " + what + ": " + e.Message;
        }

        void OnRun()
        {
            if (busy) return;
            Touch();
            ResetFieldColours();
            ClearStatus();
            view.ClearMarks();

            if (bodyField.text.Trim().Length == 0)
            {
                kepler.Oops("Your recipe is empty. Lumi needs some lines under def flower(n, size):");
                SetFieldAlert(bodyField);
                Fail();
                return;
            }

            string indented = Indent(bodyField.text);
            int bodyLines = indented.Split('\n').Length;
            string program = "def flower(n, size):\n" + indented + "\n" + MainText();

            Trace t; TurtleResult r;
            try
            {
                t = MiniPyScript.Run(program);
                r = Turtle.Build(t, Cfg());
            }
            catch (MiniPyError e)
            {
                string msg = Map(e, bodyLines, out bool inBody);
                kepler.Oops(msg);
                if (inBody) SetFieldAlert(bodyField);
                else if (e.Line > 1 + bodyLines && mainField.gameObject.activeSelf) SetFieldAlert(mainField);
                Fail();
                return;
            }

            // which calls are right?
            var callOk = new bool[t.Calls.Count];
            OrderReport[] orders = null;
            BedReport bed = null;
            switch (step)
            {
                case Step.Order:
                    orders = new[] { t.Calls.Count > 0 ? FlowerRules.CheckOrder(t.Calls[0], orderN[0], orderSize[0]) : null };
                    if (orders[0] != null) callOk[0] = orders[0].Pass;
                    break;
                case Step.Wind:
                    orders = new OrderReport[3];
                    for (int i = 0; i < 3; i++)
                        if (i < t.Calls.Count) { orders[i] = FlowerRules.CheckOrder(t.Calls[i], orderN[i], orderSize[i]); callOk[i] = orders[i].Pass; }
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
                case Step.Order:
                    if (orders[0] != null && orders[0].Pass)
                    {
                        Celebrate("Order done!");
                        Complete("Order done! Lumi grew exactly what was asked.");
                    }
                    else { OrderFail(orders, new[] { 0 }); }
                    break;

                case Step.Wind:
                    ShowOrderStatus(t, orders);
                    var failed = new List<int>();
                    for (int i = 0; i < 3; i++) if (orders[i] == null || !orders[i].Pass) failed.Add(i);
                    if (failed.Count == 0)
                    {
                        Celebrate("All orders done!");
                        Complete("Every order is right, with one recipe!");
                    }
                    else OrderFail(orders, failed.ToArray());
                    break;

                case Step.Bed:
                    ShowBedSigns(bed);
                    bool hasFor = Regex.IsMatch(mainField.text, @"(?m)^\s*for\s");
                    if (bed.Pass && hasFor) StartCoroutine(Win());
                    else if (bed.Pass)
                    {
                        kepler.Ask("All five are right! Can you plant them with a loop, in 3 lines?");
                        Fail();
                    }
                    else BedFail(bed);
                    break;
            }
        }

        string OkPrefix(OrderReport[] orders)
        {
            var ok = new List<int>();
            for (int i = 0; i < orders.Length; i++) if (orders[i] != null && orders[i].Pass) ok.Add(i + 1);
            if (ok.Count == 0) return "";
            if (ok.Count == 1) return "Order " + ok[0] + " is right! ";
            return "Orders " + string.Join(" and ", ok) + " are right! ";
        }

        void OrderFail(OrderReport[] orders, int[] failed)
        {
            int k = failed[0];
            var o = orders[k];
            string head = OkPrefix(orders);
            string line;
            if (o == null) line = "Order " + (k + 1) + " was not made. Is the recipe being used?";
            else if (o.Why == "petals") line = "Order " + (k + 1) + " wants " + orderN[k] + " petals, Lumi drew " + o.Petals + ". Where in your recipe is the petal count?";
            else if (o.Why == "size") line = "Order " + (k + 1) + " wants size " + orderSize[k] + ". Which name in def flower(n, size) holds the size?";
            else line = "Order " + (k + 1) + " has a red mark. Too far, or not far enough?";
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
                if (ok) s = "OK · " + orderN[i] + " petals";
                else if (o.Why == "petals") s = o.Petals + " petals · wants " + orderN[i];
                else if (o.Why == "size") s = "size " + Num(t.Calls[i].PetalSizes.Count > 0 ? t.Calls[i].PetalSizes[0] : 0) + " · wants " + orderSize[i];
                else s = o.Why;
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
            {
                kepler.Oops("All the plots are right, but there are extra flowers. Count the flowers in your code.");
            }
            else
            {
                string got = bed.Got[first] < 0 ? "no flower" : bed.Got[first] + " petals";
                kepler.Oops(head + "Plot " + (first + 1) + " wants " + bedWanted[first] + " petals and has " + got + ".");
            }
            Fail();
        }

        IEnumerator Win()
        {
            view.Flash(Palette.PollenGold);
            shell.Banner("You found a law!");
            kepler.Cheer("Hoo-hoo! One recipe, a whole garden. A new page in the Book of Laws!");
            yield return new WaitForSeconds(1.6f);
            book.Unlock(2);
            LawPages.MarkFound(2);
            book.Open();
            stepDone = true;
            shell.NextBtn.gameObject.SetActive(true);
            shell.RunBtn.gameObject.SetActive(false);
            shell.HintBtn.gameObject.SetActive(false);
            kepler.Cheer("Your recipe is now in the Book of Laws. Press Next to plant your own garden.");
        }

        // =====================================================================
        // KEPLER HINT LADDER
        // =====================================================================
        void Update()
        {
            if (step == Step.Free || busy || book.IsOpen || toolbox.activeSelf) return;
            if (stepDone) return;
            float idle = Time.time - lastAction;
            if (hintLevel == 0 && idle > askAfterIdleSeconds) GiveHint();
            else if (hintLevel == 1 && idle > nudgeAfterIdleSeconds) GiveHint();
        }

        void OnHintButton()
        {
            GiveHint(childAsked: true);
            Touch();
        }

        void Fail()
        {
            failCount++;
            if (failCount >= 2 && hintLevel == 0) GiveHint();
        }

        static bool Uses(string text, string name) => Regex.IsMatch(text, @"\b" + name + @"\b");

        void GiveHint(bool childAsked = false)
        {
            if (stepDone) { kepler.Say("You did it! Press Next when you are ready."); return; }
            int level = Mathf.Min(hintLevel + 1, childAsked ? 3 : 2);
            hintLevel = Mathf.Max(hintLevel, level);
            lastAction = Time.time;

            string body = bodyField.text;
            InputField target = bodyField;
            string q;
            string fill = null;
            switch (step)
            {
                case Step.Order:
                    q = "In Level 1, which two moves did Lumi repeat for each petal?";
                    if (body.Trim().Length == 0) fill = "for i in range(___):\n    petal(___)\n    turn(___)";
                    break;
                case Step.Wind:
                    if (!Uses(body, "n")) q = "Your recipe always makes the same flower. Which name in the first line holds the number of petals?";
                    else if (!Uses(body, "size")) q = "Your recipe always makes the same flower. Which name in the first line holds the size?";
                    else q = "Look at the red marks. Too far, or not far enough?";
                    if (!Uses(body, "n")) fill = "for i in range(___):\n    petal(___)\n    turn(360 / ___)";
                    break;
                default:
                    q = "flower(3, 30) makes 3 petals. Which numbers does i take in range(5)?";
                    target = mainField;
                    fill = "for i in range(5):\n    flower(___, 30)\n    next_spot()";
                    break;
            }

            if (level == 3 && fill != null)
            {
                target.text = fill;
                kepler.Ask("I wrote the start for you. Fill in each ___ . What goes in the blanks?");
                return;
            }
            kepler.Ask(q);
            if (level >= 2) kepler.Nudge(target.GetComponent<RectTransform>());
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
            ((Image)bodyField.targetGraphic).color = Palette.Bubble;
            ((Image)mainField.targetGraphic).color = Palette.Bubble;
        }

        void ClearStatus()
        {
            if (spotStatus == null) return;
            if (step == Step.Wind)
                for (int i = 0; i < spotStatus.Length; i++) { spotStatus[i].text = ""; cardBg[i].color = Palette.MossShadow; }
            if (step == Step.Order && cardBg != null) cardBg[0].color = Palette.MossShadow;
            if (step == Step.Bed)
                for (int i = 0; i < spotStatus.Length; i++) spotStatus[i].color = Palette.Dim;
        }
    }
}
