// MiniPyScript: a tiny Python interpreter for Levels 2 and 3. PURE: no UnityEngine.
// Supports: def, for ... in range(...), assignment, and calls. One statement per line.
// Running a program gives a Trace: the turtle commands and one record per function call.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace GardenOfLaws
{
    public enum CmdKind { Forward, Turn, Petal, Branch, GoHome, NextSpot, Iter }

    public struct Cmd
    {
        public CmdKind Kind;
        public double Value;
        public string Var;   // Iter: loop variable name (Value = its value this iteration)
        public int Line;
        public int Call;     // index into Trace.Calls of the outermost user-function call running now, or -1
    }

    public class CallRecord
    {
        public string Name;
        public double[] Args;
        public int Line;
        public int Petals;
        public double TurnSum;
        public List<double> PetalSizes = new List<double>();
        public int Spot;             // spot index when the call started
        public int FirstCmd, EndCmd; // [FirstCmd, EndCmd) in Trace.Cmds
    }

    public class Trace
    {
        public List<Cmd> Cmds = new List<Cmd>();
        public List<CallRecord> Calls = new List<CallRecord>();
        public Dictionary<string, double> Globals;
    }

    public static class MiniPyScript
    {
        public const int MaxSteps = 20000, MaxDepth = 20, MaxRange = 200;

        static readonly string[] Builtins = { "forward", "turn", "petal", "branch", "go_home", "next_spot" };

        static readonly Regex DefRe = new Regex(@"^def\s+([A-Za-z_]\w*)\s*\((.*)\)\s*:$");
        static readonly Regex ForRe = new Regex(@"^for\s+([A-Za-z_]\w*)\s+in\s+range\((.*)\)\s*:$");
        static readonly Regex AssignRe = new Regex(@"^([A-Za-z_]\w*)\s*=(?!=)\s*(.+)$");
        static readonly Regex CallRe = new Regex(@"^([A-Za-z_]\w*)\s*\((.*)\)$");
        static readonly Regex HeaderWord = new Regex(@"^(for|def)\b");

        enum NK { Def, For, Assign, Call }

        class Node
        {
            public NK Kind;
            public int Line;
            public string Name;          // def/call name, for var, assign target
            public string[] Params;      // def
            public string[] Args;        // call args, for range args
            public string Expr;          // assignment expression
            public List<Node> Body = new List<Node>();
        }

        struct SrcLine { public int No, Indent; public string Text; }

        public static Trace Run(string source)
        {
            var lines = Split(source);
            var top = new List<Node>();
            int idx = 0;
            if (lines.Count > 0)
            {
                if (lines[0].Indent > 0) throw new MiniPyError("This line starts with spaces, but there is no 'for' or 'def' above it.", lines[0].No);
                top = ParseBlock(lines, ref idx, 0);
                if (idx < lines.Count) throw new MiniPyError("The spaces at the start of this line don't line up with the lines above it.", lines[idx].No);
            }

            var defs = new Dictionary<string, Node>();
            foreach (var n in top) if (n.Kind == NK.Def)
            {
                if (Array.IndexOf(Builtins, n.Name) >= 0)
                    throw new MiniPyError("'" + n.Name + "' is already one of Lumi's moves. Pick another name.", n.Line);
                defs[n.Name] = n;
            }
            foreach (var n in top) Validate(n, defs, 0);

            var run = new Runner { defs = defs, trace = new Trace() };
            var globals = new Dictionary<string, double>();
            run.trace.Globals = globals;
            run.Exec(top, globals, true);
            return run.trace;
        }

        // ---------------------------------------------------------------- parsing

        static List<SrcLine> Split(string source)
        {
            var res = new List<SrcLine>();
            if (string.IsNullOrEmpty(source)) return res;
            string[] raw = source.Replace("\r", "").Replace("\t", "    ").Split('\n');
            for (int i = 0; i < raw.Length; i++)
            {
                string l = raw[i];
                int hash = l.IndexOf('#');
                if (hash >= 0) l = l.Substring(0, hash);
                l = l.TrimEnd();
                if (l.Length == 0) continue;
                int ind = 0;
                while (ind < l.Length && l[ind] == ' ') ind++;
                res.Add(new SrcLine { No = i + 1, Indent = ind, Text = l.Substring(ind) });
            }
            return res;
        }

        static List<Node> ParseBlock(List<SrcLine> lines, ref int i, int indent)
        {
            var list = new List<Node>();
            while (i < lines.Count && lines[i].Indent == indent)
            {
                var l = lines[i];
                var node = ParseStatement(l);
                i++;
                if (node.Kind == NK.Def || node.Kind == NK.For)
                {
                    string kw = node.Kind == NK.Def ? "def" : "for";
                    if (i >= lines.Count || lines[i].Indent <= indent)
                        throw new MiniPyError("The '" + kw + "' on line " + l.No + " needs at least one line under it, moved right with spaces.", l.No);
                    node.Body = ParseBlock(lines, ref i, lines[i].Indent);
                    if (i < lines.Count && lines[i].Indent > indent)
                        throw new MiniPyError("The spaces at the start of this line don't line up with the lines above it.", lines[i].No);
                }
                else if (i < lines.Count && lines[i].Indent > indent)
                    throw new MiniPyError("This line starts with spaces, but there is no 'for' or 'def' above it.", lines[i].No);
                list.Add(node);
            }
            if (i < lines.Count && lines[i].Indent > indent)
                throw new MiniPyError("The spaces at the start of this line don't line up with the lines above it.", lines[i].No);
            return list;
        }

        static Node ParseStatement(SrcLine l)
        {
            string t = l.Text;
            Match m;
            if ((m = DefRe.Match(t)).Success)
            {
                var ps = new List<string>();
                string inner = m.Groups[2].Value.Trim();
                if (inner.Length > 0)
                    foreach (var p in inner.Split(','))
                    {
                        string name = p.Trim();
                        if (!Regex.IsMatch(name, @"^[A-Za-z_]\w*$"))
                            throw new MiniPyError("Lumi doesn't understand this line. Check the spelling and the ( ).", l.No);
                        ps.Add(name);
                    }
                return new Node { Kind = NK.Def, Line = l.No, Name = m.Groups[1].Value, Params = ps.ToArray() };
            }
            if ((m = ForRe.Match(t)).Success)
                return new Node { Kind = NK.For, Line = l.No, Name = m.Groups[1].Value, Args = SplitArgs(m.Groups[2].Value, l.No) };
            if (HeaderWord.IsMatch(t))
            {
                if (!t.EndsWith(":")) throw new MiniPyError("A line that starts with '" + HeaderWord.Match(t).Value + "' needs a ':' at the end.", l.No);
                throw new MiniPyError("Lumi doesn't understand this line. Check the spelling and the ( ).", l.No);
            }
            if ((m = AssignRe.Match(t)).Success)
                return new Node { Kind = NK.Assign, Line = l.No, Name = m.Groups[1].Value, Expr = m.Groups[2].Value };
            if ((m = CallRe.Match(t)).Success)
                return new Node { Kind = NK.Call, Line = l.No, Name = m.Groups[1].Value, Args = SplitArgs(m.Groups[2].Value, l.No) };
            throw new MiniPyError("Lumi doesn't understand this line. Check the spelling and the ( ).", l.No);
        }

        static string[] SplitArgs(string s, int line)
        {
            if (s.Trim().Length == 0) return new string[0];
            var res = new List<string>();
            int depth = 0, start = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '(') depth++;
                else if (c == ')') depth--;
                else if (c == ',' && depth == 0) { res.Add(s.Substring(start, i - start)); start = i + 1; }
            }
            res.Add(s.Substring(start));
            foreach (var a in res)
                if (a.Trim().Length == 0)
                    throw new MiniPyError("There is an empty spot between the commas. Put a number there.", line);
            return res.ToArray();
        }

        static int BuiltinArity(string name) => (name == "go_home" || name == "next_spot") ? 0 : 1;

        static void Validate(Node n, Dictionary<string, Node> defs, int depth)
        {
            switch (n.Kind)
            {
                case NK.Def:
                    if (depth > 0) throw new MiniPyError("A 'def' has to start at the left edge of the code.", n.Line);
                    foreach (var c in n.Body) Validate(c, defs, depth + 1);
                    break;
                case NK.For:
                    if (n.Args.Length < 1 || n.Args.Length > 2)
                        throw new MiniPyError("range() needs 1 or 2 numbers inside the ( ).", n.Line);
                    foreach (var c in n.Body) Validate(c, defs, depth + 1);
                    break;
                case NK.Call:
                    if (Array.IndexOf(Builtins, n.Name) >= 0)
                    {
                        int k = BuiltinArity(n.Name);
                        if (n.Args.Length != k)
                            throw new MiniPyError(k == 1 ? n.Name + "() needs 1 number, like " + n.Name + "(30)."
                                                         : n.Name + "() needs nothing inside the ( ).", n.Line);
                    }
                    else if (defs.TryGetValue(n.Name, out var d))
                    {
                        if (n.Args.Length != d.Params.Length)
                            throw new MiniPyError(n.Name + " needs " + d.Params.Length + " number" + (d.Params.Length == 1 ? "" : "s") +
                                                  (d.Params.Length > 0 ? ": " + string.Join(" and ", d.Params) : "") + ".", n.Line);
                    }
                    else throw new MiniPyError(UnknownName(n.Name, defs), n.Line);
                    break;
            }
        }

        static string UnknownName(string name, Dictionary<string, Node> defs)
        {
            string low = name.ToLowerInvariant();
            foreach (var b in Builtins)
                if (b == low) return "Python cares about small and CAPITAL letters. Did you mean '" + b + "'?";
            foreach (var k in defs.Keys)
                if (k.ToLowerInvariant() == low) return "Python cares about small and CAPITAL letters. Did you mean '" + k + "'?";
            string known = "forward, turn, petal, branch, go_home, next_spot";
            foreach (var k in defs.Keys) known += ", " + k;
            return "Lumi doesn't know '" + name + "'. Lumi knows: " + known + ".";
        }

        // ---------------------------------------------------------------- running

        class Runner
        {
            public Dictionary<string, Node> defs;
            public Trace trace;
            int steps, userDepth, spot, currentCall = -1;

            void Step(int line)
            {
                if (++steps > MaxSteps) throw new MiniPyError("Lumi is tired: too many steps. Is a loop too big?", line);
            }

            double Eval(string expr, Dictionary<string, double> scope, int line)
            {
                try { return MiniPy.Eval(expr, scope); }
                catch (MiniPyError e) when (e.Line < 0) { throw new MiniPyError(e.Message, line); }
            }

            static int WholeNumber(double v, int line)
            {
                if (Math.Abs(v - Math.Round(v)) > 1e-9) throw new MiniPyError("range() needs a whole number.", line);
                return (int)Math.Round(v);
            }

            public void Exec(List<Node> body, Dictionary<string, double> scope, bool top)
            {
                foreach (var n in body)
                {
                    if (n.Kind == NK.Def) continue;
                    Step(n.Line);
                    switch (n.Kind)
                    {
                        case NK.Assign:
                            scope[n.Name] = Eval(n.Expr, scope, n.Line);
                            break;
                        case NK.For:
                            {
                                double a = Eval(n.Args[0], scope, n.Line);
                                int start = 0, stop;
                                if (n.Args.Length == 2) { start = WholeNumber(a, n.Line); stop = WholeNumber(Eval(n.Args[1], scope, n.Line), n.Line); }
                                else stop = WholeNumber(a, n.Line);
                                int count = Math.Max(0, stop - start);
                                if (count > MaxRange) throw new MiniPyError("That loop is too long for Lumi (more than " + MaxRange + " times).", n.Line);
                                for (int v = start; v < stop; v++)
                                {
                                    scope[n.Name] = v;
                                    trace.Cmds.Add(new Cmd { Kind = CmdKind.Iter, Var = n.Name, Value = v, Line = n.Line, Call = currentCall });
                                    Exec(n.Body, scope, false);
                                }
                                break;
                            }
                        case NK.Call:
                            DoCall(n, scope);
                            break;
                    }
                }
            }

            void Emit(CmdKind k, double v, int line)
            {
                trace.Cmds.Add(new Cmd { Kind = k, Value = v, Line = line, Call = currentCall });
            }

            void DoCall(Node n, Dictionary<string, double> scope)
            {
                if (Array.IndexOf(Builtins, n.Name) >= 0)
                {
                    double v = n.Args.Length > 0 ? Eval(n.Args[0], scope, n.Line) : 0;
                    var rec = currentCall >= 0 ? trace.Calls[currentCall] : null;
                    switch (n.Name)
                    {
                        case "forward": Emit(CmdKind.Forward, v, n.Line); break;
                        case "turn": Emit(CmdKind.Turn, v, n.Line); if (rec != null) rec.TurnSum += v; break;
                        case "petal": Emit(CmdKind.Petal, v, n.Line); if (rec != null) { rec.Petals++; rec.PetalSizes.Add(v); } break;
                        case "branch": Emit(CmdKind.Branch, v, n.Line); break;
                        case "go_home": Emit(CmdKind.GoHome, 0, n.Line); break;
                        case "next_spot": spot++; Emit(CmdKind.NextSpot, 0, n.Line); break;
                    }
                    return;
                }

                var d = defs[n.Name];
                if (userDepth + 1 > MaxDepth)
                    throw new MiniPyError(n.Name + " keeps calling itself. Lumi is going round in circles!", n.Line);

                var args = new double[n.Args.Length];
                for (int i = 0; i < args.Length; i++) args[i] = Eval(n.Args[i], scope, n.Line);

                var local = new Dictionary<string, double>(trace.Globals);
                for (int i = 0; i < d.Params.Length; i++) local[d.Params[i]] = args[i];

                int savedCall = currentCall;
                if (userDepth == 0)
                {
                    trace.Calls.Add(new CallRecord { Name = n.Name, Args = args, Line = n.Line, Spot = spot, FirstCmd = trace.Cmds.Count });
                    currentCall = trace.Calls.Count - 1;
                }
                userDepth++;
                try { Exec(d.Body, local, false); }
                finally
                {
                    userDepth--;
                    if (userDepth == 0)
                    {
                        trace.Calls[currentCall].EndCmd = trace.Cmds.Count;
                        currentCall = savedCall;
                    }
                }
            }
        }
    }
}
