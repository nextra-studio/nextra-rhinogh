using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Rhino;
using Rhino.Display;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace Nextra.Engine
{
    /// Viewport and document functions (2026-12-01, after RhinoAI's set_camera / zoom_to_object / zoom_to_layer / save_doc and
    /// rhinomcp's zoom_to / set_camera): small typed functions a decision can choose. Every reply says where the camera is now,
    /// so a client knows what the view shows without a picture.
    public static partial class OpsTool
    {
        static List<Op> ViewportOps() => new List<Op>
        {
            new Op { Name = "zoom", Group = "view", Target = "objects", TargetOptional = true, TargetWhat = "the objects to fit in the view (none: everything, or the layer said)",
                Description = "zoom the active view to fit objects, a layer, the selection or everything (\"zoom to the columns\", \"zoom extents\", \"show me the slabs\")",
                Slots = () => Slots(S("catalogue", "layer", "fit everything on this layer instead (default: the objects, else everything)", true, values: _layers)), Run = Zoom },
            new Op { Name = "set_camera", Group = "view", Target = "objects", TargetOptional = true, TargetWhat = "objects to frame after placing the camera (optional)",
                Description = "place the camera: where it stands and what it looks at, the lens, perspective or parallel (\"look from the south-east corner\", \"camera at eye height looking at the building\", \"a 24 mm wide lens\")",
                Slots = () => Slots(S("point", "from", "where the camera stands", true), S("point", "to", "the point it looks at (default: the centre of the objects or of everything)", true),
                    S("number", "lens", "35 mm-equivalent lens length (default: keep)", true), S("choice", "projection", "perspective or parallel (default: keep)", true, values: new[] { "perspective", "parallel" })), Run = SetCamera },
            new Op { Name = "named_view", Group = "view", Description = "save the current view under a name, or bring a saved one back (\"save this view as Entrance\", \"go back to the Entrance view\")",
                Slots = () => Slots(S("choice", "action", "save the current view or restore a saved one", values: new[] { "save", "restore" }),
                    new JsonObject { ["kind"] = "free", ["name"] = "name", ["description"] = "the view's name", ["schema"] = new JsonObject { ["type"] = "string" } }), Run = NamedViewOp },
            new Op { Name = "save_file", Group = "file", Answer = true, Description = "save the model to its file (Ctrl+S); a model never saved needs a path. Not undoable",
                Slots = () => Slots(new JsonObject { ["kind"] = "free", ["name"] = "path", ["description"] = "a full .3dm path (only for a model never saved, or to save a copy)", ["optional"] = true, ["schema"] = new JsonObject { ["type"] = "string" } }), Run = SaveFile },
            // ---- annotations, blocks, units, selection (survey: hov172 add_text / add_text_dot / create_block / insert_block /
            // set_unit_system / invert_selection) ------------------------------------------------------------------------------
            new Op { Name = "add_text", Group = "annotate", Target = "objects", TargetOptional = true, TargetWhat = "objects to label (each gets the text at its centre; none: one text at the point)",
                Description = "write a text label in the model (on each target object, or at a point): \"label the columns C1\", \"write Entrance at 0,0\"; dot = a text dot that always faces the screen",
                Slots = () => Slots(new JsonObject { ["kind"] = "free", ["name"] = "text", ["description"] = "the text", ["schema"] = new JsonObject { ["type"] = "string" } },
                    S("point", "at", "where (default: each target's centre, else the origin)", true), S("number", "height", "text height (default 1 % of the model size)", true, unit: _unit),
                    S("boolean", "dot", "a text dot (a label that faces the screen) instead of text", true), S("boolean", "numbered", "number them: the text followed by 1, 2, 3 … per object", true)), Run = AddText },
            new Op { Name = "make_block", Group = "edit", Target = "objects", TargetWhat = "the objects that become one block",
                Description = "make the objects one block (a reusable named definition), the objects replaced by one instance of it",
                Slots = () => Slots(new JsonObject { ["kind"] = "free", ["name"] = "name", ["description"] = "the block's name", ["schema"] = new JsonObject { ["type"] = "string" } }), Run = MakeBlock },
            new Op { Name = "insert_block", Group = "create", Description = "place an instance of a named block at a point (\"put a Chair block at 2000,500\")",
                Slots = () => Slots(S("catalogue", "name", "the block", values: Blocks()), S("point", "at", "where (default: the origin)", true), S("number", "angle", "turned by (degrees, default 0)", true, unit: "deg")), Run = InsertBlock },
            new Op { Name = "set_units", Group = "file", Description = "change the model's unit (sizes are scaled so nothing changes size in the real world)",
                Slots = () => Slots(S("choice", "unit", "the new unit", values: new[] { "mm", "cm", "m", "in", "ft" })), Run = SetUnits },
            new Op { Name = "invert_selection", Group = "selection", Description = "select what is not selected, and unselect what is", Slots = () => Slots(), Run = InvertSelection },
            // exact sizes per axis (2026-12-01, a held-out set by an independent author: "the Outline should be 2.6 m in x and
            // 140 cm in y, hold its lower-left corner", "stretch the table to 180 cm along x", "roof thickness 450, keep the
            // underside" had no function: scale is uniform)
            new Op { Name = "resize", Group = "transform", Target = "objects",
                Description = "give objects exact sizes along x / y / z (stretch, shrink, make longer, wider, thicker): \"the Outline should be 2.6 m in x and 1.4 m in y\", \"stretch the table to 180 cm\", \"make the roof 450 thick\"; a size not said stays; the kept point stays where it is",
                Slots = () => Slots(S("number", "width", "the new size along x (default: keep it)", true, unit: _unit), S("number", "depth", "the new size along y (default: keep it)", true, unit: _unit),
                    S("number", "height", "the new size along z, a thickness (default: keep it)", true, unit: _unit),
                    S("choice", "keep", "the point that stays where it is (default: the lower corner)", true, values: new[] { "corner", "centre", "underside", "top" })), Run = Resize },
            // parts of objects as new objects (2026-12-01, a capability audit: "duplicate the border of the plate", "the edges of the
            // box as curves", "divide the circle into 8 points", "the silhouette of the box from the top" had no single function;
            // the originals stay)
            new Op { Name = "dup_border", Group = "create", Target = "objects", TargetWhat = "the surfaces, polysurfaces or meshes whose border is copied",
                Description = "copy the border (outline, boundary) of surfaces as curves, the surfaces stay (DupBorder): \"duplicate the border of the plate\", \"the outline curve of the slab\"",
                Slots = () => Slots(), Run = DupBorder },
            new Op { Name = "dup_edge", Group = "create", Target = "objects", TargetWhat = "the surfaces or solids whose edges are copied",
                Description = "copy every edge of surfaces or solids as a curve, the objects stay (DupEdge): \"the edges of the box as curves\", \"extract the edges\"",
                Slots = () => Slots(), Run = DupEdge },
            new Op { Name = "divide_curve", Group = "create", Target = "objects", TargetWhat = "the curves to divide",
                Description = "points dividing curves into equal parts, or every so far along them; the curves stay (Divide): \"divide the circle into 8 points\", \"a point every 500 mm along the line\"",
                Slots = () => Slots(S("number", "count", "how many parts (default 4 when no spacing is said)", true, integer: true), S("number", "length", "a spacing along the curve instead of a count", true, unit: _unit)), Run = DivideCurve },
            new Op { Name = "silhouette", Group = "create", Target = "objects", TargetWhat = "the objects whose outline is drawn",
                Description = "the outline of objects seen from the top (their silhouette / shadow / footprint outline) as curves at their underside (Silhouette, Make2D from the top): \"the silhouette of the box from above\", \"the footprint outline of the building\"",
                Slots = () => Slots(), Run = SilhouetteOp },
            new Op { Name = "extract_faces", Group = "create", Target = "objects", TargetWhat = "the solids or polysurfaces whose faces are copied",
                Description = "copy faces of solids / polysurfaces as separate surfaces, the solid stays (ExtractSrf with Copy): \"the top face of the box as a surface\", \"extract the side faces\", \"copy the bottom face\"",
                Slots = () => Slots(S("choice", "which", "which faces (default all)", true, values: new[] { "all", "top", "bottom", "sides", "largest" })), Run = ExtractFaces },
            new Op { Name = "extract_points", Group = "create", Target = "objects", TargetWhat = "the objects whose points are taken",
                Description = "point objects at the points of objects, the objects stay (ExtractPt): vertices / corners of polylines, surfaces, solids and meshes, control points of curves and surfaces, the points of a point cloud, or the ends of curves: \"extract the points of the polyline\", \"ExtractPt the mesh\", \"the control points of the curve as points\"",
                Slots = () => Slots(S("choice", "which", "which points (default vertices: corners, mesh vertices, cloud points)", true, values: new[] { "vertices", "control_points", "ends" })), Run = ExtractPoints },
            new Op { Name = "set_point", Group = "transform", Target = "objects", TargetWhat = "the objects to set",
                Description = "set the x, y and / or z of objects to a value (SetPt): curves, meshes, points and surfaces are FLATTENED onto it (every point gets that coordinate: \"flatten the curves to z 0\", \"SetPt the polyline to Z=0\", \"put all the points at y 500\"); solids are moved, each by its own amount, so their lower side (or centre / upper side) is there. A coordinate not given stays",
                Slots = () => Slots(S("number", "x", "the x to set (default: keep)", true, unit: _unit), S("number", "y", "the y to set (default: keep)", true, unit: _unit), S("number", "z", "the z to set (default: keep)", true, unit: _unit),
                    S("choice", "mode", "flatten (every point gets the value) or move (each object moved as a whole); default: flatten curves, meshes, points and surfaces, move solids", true, values: new[] { "auto", "flatten", "move" }),
                    S("choice", "side", "when moved: which side of each object goes to the value (default min: its lower / left / front side)", true, values: new[] { "min", "centre", "max" })), Run = SetPoint },
        };

        static void SetPoint(Ctx c)
        {
            c.Need();
            var v = new[] { c.Num("x"), c.Num("y"), c.Num("z") };
            if (v.All(double.IsNaN)) throw new NxError("no coordinate given", "say x, y or z and its value");
            var mode = c.Str("mode", "auto"); var side = c.Str("side", "min"); int flat = 0, moved = 0;
            foreach (var o in c.Objs)
            {
                var g = o.Geometry;
                bool solid = (g is Extrusion ex && ex.IsSolid) || (g is Brep b && b.IsSolid) || g is InstanceReferenceGeometry;
                // auto: flatten only when the object keeps its kind (a surface stays two-dimensional, a curve keeps a length);
                // "y = 0" for a horizontal plate moves it rather than squashing it to a line
                var bb0 = g.GetBoundingBox(true); double tl = c.Doc.ModelAbsoluteTolerance;
                int left = Enumerable.Range(0, 3).Count(k => double.IsNaN(v[k]) && bb0.Max[k] - bb0.Min[k] > tl);
                int need = g is Point || g is PointCloud ? 0 : g is Curve ? 1 : 2;
                bool doFlat = mode == "flatten" || (mode != "move" && !solid && left >= need);
                var xf = Transform.Identity;
                if (doFlat)
                {
                    // a projection per axis given: x = v keeps y and z, and so on (Rhino's SetPt on points / control points)
                    for (int k = 0; k < 3; k++) if (!double.IsNaN(v[k]))
                    {
                        var n = k == 0 ? Vector3d.XAxis : k == 1 ? Vector3d.YAxis : Vector3d.ZAxis;
                        xf = Transform.PlanarProjection(new Plane(new Point3d(k == 0 ? v[0] : 0, k == 1 ? v[1] : 0, k == 2 ? v[2] : 0), n)) * xf;
                    }
                    flat++;
                }
                else
                {
                    var bb = g.GetBoundingBox(true); var d = new double[3];
                    for (int k = 0; k < 3; k++) if (!double.IsNaN(v[k])) { double at = side == "max" ? bb.Max[k] : side == "centre" ? bb.Center[k] : bb.Min[k]; d[k] = v[k] - at; }
                    xf = Transform.Translation(d[0], d[1], d[2]); moved++;
                }
                if (!c.Doc.Objects.Transform(o, xf, true).Equals(Guid.Empty)) continue;
                throw new NxError($"{(doFlat ? "flattening" : "moving")} {o.ObjectType} failed", doFlat ? "mode move moves it as a whole" : null);
            }
            var said = string.Join(", ", new[] { "x", "y", "z" }.Where((_, k) => !double.IsNaN(v[k])).Select(a => $"{a} = {v["xyz".IndexOf(a)]}"));
            c.R.Line($"{said}: {(flat > 0 ? $"{flat} flattened" : "")}{(flat > 0 && moved > 0 ? ", " : "")}{(moved > 0 ? $"{moved} moved" : "")}");
        }

        /// the source's layer, colour and so on for an object made FROM it, but not its name (two objects called "Block" after a DupEdge)
        static ObjectAttributes Derived(RhinoObject o) { if (o == null) return null; var a = o.Attributes.Duplicate(); a.Name = ""; return a; }

        static void AddCurves(Ctx c, IEnumerable<Curve> cs, RhinoObject from, string what)
        {
            int n = 0; foreach (var cv in cs) if (cv != null) { c.Doc.Objects.AddCurve(cv, Derived(from)); n++; }
            if (n == 0) throw new NxError($"no {what} could be made from these objects");
            c.R.Line($"{n} {what}{(n == 1 ? "" : "s")}");
        }

        static Brep BrepOfObj(RhinoObject o) => o.Geometry as Brep ?? (o.Geometry as Extrusion)?.ToBrep() ?? (o.Geometry as Surface)?.ToBrep();

        static void DupBorder(Ctx c)
        {
            c.Need(); var tol = c.Doc.ModelAbsoluteTolerance; var all = new List<Curve>();
            foreach (var o in c.Objs)
            {
                if (o.Geometry is Mesh m) { var ps = m.GetNakedEdges(); if (ps != null) all.AddRange(ps.Select(p => (Curve)new PolylineCurve(p))); continue; }
                var b = BrepOfObj(o); if (b == null) continue;
                var nk = b.DuplicateNakedEdgeCurves(true, true); var js = nk == null ? null : Curve.JoinCurves(nk, tol * 2); if (js != null) all.AddRange(js);
            }
            AddCurves(c, all, c.Objs[0], "border curve");
        }

        static void DupEdge(Ctx c)
        {
            c.Need(); var all = new List<Curve>();
            foreach (var o in c.Objs) { if (o.Geometry is Curve cv) { all.AddRange(cv.DuplicateSegments().Select(Straight)); continue; } var b = BrepOfObj(o); if (b != null) all.AddRange(b.DuplicateEdgeCurves(false).Select(Straight)); }
            AddCurves(c, all, c.Objs[0], "edge curve");
        }

        static void DivideCurve(Ctx c)
        {
            c.Need(); double len = c.Num("length"), cn = c.Num("count"); int n = double.IsNaN(cn) ? 0 : (int)Math.Round(cn); if (n < 1 && !(len > 0)) n = 4;
            int made = 0;
            foreach (var o in c.Objs)
            {
                if (!(o.Geometry is Curve cv)) continue;
                var ts = n >= 1 ? cv.DivideByCount(n, true) : cv.DivideByLength(len, true);
                if (ts == null) continue;
                foreach (var t in ts) { c.Doc.Objects.AddPoint(cv.PointAt(t), Derived(o)); made++; }
            }
            if (made == 0) throw new NxError("no points: divide needs curves (a line, circle, polyline …)");
            c.R.Line($"{made} points ({(n >= 1 ? $"{n} parts" : $"every {len}")})");
        }

        static void ExtractPoints(Ctx c)
        {
            c.Need(); var which = c.Str("which", "vertices"); var tol = c.Doc.ModelAbsoluteTolerance; int made = 0;
            foreach (var o in c.Objs)
            {
                var pts = new List<Point3d>(); var g = o.Geometry;
                if (g is PointCloud pc) pts.AddRange(pc.GetPoints());
                else if (g is Mesh m) pts.AddRange(m.Vertices.ToPoint3dArray());
                else if (g is Curve cv)
                {
                    if (which == "ends") { pts.Add(cv.PointAtStart); if (!cv.IsClosed) pts.Add(cv.PointAtEnd); }
                    else if (which == "control_points" || !cv.TryGetPolyline(out var pl0)) { var nc = cv.ToNurbsCurve(); pts.AddRange(nc.Points.Select(p => p.Location)); }
                    else pts.AddRange(pl0);
                }
                else if (BrepOfObj(o) is Brep b)
                {
                    if (which == "control_points") foreach (var f in b.Faces) { var ns = f.ToNurbsSurface(); foreach (var cp in ns.Points) pts.Add(cp.Location); }
                    else pts.AddRange(b.Vertices.Select(v => v.Location));
                }
                // one point per place (a closed curve's seam, faces sharing control points)
                var keep = new List<Point3d>(); foreach (var p in pts) if (!keep.Any(q => q.DistanceTo(p) <= tol)) keep.Add(p);
                foreach (var p in keep) { c.Doc.Objects.AddPoint(p, Derived(o)); made++; }
            }
            if (made == 0) throw new NxError("no points could be taken from these objects");
            c.R.Line($"{made} point{(made == 1 ? "" : "s")} ({which})");
        }

        static void ExtractFaces(Ctx c)
        {
            c.Need(); var which = c.Str("which", "all"); int made = 0;
            foreach (var o in c.Objs)
            {
                var b = BrepOfObj(o); if (b == null) continue;
                var faces = b.Faces.Select(f => (f, n: f.NormalAt(f.Domain(0).Mid, f.Domain(1).Mid) * (f.OrientationIsReversed ? -1 : 1), area: AreaMassProperties.Compute(f.DuplicateFace(false))?.Area ?? 0)).ToList();
                var pick = which == "top" ? faces.Where(x => x.n.Z > 0.7).ToList() : which == "bottom" ? faces.Where(x => x.n.Z < -0.7).ToList()
                    : which == "sides" ? faces.Where(x => Math.Abs(x.n.Z) <= 0.7).ToList() : which == "largest" ? faces.OrderByDescending(x => x.area).Take(1).ToList() : faces;
                // top / bottom: the highest / lowest of the faces that look up / down
                if (which == "top" && pick.Count > 1) { var z = pick.Max(x => x.f.GetBoundingBox(true).Max.Z); pick = pick.Where(x => x.f.GetBoundingBox(true).Max.Z >= z - c.Doc.ModelAbsoluteTolerance).ToList(); }
                if (which == "bottom" && pick.Count > 1) { var z = pick.Min(x => x.f.GetBoundingBox(true).Min.Z); pick = pick.Where(x => x.f.GetBoundingBox(true).Min.Z <= z + c.Doc.ModelAbsoluteTolerance).ToList(); }
                foreach (var x in pick) { c.Doc.Objects.AddBrep(x.f.DuplicateFace(false), Derived(o)); made++; }
            }
            if (made == 0) throw new NxError($"no {(which == "all" ? "" : which + " ")}faces found (solids or polysurfaces needed)");
            c.R.Line($"{made} face{(made == 1 ? "" : "s")} ({which})");
        }

        static void SilhouetteOp(Ctx c)
        {
            c.Need();
            var items = c.Objs.Select(o => o.Geometry is Point pt ? new GItem { P = pt.Location } : new GItem { G = o.Geometry }).ToList();
            AddCurves(c, Silhouettes(items, c.Doc.ModelAbsoluteTolerance), c.Objs[0], "outline curve");
        }

        static void Resize(Ctx c)
        {
            c.Need();
            var bb = BoundingBox.Empty; foreach (var o in c.Objs) bb.Union(o.Geometry.GetBoundingBox(true));
            if (!bb.IsValid) throw new NxError("the objects have no size");
            var d = bb.Diagonal; double tol = c.Doc.ModelAbsoluteTolerance;
            double F(string k, double cur, string axis)
            {
                double v = c.Num(k); if (double.IsNaN(v)) return 1;
                if (v <= 0) throw new NxError($"a size along {axis} must be more than 0");
                if (cur <= tol) throw new NxError($"the objects are flat along {axis}: there is no size there to change", "extrude them to give them a size along " + axis);
                return v / cur;
            }
            double fx = F("width", d.X, "x"), fy = F("depth", d.Y, "y"), fz = F("height", d.Z, "z");
            if (fx == 1 && fy == 1 && fz == 1) throw new NxError("no new size given", "say a size along x, y or z");
            var keep = c.Str("keep", "corner");
            var a = keep == "centre" ? bb.Center : keep == "underside" ? new Point3d(bb.Center.X, bb.Center.Y, bb.Min.Z) : keep == "top" ? new Point3d(bb.Center.X, bb.Center.Y, bb.Max.Z) : bb.Min;
            Xform(c, Transform.Scale(new Plane(a, Vector3d.XAxis, Vector3d.YAxis), fx, fy, fz), false, "resized");
        }

        static string[] Blocks() { var d = RhinoDoc.ActiveDoc; return d == null ? new string[0] : d.InstanceDefinitions.Where(x => x != null && !x.IsDeleted && !x.IsReference).Select(x => x.Name).ToArray(); }

        static void AddText(Ctx c)
        {
            var text = c.Str("text") ?? throw new NxError("the text is missing");
            var all = BoxOf(c.Doc.Objects.Where(o => o.Visible));
            double h = c.Num("height"); if (double.IsNaN(h) || h <= 0) h = Math.Max(all.IsValid ? all.Diagonal.Length * 0.01 : 100, c.Doc.ModelAbsoluteTolerance * 100);
            bool dot = c.Bool("dot"), numbered = c.Bool("numbered");
            var spots = c.Objs.Count > 0 ? c.Objs.Select(o => o.Geometry.GetBoundingBox(true).Center).ToList() : new List<Point3d> { c.Pt("at", Point3d.Origin) };
            int k = 0;
            foreach (var p in spots)
            {
                k++; var t = numbered ? $"{text}{k}" : text;
                if (dot) c.Doc.Objects.AddTextDot(new TextDot(t, p));
                else c.Doc.Objects.AddText(t, new Plane(p, Vector3d.ZAxis), h, "Arial", false, false, TextJustification.MiddleCenter);
            }
            c.R.Line($"{spots.Count} {(dot ? "dot" : "text")}{(spots.Count == 1 ? "" : "s")}: {(numbered ? $"{text}1 … {text}{spots.Count}" : text)}");
        }

        static void MakeBlock(Ctx c)
        {
            c.Need();
            var name = c.Str("name") ?? throw new NxError("the block's name is missing");
            if (c.Doc.InstanceDefinitions.Find(name) != null) throw new NxError($"a block '{name}' exists already", "another name, or insert_block");
            var bb = BoxOf(c.Objs); var basePt = new Point3d(bb.Center.X, bb.Center.Y, bb.Min.Z);
            var geo = c.Objs.Select(o => o.Geometry.Duplicate()).ToList(); var attrs = c.Objs.Select(o => o.Attributes.Duplicate()).ToList();
            var toBase = Transform.Translation(Point3d.Origin - basePt); foreach (var g in geo) g.Transform(toBase);
            int idx = c.Doc.InstanceDefinitions.Add(name, "", Point3d.Origin, geo, attrs);
            if (idx < 0) throw new NxError("the block could not be made");
            foreach (var o in c.Objs) c.Doc.Objects.Delete(o, true);
            c.Doc.Objects.AddInstanceObject(idx, Transform.Translation(basePt - Point3d.Origin));
            c.R.Line($"block '{name}' of {geo.Count} object(s), placed where they were");
        }

        static void InsertBlock(Ctx c)
        {
            var name = c.Str("name") ?? throw new NxError("which block?");
            var def = c.Doc.InstanceDefinitions.Find(name) ?? throw new NxError($"no block '{name}'", "blocks: " + string.Join(", ", Blocks()));
            var at = c.Pt("at", Point3d.Origin); double ang = c.Num("angle", 0);
            var xf = Transform.Translation(at - Point3d.Origin) * Transform.Rotation(RhinoMath.ToRadians(ang), Vector3d.ZAxis, Point3d.Origin);
            c.Doc.Objects.AddInstanceObject(def.Index, xf);
            c.R.Line($"block '{name}' at {Fmt.P(at)}{(ang != 0 ? $", turned {ang}°" : "")}");
        }

        static void SetUnits(Ctx c)
        {
            var u = c.Str("unit") ?? throw new NxError("which unit?");
            var us = u == "mm" ? UnitSystem.Millimeters : u == "cm" ? UnitSystem.Centimeters : u == "m" ? UnitSystem.Meters : u == "in" ? UnitSystem.Inches : u == "ft" ? UnitSystem.Feet : throw new NxError($"unknown unit '{u}'");
            var was = c.Doc.ModelUnitSystem;
            c.Doc.AdjustModelUnitSystem(us, true);
            c.R.Line($"units {was} -> {us} (sizes scaled, nothing changed size)");
        }

        static void InvertSelection(Ctx c)
        {
            int on = 0, off = 0;
            foreach (var o in c.Doc.Objects.GetObjectList(new ObjectEnumeratorSettings { NormalObjects = true, LockedObjects = false, HiddenObjects = false }).ToList())
            { if (o.IsSelected(false) > 0) { o.Select(false); off++; } else { o.Select(true); on++; } }
            c.Doc.Views.Redraw();
            c.R.Line($"selected {on}, unselected {off}");
        }

        static string CameraWords(RhinoViewport vp) =>
            $"camera at {Fmt.P(vp.CameraLocation)} looking at {Fmt.P(vp.CameraTarget)}, {(vp.IsPerspectiveProjection ? $"perspective, lens {Math.Round(vp.Camera35mmLensLength)} mm" : "parallel")}, {vp.DisplayMode.EnglishName}";

        static BoundingBox BoxOf(IEnumerable<RhinoObject> objs)
        {
            var bb = BoundingBox.Empty; foreach (var o in objs) bb.Union(o.Geometry.GetBoundingBox(false)); return bb;
        }

        static void Zoom(Ctx c)
        {
            var view = ActiveView(c.Doc); var vp = view.ActiveViewport;
            var layer = c.Str("layer"); string what;
            BoundingBox bb;
            if (!string.IsNullOrEmpty(layer))
            {
                int li = LayerIndex(c.Doc, layer, false); if (li < 0) throw new NxError($"no layer '{layer}'");
                var on = c.Doc.Objects.FindByLayer(c.Doc.Layers[li]) ?? new RhinoObject[0];
                if (on.Length == 0) throw new NxError($"layer '{layer}' is empty");
                bb = BoxOf(on); what = $"{on.Length} object(s) on {c.Doc.Layers[li].FullPath}";
            }
            else if (c.Objs.Count > 0 && c.Objs.Count < c.Doc.Objects.Count()) { bb = BoxOf(c.Objs); what = $"{c.Objs.Count} object(s)"; }
            else { vp.ZoomExtents(); view.Redraw(); c.R.Line($"zoomed to everything; {CameraWords(vp)}"); return; }
            bb.Inflate(Math.Max(bb.Diagonal.Length * 0.05, c.Doc.ModelAbsoluteTolerance));
            vp.ZoomBoundingBox(bb); view.Redraw();
            c.R.Line($"zoomed to {what}; {CameraWords(vp)}");
        }

        static void SetCamera(Ctx c)
        {
            var view = ActiveView(c.Doc); var vp = view.ActiveViewport;
            var proj = c.Str("projection");
            if (proj == "parallel" && vp.IsPerspectiveProjection) vp.ChangeToParallelProjection(true);
            if (proj == "perspective" && !vp.IsPerspectiveProjection) vp.ChangeToPerspectiveProjection(true, vp.Camera35mmLensLength > 0 ? vp.Camera35mmLensLength : 50);
            var frame = c.Objs.Count > 0 ? BoxOf(c.Objs) : BoundingBox.Empty;
            var target = c.Pt("to", frame.IsValid ? frame.Center : BoxOf(c.Doc.Objects.Where(o => o.Visible)).Center);
            if (c.Args["from"] is JsonArray)
            {
                var from = c.Pt("from", vp.CameraLocation);
                if (from.DistanceTo(target) < c.Doc.ModelAbsoluteTolerance) throw new NxError("the camera cannot stand on the point it looks at");
                vp.SetCameraLocations(target, from);
            }
            else if (c.Args["to"] is JsonArray) vp.SetCameraTarget(target, true);
            var lens = c.Num("lens");
            if (!double.IsNaN(lens)) { if (lens < 1 || lens > 10000) throw new NxError("lens between 1 and 10000 mm"); if (!vp.IsPerspectiveProjection) vp.ChangeToPerspectiveProjection(true, lens); vp.Camera35mmLensLength = lens; }
            if (frame.IsValid && !(c.Args["from"] is JsonArray)) { frame.Inflate(frame.Diagonal.Length * 0.05); vp.ZoomBoundingBox(frame); }
            view.Redraw();
            c.R.Line(CameraWords(vp));
        }

        static void NamedViewOp(Ctx c)
        {
            var name = c.Str("name") ?? throw new NxError("the view's name is missing");
            var view = ActiveView(c.Doc);
            if (c.Str("action", "save") == "save")
            {
                int i = c.Doc.NamedViews.Add(name, view.ActiveViewportID);
                if (i < 0) throw new NxError($"could not save the view '{name}'");
                c.R.Line($"view saved as '{name}'; {CameraWords(view.ActiveViewport)}");
                return;
            }
            int k = c.Doc.NamedViews.FindByName(name);
            if (k < 0) throw new NxError($"no saved view '{name}'", "saved: " + string.Join(", ", Enumerable.Range(0, c.Doc.NamedViews.Count).Select(j => c.Doc.NamedViews[j].Name)));
            c.Doc.NamedViews.Restore(k, view.ActiveViewport);
            view.Redraw();
            c.R.Line($"view '{name}' restored; {CameraWords(view.ActiveViewport)}");
        }

        static void SaveFile(Ctx c)
        {
            var path = c.Str("path");
            if (string.IsNullOrEmpty(path))
            {
                if (string.IsNullOrEmpty(c.Doc.Path)) throw new NxError("this model was never saved: say where (a full .3dm path)");
                if (!c.Doc.Write3dmFile(c.Doc.Path, new Rhino.FileIO.FileWriteOptions())) throw new NxError("saving failed");
                c.Doc.Modified = false;
                c.R.Line($"saved {c.Doc.Path}");
                return;
            }
            if (!path.EndsWith(".3dm", StringComparison.OrdinalIgnoreCase)) throw new NxError("the path must end with .3dm");
            if (!c.Doc.Write3dmFile(path, new Rhino.FileIO.FileWriteOptions())) throw new NxError($"could not write {path}");
            c.R.Line($"saved a copy as {path}");
        }
    }
}
