// Turtle: turns a Trace (commands) into polylines. PURE: no UnityEngine.
// Start: position Spots[0], heading 90 degrees (up), y up, units in pixels.
using System;
using System.Collections.Generic;

namespace GardenOfLaws
{
    public struct Vec { public double X, Y; public Vec(double x, double y) { X = x; Y = y; } }

    public enum PathKind { Line, Petal, Branch }

    public class TurtlePath
    {
        public List<Vec> Pts = new List<Vec>();
        public PathKind Kind;
        public int Group;
        public bool Closed;
    }

    public class IterMark { public string Var; public double Value; public Vec Pos; public double Heading; }

    public class TurtleConfig
    {
        public double UnitPx = 4;                 // length unit -> px
        public double PetalWidthRatio = 0.42;
        public double BranchAngle = 45;           // each branch() draws two strokes at heading +/- this
        public List<Vec> Spots = new List<Vec> { new Vec() };
        public string GroupByLoopVar = null;      // "arm" in Level 2: Group = current value of that loop var; else Group = Cmd.Call
    }

    public class TurtleResult
    {
        public List<TurtlePath> Paths = new List<TurtlePath>();
        public List<IterMark> Marks = new List<IterMark>();
        public List<Vec> BranchPoints = new List<Vec>();
        public Vec Origin;                        // Spots[0]
    }

    public static class Turtle
    {
        const int PetalHalf = 12;

        public static TurtleResult Build(Trace t, TurtleConfig c)
        {
            var res = new TurtleResult();
            var spots = c.Spots;
            res.Origin = spots[0];
            Vec pos = spots[0];
            double heading = 90;
            int spot = 0;
            int loopGroup = 0;
            TurtlePath openLine = null;

            foreach (var cmd in t.Cmds)
            {
                int group = c.GroupByLoopVar != null ? loopGroup : cmd.Call;
                switch (cmd.Kind)
                {
                    case CmdKind.Iter:
                        if (c.GroupByLoopVar != null && cmd.Var == c.GroupByLoopVar) loopGroup = (int)cmd.Value;
                        res.Marks.Add(new IterMark { Var = cmd.Var, Value = cmd.Value, Pos = pos, Heading = Norm(heading) });
                        break;

                    case CmdKind.Turn:
                        heading += cmd.Value;
                        break;

                    case CmdKind.Forward:
                        {
                            NeedSpot(spot, spots, cmd);
                            Vec np = Move(pos, heading, cmd.Value * c.UnitPx);
                            if (openLine != null && openLine.Group == group && Near(Last(openLine), pos)) openLine.Pts.Add(np);
                            else
                            {
                                openLine = new TurtlePath { Kind = PathKind.Line, Group = group };
                                openLine.Pts.Add(pos);
                                openLine.Pts.Add(np);
                                res.Paths.Add(openLine);
                            }
                            pos = np;
                            break;
                        }

                    case CmdKind.Petal:
                        {
                            NeedSpot(spot, spots, cmd);
                            openLine = null;
                            var p = new TurtlePath { Kind = PathKind.Petal, Group = group, Closed = true };
                            double L = cmd.Value * c.UnitPx, W = L * c.PetalWidthRatio;
                            double h = heading * Math.PI / 180;
                            Vec dir = new Vec(Math.Cos(h), Math.Sin(h)), side = new Vec(-dir.Y, dir.X);
                            for (int k = 0; k <= PetalHalf; k++)
                            {
                                double u = (double)k / PetalHalf, w = W * 0.5 * Math.Sin(Math.PI * u);
                                p.Pts.Add(new Vec(pos.X + dir.X * u * L + side.X * w, pos.Y + dir.Y * u * L + side.Y * w));
                            }
                            for (int k = PetalHalf - 1; k >= 0; k--)
                            {
                                double u = (double)k / PetalHalf, w = W * 0.5 * Math.Sin(Math.PI * u);
                                p.Pts.Add(new Vec(pos.X + dir.X * u * L - side.X * w, pos.Y + dir.Y * u * L - side.Y * w));
                            }
                            res.Paths.Add(p);
                            break;
                        }

                    case CmdKind.Branch:
                        {
                            NeedSpot(spot, spots, cmd);
                            openLine = null;
                            res.BranchPoints.Add(pos);
                            foreach (double sign in new[] { 1.0, -1.0 })
                            {
                                var p = new TurtlePath { Kind = PathKind.Branch, Group = group };
                                p.Pts.Add(pos);
                                p.Pts.Add(Move(pos, heading + sign * c.BranchAngle, cmd.Value * c.UnitPx));
                                res.Paths.Add(p);
                            }
                            break;
                        }

                    case CmdKind.GoHome:
                        NeedSpot(spot, spots, cmd);
                        openLine = null;
                        pos = spots[spot];
                        break;

                    case CmdKind.NextSpot:
                        openLine = null;
                        spot++;
                        if (spot > spots.Count)
                            throw new MiniPyError("There are no more plots. Lumi has only " + spots.Count + ".", cmd.Line);
                        if (spot < spots.Count) pos = spots[spot];
                        heading = 90;
                        break;
                }
            }
            return res;
        }

        // next_spot() may step one past the last plot (the loop's last call), but nothing can be drawn there.
        static void NeedSpot(int spot, List<Vec> spots, Cmd cmd)
        {
            if (spot >= spots.Count)
                throw new MiniPyError("There are no more plots. Lumi has only " + spots.Count + ".", cmd.Line);
        }

        static Vec Move(Vec p, double headingDeg, double d)
        {
            double h = headingDeg * Math.PI / 180;
            return new Vec(p.X + Math.Cos(h) * d, p.Y + Math.Sin(h) * d);
        }

        static Vec Last(TurtlePath p) => p.Pts[p.Pts.Count - 1];
        static bool Near(Vec a, Vec b) => Math.Abs(a.X - b.X) < 1e-6 && Math.Abs(a.Y - b.Y) < 1e-6;

        static double Norm(double deg)
        {
            double d = deg % 360;
            return d < 0 ? d + 360 : d;
        }
    }
}
