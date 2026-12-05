// MiniPy: a tiny evaluator for Python-style math expressions.
// Level 1 only needs one expression, e.g. "360 / n".
// Supports: numbers, variables, + - * / // % **, parentheses, unary minus.
// Errors are written for kids (Kepler shows them).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace GardenOfLaws
{
    public class MiniPyError : Exception
    {
        /// <summary>1-based source line the error belongs to, or -1 when unknown.</summary>
        public int Line { get; }
        public MiniPyError(string kidMessage) : base(kidMessage) { Line = -1; }
        public MiniPyError(string kidMessage, int line) : base(kidMessage) { Line = line; }
    }

    public static class MiniPy
    {
        enum T { Num, Name, Op, LParen, RParen, End }

        struct Tok
        {
            public T type;
            public string text;
            public double num;
        }

        /// <summary>Removes a surrounding "turn( ... )" if the child typed the whole call.</summary>
        public static string StripTurn(string src)
        {
            if (src == null) return "";
            string s = src.Trim();
            if (s.StartsWith("turn(") && s.EndsWith(")"))
                s = s.Substring(5, s.Length - 6).Trim();
            return s;
        }

        public static double Eval(string src, IDictionary<string, double> vars)
        {
            var p = new Parser(Tokenize(src), vars);
            double v = p.ParseExpr();
            if (p.Peek.type != T.End)
            {
                if (p.Peek.type == T.RParen) throw new MiniPyError("There is an extra ')'. Every '(' needs exactly one ')'.");
                throw new MiniPyError("I didn't expect '" + p.Peek.text + "' there. Is an operator like + - * / missing?");
            }
            if (double.IsNaN(v) || double.IsInfinity(v)) throw new MiniPyError("That number is too strange for Lumi to turn.");
            return v;
        }

        /// <summary>True if the expression mentions the given variable name.</summary>
        public static bool Uses(string src, string name)
        {
            try
            {
                foreach (var t in Tokenize(src))
                    if (t.type == T.Name && t.text == name) return true;
            }
            catch (MiniPyError) { }
            return false;
        }

        static List<Tok> Tokenize(string src)
        {
            var list = new List<Tok>();
            if (string.IsNullOrWhiteSpace(src)) throw new MiniPyError("The box is empty. Type how much Lumi should turn.");
            int i = 0;
            while (i < src.Length)
            {
                char c = src[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (char.IsDigit(c) || (c == '.' && i + 1 < src.Length && char.IsDigit(src[i + 1])))
                {
                    int s = i;
                    while (i < src.Length && (char.IsDigit(src[i]) || src[i] == '.')) i++;
                    string numText = src.Substring(s, i - s);
                    if (!double.TryParse(numText, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                        throw new MiniPyError("'" + numText + "' is not a number Python understands.");
                    list.Add(new Tok { type = T.Num, text = numText, num = d });
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int s = i;
                    while (i < src.Length && (char.IsLetterOrDigit(src[i]) || src[i] == '_')) i++;
                    string nm = src.Substring(s, i - s);
                    if (nm.Trim('_').Length == 0) throw new MiniPyError("Fill in the blank ___ first.");
                    list.Add(new Tok { type = T.Name, text = nm });
                    continue;
                }
                if (c == '(') { list.Add(new Tok { type = T.LParen, text = "(" }); i++; continue; }
                if (c == ')') { list.Add(new Tok { type = T.RParen, text = ")" }); i++; continue; }
                if (c == '*' && i + 1 < src.Length && src[i + 1] == '*') { list.Add(new Tok { type = T.Op, text = "**" }); i += 2; continue; }
                if (c == '/' && i + 1 < src.Length && src[i + 1] == '/') { list.Add(new Tok { type = T.Op, text = "//" }); i += 2; continue; }
                if ("+-*/%".IndexOf(c) >= 0) { list.Add(new Tok { type = T.Op, text = c.ToString() }); i++; continue; }
                if (c == '×') throw new MiniPyError("Python writes 'times' with a star: *");
                if (c == '÷') throw new MiniPyError("Python writes 'divide' with a slash: /");
                if (c == '°') throw new MiniPyError("No need for the ° sign. Python only wants the number.");
                if (c == ',') throw new MiniPyError("Python uses a dot for decimals, like 2.5 (not 2,5).");
                throw new MiniPyError("Python doesn't know the sign '" + c + "'.");
            }
            list.Add(new Tok { type = T.End, text = "end" });
            return list;
        }

        class Parser
        {
            readonly List<Tok> toks;
            readonly IDictionary<string, double> vars;
            int pos;

            public Parser(List<Tok> t, IDictionary<string, double> v) { toks = t; vars = v; }
            public Tok Peek => toks[pos];
            Tok Next() => toks[pos++];

            public double ParseExpr()
            {
                double v = ParseTerm();
                while (Peek.type == T.Op && (Peek.text == "+" || Peek.text == "-"))
                {
                    string op = Next().text;
                    double r = ParseTerm();
                    v = op == "+" ? v + r : v - r;
                }
                return v;
            }

            double ParseTerm()
            {
                double v = ParseUnary();
                while (Peek.type == T.Op && (Peek.text == "*" || Peek.text == "/" || Peek.text == "//" || Peek.text == "%"))
                {
                    string op = Next().text;
                    double r = ParseUnary();
                    if (op != "*" && r == 0) throw new MiniPyError("Lumi can't divide by zero!");
                    switch (op)
                    {
                        case "*": v *= r; break;
                        case "/": v /= r; break;
                        case "//": v = Math.Floor(v / r); break;
                        case "%": v = v - r * Math.Floor(v / r); break;
                    }
                }
                return v;
            }

            double ParseUnary()
            {
                if (Peek.type == T.Op && (Peek.text == "-" || Peek.text == "+"))
                {
                    string op = Next().text;
                    double v = ParseUnary();
                    return op == "-" ? -v : v;
                }
                return ParsePower();
            }

            double ParsePower()
            {
                double b = ParseAtom();
                if (Peek.type == T.Op && Peek.text == "**")
                {
                    Next();
                    double e = ParseUnary();
                    return Math.Pow(b, e);
                }
                return b;
            }

            double ParseAtom()
            {
                Tok t = Next();
                switch (t.type)
                {
                    case T.Num:
                        if (Peek.type == T.Name || Peek.type == T.LParen)
                            throw new MiniPyError("Python needs a * between " + t.text + " and " + Peek.text + ". Try " + t.text + " * " + Peek.text);
                        return t.num;
                    case T.Name:
                        if (vars != null && vars.TryGetValue(t.text, out double v)) return v;
                        if (vars != null && vars.ContainsKey(t.text.ToLowerInvariant()))
                            throw new MiniPyError("Python cares about small and CAPITAL letters. Did you mean '" + t.text.ToLowerInvariant() + "'?");
                        throw new MiniPyError("Lumi doesn't know the name '" + t.text + "'. Which names can you see in the code?");
                    case T.LParen:
                        double inner = ParseExpr();
                        if (Peek.type != T.RParen) throw new MiniPyError("A '(' is missing its ')'.");
                        Next();
                        return inner;
                    case T.RParen:
                        throw new MiniPyError("There is a ')' with nothing before it.");
                    case T.End:
                        throw new MiniPyError("Something is missing at the end. A number or a name should come after the last sign.");
                    default:
                        throw new MiniPyError("Two signs in a row: '" + t.text + "'. Put a number or a name between them.");
                }
            }
        }
    }
}
