using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace Nextra.Engine
{
    /// `ops` fn "graph": a small typed geometry program, evaluated in memory on RhinoCommon and committed ONCE (one checkpoint,
    /// one Rhino undo step). Each node is an operator over LISTS (Grasshopper style: two list inputs pair item by item, a single
    /// item is used for every item of the other); only nodes marked keep are added to the model. Expectations (kind, count) are
    /// checked before anything is kept: a graph that would make the wrong thing makes nothing and fails.
    ///   {fn:'graph', args:{ nodes:[{id, op, in:{name: nodeId}, args:{...}, keep?, layer?}], expect:{nodeId:{kind, min, max, count}} }}
    /// Operators: objects, point, line, polyline, rectangle, circle, box, sphere, cylinder, interp_curve, planar_surface, corners,
    /// endpoints, midpoints, centre, edges, segments, faces, border, control_points, divide, divide_length, closest_point,
    /// translate, move, connect, pair, sweep, loft, pipe, revolve, section, offset, cap, boolean, join, array, array_polar, grid.
    /// Values: lengths in the model's unit.
    public static partial class OpsTool
    {
        /// one value in a graph: a point, a vector, or a geometry (with the model object it came from, if any)
        class GItem
        {
            public Point3d? P; public GeometryBase G; public RhinoObject Src;
            public string Kind => P.HasValue ? "point" : KindOf(G);
        }

        static string KindOf(GeometryBase g)
        {
            switch (g)
            {
                case Point _: return "point";
                case LineCurve _: return "line";
                case PolylineCurve pc: return pc.PointCount == 2 ? "line" : "polyline";
                case Curve cv: return cv.IsLinear() ? "line" : cv.TryGetPolyline(out _) ? "polyline" : "curve";
                case Extrusion e: return e.IsSolid ? "solid" : "surface";
                case Brep b: return b.IsSolid ? "solid" : "surface";
                case Surface _: return "surface";
                case Mesh _: return "mesh";
                default: return g == null ? "none" : g.ObjectType.ToString().ToLowerInvariant();
            }
        }

        /// a kind matches an expected kind ("curve" accepts lines and polylines, "geometry" anything)
        static bool KindIs(string kind, string want) =>
            want == null || want == "geometry" || kind == want || (want == "curve" && (kind == "line" || kind == "polyline")) || (want == "polyline" && kind == "line");

        static Point3d PointOf(GItem x)
        {
            if (x.P.HasValue) return x.P.Value;
            if (x.G is Point p) return p.Location;
            throw new NxError($"a point is needed here, not a {x.Kind}");
        }
        static Curve CurveOf(GItem x) => x.G as Curve ?? throw new NxError($"a curve is needed here, not a {x.Kind}");
        /// a straight piece as a line (edges and segments come back as degree-1 NURBS, which read as polylines)
        static Curve Straight(Curve c) => c != null && !(c is LineCurve) && c.IsLinear() ? new LineCurve(c.PointAtStart, c.PointAtEnd) : c;
        static Brep BrepOf(GItem x) => x.G as Brep ?? (x.G as Extrusion)?.ToBrep() ?? (x.G as Surface)?.ToBrep() ?? throw new NxError($"a surface or solid is needed here, not a {x.Kind}");

        /// the outline of the items seen from the top, at their underside: surfaces / solids / meshes meshed together and their
        /// shadow's outline taken (Mesh.GetOutlines), curves projected down; collinear vertices merged (a box gives its rectangle)
        static List<Curve> Silhouettes(List<GItem> xs, double tol)
        {
            var res = new List<Curve>();
            var bb = BoundingBox.Empty;
            foreach (var x in xs) { if (x.P.HasValue) bb.Union(x.P.Value); else if (x.G != null) bb.Union(x.G.GetBoundingBox(true)); }
            if (!bb.IsValid) return res;
            var pl = new Plane(new Point3d(0, 0, bb.Min.Z), Vector3d.ZAxis);
            var m = new Mesh();
            foreach (var x in xs)
            {
                if (x.G is Mesh mm) m.Append(mm);
                else if (x.G is Curve cv) { var pc = Curve.ProjectToPlane(cv, pl); if (pc != null) res.Add(pc); }
                else if (x.G is Brep || x.G is Extrusion || x.G is Surface) { var ms = Mesh.CreateFromBrep(BrepOf(x), MeshingParameters.Default); if (ms != null) foreach (var q in ms) m.Append(q); }
            }
            if (m.Vertices.Count > 0)
            {
                var ols = m.GetOutlines(pl);
                if (ols != null) foreach (var p in ols) { if (p == null || p.Count < 3) continue; p.MergeColinearSegments(0.01, true); res.Add(new PolylineCurve(p)); }
            }
            return res;
        }

        /// longest list: two lists paired item by item, a single item repeated for the other's items
        static IEnumerable<(T a, U b)> Pair<T, U>(List<T> a, List<U> b)
        {
            if (a.Count == 0 || b.Count == 0) yield break;
            int n = Math.Max(a.Count, b.Count);
            for (int i = 0; i < n; i++) yield return (a[Math.Min(i, a.Count - 1)], b[Math.Min(i, b.Count - 1)]);
        }

        static List<Point3d> PointsArg(JsonNode n)
        {
            var o = new List<Point3d>();
            if (n is JsonArray a && a.Count == 3 && a.All(x => x is JsonValue)) { o.Add(new Point3d((double)a[0], (double)a[1], (double)a[2])); return o; }
            if (n is JsonArray l) foreach (var p in l) o.AddRange(PointsArg(p));
            return o;
        }
        static List<Vector3d> VectorsArg(JsonNode n) => PointsArg(n).Select(p => new Vector3d(p)).ToList();

        static void Graph(Ctx c)
        {
            var nodes = c.Args["nodes"] as JsonArray ?? throw new NxError("graph: nodes missing", "nodes: [{id, op, in:{...}, args:{...}, keep}]");
            if (nodes.Count > 200) throw new NxError("graph: at most 200 nodes");
            var tol = c.Doc.ModelAbsoluteTolerance;
            var val = new Dictionary<string, List<GItem>>();
            var keep = new List<(string id, JsonObject node)>();
            var lines = new List<string>();

            foreach (var nn in nodes)
            {
                var node = nn as JsonObject ?? throw new NxError("graph: each node is an object");
                string id = (string)node["id"] ?? throw new NxError("graph: a node has no id");
                string op = (string)node["op"] ?? throw new NxError($"graph: node {id} has no op");
                var ins = node["in"] as JsonObject ?? new JsonObject();
                var args = node["args"] as JsonObject ?? new JsonObject();
                List<GItem> In(string name, bool need = true)
                {
                    if (ins[name] is JsonValue v && v.TryGetValue<string>(out var src))
                        return val.TryGetValue(src, out var l) ? l : throw new NxError($"graph: node {id}.{name} reads '{src}', which comes later or does not exist");
                    if (args[name] != null) { var pts = PointsArg(args[name]); if (pts.Count > 0) return pts.Select(p => new GItem { P = p }).ToList(); }
                    if (need) throw new NxError($"graph: node {id} ({op}) needs '{name}'");
                    return new List<GItem>();
                }
                double Num(string k, double d) => args[k] is JsonValue v && v.TryGetValue<double>(out var x) ? x : d;
                List<Vector3d> Vecs(string k)
                {
                    if (ins[k] is JsonValue) return In(k).Select(x => new Vector3d(PointOf(x))).ToList();
                    var vs = args[k] != null ? VectorsArg(args[k]) : new List<Vector3d>();
                    if (vs.Count == 0) throw new NxError($"graph: node {id} ({op}) needs the vector '{k}' [x, y, z]");
                    return vs;
                }
                GItem Geo(GeometryBase g, RhinoObject src = null) => new GItem { G = g, Src = src };
                var outp = new List<GItem>();

                switch (op)
                {
                    // ---- what is there ----------------------------------------------------------------------------------------
                    case "objects":
                    {
                        var hs = (args["handles"] as JsonArray)?.Select(x => (string)x).ToList() ?? new List<string>();
                        var objs = new List<RhinoObject>();
                        foreach (var h in hs)
                        {
                            if (!Handles.TryRh(h, out var g)) throw new NxError($"graph: unknown object '{h}'");
                            var o = c.Doc.Objects.FindId(g); if (o != null && !o.IsDeleted) objs.Add(o);
                        }
                        if (hs.Count == 0 && (string)args["from"] == "selection") objs.AddRange(c.Doc.Objects.GetSelectedObjects(false, false));
                        foreach (var o in objs) outp.Add(o.Geometry is Point pt ? new GItem { P = pt.Location, Src = o } : Geo(o.Geometry.Duplicate(), o));
                        break;
                    }
                    // ---- construct --------------------------------------------------------------------------------------------
                    case "point": outp.AddRange(In("at").Select(x => new GItem { P = PointOf(x) })); break;
                    case "line":
                        foreach (var (a, b) in Pair(In("a"), In("b"))) { var p = PointOf(a); var q = PointOf(b); if (p.DistanceTo(q) > tol) outp.Add(Geo(new LineCurve(p, q))); }
                        break;
                    case "polyline":
                    {
                        var pts = In("points").Select(PointOf).ToList();
                        if ((bool?)args["closed"] == true && pts.Count > 2) pts.Add(pts[0]);
                        if (pts.Count >= 2) outp.Add(Geo(new PolylineCurve(pts)));
                        break;
                    }
                    case "rectangle":
                    {
                        double w = Num("width", double.NaN), d = Num("depth", double.NaN);
                        if (!(w > 0) || !(d > 0)) throw new NxError($"graph: rectangle {id} needs width and depth > 0");
                        var at = In("origin", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) { var p = PointOf(o); outp.Add(Geo(new Rectangle3d(new Plane(p, Vector3d.ZAxis), w, d).ToNurbsCurve())); }
                        break;
                    }
                    case "circle":
                    {
                        double r = Num("radius", double.NaN); if (!(r > 0)) throw new NxError($"graph: circle {id} needs a radius > 0");
                        var at = In("centre", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) outp.Add(Geo(new ArcCurve(new Circle(new Plane(PointOf(o), Vector3d.ZAxis), r))));
                        break;
                    }
                    case "box":
                    {
                        double w = Num("width", double.NaN), d = Num("depth", double.NaN), h = Num("height", double.NaN);
                        if (!(w > 0 && d > 0 && h > 0)) throw new NxError($"graph: box {id} needs width, depth and height > 0");
                        var at = In("origin", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) { var p = PointOf(o); outp.Add(Geo(new Box(new Plane(p, Vector3d.ZAxis), new Interval(0, w), new Interval(0, d), new Interval(0, h)).ToBrep())); }
                        break;
                    }
                    case "planar_surface":
                    {
                        var all = In("curves").Select(CurveOf).ToList();
                        var cs = all.Where(x => x.IsClosed && x.IsPlanar(tol)).ToList();
                        if (cs.Count > 0) { var bs = Brep.CreatePlanarBreps(cs, tol); if (bs != null) outp.AddRange(bs.Select(b => Geo(b))); }
                        // not planar: 2-4 edge curves make an edge surface; otherwise a patch through them
                        else if (all.Count >= 2 && all.Count <= 4) { var es = Brep.CreateEdgeSurface(all); if (es != null) outp.Add(Geo(es)); }
                        else if (all.Count == 1 && all[0].IsClosed) { var segs = all[0].DuplicateSegments(); var es = segs.Length >= 2 && segs.Length <= 4 ? Brep.CreateEdgeSurface(segs) : null; if (es != null) outp.Add(Geo(es)); else { var pt = Brep.CreatePatch(all.Cast<GeometryBase>(), 10, 10, tol); if (pt != null) outp.Add(Geo(pt)); } }
                        if (outp.Count == 0 && all.Count > 0) { var pt = Brep.CreatePatch(all.Cast<GeometryBase>(), 10, 10, tol); if (pt != null) outp.Add(Geo(pt)); }
                        break;
                    }
                    // ---- decompose --------------------------------------------------------------------------------------------
                    case "corners":
                        foreach (var x in In("geom"))
                        {
                            if (x.Kind == "point") { outp.Add(new GItem { P = PointOf(x) }); continue; }
                            if (x.G is Curve cv)
                            {
                                if (cv.TryGetPolyline(out var pl)) { var ps = pl.ToList(); if (cv.IsClosed && ps.Count > 1) ps.RemoveAt(ps.Count - 1); outp.AddRange(ps.Select(p => new GItem { P = p })); }
                                else { var segs = cv.DuplicateSegments(); var ps = segs.Length > 0 ? segs.Select(s => s.PointAtStart).ToList() : new List<Point3d> { cv.PointAtStart }; if (!cv.IsClosed) ps.Add(cv.PointAtEnd); outp.AddRange(ps.Select(p => new GItem { P = p })); }
                                continue;
                            }
                            var b = BrepOf(x); outp.AddRange(b.Vertices.Select(v => new GItem { P = v.Location }));
                        }
                        break;
                    case "endpoints":
                        foreach (var x in In("curves")) { var cv = CurveOf(x); outp.Add(new GItem { P = cv.PointAtStart }); if (!cv.IsClosed) outp.Add(new GItem { P = cv.PointAtEnd }); }
                        break;
                    case "midpoints":
                        foreach (var x in In("curves")) outp.Add(new GItem { P = CurveOf(x).PointAtNormalizedLength(0.5) });
                        break;
                    case "centre":
                        foreach (var x in In("geom"))
                        {
                            if (x.Kind == "point") { outp.Add(new GItem { P = PointOf(x) }); continue; }
                            Point3d? p = null;
                            if (x.G is Curve cv && cv.IsClosed && cv.IsPlanar(tol)) p = AreaMassProperties.Compute(cv)?.Centroid;
                            else if (x.G is Brep || x.G is Extrusion || x.G is Surface) { var b = BrepOf(x); p = b.IsSolid ? VolumeMassProperties.Compute(b)?.Centroid : AreaMassProperties.Compute(b)?.Centroid; }
                            outp.Add(new GItem { P = p ?? x.G.GetBoundingBox(true).Center });
                        }
                        break;
                    case "edges":
                        foreach (var x in In("geom")) { if (x.G is Curve cv) outp.AddRange(cv.DuplicateSegments().Select(s => Geo(Straight(s)))); else outp.AddRange(BrepOf(x).DuplicateEdgeCurves(false).Select(s => Geo(Straight(s)))); }  // every edge (true = the naked ones only: a closed box gave none, 2026-12-01)
                        break;
                    case "segments":
                        foreach (var x in In("curves")) { var segs = CurveOf(x).DuplicateSegments(); outp.AddRange(segs.Length > 0 ? segs.Select(s => Geo(Straight(s))) : new[] { Geo(CurveOf(x).DuplicateCurve()) }); }
                        break;
                    case "divide":
                    {
                        int n = (int)Num("count", 0); if (n < 1) throw new NxError($"graph: divide {id} needs count >= 1");
                        foreach (var x in In("curves")) { var cv = CurveOf(x); var ts = cv.DivideByCount(n, true); if (ts != null) outp.AddRange(ts.Select(t => new GItem { P = cv.PointAt(t) })); }
                        break;
                    }
                    // ---- transform ------------------------------------------------------------------------------------------
                    case "translate":
                        foreach (var (x, v) in Pair(In("geom"), Vecs("by")))
                        {
                            if (x.Kind == "point") { outp.Add(new GItem { P = PointOf(x) + v }); continue; }
                            var g = x.G.Duplicate(); g.Transform(Transform.Translation(v)); outp.Add(Geo(g));
                        }
                        break;
                    case "move":
                    {
                        // the MODEL objects themselves (not copies) move; the node's value is where they are now
                        var xs = In("geom");
                        if (xs.Any(x => x.Src == null)) throw new NxError($"graph: move {id} moves model objects only (use translate for new geometry)");
                        foreach (var (x, v) in Pair(xs, Vecs("by")))
                        {
                            c.Doc.Objects.Transform(x.Src, Transform.Translation(v), true);
                            if (x.Kind == "point") outp.Add(new GItem { P = PointOf(x) + v, Src = x.Src });
                            else { var g = x.G.Duplicate(); g.Transform(Transform.Translation(v)); outp.Add(new GItem { G = g, Src = x.Src }); }
                        }
                        lines.Add($"{id}: moved {xs.Count}");
                        break;
                    }
                    // ---- combine ----------------------------------------------------------------------------------------------
                    case "connect":
                        foreach (var (a, b) in Pair(In("a"), In("b"))) { var p = PointOf(a); var q = PointOf(b); if (p.DistanceTo(q) > tol) outp.Add(Geo(new LineCurve(p, q))); }
                        break;
                    case "sweep":
                        // one dimension up along a vector: a point a line, a curve a surface, a planar surface a solid
                        foreach (var (x, v) in Pair(In("geom"), Vecs("by")))
                        {
                            if (v.Length <= tol) continue;
                            if (x.Kind == "point") { var p = PointOf(x); outp.Add(Geo(new LineCurve(p, p + v))); continue; }
                            if (x.G is Curve cv)
                            {
                                var s = Surface.CreateExtrusion(cv, v); if (s == null) continue;
                                var b = s.ToBrep(); if (cv.IsClosed && cv.IsPlanar(tol)) b = b.CapPlanarHoles(tol) ?? b;
                                outp.Add(Geo(b)); continue;
                            }
                            var br = BrepOf(x);
                            if (br.Faces.Count == 1)
                            {
                                var path = new LineCurve(Point3d.Origin, Point3d.Origin + v);
                                var solid = br.Faces[0].CreateExtrusion(path, true); if (solid != null) outp.Add(Geo(solid));
                            }
                        }
                        break;
                    case "loft":
                    {
                        var cs = In("curves").Select(CurveOf).ToList();
                        if (cs.Count >= 2) { var bs = Brep.CreateFromLoft(cs, Point3d.Unset, Point3d.Unset, LoftType.Normal, (bool?)args["closed"] == true); if (bs != null) outp.AddRange(bs.Select(b => Geo(b))); }
                        break;
                    }
                    case "join":
                    {
                        var js = Curve.JoinCurves(In("curves").Select(CurveOf), tol * 2);
                        if (js != null) outp.AddRange(js.Select(x => Geo(x)));
                        break;
                    }
                    // ---- more operators (2026-12-01, from the survey of Rhino MCP servers: the useful ones, as list operators) ----
                    case "sphere":
                    {
                        double r = Num("radius", double.NaN); if (!(r > 0)) throw new NxError($"graph: sphere {id} needs a radius > 0");
                        var at = In("centre", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) outp.Add(Geo(Brep.CreateFromSphere(new Sphere(PointOf(o), r))));
                        break;
                    }
                    case "cylinder":
                    {
                        // standing on each point (its base centre), up by height (a round column)
                        double r = Num("radius", double.NaN), h = Num("height", double.NaN);
                        if (!(r > 0) || !(Math.Abs(h) > tol)) throw new NxError($"graph: cylinder {id} needs a radius > 0 and a height");
                        var at = In("base", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) outp.Add(Geo(new Cylinder(new Circle(new Plane(PointOf(o), Vector3d.ZAxis), r), h).ToBrep(true, true)));
                        break;
                    }
                    case "interp_curve":
                    {
                        var pts = In("points").Select(PointOf).ToList();
                        if (pts.Count >= 2) { var cv = Curve.CreateInterpolatedCurve(pts, 3); if (cv != null) outp.Add(Geo(cv)); }
                        break;
                    }
                    case "pair":
                    {
                        // consecutive points joined by lines (a chain; closed: the last back to the first)
                        var pts = In("points").Select(PointOf).ToList();
                        for (int i = 0; i + 1 < pts.Count; i++) if (pts[i].DistanceTo(pts[i + 1]) > tol) outp.Add(Geo(new LineCurve(pts[i], pts[i + 1])));
                        if ((bool?)args["closed"] == true && pts.Count > 2) outp.Add(Geo(new LineCurve(pts[pts.Count - 1], pts[0])));
                        break;
                    }
                    case "faces":
                        foreach (var x in In("geom")) { var b = BrepOf(x); foreach (var f in b.Faces) outp.Add(Geo(f.DuplicateFace(false))); }
                        break;
                    case "border":
                        foreach (var x in In("geom")) { var b = BrepOf(x); var nk = b.DuplicateNakedEdgeCurves(true, false); var js = nk == null ? null : Curve.JoinCurves(nk, tol * 2); if (js != null) outp.AddRange(js.Select(c2 => Geo(c2))); }
                        break;
                    case "outline":
                        // the silhouette seen from the top, drawn at the underside of the objects (their shadow's outline; curves projected down)
                        outp.AddRange(Silhouettes(In("geom"), tol).Select(x => Geo(x)));
                        break;
                    case "control_points":
                        foreach (var x in In("curves")) { var nc = CurveOf(x).ToNurbsCurve(); foreach (var cp in nc.Points) outp.Add(new GItem { P = cp.Location }); }
                        break;
                    case "divide_length":
                    {
                        double len = Num("length", double.NaN); if (!(len > tol)) throw new NxError($"graph: divide_length {id} needs a length > 0");
                        foreach (var x in In("curves")) { var cv = CurveOf(x); var ts = cv.DivideByLength(len, true); if (ts != null) outp.AddRange(ts.Select(t => new GItem { P = cv.PointAt(t) })); }
                        break;
                    }
                    case "closest_point":
                    {
                        // each point pulled onto the nearest of the target geometry
                        var targets = In("geom").ToList();
                        foreach (var x in In("points"))
                        {
                            var p = PointOf(x); Point3d best = Point3d.Unset; double bd = double.MaxValue;
                            foreach (var t in targets)
                            {
                                Point3d q = Point3d.Unset;
                                if (t.Kind == "point") q = PointOf(t);
                                else if (t.G is Curve cv && cv.ClosestPoint(p, out var tt)) q = cv.PointAt(tt);
                                else { var b = BrepOf(t); q = b.ClosestPoint(p); }
                                if (q.IsValid && p.DistanceTo(q) < bd) { bd = p.DistanceTo(q); best = q; }
                            }
                            if (best.IsValid) outp.Add(new GItem { P = best });
                        }
                        break;
                    }
                    case "pipe":
                    {
                        double r = Num("radius", double.NaN); if (!(r > 0)) throw new NxError($"graph: pipe {id} needs a radius > 0");
                        foreach (var x in In("curves")) { var ps = Brep.CreatePipe(CurveOf(x), r, false, PipeCapMode.Flat, true, tol, c.Doc.ModelAngleToleranceRadians); if (ps != null) outp.AddRange(ps.Select(b => Geo(b))); }
                        break;
                    }
                    case "revolve":
                    {
                        // about a vertical axis through a point (default the origin), by an angle (default 360)
                        var at = In("axis_at", false); var o0 = at.Count > 0 ? PointOf(at[0]) : Point3d.Origin;
                        double ang = RhinoMath.ToRadians(Num("angle", 360));
                        var axis = new Line(o0, o0 + Vector3d.ZAxis);
                        foreach (var x in In("curves")) { var s = RevSurface.Create(CurveOf(x), axis, 0, ang); if (s != null) outp.Add(Geo(s.ToBrep())); }
                        break;
                    }
                    case "section":
                    {
                        // cut at horizontal levels: the curves where each level plane meets the geometry
                        var zs = (args["levels"] as JsonArray)?.Select(z => (double)z).ToList() ?? new List<double>();
                        if (zs.Count == 0) throw new NxError($"graph: section {id} needs levels [z, ...]");
                        foreach (var x in In("geom"))
                            foreach (var z in zs)
                            {
                                var pl = new Plane(new Point3d(0, 0, z), Vector3d.ZAxis);
                                if (x.G is Curve cv) { var ev = Rhino.Geometry.Intersect.Intersection.CurvePlane(cv, pl, tol); if (ev != null) outp.AddRange(ev.Select(e => new GItem { P = e.PointA })); continue; }
                                if (Rhino.Geometry.Intersect.Intersection.BrepPlane(BrepOf(x), pl, tol, out var crvs, out var _p) && crvs != null)
                                { var js = Curve.JoinCurves(crvs, tol * 2); outp.AddRange((js ?? crvs).Select(k => Geo(k))); }
                            }
                        break;
                    }
                    case "offset":
                        foreach (var x in In("curves"))
                        {
                            if (!(x.G is Curve))
                            {
                                // a surface offset by a distance along its normal (survey: offset_surface)
                                double ds = Num("distance", double.NaN); if (double.IsNaN(ds)) throw new NxError($"graph: offset {id} needs a distance");
                                var b0 = BrepOf(x); var ob = Brep.CreateOffsetBrep(b0, ds, false, true, tol, out var _bl, out var _wl);
                                if (ob != null) outp.AddRange(ob.Select(k => Geo(k)));
                                continue;
                            }
                            var cv = CurveOf(x); double d = Num("distance", double.NaN); if (double.IsNaN(d)) throw new NxError($"graph: offset {id} needs a distance");
                            if (!cv.TryGetPlane(out var pl, tol)) pl = Plane.WorldXY;
                            var res = cv.Offset(pl, d, tol, CurveOffsetCornerStyle.Sharp);
                            // closed curves: positive = outwards (the longer result)
                            if (cv.IsClosed) { var alt = cv.Offset(pl, -d, tol, CurveOffsetCornerStyle.Sharp); double l1 = res?.Sum(k => k.GetLength()) ?? -1, l2 = alt?.Sum(k => k.GetLength()) ?? -1; res = (l1 >= l2) == (d >= 0) ? res : alt; }
                            if (res != null) outp.AddRange(res.Select(k => Geo(k)));
                        }
                        break;
                    case "cap":
                        foreach (var x in In("geom")) { var b = BrepOf(x).CapPlanarHoles(tol); if (b != null) outp.Add(Geo(b)); }
                        break;
                    case "boolean":
                    {
                        var a = In("a").Select(BrepOf).ToList(); var bb = In("b", false).Select(BrepOf).ToList();
                        var mode = (string)args["mode"] ?? "union";
                        Brep[] res = mode == "difference" ? Brep.CreateBooleanDifference(a, bb, tol) : mode == "intersection" ? Brep.CreateBooleanIntersection(a, bb, tol) : Brep.CreateBooleanUnion(a.Concat(bb), tol);
                        if (res != null) outp.AddRange(res.Select(b => Geo(b)));
                        break;
                    }
                    case "sweep1":
                    {
                        // profiles swept along one rail (rhinomcp's measured most-used list)
                        var rails = In("rail").Select(CurveOf).ToList();
                        var rail = rails.FirstOrDefault() ?? throw new NxError($"graph: sweep1 {id} needs a rail curve");
                        var profiles = In("profiles").Select(CurveOf).ToList();
                        if (profiles.Count == 0) throw new NxError($"graph: sweep1 {id} needs profile curves");
                        var bs = rails.Count >= 2 ? Brep.CreateFromSweep(rails[0], rails[1], profiles, (bool?)args["closed"] == true, tol) : Brep.CreateFromSweep(rail, profiles, (bool?)args["closed"] == true, tol);
                        if (bs != null) outp.AddRange(bs.Select(b => Geo(b)));
                        break;
                    }
                    case "project":
                    {
                        // curves (or points) projected onto surfaces / solids along a direction (default straight down)
                        var onto = In("onto").Select(BrepOf).ToList(); var dirs = args["dir"] != null ? VectorsArg(args["dir"]) : new List<Vector3d>();
                        var d = dirs.Count > 0 ? dirs[0] : -Vector3d.ZAxis;
                        foreach (var x in In("geom"))
                        {
                            if (x.Kind == "point") { var ps = Rhino.Geometry.Intersect.Intersection.ProjectPointsToBreps(onto, new[] { PointOf(x) }, d, tol); if (ps != null) outp.AddRange(ps.Select(p => new GItem { P = p })); continue; }
                            var cs = Curve.ProjectToBrep(new[] { CurveOf(x) }, onto, d, tol); if (cs != null) outp.AddRange(cs.Select(k => Geo(k)));
                        }
                        break;
                    }
                    case "split":
                    {
                        // curves split where cutting objects cross them, or at points (the pieces)
                        var cutters = In("by").ToList();
                        foreach (var x in In("curves"))
                        {
                            var cv = CurveOf(x); var ts = new List<double>();
                            foreach (var k in cutters)
                            {
                                if (k.Kind == "point") { if (cv.ClosestPoint(PointOf(k), out var t) && cv.PointAt(t).DistanceTo(PointOf(k)) < tol * 10) ts.Add(t); continue; }
                                if (k.G is Curve kc) { var ev = Rhino.Geometry.Intersect.Intersection.CurveCurve(cv, kc, tol, tol); if (ev != null) ts.AddRange(ev.Select(e => e.ParameterA)); }
                                else if (Rhino.Geometry.Intersect.Intersection.CurveBrep(cv, BrepOf(k), tol, out var _c, out var _pts, out var prms) && prms != null) ts.AddRange(prms);
                            }
                            var pieces = ts.Count > 0 ? cv.Split(ts.Distinct().OrderBy(t => t)) : null;
                            if (pieces != null && pieces.Length > 1) outp.AddRange(pieces.Select(k => Geo(k)));
                        }
                        break;
                    }
                    case "intersect":
                    {
                        // where two sets meet: points for curves, curves for surfaces / solids
                        foreach (var a in In("a"))
                            foreach (var b in In("b"))
                            {
                                if (a.G is Curve ca && b.G is Curve cb) { var ev = Rhino.Geometry.Intersect.Intersection.CurveCurve(ca, cb, tol, tol); if (ev != null) outp.AddRange(ev.Select(e => new GItem { P = e.PointA })); continue; }
                                if (a.G is Curve cc || b.G is Curve) { var cv = (a.G as Curve) ?? (Curve)b.G; var br = BrepOf(a.G is Curve ? b : a); if (Rhino.Geometry.Intersect.Intersection.CurveBrep(cv, br, tol, out var ov, out var pts)) { outp.AddRange(pts.Select(p => new GItem { P = p })); outp.AddRange(ov.Select(k => Geo(k))); } continue; }
                                if (Rhino.Geometry.Intersect.Intersection.BrepBrep(BrepOf(a), BrepOf(b), tol, out var crvs, out var ip) && crvs != null) { var js = Curve.JoinCurves(crvs, tol * 2); outp.AddRange((js ?? crvs).Select(k => Geo(k))); }
                            }
                        break;
                    }
                    // ---- more from the survey (hov172 / EaseHee / rhinomcp), 2026-12-01 -----------------------------------------
                    case "cone":
                    {
                        double r = Num("radius", double.NaN), h = Num("height", double.NaN);
                        if (!(r > 0) || !(Math.Abs(h) > tol)) throw new NxError($"graph: cone {id} needs a radius > 0 and a height");
                        var at = In("base", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) { var b = PointOf(o); outp.Add(Geo(new Cone(new Plane(b + new Vector3d(0, 0, h), -Vector3d.ZAxis), h, r).ToBrep(true))); }
                        break;
                    }
                    case "torus":
                    {
                        double R = Num("radius", double.NaN), r2 = Num("tube", double.NaN);
                        if (!(R > 0) || !(r2 > 0) || r2 >= R) throw new NxError($"graph: torus {id} needs radius > tube > 0");
                        var at = In("centre", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) outp.Add(Geo(new Torus(new Plane(PointOf(o), Vector3d.ZAxis), R, r2).ToNurbsSurface().ToBrep()));
                        break;
                    }
                    case "helix":
                    {
                        double r = Num("radius", double.NaN), h = Num("height", double.NaN), turns = Num("turns", 3);
                        if (!(r > 0) || !(Math.Abs(h) > tol) || !(turns > 0)) throw new NxError($"graph: helix {id} needs radius, height and turns");
                        var at = In("base", false); if (at.Count == 0) at.Add(new GItem { P = Point3d.Origin });
                        foreach (var o in at) { var b = PointOf(o); var hx = NurbsCurve.CreateSpiral(b, Vector3d.ZAxis, b + new Vector3d(r, 0, 0), h / turns, turns, r, r); if (hx != null) outp.Add(Geo(hx)); }
                        break;
                    }
                    case "fillet":
                    {
                        // round the corners of curves (survey: fillet_curves); radius in the model unit
                        double r = Num("radius", double.NaN); if (!(r > 0)) throw new NxError($"graph: fillet {id} needs a radius > 0");
                        foreach (var x in In("curves")) { var f = Curve.CreateFilletCornersCurve(CurveOf(x), r, tol, c.Doc.ModelAngleToleranceRadians); if (f != null) outp.Add(Geo(f)); }
                        break;
                    }
                    case "rebuild":
                    {
                        int n = (int)Num("points", 10); int deg = (int)Num("degree", 3);
                        foreach (var x in In("curves")) { var rb = CurveOf(x).Rebuild(Math.Max(deg + 1, n), deg, true); if (rb != null) outp.Add(Geo(rb)); }
                        break;
                    }
                    case "join_surfaces":
                    {
                        var js = Brep.JoinBreps(In("geom").Select(BrepOf), tol * 2);
                        if (js != null) outp.AddRange(js.Select(k => Geo(k)));
                        break;
                    }
                    case "mesh":
                        foreach (var x in In("geom"))
                        {
                            if (x.G is Mesh m0) { outp.Add(Geo(m0.DuplicateMesh())); continue; }
                            var ms = Mesh.CreateFromBrep(BrepOf(x), MeshingParameters.Default);
                            if (ms != null && ms.Length > 0) { var m = new Mesh(); foreach (var k in ms) m.Append(k); outp.Add(Geo(m)); }
                        }
                        break;
                    case "rotate":
                    {
                        // turned about a vertical axis (or x / y) through a point (default each item's own centre)
                        double ang = RhinoMath.ToRadians(Num("angle", double.NaN)); if (double.IsNaN(ang)) throw new NxError($"graph: rotate {id} needs an angle");
                        var ax = (string)args["axis"] ?? "z"; var v = ax == "x" ? Vector3d.XAxis : ax == "y" ? Vector3d.YAxis : Vector3d.ZAxis;
                        var at = In("about", false);
                        foreach (var x in In("geom"))
                        {
                            var o0 = at.Count > 0 ? PointOf(at[0]) : x.P ?? x.G.GetBoundingBox(true).Center; var xf = Transform.Rotation(ang, v, o0);
                            if (x.Kind == "point") { var p = PointOf(x); p.Transform(xf); outp.Add(new GItem { P = p }); continue; }
                            var g = x.G.Duplicate(); g.Transform(xf); outp.Add(Geo(g));
                        }
                        break;
                    }
                    case "scale":
                    {
                        double f = Num("factor", double.NaN); if (!(f > 0)) throw new NxError($"graph: scale {id} needs a factor > 0");
                        var at = In("about", false);
                        foreach (var x in In("geom"))
                        {
                            var o0 = at.Count > 0 ? PointOf(at[0]) : x.P ?? x.G.GetBoundingBox(true).Center; var xf = Transform.Scale(o0, f);
                            if (x.Kind == "point") { var p = PointOf(x); p.Transform(xf); outp.Add(new GItem { P = p }); continue; }
                            var g = x.G.Duplicate(); g.Transform(xf); outp.Add(Geo(g));
                        }
                        break;
                    }
                    case "mirror":
                    {
                        // across a plane through a point (default the origin), normal along x / y / z
                        var ax = (string)args["across"] ?? "x"; var n = ax == "y" ? Vector3d.YAxis : ax == "z" ? Vector3d.ZAxis : Vector3d.XAxis;
                        var at = In("at", false); var xf = Transform.Mirror(new Plane(at.Count > 0 ? PointOf(at[0]) : Point3d.Origin, n));
                        foreach (var x in In("geom"))
                        {
                            if (x.Kind == "point") { var p = PointOf(x); p.Transform(xf); outp.Add(new GItem { P = p }); continue; }
                            var g = x.G.Duplicate(); g.Transform(xf); outp.Add(Geo(g));
                        }
                        break;
                    }
                    case "array_polar":
                    {
                        int n = (int)Num("count", 0); if (n < 1) throw new NxError($"graph: array_polar {id} needs count >= 1 (copies)");
                        double tot = RhinoMath.ToRadians(Num("angle", 360)); var at = In("centre", false); var o0 = at.Count > 0 ? PointOf(at[0]) : Point3d.Origin;
                        double step = Math.Abs(tot - 2 * Math.PI) < 1e-6 ? tot / (n + 1) : tot / n;
                        foreach (var x in In("geom"))
                            for (int k = 1; k <= n; k++)
                            {
                                var xf = Transform.Rotation(step * k, Vector3d.ZAxis, o0);
                                if (x.Kind == "point") { var p = PointOf(x); p.Transform(xf); outp.Add(new GItem { P = p }); continue; }
                                var g = x.G.Duplicate(); g.Transform(xf); outp.Add(Geo(g));
                            }
                        break;
                    }
                    // ---- collections ----------------------------------------------------------------------------------------
                    case "array":
                    {
                        int n = (int)Num("count", 0); if (n < 1) throw new NxError($"graph: array {id} needs count >= 1 (copies)");
                        var v = Vecs("by")[0];
                        foreach (var x in In("geom"))
                            for (int k = 1; k <= n; k++)
                            {
                                if (x.Kind == "point") { outp.Add(new GItem { P = PointOf(x) + v * k }); continue; }
                                var g = x.G.Duplicate(); g.Transform(Transform.Translation(v * k)); outp.Add(Geo(g));
                            }
                        break;
                    }
                    case "grid":
                    {
                        int nx = (int)Num("nx", 0), ny = (int)Num("ny", 1); double sx = Num("sx", double.NaN), sy = Num("sy", sx);
                        if (nx < 1 || ny < 1 || !(sx > 0)) throw new NxError($"graph: grid {id} needs nx, ny >= 1 and sx > 0");
                        var at = In("origin", false); var o0 = at.Count > 0 ? PointOf(at[0]) : Point3d.Origin;
                        for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) outp.Add(new GItem { P = o0 + new Vector3d(i * sx, j * sy, 0) });
                        break;
                    }
                    default:
                        throw new NxError($"graph: unknown op '{op}'", "objects, point, line, polyline, rectangle, circle, box, sphere, cylinder, cone, torus, helix, interp_curve, fillet, rebuild, join_surfaces, mesh, rotate, scale, mirror, planar_surface, corners, endpoints, midpoints, centre, edges, segments, faces, border, control_points, divide, divide_length, closest_point, translate, move, connect, pair, sweep, loft, pipe, revolve, section, offset, cap, boolean, join, array, array_polar, grid");
                }

                val[id] = outp;
                var kinds = outp.GroupBy(x => x.Kind).Select(g => $"{g.Count()} {g.Key}{(g.Count() > 1 ? "s" : "")}");
                if (op != "move") lines.Add($"{id} {op}: {(outp.Count == 0 ? "nothing" : string.Join(", ", kinds))}");
                if ((bool?)node["keep"] == true) keep.Add((id, node));
            }

            // expectations first: nothing is kept when the program would make the wrong thing (the whole call fails)
            if (c.Args["expect"] is JsonObject ex)
                foreach (var kv in ex)
                {
                    if (!val.TryGetValue(kv.Key, out var got)) throw new NxError($"graph: expect names an unknown node '{kv.Key}'");
                    var e = kv.Value as JsonObject ?? new JsonObject();
                    string kind = (string)e["kind"]; int? min = (int?)e["min"], max = (int?)e["max"], cnt = (int?)e["count"];
                    var wrong = kind == null ? new List<GItem>() : got.Where(x => !KindIs(x.Kind, kind)).ToList();
                    if (wrong.Count > 0) throw new NxError($"expected {kind}s from {kv.Key}, got {string.Join(", ", wrong.Select(x => x.Kind).Distinct())}", string.Join(" · ", lines));
                    if (cnt.HasValue && got.Count != cnt.Value) throw new NxError($"expected {cnt} from {kv.Key}, got {got.Count}", string.Join(" · ", lines));
                    if (min.HasValue && got.Count < min.Value) throw new NxError($"expected at least {min} from {kv.Key}, got {got.Count}", string.Join(" · ", lines));
                    if (max.HasValue && got.Count > max.Value) throw new NxError($"expected at most {max} from {kv.Key}, got {got.Count}", string.Join(" · ", lines));
                }
            if (keep.Count > 0 && keep.All(k => val[k.id].Count == 0)) throw new NxError("the program made nothing", string.Join(" · ", lines));

            // commit the kept outputs
            int added = 0;
            foreach (var (kid, node) in keep)
            {
                var attr = new ObjectAttributes();
                if ((string)node["layer"] is string ln && ln.Length > 0) attr.LayerIndex = LayerIndex(c.Doc, ln, true);
                else attr.LayerIndex = c.Doc.Layers.CurrentLayerIndex;
                foreach (var x in val[kid])
                {
                    Guid g = x.P.HasValue ? c.Doc.Objects.AddPoint(x.P.Value, attr)
                        : x.G is Curve cv ? c.Doc.Objects.AddCurve(cv, attr)
                        : x.G is Brep b ? c.Doc.Objects.AddBrep(b, attr)
                        : x.G is Extrusion e ? c.Doc.Objects.AddExtrusion(e, attr)
                        : x.G is Surface s ? c.Doc.Objects.AddSurface(s, attr)
                        : x.G is Mesh m ? c.Doc.Objects.AddMesh(m, attr)
                        : x.G is Point p ? c.Doc.Objects.AddPoint(p.Location, attr) : Guid.Empty;
                    if (g != Guid.Empty) added++;
                }
            }
            foreach (var l in lines) c.R.Line(l);
            c.R.Line($"kept {added}");
        }
    }
}
