# parametric: a model with sliders

when: a new form that the person wants to vary (parametric, sliders, variants, options, "play with") **or has not fully decided** (sizes, counts or the shape are open: "a pavilion", "a roof of about 30 m"). Use it on your own then; do not ask for each number first.
not when: everything is given exactly, it is one simple object, it is a change to what is already there, or they ask for Grasshopper (then `gh_edit`; its definition can get this window too, see below).

What they gave is the starting value; what they left open gets a sensible start and a slider. A number they fixed ("exactly 12 m") stays fixed in the code.

You write a **module** once: parameters and a generator. A small window shows a slider for each parameter; the model moves in Rhino. Moving a slider needs no call from you. Do not build your own server, page or polling.

```json
{"action":"create","name":"Arched truss","about":"Plane arched truss with vertical posts","units":"m",
 "parameters":[
  {"id":"span","label":"Span","value":30,"min":10,"max":60,"step":0.5,"unit":"m","group":"Size"},
  {"id":"rise","label":"Rise","value":5,"min":0,"max":15,"step":0.1,"unit":"m","group":"Size"},
  {"id":"depth","label":"Depth","value":2,"min":0.5,"max":4,"step":0.1,"unit":"m","group":"Size"},
  {"id":"n","label":"Bays","type":"integer","value":10,"min":4,"max":30,"group":"Grid"},
  {"id":"kind","label":"Diagonals","type":"choice","options":["one way","mirrored"],"value":"mirrored","group":"Grid"}],
 "code":"def generate(p): ..."}
```

```python
def generate(p):
    n = p.n
    def low(i):
        u = i / n
        return rg.Point3d(u * p.span, 0, 4 * p.rise * u * (1 - u))
    def top(i): return low(i) + rg.Vector3d(0, 0, p.depth)
    count = 0
    for i in range(n + 1):
        part('post-%d' % i, rg.Line(low(i), top(i)), 'Truss::Posts'); count += 1
        if i == n: break
        part('bottom-%d' % i, rg.Line(low(i), low(i + 1)), 'Truss::Bottom')
        part('top-%d' % i, rg.Line(top(i), top(i + 1)), 'Truss::Top')
        left = p.kind == 'one way' or i < n / 2
        part('diag-%d' % i, rg.Line(top(i), low(i + 1)) if left else rg.Line(low(i), top(i + 1)), 'Truss::Diagonals')
        count += 3
    info('Members', count); info('Rise / span', p.rise / p.span)
```

## Rules
- `generate(p)` only computes: `rg` (Rhino.Geometry), `math`, your own functions. No document, no `rhinoscriptsyntax`, no picking. NextraRhinoGh writes the parts, undoes them and cleans up.
- `part(key, geometry, layer=None, name=None, color=None)` per element. Geometry: Line, Curve, Circle, Point3d, Brep, Box, Sphere, Extrusion, Mesh, SubD; a list becomes key/0, key/1 …
- **Keys carry identity.** Build them from the element's own place (`top-3`, `web-2-5-1`), not from a running number over everything. An object with the same key keeps its id, and with it the layer, material, name and analysis data the person gave it.
- `units` is what your numbers are in; the result is scaled to the file's units.
- `info(label, value, unit)` shows a result under the sliders (members, length, area). At most 12.
- Real elements: for bars use centre lines, on layers by type, unless the person wants solids.
- Free forms: make one function that gives the surface or section at `(u, v)` and build every part from it; then all parts follow each slider together. Give the form its own sliders (wave, lean, twist, waist), not only sizes.
- Solids that must move smoothly (ribs, fins, panels): build a Mesh yourself (`Vertices.Add`, `Faces.AddFace`), then `m.Unweld(0.6, True)` and `m.Normals.ComputeNormals()` for clean edges. Lofts, booleans and fillets on many parts make a slider lag.
- `color` shows in Shaded; Rendered shows the layer's material instead. For a rendered look give the module's layer a material once with `run`; it stays when sliders move.
- Choose ends that always give a valid form. Guard divisions by 0. Keep it under about 2000 parts, so a slider stays smooth; the generator is stopped after 20 s.
- Every parameter must change something. 4 to 10 parameters, grouped, with units and labels a person reads.

## A Grasshopper definition with the same window
When a definition exists (the person's, or one you made with `gh_edit` because they asked for Grasshopper) and they want sliders, saving or reuse: `{"action":"create","definition":"open","name":"Arched roof"}`, or `definition:"C:/…/roof.gh"`. No code, no parameters.
- Number sliders, toggles and value lists that are wired to something become the parameters: name them and put them in named groups first. `inputs:["g3","Span"]` takes only these.
- The parts are what the definition shows at its ends: preview on, and not used by another component with preview on. The reply names the steps left out; `outputs:["g12","Posts","g5.P"]` takes exactly these.
- Nextra keeps its own copy and solves it out of sight; the person's file is never changed. After a change in Grasshopper: `update` with `module` and `definition:"open"` (values that still fit stay). `code` and `parameters` do not apply.
- A panel with its own nickname that is wired to a result shows that result under the sliders.

## After create
Say in one line what can be changed, first the things they had left open ("Span, rise and number of bays are sliders: try them"). The person gets an **Open** button in the Nexiy chat, or the window opens by itself. **Save** in the window puts the module in Nexiy's Saved list; they do this, or `action:'save'` when they ask you to.
- Change the module: `update` with `module` and only what changes (`code`, `parameters`, `name`, `about`, `page`). `get` shows what is there now.
- Change values: `set` with `values:{span:42}`. Ask `list` with `search` before making something that may exist.
- `detach`: the objects become ordinary ones, the module makes new ones next time. `delete`: removes the module, its objects stay.

## A page of your own (optional)
The sliders are made for you; send `page` (one HTML file, script and style inside) only when the person asks for a special interface. It takes the sliders' place in a narrow window (about 350 px wide); draw no 3D picture, the model is seen in Rhino. The window is dark: leave the background out and keep text light, or set both; plain inputs already match, and `var(--accent)`, `--ink`, `--ink-2`, `--field`, `--line` are there. It runs alone: no network, no libraries from outside. It has:
- `nextra.parameters` (as created), `nextra.values`
- `nextra.set(id, value, final)`: `final` false while dragging (preview), true on release (writes to Rhino)
- `nextra.onChange(values => …)`: called at the start and after every change
