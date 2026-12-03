using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace Nextra.Engine.Rh
{
    /// `query {scope:'structure'}`: a frame checked from its numbers (2026-12-03, user: "if the structure is complicated,
    /// then also check"; measured: one picture of a frame showed a missing column but not a beam 400 mm too high, a
    /// duplicate column or a beam on the wrong level). Members are straight lines, extrusions and elongated solids (boxes,
    /// beams); each gets an axis. Reported: member ends that touch nothing (not on the ground), columns that stand on
    /// beams with no column below, beams on a level of their own, and members that overlap most of another (duplicates).
    public static class StructureCheck
    {
        enum Dir { X, Y, Z, Other }

        class M
        {
            public RhinoObject O; public string H; public Point3d A, B; public BoundingBox Box; public Dir D; public double Size;
            public bool Vertical => D == Dir.Z;
            public bool Horizontal => D == Dir.X || D == Dir.Y || (D == Dir.Other && Math.Abs(A.Z - B.Z) < 1e-6);
        }

        public static void Run(Args a, Reply r)
        {
            var doc = RhinoDoc.ActiveDoc ?? throw new NxError("no active Rhino document");
            var f = Filter.Parse(a.Str("filter", null));
            var objs = f.Apply(doc);
            double mm = RhinoMath.UnitScale(UnitSystem.Millimeters, doc.ModelUnitSystem);
            double tol = Math.Max(a.Num("tol", 10 * mm), doc.ModelAbsoluteTolerance * 2);

            var ms = new List<M>();
            int skipped = 0;
            foreach (var o in objs)
            {
                var m = Member(o);
                if (m == null) { if (o.Geometry is Brep || o.Geometry is Extrusion || o.Geometry is Curve) skipped++; continue; }
                ms.Add(m);
            }
            if (ms.Count == 0) { r.Line($"structure check: no members found (lines, extrusions or elongated solids){(skipped > 0 ? $"; {skipped} other objects (plates, curved or not straight) not checked" : "")}."); return; }
            if (ms.Count > 4000) throw new NxError($"{ms.Count} members: too many for one check", "narrow it with filter, e.g. filter:'layer:Level2'");

            // the ground: the lowest end of the straight members (a diagonal's ends come from its box and can reach below)
            var straight = ms.Where(m => m.D != Dir.Other).ToList();
            double ground = (straight.Count > 0 ? straight : ms).Min(m => Math.Min(m.A.Z, m.B.Z));
            int cols = ms.Count(m => m.Vertical), beams = ms.Count(m => m.Horizontal), other = ms.Count - cols - beams;
            r.Line($"structure check: {ms.Count} members ({cols} vertical, {beams} horizontal, {other} inclined); tolerance {Fmt.N(tol)}; ground z {Fmt.N(ground)}" +
                   (skipped > 0 ? $"; {skipped} objects not checked (plates, curved)" : ""));

            var problems = new List<string>();

            // 1. levels of the horizontal members (their tops): a level with very few members next to busy ones
            var levels = new List<(double z, List<M> ms)>();
            foreach (var m in ms.Where(x => x.Horizontal).OrderBy(x => x.Box.Max.Z))
            {
                var z = m.Box.Max.Z;
                if (levels.Count > 0 && Math.Abs(levels[levels.Count - 1].z - z) <= tol) levels[levels.Count - 1].ms.Add(m);
                else levels.Add((z, new List<M> { m }));
            }
            if (levels.Count > 0)
            {
                r.Line("levels (tops of horizontal members): " + string.Join(", ", levels.Select(l => $"{Fmt.N(l.z)} ({l.ms.Count})")));
                int busiest = levels.Max(l => l.ms.Count);
                if (busiest >= 4)
                    foreach (var l in levels.Where(l => l.ms.Count <= Math.Max(2, busiest / 10)))
                    {
                        var main = levels.Where(x => x.ms.Count > Math.Max(2, busiest / 10)).OrderBy(x => Math.Abs(x.z - l.z)).FirstOrDefault();
                        var near = main.ms == null ? "" : $", {Fmt.N(Math.Abs(l.z - main.z))} {(l.z < main.z ? "below" : "above")} the level at {Fmt.N(main.z)} where the other {main.ms.Count} members are";
                        problems.Add($"{Names(l.ms)}: top at {Fmt.N(l.z)}, a level of its own{near}");
                    }
            }

            // 2. member ends that touch no other member and are not on the ground
            foreach (var m in ms)
                foreach (var (p, which) in new[] { (m.A, "start"), (m.B, "end") })
                {
                    double slack = tol + (m.D == Dir.Other ? m.Size : 0);   // a diagonal's ends are estimated within its thickness
                    if (Math.Abs(p.Z - ground) <= slack) continue;
                    bool touches = false;
                    foreach (var n in ms)
                    {
                        if (ReferenceEquals(n, m)) continue;
                        var bb = n.Box; bb.Inflate(slack);
                        if (bb.Contains(p)) { touches = true; break; }
                    }
                    if (!touches)
                    {
                        var (gap, to) = Nearest(ms, m, p);
                        problems.Add($"{m.H} {Kind(m)} {which} {Fmt.P(p)} touches nothing{(to != null ? $" (nearest {to.H}, {Fmt.N(gap)} away)" : "")}");
                    }
                }

            // 3. vertical members that do not start on the ground and have no vertical member below (they stand on beams)
            foreach (var c in ms.Where(x => x.Vertical))
            {
                var bottom = c.A.Z < c.B.Z ? c.A : c.B;
                if (Math.Abs(bottom.Z - ground) <= tol) continue;
                bool below = ms.Any(n => n.Vertical && !ReferenceEquals(n, c) && Math.Max(n.A.Z, n.B.Z) >= bottom.Z - tol && Math.Min(n.A.Z, n.B.Z) < bottom.Z - tol &&
                                         Flat(n.A).DistanceTo(Flat(bottom)) <= Math.Max(tol, (n.Size + c.Size) / 2));
                if (!below) problems.Add($"{c.H} column at ({Fmt.N(bottom.X)},{Fmt.N(bottom.Y)}) starts at z {Fmt.N(bottom.Z)} with no column below (stands on beams)");
            }

            // 4. members that overlap most of another of the same direction (a duplicate, or one placed twice)
            for (int i = 0; i < ms.Count; i++)
                for (int j = i + 1; j < ms.Count; j++)
                {
                    var p = ms[i]; var q = ms[j];
                    if (p.D != q.D) continue;
                    if (p.D == Dir.Other)
                    {
                        // diagonals: the two bars of an X share one box, so compare their ends instead
                        double near = Math.Max(tol, (p.Size + q.Size) / 2);
                        if ((p.A.DistanceTo(q.A) <= near && p.B.DistanceTo(q.B) <= near) || (p.A.DistanceTo(q.B) <= near && p.B.DistanceTo(q.A) <= near))
                            problems.Add($"{p.H} and {q.H} run between the same points (duplicate)");
                        continue;
                    }
                    var inter = BoundingBox.Intersection(p.Box, q.Box);
                    if (!inter.IsValid) continue;
                    double vi = Vol(inter), vmin = Math.Min(Vol(p.Box), Vol(q.Box));
                    if (vmin > 0 && vi / vmin >= 0.3) problems.Add($"{p.H} and {q.H} overlap {Math.Round(100 * vi / vmin)}% (a duplicate or a clash)");
                    else if (vmin == 0 && p.A.DistanceTo(q.A) <= tol && p.B.DistanceTo(q.B) <= tol) problems.Add($"{p.H} and {q.H} lie on top of each other (duplicate)");
                }

            if (problems.Count == 0) { r.Line("no problems found: every member end meets another member or the ground, no odd levels, no duplicates."); return; }
            r.Line($"{problems.Count} problem(s):");
            foreach (var p in problems.Take(40)) r.Line("- " + p);
            if (problems.Count > 40) r.Line($"… and {problems.Count - 40} more (narrow it with filter)");
            r.Line("Tell the person about each problem you did not fix (in your reply's Check), also those that were there before your change.");
        }

        static M Member(RhinoObject o)
        {
            var g = o.Geometry;
            var m = new M { O = o, H = Handles.Rh(o.Id), Box = g.GetBoundingBox(true) };
            switch (g)
            {
                case Curve c when c.IsLinear():
                    m.A = c.PointAtStart; m.B = c.PointAtEnd; m.Size = 0; break;
                case Extrusion e:
                    m.A = e.PathStart; m.B = e.PathEnd;
                    var d = m.Box.Diagonal; var ax = m.B - m.A; ax.Unitize();
                    m.Size = Math.Max(Math.Abs(ax.X) > .9 ? 0 : d.X, Math.Max(Math.Abs(ax.Y) > .9 ? 0 : d.Y, Math.Abs(ax.Z) > .9 ? 0 : d.Z));
                    if (m.A.DistanceTo(m.B) < 3 * m.Size) return null;   // a slab or a plate extruded through its thickness
                    break;
                case Brep br:
                {
                    var d2 = m.Box.Diagonal; var dims = new[] { d2.X, d2.Y, d2.Z };
                    var order = new[] { 0, 1, 2 }.OrderByDescending(i => dims[i]).ToArray();
                    double big = dims[order[0]], mid = dims[order[1]], small = dims[order[2]];
                    if (big >= 3 * mid)
                    {
                        // an elongated solid along an axis: its axis runs along the longest side, through the middle of both ends
                        int k = order[0];
                        var c0 = m.Box.Center; var a = c0; var b = c0;
                        if (k == 0) { a.X = m.Box.Min.X; b.X = m.Box.Max.X; } else if (k == 1) { a.Y = m.Box.Min.Y; b.Y = m.Box.Max.Y; } else { a.Z = m.Box.Min.Z; b.Z = m.Box.Max.Z; }
                        m.A = a; m.B = b; m.Size = mid;
                        break;
                    }
                    // a diagonal bar fills little of its box (a slab or a block fills most of it): its axis runs along the
                    // diagonal of the box's flat side, the one that passes through the solid
                    if (mid < 3 * small) return null;
                    double vol = 0;
                    try { vol = VolumeMassProperties.Compute(br)?.Volume ?? 0; } catch { }
                    if (vol <= 0 || vol / Math.Max(big * mid * small, 1e-9) > 0.3) return null;   // a plate or a block, not a member
                    int i0 = order[0], i1 = order[1], it = order[2];
                    Point3d Corner(bool hi0, bool hi1)
                    {
                        var c = new double[3]; var mn = m.Box.Min; var mx = m.Box.Max;
                        var lo = new[] { mn.X, mn.Y, mn.Z }; var hi = new[] { mx.X, mx.Y, mx.Z };
                        c[i0] = hi0 ? hi[i0] : lo[i0]; c[i1] = hi1 ? hi[i1] : lo[i1]; c[it] = (lo[it] + hi[it]) / 2;
                        return new Point3d(c[0], c[1], c[2]);
                    }
                    var (p1, q1) = (Corner(false, false), Corner(true, true));
                    var (p2, q2) = (Corner(false, true), Corner(true, false));
                    double Off(Point3d p, Point3d q) { var t = p + 0.25 * (q - p); return br.ClosestPoint(t).DistanceTo(t); }
                    (m.A, m.B) = Off(p1, q1) <= Off(p2, q2) ? (p1, q1) : (p2, q2);
                    m.Size = small;
                    break;
                }
                default: return null;
            }
            var v = m.B - m.A;
            if (v.Length <= RhinoMath.ZeroTolerance) return null;
            v.Unitize();
            m.D = Math.Abs(v.Z) > .999 ? Dir.Z : Math.Abs(v.X) > .999 ? Dir.X : Math.Abs(v.Y) > .999 ? Dir.Y : Dir.Other;
            if (m.Vertical && m.A.Z > m.B.Z) (m.A, m.B) = (m.B, m.A);
            return m;
        }

        static (double, M) Nearest(List<M> ms, M self, Point3d p)
        {
            double best = double.MaxValue; M to = null;
            foreach (var n in ms)
            {
                if (ReferenceEquals(n, self)) continue;
                var d = n.Box.ClosestPoint(p, true).DistanceTo(p);
                if (d < best) { best = d; to = n; }
            }
            return (best, to);
        }

        static string Kind(M m) => m.Vertical ? "column" : m.Horizontal ? "beam" : "member";
        static string Names(List<M> l) => string.Join(" ", l.Take(6).Select(m => m.H)) + (l.Count > 6 ? $" (+{l.Count - 6})" : "") + (l.Count == 1 ? $" {Kind(l[0])}" : " members");
        static Point3d Flat(Point3d p) => new Point3d(p.X, p.Y, 0);
        static double Vol(BoundingBox b) { var d = b.Diagonal; return Math.Max(0, d.X) * Math.Max(0, d.Y) * Math.Max(0, d.Z); }
    }
}
