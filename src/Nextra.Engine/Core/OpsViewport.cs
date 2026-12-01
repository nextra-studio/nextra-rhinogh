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
        };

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
