using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.Display;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace Nextra.Engine
{
    /// Typed functions for views, clipping, surfaces from curves, closing gaps and structural models (backlog U14 / framework v2 F,
    /// 2026-11-29): each small and deterministic, so the decision chain can pick it and fill its values.
    public static partial class OpsTool
    {
        static readonly string[] Views = { "top", "bottom", "front", "back", "left", "right", "perspective" };
        static readonly string[] Modes = { "wireframe", "shaded", "rendered", "ghosted", "x-ray", "technical", "artistic", "pen", "arctic", "raytraced" };

        static RhinoView ActiveView(RhinoDoc doc) => doc.Views.ActiveView ?? doc.Views.GetViewList(ViewTypeFilter.Model).FirstOrDefault() ?? throw new NxError("no view open");

        /// a standard view, a display mode, and / or this view alone (maximised)
        static void SetView(Ctx c)
        {
            var view = ActiveView(c.Doc);
            var vp = view.ActiveViewport;
            var which = c.Str("view"); var mode = c.Str("mode"); bool only = c.Bool("only");
            if (which == null && mode == null && !only) throw new NxError("say a view (top, front, perspective …), a display mode (shaded, rendered …) or 'only'");
            var said = new List<string>();
            if (which != null)
            {
                var p = which switch
                {
                    "top" => DefinedViewportProjection.Top, "bottom" => DefinedViewportProjection.Bottom, "front" => DefinedViewportProjection.Front,
                    "back" => DefinedViewportProjection.Back, "left" => DefinedViewportProjection.Left, "right" => DefinedViewportProjection.Right,
                    "perspective" => DefinedViewportProjection.Perspective, _ => throw new NxError($"no view '{which}'", string.Join(", ", Views)),
                };
                vp.SetProjection(p, char.ToUpper(which[0]) + which.Substring(1), true);
                vp.ZoomExtents();
                said.Add($"{which} view");
            }
            if (mode != null)
            {
                var dm = DisplayModeDescription.GetDisplayModes().FirstOrDefault(d => string.Equals(d.EnglishName, mode, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(d.EnglishName.Replace("-", ""), mode.Replace("-", ""), StringComparison.OrdinalIgnoreCase))
                    ?? throw new NxError($"no display mode '{mode}'", string.Join(", ", DisplayModeDescription.GetDisplayModes().Select(d => d.EnglishName)));
                vp.DisplayMode = dm;
                said.Add($"display {dm.EnglishName}");
            }
            if (only) { view.Maximized = true; said.Add("this view only"); }
            view.Redraw();
            c.R.Line($"view: {string.Join(", ", said)} ({view.ActiveViewport.Name})");
        }

        /// the camera square on to a surface (looking along its normal, parallel projection), the surface filling the view
        static void ViewNormalTo(Ctx c)
        {
            c.Need();
            var o = c.Objs[0];
            if (!TryFacePlane(o.Geometry, out var pl)) throw new NxError("needs a surface (or a planar face) to look at", "select a surface");
            var view = ActiveView(c.Doc);
            var vp = view.ActiveViewport;
            var bb = o.Geometry.GetBoundingBox(true);
            double dist = Math.Max(bb.Diagonal.Length, 1) * 2;
            vp.ChangeToParallelProjection(true);
            vp.SetCameraLocations(pl.Origin, pl.Origin + pl.ZAxis * dist);
            vp.CameraUp = Math.Abs(pl.ZAxis.Z) > 0.99 ? Vector3d.YAxis : Vector3d.ZAxis;
            vp.ZoomBoundingBox(bb);
            view.Redraw();
            c.R.Line($"camera square on to {Handles.Rh(o.Id)} (looking along {Fmt.P(new Point3d(-pl.ZAxis.X, -pl.ZAxis.Y, -pl.ZAxis.Z))})");
        }

        /// the plane of a surface at its centre (a brep: its largest face)
        static bool TryFacePlane(GeometryBase g, out Plane pl)
        {
            pl = Plane.Unset;
            Surface s = g as Surface;
            if (g is Brep b && b.Faces.Count > 0) s = b.Faces.OrderByDescending(f => AreaMassProperties.Compute(f)?.Area ?? 0).First();
            if (g is Extrusion ex) { var eb = ex.ToBrep(); if (eb != null && eb.Faces.Count > 0) s = eb.Faces.OrderByDescending(f => AreaMassProperties.Compute(f)?.Area ?? 0).First(); }
            if (s == null) return false;
            double u = s.Domain(0).Mid, v = s.Domain(1).Mid;
            if (!s.FrameAt(u, v, out var frame)) return false;
            if (s is BrepFace bf && bf.OrientationIsReversed) frame = new Plane(frame.Origin, frame.XAxis, -frame.YAxis);
            pl = frame;
            return true;
        }

        /// a clipping plane in every view: level at a height, or on the plane of a chosen planar surface; `keep` says which side stays
        /// visible (Rhino keeps the side the plane's normal points to: docs.mcneel.com, ClippingPlane)
        static void ClippingPlane(Ctx c)
        {
            var keep = c.Str("keep", "below");
            var model = BoundingBox.Empty;
            foreach (var ob in c.Doc.Objects.Where(x => !x.IsDeleted && x.Visible && !(x is ClippingPlaneObject))) model.Union(ob.Geometry.GetBoundingBox(true));
            if (!model.IsValid) model = new BoundingBox(new Point3d(-1000, -1000, 0), new Point3d(1000, 1000, 1000));
            double size = Math.Max(model.Diagonal.Length, 1) * 0.75;
            Plane pl; string where;
            // a height said is a level cut, whatever objects came with it ("section the model at 2.5 m" came with the model's objects)
            double zSaid = c.Num("height") * c.Scale;
            if (double.IsNaN(zSaid) && c.Objs.Count > 0 && TryFacePlane(c.Objs[0].Geometry, out var fp))
            {
                // the surface's plane; the kept side: below (normal down) / above (normal up); a vertical plane keeps the side its face looks at
                var n = fp.ZAxis;
                if (keep == "above" ? n.Z < 0 : keep == "below" ? n.Z > 0 : false) n = -n;
                pl = new Plane(fp.Origin, n);
                where = $"on the plane of {Handles.Rh(c.Objs[0].Id)}";
            }
            else
            {
                double z = c.Num("height") * c.Scale;
                if (double.IsNaN(z)) throw new NxError("say the height (e.g. 4 m) or select a planar surface");
                pl = new Plane(new Point3d(model.Center.X, model.Center.Y, z), keep == "above" ? Vector3d.ZAxis : -Vector3d.ZAxis);
                where = $"at z = {Fmt.N(z)}";
            }
            var ids = c.Doc.Views.GetViewList(ViewTypeFilter.Model).Select(v => v.ActiveViewportID).ToList();
            var id = c.Doc.Objects.AddClippingPlane(pl, size, size, ids);
            if (id == Guid.Empty) throw new NxError("the clipping plane could not be added");
            c.Doc.Views.Redraw();
            c.R.Line($"clipping plane {where}, keeps what is {keep} (in {ids.Count} views)");
        }

        /// surfaces from curves: closed planar curves -> planar surfaces; 2-4 open curves -> one edge surface; a closed, non-planar
        /// four-sided polyline -> an edge surface from its sides (a facade panel of a slanted building)
        static void SurfaceFromCurves(Ctx c)
        {
            c.Need();
            var tol = c.Doc.ModelAbsoluteTolerance;
            var curves = c.Objs.Where(o => o.Geometry is Curve).Select(o => (o, cv: (Curve)o.Geometry)).ToList();
            if (curves.Count == 0) throw new NxError("needs curves", "select the boundary curves");
            int made = 0;
            var planar = curves.Where(x => x.cv.IsClosed && x.cv.IsPlanar(tol)).ToList();
            if (planar.Count > 0)
            {
                var breps = Brep.CreatePlanarBreps(planar.Select(x => x.cv), tol) ?? new Brep[0];
                foreach (var b in breps) { c.Doc.Objects.AddBrep(b, planar[0].o.Attributes.Duplicate()); made++; }
            }
            foreach (var x in curves.Where(x => x.cv.IsClosed && !x.cv.IsPlanar(tol)))
            {
                if (x.cv.TryGetPolyline(out var pl) && pl.SegmentCount == 4)
                {
                    var b = Brep.CreateEdgeSurface(pl.GetSegments().Select(s => (Curve)new LineCurve(s)));
                    if (b != null) { c.Doc.Objects.AddBrep(b, x.o.Attributes.Duplicate()); made++; }
                }
            }
            var open = curves.Where(x => !x.cv.IsClosed).ToList();
            if (open.Count >= 2 && open.Count <= 4)
            {
                var b = Brep.CreateEdgeSurface(open.Select(x => x.cv));
                if (b != null) { c.Doc.Objects.AddBrep(b, open[0].o.Attributes.Duplicate()); made++; }
            }
            if (made == 0) throw new NxError("no surface made", "closed planar curves, a closed four-sided polyline, or 2-4 open edge curves");
            c.R.Line($"made {made} surface{(made == 1 ? "" : "s")}");
        }

        /// close small gaps between curves: an end within the tolerance of another curve's end meets it (both moved to the middle);
        /// else an end within the tolerance of another curve is moved onto it
        static void ConnectLines(Ctx c)
        {
            c.Need(2);
            double tol = c.Num("tolerance", double.NaN) * c.Scale;
            var items = c.Objs.Where(o => o.Geometry is Curve).Select(o => (o, cv: ((Curve)o.Geometry).DuplicateCurve())).ToList();
            if (items.Count < 2) throw new NxError("needs two or more curves");
            if (double.IsNaN(tol) || tol <= 0)
            {
                // the default: 1 % of the typical curve length, at most 50 mm (in model units), at least 10 x the model tolerance
                // (10 x the tolerance alone, 0.1 mm, left the few-millimetre gaps of "not quite connected" lines open)
                var lens = items.Select(x => x.cv.GetLength()).OrderBy(l => l).ToList();
                double mm = RhinoMath.UnitScale(UnitSystem.Millimeters, c.Doc.ModelUnitSystem);
                tol = Math.Max(10 * c.Doc.ModelAbsoluteTolerance, Math.Min(0.01 * lens[lens.Count / 2], 50 * mm));
            }
            var ends = new List<(int i, bool start, Point3d p)>();
            for (int i = 0; i < items.Count; i++) { ends.Add((i, true, items[i].cv.PointAtStart)); ends.Add((i, false, items[i].cv.PointAtEnd)); }
            var moved = new Dictionary<(int, bool), Point3d>();
            int gaps = 0;
            // ends that meet ends: grouped, all moved to their middle
            var used = new HashSet<int>();
            for (int a = 0; a < ends.Count; a++)
            {
                if (used.Contains(a)) continue;
                var group = new List<int> { a };
                for (int b = a + 1; b < ends.Count; b++)
                    if (!used.Contains(b) && ends[b].i != ends[a].i && ends[a].p.DistanceTo(ends[b].p) <= tol) group.Add(b);
                if (group.Count < 2) continue;
                var mid = new Point3d(group.Average(g => ends[g].p.X), group.Average(g => ends[g].p.Y), group.Average(g => ends[g].p.Z));
                if (group.All(g => ends[g].p.DistanceTo(mid) < c.Doc.ModelAbsoluteTolerance)) { foreach (var g in group) used.Add(g); continue; }   // already meet
                foreach (var g in group) { used.Add(g); moved[(ends[g].i, ends[g].start)] = mid; }
                gaps++;
            }
            // a loose end near another curve: onto that curve
            for (int a = 0; a < ends.Count; a++)
            {
                if (used.Contains(a)) continue;
                var e = ends[a];
                for (int j = 0; j < items.Count; j++)
                {
                    if (j == e.i || !items[j].cv.ClosestPoint(e.p, out var t, tol)) continue;
                    var q = items[j].cv.PointAt(t);
                    if (q.DistanceTo(e.p) < c.Doc.ModelAbsoluteTolerance) break;   // already on it
                    moved[(e.i, e.start)] = q; gaps++; break;
                }
            }
            int changed = 0;
            foreach (var g in moved.GroupBy(m => m.Key.Item1))
            {
                var cv = items[g.Key].cv;
                foreach (var m in g) { if (m.Key.Item2) cv.SetStartPoint(m.Value); else cv.SetEndPoint(m.Value); }
                if (c.Doc.Objects.Replace(items[g.Key].o.Id, cv)) changed++;
            }
            c.R.Line(gaps == 0 ? $"no gaps under {Fmt.N(tol)} between the {items.Count} curves" : $"closed {gaps} gap{(gaps == 1 ? "" : "s")} (tolerance {Fmt.N(tol)}), {changed} curves changed");
        }

        /// the main axes of an object (its points' principal directions) and its sizes along them, largest first
        static (Point3d centre, Vector3d[] axes, double[] size, Point3d[] lo, Point3d[] hi) Axes(GeometryBase g)
        {
            var pts = new List<Point3d>();
            Brep b = g as Brep ?? (g as Extrusion)?.ToBrep();
            if (b != null) { foreach (var v in b.Vertices) pts.Add(v.Location); foreach (var e in b.Edges) pts.Add(e.PointAt(e.Domain.Mid)); }
            else if (g is Mesh m) pts.AddRange(m.Vertices.ToPoint3dArray());
            else { var bb = g.GetBoundingBox(true); pts.AddRange(bb.GetCorners()); }
            var ctr = new Point3d(pts.Average(p => p.X), pts.Average(p => p.Y), pts.Average(p => p.Z));
            // covariance, then its eigenvectors by power iteration with deflation
            var cov = new double[3, 3];
            foreach (var p in pts) { var d = new[] { p.X - ctr.X, p.Y - ctr.Y, p.Z - ctr.Z }; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) cov[i, j] += d[i] * d[j]; }
            var axes = new List<Vector3d>();
            for (int k = 0; k < 3; k++)
            {
                var v = k == 0 ? new Vector3d(1, 0.3, 0.7) : k == 1 ? Vector3d.CrossProduct(axes[0], Vector3d.ZAxis.IsParallelTo(axes[0]) != 0 ? Vector3d.XAxis : Vector3d.ZAxis) : Vector3d.CrossProduct(axes[0], axes[1]);
                if (k < 2)
                {
                    for (int it = 0; it < 60; it++)
                    {
                        var w = new Vector3d(cov[0, 0] * v.X + cov[0, 1] * v.Y + cov[0, 2] * v.Z, cov[1, 0] * v.X + cov[1, 1] * v.Y + cov[1, 2] * v.Z, cov[2, 0] * v.X + cov[2, 1] * v.Y + cov[2, 2] * v.Z);
                        foreach (var a in axes) w -= (w * a) * a;
                        if (!w.Unitize()) break;
                        v = w;
                    }
                }
                v.Unitize();
                axes.Add(v);
            }
            var size = new double[3]; var lo = new Point3d[3]; var hi = new Point3d[3];
            for (int k = 0; k < 3; k++)
            {
                double mn = pts.Min(p => (p - ctr) * axes[k]), mx = pts.Max(p => (p - ctr) * axes[k]);
                size[k] = mx - mn; lo[k] = ctr + axes[k] * mn; hi[k] = ctr + axes[k] * mx;
            }
            var order = Enumerable.Range(0, 3).OrderByDescending(k => size[k]).ToArray();
            return (ctr, order.Select(k => axes[k]).ToArray(), order.Select(k => size[k]).ToArray(), order.Select(k => lo[k]).ToArray(), order.Select(k => hi[k]).ToArray());
        }

        static void CentreLine(Ctx c)
        {
            c.Need();
            int li = LayerIndex(c.Doc, c.Str("layer", "Centre lines"), true, System.Drawing.Color.FromArgb(220, 50, 50));
            int made = 0;
            foreach (var o in c.Objs)
            {
                var a = Axes(o.Geometry);
                if (a.size[0] < 1e-9) continue;
                var ln = new Line(a.centre - a.axes[0] * (a.size[0] / 2), a.centre + a.axes[0] * (a.size[0] / 2));
                c.Doc.Objects.AddLine(ln, new ObjectAttributes { LayerIndex = li });
                made++;
            }
            if (made == 0) throw new NxError("no centre line made", "select solid members (columns, beams)");
            c.R.Line($"{made} centre line{(made == 1 ? "" : "s")} on layer {c.Doc.Layers[li].FullPath}");
        }

        /// a structural model from solids (an IFC import, say): long members -> centre lines, plates (slabs, walls) -> mid-surfaces,
        /// and grid lines through the vertical members; each on its own layer
        static void StructuralModel(Ctx c)
        {
            c.Need();
            int lines = LayerIndex(c.Doc, "Structure::Members", true, System.Drawing.Color.FromArgb(220, 50, 50));
            int plates = LayerIndex(c.Doc, "Structure::Plates", true, System.Drawing.Color.FromArgb(40, 90, 220));
            int nl = 0, np = 0, skipped = 0;
            var vertical = new List<Point3d>();
            var all = BoundingBox.Empty;
            foreach (var o in c.Objs)
            {
                var g = o.Geometry;
                if (!(g is Brep || g is Extrusion || g is Mesh)) { skipped++; continue; }
                all.Union(g.GetBoundingBox(true));
                var a = Axes(g);
                if (a.size[0] > 3 * a.size[1])
                {
                    var ln = new Line(a.centre - a.axes[0] * (a.size[0] / 2), a.centre + a.axes[0] * (a.size[0] / 2));
                    c.Doc.Objects.AddLine(ln, new ObjectAttributes { LayerIndex = lines }); nl++;
                    if (Math.Abs(a.axes[0].Z) > 0.95) vertical.Add(a.centre);
                }
                else if (a.size[2] < 0.3 * a.size[1])
                {
                    var pl = new Plane(a.centre, a.axes[0], a.axes[1]);
                    var srf = new PlaneSurface(pl, new Interval(-a.size[0] / 2, a.size[0] / 2), new Interval(-a.size[1] / 2, a.size[1] / 2));
                    c.Doc.Objects.AddSurface(srf, new ObjectAttributes { LayerIndex = plates }); np++;
                }
                else skipped++;
            }
            int ng = 0;
            if (c.Bool("grids", true) && vertical.Count > 1 && all.IsValid)
            {
                int grid = LayerIndex(c.Doc, "Structure::Grids", true, System.Drawing.Color.FromArgb(128, 128, 128));
                double tol = Math.Max(all.Diagonal.Length * 0.005, 10 * c.Doc.ModelAbsoluteTolerance), m = all.Diagonal.Length * 0.05;
                List<double> Cluster(IEnumerable<double> xs) { var o = new List<double>(); foreach (var x in xs.OrderBy(x => x)) if (o.Count == 0 || x - o[o.Count - 1] > tol) o.Add(x); return o; }
                var gx = Cluster(vertical.Select(p => p.X)); var gy = Cluster(vertical.Select(p => p.Y));
                for (int i = 0; i < gx.Count; i++) { var id = c.Doc.Objects.AddLine(new Line(new Point3d(gx[i], all.Min.Y - m, all.Min.Z), new Point3d(gx[i], all.Max.Y + m, all.Min.Z)), new ObjectAttributes { LayerIndex = grid, Name = (i + 1).ToString() }); ng++; }
                for (int j = 0; j < gy.Count; j++) { var id = c.Doc.Objects.AddLine(new Line(new Point3d(all.Min.X - m, gy[j], all.Min.Z), new Point3d(all.Max.X + m, gy[j], all.Min.Z)), new ObjectAttributes { LayerIndex = grid, Name = ((char)('A' + j % 26)).ToString() }); ng++; }
            }
            if (nl + np == 0) throw new NxError("nothing turned into members or plates", "select solids: long ones become members, flat ones plates");
            c.R.Line($"structural model: {nl} member lines, {np} plate mid-surfaces{(ng > 0 ? $", {ng} grid lines" : "")}{(skipped > 0 ? $"; {skipped} objects left (neither long nor flat)" : "")}");
        }
    }
}
