// Level 3 checks, on the program's values (not the picture). PURE: no UnityEngine.
using System;

namespace GardenOfLaws
{
    public class OrderReport { public bool Pass; public int Petals; public double TurnSum; public bool SizeOk; public string Why; }

    public class BedReport
    {
        public bool Pass;
        public bool[] PlotOk;
        public int[] Got;      // petals drawn in each plot, -1 when no flower was planted there
        public string Why;     // "ok", "wrong", "extra"
    }

    public static class FlowerRules
    {
        public static OrderReport CheckOrder(CallRecord c, int n, double size)
        {
            var r = new OrderReport { Petals = c.Petals, TurnSum = c.TurnSum, SizeOk = true };
            foreach (double s in c.PetalSizes) if (Math.Abs(s - size) > 0.01) r.SizeOk = false;
            bool closed = Math.Abs(c.TurnSum - 360) < 0.01;
            r.Pass = c.Petals == n && closed && r.SizeOk;
            if (r.Pass) r.Why = "ok";
            else if (c.Petals != n) r.Why = "petals";
            else if (!r.SizeOk) r.Why = "size";
            else if (c.TurnSum < 360) r.Why = "gap";
            else r.Why = "overlap";
            return r;
        }

        public static BedReport CheckBed(Trace t, int[] wanted)
        {
            var rep = new BedReport { PlotOk = new bool[wanted.Length], Got = new int[wanted.Length] };
            int flowerCalls = 0;
            for (int k = 0; k < wanted.Length; k++)
            {
                rep.Got[k] = -1;
                int found = 0;
                CallRecord hit = null;
                foreach (var c in t.Calls)
                    if (c.Name == "flower" && c.Spot == k) { found++; hit = c; }
                if (found == 1)
                {
                    rep.Got[k] = hit.Petals;
                    rep.PlotOk[k] = hit.Args.Length >= 2 && CheckOrder(hit, wanted[k], hit.Args[1]).Pass;
                }
            }
            foreach (var c in t.Calls) if (c.Name == "flower") flowerCalls++;
            bool all = true;
            foreach (bool b in rep.PlotOk) if (!b) all = false;
            rep.Pass = all && flowerCalls == wanted.Length;
            rep.Why = !all ? "wrong" : flowerCalls != wanted.Length ? "extra" : "ok";
            return rep;
        }
    }
}
