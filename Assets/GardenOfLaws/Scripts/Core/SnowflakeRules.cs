// Level 2 checks, on the program's values (not the picture). PURE: no UnityEngine.
using System;
using System.Collections.Generic;

namespace GardenOfLaws
{
    public class ArmReport { public int Branches; public bool BranchAtCentre; public bool Pass; }

    public class SnowflakeReport
    {
        public int Arms, OkCount;
        public bool[] ArmOk;
        public double TotalTurn;
        public bool Pass;
        public string Why; // "ok", "off_centre", "around_again", "too_little", "too_much"
    }

    public static class SnowflakeRules
    {
        public static ArmReport CheckArm(Trace t, TurtleResult r)
        {
            var rep = new ArmReport { Branches = r.BranchPoints.Count };
            foreach (var p in r.BranchPoints) if (Dist(p, r.Origin) < 1.0) rep.BranchAtCentre = true;
            rep.Pass = rep.Branches == 3 && !rep.BranchAtCentre;
            return rep;
        }

        public static SnowflakeReport Check(Trace t, TurtleResult r, int arms)
        {
            var rep = new SnowflakeReport { Arms = arms, ArmOk = new bool[Math.Max(arms, 0)] };
            var marks = new List<IterMark>();
            foreach (var m in r.Marks) if (m.Var == "arm") marks.Add(m);

            var claimed = new bool[Math.Max(arms, 1)];
            bool allAtCentre = marks.Count > 0;
            for (int i = 0; i < marks.Count && i < arms; i++)
            {
                var m = marks[i];
                bool centre = Dist(m.Pos, r.Origin) < 1.0;
                if (!centre) { allAtCentre = false; continue; }
                for (int k = 0; k < arms; k++)
                {
                    if (claimed[k]) continue;
                    double want = (90 + k * 360.0 / arms) % 360;
                    double diff = Math.Abs(m.Heading - want);
                    diff = Math.Min(diff, 360 - diff);
                    if (diff < 0.5) { claimed[k] = true; rep.ArmOk[i] = true; break; }
                }
            }
            foreach (bool b in rep.ArmOk) if (b) rep.OkCount++;
            if (marks.Count != arms) allAtCentre = false;

            foreach (var c in t.Cmds) if (c.Kind == CmdKind.Turn) rep.TotalTurn += c.Value;

            bool totalOk = Math.Abs(rep.TotalTurn - 360) < 0.01;
            rep.Pass = rep.OkCount == arms && marks.Count == arms && totalOk;

            double rem = rep.TotalTurn % 360;
            bool multiple = Math.Abs(rem) < 0.01 || Math.Abs(rem) > 359.99;
            if (rep.Pass) rep.Why = "ok";
            else if (!allAtCentre) rep.Why = "off_centre";
            else if (multiple && rep.TotalTurn > 360.01) rep.Why = "around_again";
            else if (rep.TotalTurn < 360) rep.Why = "too_little";
            else rep.Why = "too_much";
            return rep;
        }

        static double Dist(Vec a, Vec b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
