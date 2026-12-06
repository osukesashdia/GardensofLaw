// LEVEL 2 · SNOWFLAKE  (nested loop, drag-and-drop code blocks)
// Step 1 Arm      : fill the empty slot so one arm has 3 little branches.
// Step 2 Snowflake: wrap the arm in the purple loop block, then choose the block that spreads the arms.
// Step 3 Wind     : the wind brings 8 arms. The old turn breaks. Edit the number in the turn block.
// Step 4 Law      : one turn that fits 5, 6 and 8 arms (Lumi tests all three).
// Step 5 Free     : any number of arms and colour.
//
// The blocks are written out as Python text and run by MiniPyScript, so the code panel
// always shows exactly what runs. Use the menu: Garden of Laws > Create Level 2 Scene.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public class Level2Game : MonoBehaviour
    {
        enum Step { Arm = 1, Snowflake = 2, Wind = 3, Law = 4, Free = 5 }

        [Header("Tuning (safe to change)")]
        public float askAfterIdleSeconds = 20f;
        public float nudgeAfterIdleSeconds = 40f;
        public float bigHintIdleSeconds = 70f;
        public int windArms = 8;
        public int[] lawTests = { 5, 6, 8 };

        const float X = LevelShell.X, W = LevelShell.W;

        // ---- UI ----
        LevelShell shell;
        TurtleView view;
        Kepler kepler;
        BookOfLaws book;
        Text instrText, statusText;
        RectTransform codeRows, paletteRow, chipsRow, freeRow, colorRow;
        Text paletteLabel, armsValue;
        Slider armsSlider;
        Text armsText;
        Image[] testChips;
        Text[] testChipText;
        BlockSlot slotA, slotB, wrapSlot;

        // ---- model ----
        Step step;
        bool stepDone, busy, wrapped, slotAFixed;
        int arms = 6, slotBLine;
        BlockData keepA, keepB;
        Color freeColour = Color.Lerp(Palette.Moonlight, Palette.LawBlue, 0.15f);
        float lastAction;
        int hintLevel, failCount;
        bool bigHintOffered;
        string law = "";

        // =====================================================================
        // BUILD
        // =====================================================================
        void Awake()
        {
            shell = LevelShell.Build(this, "Level 2 · Snowflake", new[] { "Arm", "Snowflake", "Wind", "Law", "Free" },
                OnHintButton, OnRun, OnNext);
            shell.StepClicked = GoBack;
            kepler = shell.Kepler;
            book = shell.Book;
            instrText = shell.Instr;

            view = TurtleView.Create(shell.Garden, new Vector2(0, 10));
            statusText = UIFactory.Txt(shell.Garden, "Status", 0, 900, 1160, 50, "", 30, Palette.Moonlight, TextAnchor.MiddleCenter, true);
            shell.BannerToFront();

            var panel = shell.Panel;
            var code = UIFactory.Img(panel, "Code", X, 244, W, 410, Palette.CodeBg, UIFactory.Rounded).rectTransform;
            UIFactory.Txt(code, "Lang", W - 120, 12, 100, 24, "python", 18, Palette.Dim, TextAnchor.UpperRight);
            codeRows = UIFactory.Rect(code, "Rows", 0, 0, W, 410);

            paletteLabel = UIFactory.Txt(panel, "BlocksLabel", X, 664, W, 26, "Blocks", 20, Palette.Dim, TextAnchor.UpperLeft, true);
            paletteRow = UIFactory.Rect(panel, "Palette", X, 694, W, 52);

            // free step: arms slider + colours
            freeRow = UIFactory.Rect(panel, "RowArms", X, 664, W, 56);
            UIFactory.Txt(freeRow, "Label", 0, 0, 100, 56, "arms", 30, Palette.LawBlue, TextAnchor.MiddleLeft, true);
            armsSlider = UIFactory.Sld(freeRow, "Slider", 110, 4, 410, 48, 3, 12, 6, Palette.LawBlue);
            armsValue = UIFactory.Txt(freeRow, "Value", 530, 0, 108, 56, "6", 34, Palette.LawBlue, TextAnchor.MiddleRight, true);
            armsSlider.onValueChanged.AddListener(OnArmsSlider);

            colorRow = UIFactory.Rect(panel, "RowColour", X, 730, W, 60);
            UIFactory.Txt(colorRow, "Label", 0, 0, 100, 60, "colour", 26, Palette.Dim, TextAnchor.MiddleLeft, true);
            Color[] swatches = { Palette.Moonlight, Palette.PetalRose, Palette.PollenGold, Palette.LawBlue, Palette.LoopPurple, Palette.LeafGreen };
            for (int i = 0; i < swatches.Length; i++)
            {
                Color sc = swatches[i];
                var b = UIFactory.Btn(colorRow, "Swatch", 110 + i * 74, 4, 52, 52, "", sc, Color.clear, () => { Touch(); freeColour = sc; RedrawFree(); });
                ((Image)b.targetGraphic).sprite = UIFactory.Circle;
                ((Image)b.targetGraphic).type = Image.Type.Simple;
            }

            // test chips (law step)
            chipsRow = UIFactory.Rect(panel, "Tests", X, 756, W, 48);
            testChips = new Image[lawTests.Length];
            testChipText = new Text[lawTests.Length];
            float cw = (W - 12 * (lawTests.Length - 1)) / lawTests.Length;
            for (int i = 0; i < lawTests.Length; i++)
            {
                testChips[i] = UIFactory.Img(chipsRow, "Test", i * (cw + 12), 0, cw, 48, Palette.CodeBg, UIFactory.Rounded);
                testChipText[i] = UIFactory.Txt(testChips[i].transform, "T", 0, 0, cw, 48, "arms = " + lawTests[i], 24, Palette.Dim, TextAnchor.MiddleCenter, true);
                UIFactory.Fill(testChipText[i].rectTransform);
            }
        }

        // =====================================================================
        // FLOW
        // =====================================================================
        void Start()
        {
            int f = Mathf.Clamp(Progress.Furthest(2), 1, 5);
            shell.SetFurthest(f);
            law = Progress.Get(2, "law", "");
            if (f >= 2) slotAFixed = true;
            if (f >= 3)
            {
                wrapped = true;
                var saved = Progress.Get(2, "turnBlock", "60");
                keepB = new BlockData(BlockKind.Turn, saved);
            }
            Enter((Step)f);
        }

        void SaveTurnBlock()
        {
            if (slotB != null && slotB.Data != null && slotB.Data.Kind == BlockKind.Turn) Progress.Set(2, "turnBlock", slotB.Data.Arg);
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
            statusText.text = "";
            view.ClearMarks();
            view.maxSeconds = 3f;

            shell.RunBtn.gameObject.SetActive(s != Step.Free);
            shell.RunBtn.interactable = true;
            shell.HintBtn.gameObject.SetActive(s != Step.Free);
            shell.NextBtn.gameObject.SetActive(false);
            SetNextLabel("Next  >");
            chipsRow.gameObject.SetActive(false);
            freeRow.gameObject.SetActive(false);
            colorRow.gameObject.SetActive(false);
            paletteRow.gameObject.SetActive(true);
            paletteLabel.gameObject.SetActive(true);

            switch (s)
            {
                case Step.Arm:
                    if (revisit) { wrapped = false; slotAFixed = true; arms = 6; }
                    else { wrapped = false; slotAFixed = false; keepA = null; keepB = null; arms = 6; }
                    shell.StepLabel.text = "STEP 1 · ONE ARM";
                    shell.Title.text = "Build one arm";
                    instrText.text = "Lumi walks out along an arm of a snowflake and comes back.\nFill the empty slot with a block, then press Run.";
                    BuildCode();
                    BuildPalette(false);
                    if (revisit) { ShowStatic(); kepler.Say("Here is the arm you built. Press Next to go on."); }
                    else
                    {
                        view.Clear();
                        kepler.Say("Hoo! A snowflake starts with one arm. Drop a block into the empty slot, then press Run.");
                    }
                    break;

                case Step.Snowflake:
                    shell.StepLabel.text = "STEP 2 · THE SNOWFLAKE";
                    shell.Title.text = "From one arm to a snowflake";
                    instrText.text = "One arm is lonely.\nBuild a whole snowflake with 6 arms.";
                    arms = 6;
                    if (revisit) wrapped = true;
                    BuildCode();
                    BuildPalette(wrapped);
                    ShowStatic();
                    kepler.Say(revisit ? "Here is your snowflake with 6 arms. Press Next to go on."
                                       : "One arm is not a snowflake. Can you make Lumi repeat the whole arm? Look at the purple block.");
                    break;

                case Step.Wind:
                    shell.StepLabel.text = "STEP 3 · THE WIND";
                    shell.Title.text = "The wind is coming...";
                    instrText.text = "The wind changes the snowflake.\nFix your block so every arm fits again.";
                    if (revisit)
                    {
                        wrapped = true;
                        arms = windArms;
                        BuildCode();
                        BuildPalette(true);
                        ShowStatic();
                        kepler.Say("The wind brought " + windArms + " arms, and you fixed it. Press Next to go on.");
                    }
                    else
                    {
                        BuildCode();
                        BuildPalette(true);
                        shell.RunBtn.interactable = false;
                        StartCoroutine(Wind());
                    }
                    break;

                case Step.Law:
                    shell.StepLabel.text = "STEP 4 · THE LAW";
                    shell.Title.text = "One turn for every snowflake";
                    instrText.text = "The wind keeps changing <b>arms</b>: one number can't fit them all.\n<b>Type</b> a rule in your <color=" + Palette.Tag(Palette.LawBlue) + "><b>turn( )</b></color> block, like in Level 1.";
                    chipsRow.gameObject.SetActive(true);
                    ResetChips();
                    if (revisit) wrapped = true;
                    BuildCode();
                    BuildPalette(true);
                    statusText.text = "";
                    kepler.Say("No new blocks this time: you write the rule yourself! In Level 1 you wrote one turn for every flower. Can you do it for every snowflake?");
                    if (slotB != null && slotB.Field != null) kepler.Nudge(slotB.Field.GetComponent<RectTransform>());
                    break;

                case Step.Free:
                    shell.StepLabel.text = "FREE GARDEN";
                    shell.Title.text = "Make your own snowflake";
                    instrText.text = "Your rule works for any snowflake. Drag the slider and pick a colour.";
                    paletteRow.gameObject.SetActive(false);
                    paletteLabel.gameObject.SetActive(false);
                    freeRow.gameObject.SetActive(true);
                    colorRow.gameObject.SetActive(true);
                    arms = 6;
                    armsSlider.SetValueWithoutNotify(6);
                    armsValue.text = "6";
                    BuildCode();
                    if (slotB != null) slotB.Locked = true;
                    SetNextLabel("Finish my snowflake");
                    shell.NextBtn.gameObject.SetActive(true);
                    RedrawFree();
                    kepler.Say("There is no right answer here. When your snowflake is just right, press Finish my snowflake.");
                    break;
            }
        }

        void MarkRevisitDone()
        {
            stepDone = true;
            shell.NextBtn.gameObject.SetActive(true);
        }

        /// <summary>The child clicked an earlier step chip to look back at it.</summary>
        void GoBack(int stepNo)
        {
            if (busy) return;
            if (book.IsOpen) book.Close();
            Enter((Step)stepNo);
            if (stepNo < shell.Furthest && (Step)stepNo != Step.Free) MarkRevisitDone();
        }

        void Complete(string cheer)
        {
            stepDone = true;
            SaveTurnBlock();
            Progress.Reach(2, (int)step + 1);
            shell.SetFurthest(Mathf.Max(shell.Furthest, (int)step + 1));
            shell.SetStep((int)step);
            shell.GlowHintButton(false);
            shell.NextBtn.gameObject.SetActive(true);
            kepler.Cheer(cheer);
        }

        void OnNext()
        {
            Touch();
            if (book.IsOpen) book.Close();
            if (step == Step.Free)
            {
                if (shell.InShowcase) return;
                shell.Showcase("Your snowflake!", 3.5f, GoToLevel3);
                return;
            }
            int nx = (int)step + 1;
            Enter((Step)nx);
            if (nx < shell.Furthest && (Step)nx != Step.Free) MarkRevisitDone();
        }

        void GoToLevel3()
        {
            {
                if (GardenHub.Go(3)) return;
                if (Application.CanStreamedLevelBeLoaded("Level3_FlowerTool")) SceneManager.LoadScene("Level3_FlowerTool");
                else { shell.EndShowcase(); kepler.Say("Level 3 is not in the build yet. Use Garden of Laws > Create Level 3 Scene."); }
            }
        }

        void SetNextLabel(string s) => shell.SetNextLabel(s);

        // =====================================================================
        // CODE PANEL (rebuilt when the structure changes)
        // =====================================================================
        static string K(string s) => "<color=" + Palette.Tag(Palette.LoopPurple) + "><b>" + s + "</b></color>";
        static string V(string s) => "<color=" + Palette.Tag(Palette.LawBlue) + "><b>" + s + "</b></color>";

        int row;

        void BuildCode()
        {
            if (slotA != null) keepA = slotA.Data;
            if (slotB != null) keepB = slotB.Data;
            for (int i = codeRows.childCount - 1; i >= 0; i--) Destroy(codeRows.GetChild(i).gameObject);
            slotA = slotB = wrapSlot = null;
            armsText = null;
            row = 0;

            if (!wrapped)
            {
                if (step == Step.Snowflake)
                {
                    armsText = TextRow(0, ArmsLine());   // arms = 6 is there before the loop block arrives
                    wrapSlot = SlotRow(0, 330, k => k == BlockKind.OuterLoop);
                    wrapSlot.Changed += OnWrapChanged;
                }
                TextRow(0, K("for") + " b " + K("in") + " " + K("range") + "(3):");
                TextRow(1, "forward(30)");
                if (slotAFixed) TextRow(1, "branch(20)");
                else
                {
                    slotA = SlotRow(1, 330, k => k != BlockKind.OuterLoop);
                    if (keepA != null) slotA.Put(keepA, true);
                    slotA.Changed += OnSlotChanged;
                }
            }
            else
            {
                armsText = TextRow(0, ArmsLine());
                TextRow(0, K("for") + " arm " + K("in") + " " + K("range") + "(arms):");
                TextRow(1, K("for") + " b " + K("in") + " " + K("range") + "(3):");
                TextRow(2, "forward(30)");
                TextRow(2, "branch(20)");
                TextRow(1, "go_home()");
                slotB = SlotRow(1, 400, k => k != BlockKind.OuterLoop);
                if (keepB != null) slotB.Put(keepB, true);
                slotB.Changed += OnSlotChanged;
            }
        }

        Text TextRow(int indent, string rich)
        {
            var t = UIFactory.Txt(codeRows, "Row", 26 + indent * 36, 20 + row * 46, W - 52 - indent * 36, 46, rich, 28, Palette.Moonlight, TextAnchor.MiddleLeft);
            row++;
            return t;
        }

        BlockSlot SlotRow(int indent, float width, Func<BlockKind, bool> accepts)
        {
            var s = BlockSlot.Create(codeRows, "Slot", 26 + indent * 36, 20 + row * 46 + 2, width, 42, accepts);
            row++;
            return s;
        }

        string ArmsLine() => step == Step.Law
            ? "arms = <color=" + Palette.Tag(Palette.Dim) + ">(the wind decides)</color>"
            : "arms = " + V(arms.ToString());

        void UpdateArmsText() { if (armsText != null) armsText.text = ArmsLine(); }

        void OnSlotChanged()
        {
            Touch();
            if (step != Step.Arm) SaveTurnBlock();
            if (slotA != null) slotA.SetAlert(false);
            if (slotB != null)
            {
                slotB.SetAlert(false);
                if (slotB.Field != null) ((Image)slotB.Field.targetGraphic).color = Palette.Bubble;
            }
        }

        void OnWrapChanged()
        {
            Touch();
            if (wrapSlot != null && wrapSlot.Data != null && wrapSlot.Data.Kind == BlockKind.OuterLoop && !wrapped)
                StartCoroutine(DoWrap());
        }

        IEnumerator DoWrap()
        {
            yield return null; // let the drop finish before the rows are rebuilt
            wrapped = true;
            arms = 6;
            BuildCode();
            BuildPalette(true);
            statusText.text = "";
            view.Clear();
            kepler.Say("The purple block repeats the arm. Press Run to see what Lumi draws.");
        }

        /// <summary>The Python that runs. armsOverride substitutes the number of arms (Law tests).</summary>
        string Source(int armsOverride = -1)
        {
            int a = armsOverride > 0 ? armsOverride : arms;
            var L = new List<string>();
            slotBLine = 0;
            if (!wrapped)
            {
                L.Add("for b in range(3):");
                L.Add("    forward(30)");
                if (slotAFixed) L.Add("    branch(20)");
                else if (slotA != null && slotA.Data != null) L.Add("    " + slotA.Data.Text);
            }
            else
            {
                L.Add("arms = " + a);
                L.Add("for arm in range(arms):");
                L.Add("    for b in range(3):");
                L.Add("        forward(30)");
                L.Add("        branch(20)");
                L.Add("    go_home()");
                if (slotB != null && slotB.Data != null) { L.Add("    " + slotB.Data.Text); slotBLine = L.Count; }
            }
            return string.Join("\n", L);
        }

        // =====================================================================
        // PALETTE
        // =====================================================================
        void BuildPalette(bool turnBlocks)
        {
            for (int i = paletteRow.childCount - 1; i >= 0; i--) Destroy(paletteRow.GetChild(i).gameObject);
            paletteLabel.text = "Blocks";
            if (step == Step.Law)
            {
                // no blocks to pick from: the child types the rule into the turn block
                paletteLabel.text = "Need a reminder?";
                var page1 = UIFactory.Btn(paletteRow, "Page1", 0, 0, 330, 52, "Book of Laws, page 1", Palette.Bubble, Palette.PollenGold, () => { Touch(); book.OpenPage(0); });
                page1.GetComponentInChildren<Text>().fontSize = 22;
                var tip = UIFactory.Txt(paletteRow, "Tip", 346, 0, W - 346, 52, "The name for the number of arms is <color=" + Palette.Tag(Palette.LawBlue) + "><b>arms</b></color>.", 21, Palette.Moonlight, TextAnchor.MiddleLeft);
                tip.lineSpacing = 0.95f;
                return;
            }
            var blocks = new List<BlockData>();
            if (step == Step.Snowflake && !wrapped) blocks.Add(new BlockData(BlockKind.OuterLoop));
            else if (!turnBlocks)
            {
                blocks.Add(new BlockData(BlockKind.Branch, "20"));
                blocks.Add(new BlockData(BlockKind.Turn, "60"));
                blocks.Add(new BlockData(BlockKind.Forward, "40"));
            }
            else
            {
                blocks.Add(new BlockData(BlockKind.Turn, "45"));
                blocks.Add(new BlockData(BlockKind.Turn, "60"));
                blocks.Add(new BlockData(BlockKind.Forward, "40"));
                blocks.Add(new BlockData(BlockKind.Turn, "90"));
            }
            float x = 0;
            foreach (var b in blocks)
            {
                float w = b.Kind == BlockKind.OuterLoop ? 320 : 150;
                var item = BlockPaletteItem.Create(paletteRow, x, 0, w, 52, b, b.Kind == BlockKind.OuterLoop ? 20 : 22);
                item.OnClicked = PutInFirstSlot;
                x += w + 12;
            }
        }

        void PutInFirstSlot(BlockData d)
        {
            Touch();
            var slots = new[] { wrapSlot, slotA, slotB };
            foreach (var s in slots)
                if (s != null && s.IsEmpty && s.Accepts(d.Kind) && s.Put(d)) return;
            foreach (var s in slots)
                if (s != null && !s.Locked && s.Accepts(d.Kind) && s.Put(d)) return;
        }

        // =====================================================================
        // RUNNING
        // =====================================================================
        bool TryRun(string src, out Trace t, out TurtleResult r)
        {
            t = null; r = null;
            try
            {
                t = MiniPyScript.Run(src);
                r = Turtle.Build(t, new TurtleConfig { UnitPx = 4, GroupByLoopVar = "arm" });
                return true;
            }
            catch (MiniPyError e)
            {
                ShowError(e);
                return false;
            }
        }

        void ShowError(MiniPyError e)
        {
            kepler.Oops(e.Message);
            if (slotB != null && slotBLine > 0 && e.Line == slotBLine)
            {
                slotB.SetAlert(true);
                if (slotB.Field != null) ((Image)slotB.Field.targetGraphic).color = Color.Lerp(Palette.Bubble, Palette.EmberRed, 0.5f);
            }
            else if (slotA != null) slotA.SetAlert(true);
            Fail();
        }

        void ShowStatic()
        {
            if (TryRun(Source(), out var t, out var r)) view.Show(r, p => Palette.Moonlight, false);
        }

        void OnRun()
        {
            if (busy || step == Step.Free) return;
            Touch();
            if (step == Step.Law) { StartCoroutine(RunTests()); return; }

            if (slotA != null) slotA.SetAlert(false);
            if (slotB != null) slotB.SetAlert(false);
            if (!TryRun(Source(), out var t, out var r)) return;

            ArmReport armRep = null;
            SnowflakeReport flake = null;
            Func<TurtlePath, Color> colour;
            if (!wrapped)
            {
                armRep = SnowflakeRules.CheckArm(t, r);
                bool ok = armRep.Pass;
                colour = p => ok || step != Step.Arm ? Palette.Moonlight : Palette.EmberRed;
            }
            else
            {
                flake = SnowflakeRules.Check(t, r, arms);
                var f = flake;
                // red arms first, matching arms on top, so a stack of arms still shows the good one
                r.Paths = r.Paths.OrderBy(p => ArmOk(f, p.Group) ? 1 : 0).ToList();
                colour = p => ArmOk(f, p.Group) ? Color.Lerp(Palette.Moonlight, Palette.LawBlue, 0.15f) : Palette.EmberRed;
            }

            busy = true;
            shell.RunBtn.interactable = false;
            view.Show(r, colour, true, () =>
            {
                busy = false;
                shell.RunBtn.interactable = true;
                Evaluate(armRep, flake);
            });
        }

        static bool ArmOk(SnowflakeReport f, int group) => group >= 0 && group < f.ArmOk.Length && f.ArmOk[group];

        void Evaluate(ArmReport armRep, SnowflakeReport flake)
        {
            if (armRep != null)
            {
                if (step == Step.Snowflake)
                {
                    statusText.text = "One arm. Where are the others?";
                    kepler.Say("One arm is not a snowflake. Can you make Lumi repeat the whole arm? Look at the purple block.");
                    return;
                }
                if (armRep.Pass)
                {
                    Celebrate("Arm done!");
                    if (slotA != null) { slotA.Locked = true; slotAFixed = true; }
                    Complete("One arm with three branches! A snowflake needs more than one arm, though...");
                }
                else
                {
                    kepler.Oops("Lumi went out and back, but the arm has no little branches. Which block makes a branch?");
                    if (slotA != null) slotA.SetAlert(true);
                    Fail();
                }
                return;
            }

            statusText.text = flake.OkCount + " of " + arms + " arms match.";
            if (flake.Pass)
            {
                if (step == Step.Snowflake)
                {
                    Celebrate("Perfect!");
                    Complete("A perfect snowflake! Six arms, all the same.");
                }
                else
                {
                    Celebrate("It fits!");
                    Complete("It fits again! But the wind never stops...");
                }
                return;
            }

            if (slotB != null && slotB.IsEmpty)
                kepler.Ask("Lumi drew 6 arms... but where are they? Something is missing after go_home().");
            else
                kepler.Oops(FailLine(flake, arms));
            if (slotB != null) slotB.SetAlert(true);
            Fail();
        }

        static string FailLine(SnowflakeReport f, int a)
        {
            string head = f.OkCount + " of " + a + " arms match. ";
            switch (f.Why)
            {
                case "too_little": return head + "The snowflake has an empty side. Should Lumi turn more, or less?";
                case "off_centre": return "The arms don't start from the middle any more. What did your block do after go_home()?";
                default: return head + "Some arms land on top of others. Should Lumi turn more, or less?";
            }
        }

        IEnumerator Wind()
        {
            busy = true;
            yield return new WaitForSeconds(0.6f);
            arms = windArms;
            UpdateArmsText();
            shell.Banner("Whoosh!");
            shell.Gust();
            view.Shake();
            shell.Title.text = "A snowflake with " + arms + " arms";
            kepler.Say("The wind brought a snowflake with " + arms + " arms. Your old turn doesn't fit any more! Click the number in your turn block.");
            if (TryRun(Source(), out var t, out var r))
            {
                var f = SnowflakeRules.Check(t, r, arms);
                r.Paths = r.Paths.OrderBy(p => ArmOk(f, p.Group) ? 1 : 0).ToList();
                bool done = false;
                view.Show(r, p => ArmOk(f, p.Group) ? Color.Lerp(Palette.Moonlight, Palette.LawBlue, 0.15f) : Palette.EmberRed, true, () => done = true);
                while (!done) yield return null;
                statusText.text = f.OkCount + " of " + arms + " arms match.";
            }
            shell.RunBtn.interactable = true;
            hintLevel = 0;
            failCount = 0;
            Touch();
            busy = false;
        }

        IEnumerator RunTests()
        {
            // first check the code for typos, using the middle test
            if (!TryRun(Source(lawTests[0]), out _, out _)) yield break;

            busy = true;
            shell.RunBtn.interactable = false;
            ResetChips();
            kepler.Say("Lumi is testing your turn on every snowflake...");
            view.maxSeconds = 1.3f;
            int passed = 0;
            var passedList = new List<int>();
            for (int i = 0; i < lawTests.Length; i++)
            {
                int a = lawTests[i];
                testChips[i].color = Palette.A(Palette.LawBlue, 0.5f);
                if (!TryRun(Source(a), out var t, out var r)) break;
                var f = SnowflakeRules.Check(t, r, a);
                r.Paths = r.Paths.OrderBy(p => ArmOk(f, p.Group) ? 1 : 0).ToList();
                bool done = false;
                view.Show(r, p => ArmOk(f, p.Group) ? Color.Lerp(Palette.Moonlight, Palette.LawBlue, 0.15f) : Palette.EmberRed, true, () => done = true);
                while (!done) yield return null;
                statusText.text = f.OkCount + " of " + a + " arms match.";
                if (f.Pass) { passed++; passedList.Add(a); }
                testChips[i].color = f.Pass ? Palette.LeafGreen : Palette.EmberRed;
                testChipText[i].color = Palette.NightSoil;
                yield return new WaitForSeconds(f.Pass ? 0.35f : 0.9f);
            }
            view.maxSeconds = 3f;
            busy = false;
            shell.RunBtn.interactable = true;

            if (passed == lawTests.Length)
            {
                law = slotB != null && slotB.Data != null ? slotB.Data.Text : "";
                StartCoroutine(Win());
                yield break;
            }

            string list = string.Join(", ", passedList);
            bool usesArms = slotB != null && slotB.Data != null && MiniPy.Uses(slotB.Data.Arg, "arms");
            if (passed > 0 && !usesArms)
                kepler.Oops("It works for arms = " + list + ". Your turn is always the same number, but arms changes. Can your turn change too?");
            else if (passed > 0)
                kepler.Oops("It works for arms = " + list + ". Look at the red arms on the others. Too far, or not far enough?");
            else
                kepler.Oops("No snowflake fits yet. Look at the red arms. Too far, or not far enough?");
            if (slotB != null) slotB.SetAlert(true);
            Fail();
        }

        IEnumerator Win()
        {
            view.Flash(Palette.PollenGold);
            shell.Banner("You found a law!");
            kepler.Cheer("Hoo-hoo! One snowflake rule for any number of arms. A new page in the Book of Laws!");
            yield return new WaitForSeconds(1.6f);
            book.Unlock(1);
            LawPages.MarkFound(1);
            Progress.Set(2, "law", law);
            SaveTurnBlock();
            Progress.Reach(2, (int)Step.Free);
            book.Open();
            stepDone = true;
            shell.NextBtn.gameObject.SetActive(true);
            shell.RunBtn.gameObject.SetActive(false);
            shell.HintBtn.gameObject.SetActive(false);
            kepler.Cheer("Your rule is now in the Book of Laws. Press Next to make your own snowflakes.");
        }

        // ---- free step ----
        void OnArmsSlider(float v)
        {
            Touch();
            arms = (int)v;
            armsValue.text = arms.ToString();
            UpdateArmsText();
            RedrawFree();
        }

        void RedrawFree()
        {
            if (step != Step.Free) return;
            if (TryRun(Source(), out var t, out var r))
            {
                statusText.text = "";
                view.Show(r, p => freeColour, false);
            }
            else view.Clear();
        }

        // =====================================================================
        // KEPLER HINT LADDER
        // =====================================================================
        void Update()
        {
            if (step == Step.Free || busy || book.IsOpen || shell.InShowcase) return;
            if (stepDone) return;
            float idle = Time.time - lastAction;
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
            lastAction = Time.time;

            string q;
            RectTransform target = null;
            switch (step)
            {
                case Step.Arm:
                    q = "How many little branches does a snowflake arm have? Which block makes one?";
                    if (slotA != null) target = slotA.Rt;
                    break;
                case Step.Snowflake:
                    if (!wrapped)
                    {
                        q = "Which block can repeat other lines?";
                        if (wrapSlot != null) target = wrapSlot.Rt;
                    }
                    else
                    {
                        q = "After one arm, Lumi is back in the middle. Which way should Lumi face for the next arm?";
                        if (slotB != null) target = slotB.Rt;
                    }
                    break;
                case Step.Wind:
                    q = "More arms than before. Should each turn be bigger, or smaller?";
                    if (slotB != null) target = slotB.Field != null ? slotB.Field.GetComponent<RectTransform>() : slotB.Rt;
                    break;
                default:
                    q = level == 1 ? "Open the Book of Laws, page 1. How did you make one turn for every flower?"
                                   : "In Level 1 the number of petals was n. Here the number of arms is called arms. Can you use it in your turn block?";
                    if (slotB != null) target = slotB.Field != null ? slotB.Field.GetComponent<RectTransform>() : slotB.Rt;
                    break;
            }

            if (level == 3 && step == Step.Law && slotB != null && slotB.Field != null)
            {
                slotB.Field.text = "360 / ";
                kepler.Ask("I wrote the start for you in the turn block: 360 / ... What comes next?", 3);
                return;
            }
            kepler.Ask(q, level);
            if (level >= 2) kepler.Nudge(target);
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
                    case Step.Arm:
                        shell.ShowAnswer("Drag the branch(20) block into the empty slot, then press Run.", "branch(20)");
                        break;
                    case Step.Snowflake:
                        if (!wrapped) shell.ShowAnswer("Drag the purple loop block into the slot at the top. It repeats the whole arm.", "for arm in range(arms):");
                        else shell.ShowAnswer("Put a turn block after go_home(). 6 arms × 60° = 360°, one full turn.", "turn(60)");
                        break;
                    case Step.Wind:
                        shell.ShowAnswer("Click the number in your turn block and type 45. 8 arms × 45° = 360°.", "turn(45)");
                        break;
                    default:
                        shell.ShowAnswer("Click inside your turn block and type this. A full turn, shared among all the arms:", "turn(360 / arms)");
                        break;
                }
                if (slotB != null) kepler.Nudge(slotB.Rt);
                kepler.Say("Here is the answer. Copy it in yourself, then press Run!");
            }, () => kepler.Say("Great, keep trying! Look at the red arms for a clue."));
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        void Touch() => lastAction = Time.time;

        void ResetChips()
        {
            for (int i = 0; i < testChips.Length; i++)
            {
                testChips[i].color = Palette.CodeBg;
                testChipText[i].color = Palette.Dim;
                testChipText[i].text = "arms = " + lawTests[i];
            }
        }

        void Celebrate(string text)
        {
            view.Flash(Palette.LeafGreen);
            shell.Banner(text);
        }
    }
}
