using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Nextra.Engine
{
    /// More modelling functions for the decision-API assistant (2026-12-01, the user: "go ahead" on the list of gaps): boolean
    /// difference / intersection, thicken (OffsetSrf solid), fillet / chamfer edges, split and trim, array along a curve,
    /// contour, ungroup / explode block, match properties, distribute, cap, project. Several take a SECOND set of objects through
    /// an "objects" slot (what cuts, the curve to follow, where the properties come from), given as handles. Listed for the
    /// assistant only, like the viewport functions; MCP clients do not see them.
    public static partial class OpsTool
    {
        /// a slot of kind "objects": a second set of objects, given as handles (Ctx.ObjsArg)
        static System.Text.Json.Nodes.JsonObject O(string name, string desc, bool optional = false) => S("objects", name, desc + " (object handles)", optional);

        static List<Op> AssistOps() => new List<Op>
        {
            new Op { Name = "boolean_difference", Group = "edit", Target = "objects", TargetWhat = "the solids that are cut (they stay, with the holes)",
                Description = "cut solids with other solids: subtract, cut a hole / opening, carve (BooleanDifference): \"subtract the box from the slab\", \"cut a door opening in the wall with the box\"; the cutters are used up",
                Slots = () => Slots(O("cutters", "the solids that cut (they are removed)"), S("boolean", "keep_cutters", "keep the cutting solids (default no)", true)), Run = BoolDifference },
            new Op { Name = "boolean_intersection", Group = "edit", Target = "objects", TargetWhat = "the solids",
                Description = "keep only where solids overlap (BooleanIntersection): \"keep only the overlap of the two boxes\", \"the common part\"",
                Slots = () => Slots(O("with", "the other solids (default: the targets with each other)", true)), Run = BoolIntersection },
            new Op { Name = "thicken", Group = "edit", Target = "objects", TargetWhat = "the surfaces to thicken",
                Description = "give surfaces a thickness: a solid slab / plate / wall from a surface (OffsetSrf with Solid): \"make the floor surface a 250 slab\", \"thicken the roof 300 downwards\"; the surface becomes the solid",
                Slots = () => Slots(S("number", "thickness", "the thickness", unit: _unit), S("choice", "side", "which way (default up / out: along the surface's normal, upward for a flat floor)", true, values: new[] { "up", "down", "both" }),
                    S("boolean", "keep", "keep the surface too (default no)", true)), Run = Thicken },
            new Op { Name = "fillet_edges", Group = "edit", Target = "objects", TargetWhat = "the solids or polysurfaces",
                Description = "round (fillet) or bevel (chamfer) the edges of solids (FilletEdge / ChamferEdge): \"round the box edges 50\", \"chamfer the vertical edges 20\"",
                Slots = () => Slots(S("number", "radius", "the radius (or the chamfer distance)", unit: _unit), S("choice", "edges", "which edges (default all)", true, values: new[] { "all", "vertical", "horizontal", "top", "bottom" }),
                    S("boolean", "chamfer", "a flat bevel instead of a round", true)), Run = FilletEdges },
            new Op { Name = "split", Group = "edit", Target = "objects", TargetWhat = "the curves or surfaces to split or trim",
                Description = "split curves or surfaces where other objects cross them, or trim curves back to their crossings (Split / Trim): \"split the wall surface at the line\", \"split the lines where they cross\", \"trim the overshooting ends\"",
                Slots = () => Slots(O("by", "the cutting objects (default: the targets cut each other)", true),
                    S("choice", "keep", "all = every piece (split); between = only the part between the first and last crossing (trim the ends)", true, values: new[] { "all", "between" })), Run = SplitOp },
            new Op { Name = "array_curve", Group = "transform", Target = "objects", TargetWhat = "the objects to repeat",
                Description = "copies of objects placed along a curve, by a count or a spacing (ArrayCrv): \"posts every 2 m along the path\", \"8 lamps along the polyline\"; the originals stay",
                Slots = () => Slots(O("along", "the curve to follow"), S("number", "count", "how many copies (default: by the spacing, else 5)", true, integer: true), S("number", "spacing", "the distance between copies along the curve", true, unit: _unit),
                    S("boolean", "orient", "turn each copy with the curve (default no)", true)), Run = ArrayCurve },
            new Op { Name = "contour", Group = "create", Target = "objects", TargetWhat = "the solids, surfaces or meshes to cut",
                Description = "contour curves through objects at a regular spacing (Contour): \"contours every 500 on the terrain\", \"horizontal sections of the tower every floor\"",
                Slots = () => Slots(S("number", "spacing", "the distance between contours (default: 10 contours)", true, unit: _unit), S("choice", "axis", "the direction they step along (default z: horizontal cuts)", true, values: new[] { "z", "x", "y" })), Run = ContourOp },
            new Op { Name = "ungroup", Group = "edit", Target = "objects", TargetWhat = "the grouped objects or block instances",
                Description = "take objects out of their groups (Ungroup), or explode block instances into their objects (\"explode the block\")",
                Slots = () => Slots(S("boolean", "blocks", "explode block instances into their objects too (default yes)", true)), Run = Ungroup },
            new Op { Name = "match_properties", Group = "tidy", Target = "objects", TargetWhat = "the objects that get the properties",
                Description = "give objects the layer, colour, material and line type of another object (MatchProperties): \"give these the same layer and colour as the Roof\", \"match the walls to the north wall\"",
                Slots = () => Slots(O("from", "the object whose properties are copied"), S("choice", "what", "which properties (default all)", true, values: new[] { "all", "layer", "colour", "material" })), Run = MatchProperties },
            new Op { Name = "distribute", Group = "transform", Target = "objects", TargetWhat = "three or more objects (the first and last stay)",
                Description = "space objects evenly between the first and the last (Distribute): \"space the chairs evenly\", \"equal gaps between the columns\"",
                Slots = () => Slots(S("choice", "axis", "along which axis (default: the one they spread along most)", true, values: new[] { "auto", "x", "y", "z" }),
                    S("choice", "by", "equal centre spacing or equal clear gaps (default centres)", true, values: new[] { "centres", "gaps" })), Run = Distribute },
            new Op { Name = "cap", Group = "edit", Target = "objects", TargetWhat = "open polysurfaces / extrusions with planar openings",
                Description = "close the planar openings of open polysurfaces so they become solids (Cap): \"cap the tube\", \"close the open ends\"",
                Slots = () => Slots(), Run = CapOp },
            new Op { Name = "project_onto", Group = "create", Target = "objects", TargetWhat = "the curves or points to project",
                Description = "project curves or points onto surfaces / solids along a direction, the originals stay (Project): \"project the path onto the terrain\", \"drop the points onto the roof\"",
                Slots = () => Slots(O("onto", "the surfaces or solids projected onto"), S("choice", "direction", "the direction (default down: from above, along -z)", true, values: new[] { "down", "up", "x", "y" })), Run = ProjectOnto },
        };

        static Brep BrepOrNull(GeometryBase g) => g as Brep ?? (g as Extrusion)?.ToBrep() ?? (g as Surface)?.ToBrep();

        static void ReplaceWith(Ctx c, IEnumerable<RhinoObject> old, IEnumerable<GeometryBase> made, RhinoObject attrsFrom)
        {
            var a = attrsFrom?.Attributes.Duplicate();
            foreach (var g in made) c.Doc.Objects.Add(g, a);
            foreach (var o in old) c.Doc.Objects.Delete(o, true);
        }

        static void BoolDifference(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            var cutters = c.ObjsArg("cutters").Where(o => !c.Objs.Contains(o)).ToList();
            if (cutters.Count == 0) throw new NxError("which solids cut?", "the cutters must be other objects than the ones cut");
            var cb = cutters.Select(o => BrepOrNull(o.Geometry)).Where(b => b != null).ToList();
            int done = 0;
            foreach (var o in c.Objs)
            {
                var b = BrepOrNull(o.Geometry); if (b == null) continue;
                var res = Brep.CreateBooleanDifference(new[] { b }, cb, tol);
                if (res == null) throw new NxError($"the difference failed for {o.Id.ToString().Substring(0, 8)} (closed solids that overlap are needed)");
                ReplaceWith(c, new[] { o }, res, o); done++;
            }
            if (!c.Bool("keep_cutters")) foreach (var o in cutters) c.Doc.Objects.Delete(o, true);
            c.R.Line($"{done} cut by {cutters.Count}{(c.Bool("keep_cutters") ? " (cutters kept)" : "")}");
        }

        static void BoolIntersection(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            var with = c.ObjsArg("with").Where(o => !c.Objs.Contains(o)).ToList();
            List<RhinoObject> a = c.Objs, b = with;
            if (b.Count == 0) { if (c.Objs.Count < 2) throw new NxError("two or more overlapping solids are needed"); a = c.Objs.Take(1).ToList(); b = c.Objs.Skip(1).ToList(); }
            var res = Brep.CreateBooleanIntersection(a.Select(o => BrepOrNull(o.Geometry)).Where(x => x != null), b.Select(o => BrepOrNull(o.Geometry)).Where(x => x != null), tol);
            if (res == null || res.Length == 0) throw new NxError("they do not overlap (or are not closed solids)");
            ReplaceWith(c, a.Concat(b).Distinct(), res, a[0]);
            c.R.Line($"the overlap: {res.Length} solid{(res.Length == 1 ? "" : "s")}");
        }

        static void Thicken(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            double t = c.Num("thickness"); if (!(t > 0)) throw new NxError("a thickness above 0 is needed");
            var side = c.Str("side", "up"); int made = 0;
            foreach (var o in c.Objs)
            {
                var b = BrepOrNull(o.Geometry); if (b == null || b.IsSolid) continue;
                // "up" = along the normal, the normal turned upward for a flat (horizontal) surface
                var f0 = b.Faces[0]; var n = f0.NormalAt(f0.Domain(0).Mid, f0.Domain(1).Mid); if (f0.OrientationIsReversed) n.Reverse();
                if (Math.Abs(n.Z) > 0.7 && n.Z < 0) { b.Flip(); n.Reverse(); }
                double dist = side == "down" ? -t : t; var src = b;
                if (side == "both") { src = b.DuplicateBrep(); src.Translate(-n * (t / 2)); dist = t; }
                var res = Brep.CreateOffsetBrep(src, dist, true, true, tol, out _, out _);
                Brep solid = res != null && res.Length > 0 ? res[0] : null;
                if (solid == null && b.Faces.Count == 1 && f0.IsPlanar(tol))
                {
                    var face = src.Faces[0]; var path = new LineCurve(Point3d.Origin, Point3d.Origin + n * dist);
                    solid = face.CreateExtrusion(path, true);
                }
                if (solid == null) throw new NxError("this surface could not be thickened", "a smaller thickness, or extrude it");
                c.Doc.Objects.AddBrep(solid, o.Attributes.Duplicate()); made++;
                if (!c.Bool("keep")) c.Doc.Objects.Delete(o, true);
            }
            if (made == 0) throw new NxError("no open surfaces to thicken");
            c.R.Line($"{made} solid{(made == 1 ? "" : "s")}, {t} thick ({side})");
        }

        static void FilletEdges(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            double r = c.Num("radius"); if (!(r > 0)) throw new NxError("a radius above 0 is needed");
            var which = c.Str("edges", "all"); bool chamfer = c.Bool("chamfer"); int done = 0;
            foreach (var o in c.Objs)
            {
                var b = BrepOrNull(o.Geometry); if (b == null) continue;
                var bb = b.GetBoundingBox(true);
                var idx = b.Edges.Where(e =>
                {
                    var d = e.PointAtEnd - e.PointAtStart; bool vert = e.IsLinear() && Math.Abs(d.Z) > 0.99 * d.Length; bool hor = Math.Abs(d.Z) <= tol && Math.Abs(e.PointAtStart.Z - e.PointAtEnd.Z) <= tol;
                    double z = (e.PointAtStart.Z + e.PointAtEnd.Z) / 2;
                    return which == "vertical" ? vert : which == "horizontal" ? hor : which == "top" ? hor && Math.Abs(z - bb.Max.Z) <= tol * 10 : which == "bottom" ? hor && Math.Abs(z - bb.Min.Z) <= tol * 10 : true;
                }).Select(e => e.EdgeIndex).ToArray();
                if (idx.Length == 0) continue;
                var rr = idx.Select(_ => r).ToArray();
                var res = Brep.CreateFilletEdges(b, idx, rr, rr, chamfer ? BlendType.Chamfer : BlendType.Fillet, RailType.RollingBall, tol);
                if (res == null || res.Length == 0) throw new NxError($"the {(chamfer ? "chamfer" : "fillet")} failed (a smaller radius?)");
                ReplaceWith(c, new[] { o }, res, o); done++;
            }
            if (done == 0) throw new NxError($"no {which} edges found on solids");
            c.R.Line($"{(chamfer ? "chamfered" : "filleted")} {which} edges of {done}, {r}");
        }

        /// the parameters where a curve meets cutters (curves, surfaces / solids)
        static List<double> CrossingsOn(Curve cv, IEnumerable<GeometryBase> cutters, double tol)
        {
            var ts = new List<double>();
            foreach (var g in cutters)
            {
                if (g is Curve k) { var xs = Intersection.CurveCurve(cv, k, tol, tol); if (xs != null) ts.AddRange(xs.Select(x => x.ParameterA)); }
                else if (BrepOrNull(g) is Brep b && Intersection.CurveBrep(cv, b, tol, out _, out var pts) && pts != null) foreach (var p in pts) if (cv.ClosestPoint(p, out var t)) ts.Add(t);
            }
            ts.Sort(); var res = new List<double>(); foreach (var t in ts) if (res.Count == 0 || Math.Abs(t - res[res.Count - 1]) > tol) res.Add(t);
            return res.Where(t => t > cv.Domain.Min + tol && t < cv.Domain.Max - tol).ToList();
        }

        static void SplitOp(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            var by = c.ObjsArg("by"); var keep = c.Str("keep", "all"); int pieces = 0, split = 0;
            foreach (var o in c.Objs.ToList())
            {
                // no cutters said: the other targets; one target alone: whatever visible curve or surface crosses it ("trim the overshoot")
                var pool = by.Count > 0 ? by : c.Objs.Count > 1 ? c.Objs : c.Doc.Objects.Where(x => x.Visible && (x.Geometry is Curve || BrepOrNull(x.Geometry) != null)).ToList();
                var cutters = pool.Where(x => x.Id != o.Id).Select(x => x.Geometry).ToList();
                if (o.Geometry is Curve cv)
                {
                    var ts = CrossingsOn(cv, cutters, tol); if (ts.Count == 0) continue;
                    Curve[] parts;
                    if (keep == "between")
                    {
                        // two crossings or more: the part between the first and last; one crossing: the longer side (the overshoot goes)
                        Curve trimmed;
                        if (ts.Count >= 2) trimmed = cv.Trim(ts.First(), ts.Last());
                        else { var two = cv.Split(ts); trimmed = two == null || two.Length < 2 ? null : two.OrderByDescending(x => x.GetLength()).First(); }
                        parts = trimmed == null ? null : new[] { trimmed };
                    }
                    else parts = cv.Split(ts);
                    if (parts == null || parts.Length == 0) continue;
                    ReplaceWith(c, new[] { o }, parts, o); pieces += parts.Length; split++;
                    continue;
                }
                var b = BrepOrNull(o.Geometry); if (b == null) continue;
                Brep[] res = null;
                var cb = cutters.Select(BrepOrNull).Where(x => x != null).ToList(); var cc = cutters.OfType<Curve>().ToList();
                if (cb.Count > 0) res = b.Split(cb, tol);
                if ((res == null || res.Length < 2) && cc.Count > 0 && b.Faces.Count == 1) { var sb = b.Faces[0].Split(cc, tol); if (sb != null && sb.Faces.Count > 1) res = sb.Faces.Select(f => f.DuplicateFace(false)).ToArray(); }
                if (res == null || res.Length < 2) continue;
                ReplaceWith(c, new[] { o }, res, o); pieces += res.Length; split++;
            }
            if (split == 0) throw new NxError("nothing crosses them: no split", "the cutters must cross the objects");
            c.R.Line($"{split} {(keep == "between" ? "trimmed" : "split")} into {pieces} piece{(pieces == 1 ? "" : "s")}");
        }

        static void ArrayCurve(Ctx c)
        {
            c.Need(); var along = c.ObjsArg("along").Select(o => o.Geometry as Curve).Where(x => x != null).ToList();
            if (along.Count == 0) throw new NxError("which curve to follow?");
            var path = along[0]; double cnt = c.Num("count"), sp = c.Num("spacing"); bool orient = c.Bool("orient");
            double[] ts = cnt >= 1 ? (path.IsClosed ? path.DivideByCount((int)cnt, true) : path.DivideByCount(Math.Max(1, (int)cnt - 1), true))
                : sp > 0 ? path.DivideByLength(sp, true) : path.DivideByCount(4, true);
            if (ts == null || ts.Length == 0) throw new NxError("the curve could not be divided (a spacing longer than the curve?)");
            var bb = BoxOf(c.Objs); var basePt = new Point3d(bb.Center.X, bb.Center.Y, bb.Min.Z);
            var t0 = path.TangentAt(ts[0]); int made = 0;
            int skipped = 0;
            foreach (var t in ts)
            {
                var p = path.PointAt(t);
                // the original already sits there (it stays): no copy on top of it ("5 in total including the first")
                if (p.DistanceTo(basePt) <= c.Doc.ModelAbsoluteTolerance * 10) { skipped++; continue; }
                var xf = Transform.Translation(p - basePt);
                if (orient) { var tg = path.TangentAt(t); var ang = Math.Atan2(tg.Y, tg.X) - Math.Atan2(t0.Y, t0.X); xf = Transform.Rotation(ang, Vector3d.ZAxis, p) * xf; }
                foreach (var o in c.Objs) { var g = o.Geometry.Duplicate(); g.Transform(xf); if (c.Doc.Objects.Add(g, Derived(o)) != Guid.Empty) made++; }
            }
            c.R.Line($"{ts.Length} along the curve ({made} new objects{(skipped > 0 ? ", the original counted as the first" : "")}){(orient ? ", turned with it" : "")}");
        }

        static void ContourOp(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance; var axis = c.Str("axis", "z"); int k = axis == "x" ? 0 : axis == "y" ? 1 : 2;
            var bb = BoxOf(c.Objs); double ext = bb.Max[k] - bb.Min[k]; if (ext <= tol) throw new NxError($"the objects are flat along {axis}");
            double sp = c.Num("spacing"); if (!(sp > 0)) sp = ext / 11;
            // the interior levels: from the bottom + spacing up to below the top (a cut exactly at a face gives that face's edges)
            var levels = new List<double>(); for (double v = bb.Min[k] + sp; v < bb.Max[k] - tol * 10 && levels.Count < 1000; v += sp) levels.Add(v);
            if (levels.Count == 0) levels.Add((bb.Min[k] + bb.Max[k]) / 2);
            var nrm = k == 0 ? Vector3d.XAxis : k == 1 ? Vector3d.YAxis : Vector3d.ZAxis;
            int made = 0;
            foreach (var o in c.Objs)
            {
                var br = BrepOrNull(o.Geometry); var m = o.Geometry as Mesh;
                foreach (var v in levels)
                {
                    var o0 = new Point3d(); o0[k] = v; var pl = new Plane(o0, nrm);
                    Curve[] cs = m != null ? Mesh.CreateContourCurves(m, pl) : br != null ? Brep.CreateContourCurves(br, pl) : null;
                    if (cs == null) continue;
                    var js = Curve.JoinCurves(cs, tol * 2) ?? cs;
                    foreach (var cv in js) { c.Doc.Objects.AddCurve(cv, Derived(o)); made++; }
                }
            }
            if (made == 0) throw new NxError("no contours (solids, surfaces or meshes are needed)");
            c.R.Line($"{made} contour curves every {Math.Round(sp, 3)} along {axis}");
        }

        static void Ungroup(Ctx c)
        {
            c.Need(); int ungrouped = 0, exploded = 0; bool blocks = c.Bool("blocks", true);
            foreach (var o in c.Objs)
            {
                if (blocks && o is InstanceObject io) { c.Doc.Objects.AddExplodedInstancePieces(io, false, true); exploded++; continue; }
                if (o.Attributes.GroupCount > 0) { var a = o.Attributes.Duplicate(); a.RemoveFromAllGroups(); c.Doc.Objects.ModifyAttributes(o, a, true); ungrouped++; }
            }
            if (ungrouped + exploded == 0) throw new NxError("none of them is in a group or a block");
            c.R.Line($"{ungrouped} ungrouped{(exploded > 0 ? $", {exploded} block{(exploded == 1 ? "" : "s")} exploded" : "")}");
        }

        static void MatchProperties(Ctx c)
        {
            c.Need(); var from = c.ObjsArg("from").FirstOrDefault(o => !c.Objs.Contains(o)) ?? throw new NxError("whose properties?");
            var what = c.Str("what", "all"); var s = from.Attributes; int n = 0;
            foreach (var o in c.Objs)
            {
                var a = o.Attributes.Duplicate();
                if (what == "all" || what == "layer") a.LayerIndex = s.LayerIndex;
                if (what == "all" || what == "colour") { a.ColorSource = s.ColorSource; a.ObjectColor = s.ObjectColor; }
                if (what == "all" || what == "material") { a.MaterialSource = s.MaterialSource; a.MaterialIndex = s.MaterialIndex; }
                if (what == "all") { a.LinetypeSource = s.LinetypeSource; a.LinetypeIndex = s.LinetypeIndex; a.PlotWeightSource = s.PlotWeightSource; a.PlotWeight = s.PlotWeight; }
                if (c.Doc.Objects.ModifyAttributes(o, a, true)) n++;
                // a render material is on the object, not only in its attributes' index
                if ((what == "all" || what == "material") && from.RenderMaterial != null && c.Doc.Objects.FindId(o.Id) is RhinoObject o2) { o2.RenderMaterial = from.RenderMaterial; o2.CommitChanges(); }
            }
            c.R.Line($"{n} matched ({what}) to {(string.IsNullOrEmpty(s.Name) ? "the source" : s.Name)}");
        }

        static void Distribute(Ctx c)
        {
            c.Need(3); var boxes = c.Objs.Select(o => (o, b: o.Geometry.GetBoundingBox(true))).ToList();
            var ax = c.Str("axis", "auto"); int k;
            if (ax == "x") k = 0; else if (ax == "y") k = 1; else if (ax == "z") k = 2;
            else { var spread = Enumerable.Range(0, 3).Select(i => boxes.Max(x => x.b.Center[i]) - boxes.Min(x => x.b.Center[i])).ToArray(); k = Array.IndexOf(spread, spread.Max()); }
            var s = boxes.OrderBy(x => x.b.Center[k]).ToList(); int n = s.Count; bool gaps = c.Str("by", "centres") == "gaps";
            double first = s[0].b.Center[k], last = s[n - 1].b.Center[k];
            double gap = gaps ? ((s[n - 1].b.Max[k] - s[0].b.Min[k]) - s.Sum(x => x.b.Max[k] - x.b.Min[k])) / (n - 1) : 0;
            double cursor = s[0].b.Max[k];
            for (int i = 1; i < n - 1; i++)
            {
                double target, now;
                if (gaps) { target = cursor + gap; now = s[i].b.Min[k]; cursor = target + (s[i].b.Max[k] - s[i].b.Min[k]); }
                else { target = first + (last - first) * i / (n - 1); now = s[i].b.Center[k]; }
                var v = new Vector3d(); v[k] = target - now; if (v.Length > 0) c.Doc.Objects.Transform(s[i].o, Transform.Translation(v), true);
            }
            c.R.Line($"{n} spaced evenly along {"xyz"[k]} ({(gaps ? "equal gaps" : "equal centre spacing")}), the first and last stay");
        }

        static void CapOp(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance; int n = 0;
            foreach (var o in c.Objs)
            {
                var b = BrepOrNull(o.Geometry); if (b == null || b.IsSolid) continue;
                var capped = b.CapPlanarHoles(tol); if (capped == null) continue;
                ReplaceWith(c, new[] { o }, new[] { capped }, o); n++;
            }
            if (n == 0) throw new NxError("nothing to cap (open polysurfaces with planar openings are needed)");
            c.R.Line($"{n} capped");
        }

        static void ProjectOnto(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance;
            var onto = c.ObjsArg("onto").Select(o => BrepOrNull(o.Geometry)).Where(b => b != null).ToList();
            if (onto.Count == 0) throw new NxError("onto which surfaces?");
            var d = c.Str("direction", "down"); var dir = d == "up" ? Vector3d.ZAxis : d == "x" ? Vector3d.XAxis : d == "y" ? Vector3d.YAxis : -Vector3d.ZAxis;
            int made = 0;
            var curves = c.Objs.Where(o => o.Geometry is Curve).ToList(); var points = c.Objs.Where(o => o.Geometry is Point).ToList();
            foreach (var o in curves) { var res = Curve.ProjectToBrep(new[] { (Curve)o.Geometry }, onto, dir, tol); if (res != null) foreach (var p in res) { c.Doc.Objects.AddCurve(p, Derived(o)); made++; } }
            if (points.Count > 0)
            {
                var pts = Intersection.ProjectPointsToBreps(onto, points.Select(o => ((Point)o.Geometry).Location), dir, tol);
                if (pts != null) foreach (var p in pts) { c.Doc.Objects.AddPoint(p); made++; }
            }
            if (made == 0) throw new NxError("nothing landed on them (are they below / above each other in that direction?)");
            c.R.Line($"{made} projected {d}");
        }
    }
}
