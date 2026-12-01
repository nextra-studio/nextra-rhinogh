# 03 — The seven tools

The schemas the LLM sees are in `bridge/server/index.js` (`TOOLS`). They are kept short, because the schema is paid for on every request (≈1.3k tokens in total). Longer explanations live in the skill.

Every reply: `{ok, text, images[]}`. Unknown argument names are reported as `(ignored args: …)`.

---

## view — look

Image of Rhino (`target:'rhino'`), the GH canvas (`gh`) or the unbaked GH geometry shown in Rhino (`gh_preview`), with an 8×8 grid and handle tags.

| arg | meaning |
|---|---|
| `target` | `rhino` (default) · `gh` · `gh_preview` |
| `focus` | cells of the **last image** `C3:E5` · handles `r3 r7` / `g12` · filter `layer:Walls` / `group:Inputs` |
| `view` | `current` `top` `front` `right` `left` `back` `persp` `iso` or a named view |
| `mode` | display mode, default shaded (`current` keeps the user's) |
| `tags` | `auto` · `on` · `off` |
| `isolate` | hide everything except the focus |
| `size` | `[w,h]`, default 800×600 |

**How it works**
- *Region-first.* The overview tags only if it is not crowded. A crowded view returns **per-cell object counts** and no tags; the LLM then picks cells and calls `view {focus:'C3:E5'}`. That re-renders the same camera, cropped from a supersampled capture, with tags.
- *Tags are text next to the element*, rotated along linear members and placed beside planar/blocky ones, with a white halo. They are not dots. A candidate-position search plus an overlap test keeps labels from colliding.
- *Occlusion.* An object hidden behind others gets a faded tag ending in `*` (the camera ray is cast against the other objects' meshes).
- The user's viewport is always restored. Capture uses `RhinoView.CaptureToBitmap` at the viewport's own aspect ratio, so the frustum is unchanged and image ↔ world mapping is exact.
- Lowercase `g1`–`g8` means a GH handle in `focus`; uppercase `G1`–`G8` means a grid cell. Cell ranges such as `C3:E5` are unambiguous. Frame/cell inclusion uses projected bounds, including long geometry whose centre is outside the crop.
- GH canvas: rendered by GH's own painter on a private viewport (`GH_Canvas.GenerateHiResImageTile`), so the user's canvas is untouched; a schematic drawing is the fallback. Errors (red components) are listed.

**Reply example**
```
rhino view 'Perspective' 800x600, zoom extents. Grid A-H x 1-8.
7 object(s) in frame, tagged: r1-r7
```
```
gh canvas 800x600, whole canvas, zoom 0.69 (gh). Grid A-H x 1-8. 14 object(s) visible.
tagged: g1-g12 g17 g18
errors (red): g11
```

---

## query — read (text only, cheapest first)

| `scope` | answers |
|---|---|
| `rhino` (default) | model contents |
| `gh` | the Grasshopper definition as shorthand |
| `components` | installed GH components with ports (replaces a RAG index) |
| `api` | cleaned API reference of the installed versions: RhinoCommon, Grasshopper SDK, rhinoscriptsyntax (see 05 §12) |
| `docs` | the skill documents + the user's workflows / plug-in guides / preferences (marked "yours") |
| `library` | saved scripts and your own functions: an index (`name: what [cost]` from a function header, see `skill/nextra/functions/_TEMPLATE.py`); `dir` = only that folder; `name` + `header:true` = the header only; `template:true` + `dir` = copy the template there |
| `status` | busy / dialog state, works even when Rhino is blocked (`dismiss_dialog:true` cancels the modal) |
| `instances` | answered by the bridge: open Rhinos and which one this session is bound to |

`level`: `summary` → `list` → `detail` → `verts` (rhino) / `data` (gh). `filter` selects. `limit` / `offset` page.

**Rhino filter tokens** (all AND together): `r3 r4` · `layer:X` · `type:curve` · `name:C*` · `sel` · `hidden` · `cells:C3:E5` · `bbox:x0,y0,z0,x1,y1,z1` (touches) · `inside:…` (fully inside).
**GH filter tokens:** `g12` · `group:X` · `type:Loft` · `name:nick*` · `errors` · `warnings` · `sel` · `cells:…` · `near:g12:2` · `all`.
Names, layers, groups and types match **exactly** (case-insensitive) unless the pattern has `*`/`?` — `layer:Beams` never picks "Beams_old", because code acts on what it selects. `layer:FE` includes its sub-layers.

**API search** (`scope:'api'`, `filter`):
- free words → ranked one-liners: `Brep.CreateFromLoft(IEnumerable<Curve> curves, …) → Brep[] · static · +2 overloads — summary`
- `Type.Member` → full docs of all overloads (params, returns, remarks, example; Python note for `out` parameters)
- `Type` → overview: summary, ctors, static / props / methods as names with overload counts
- `rs.Name` → rhinoscriptsyntax; `src:gh` / `src:rc` / `src:rs` restricts the source; misspellings get "did you mean"
**components filter:** a name (`extrude`), several (`loft, divide curve`), or a category (`@Karamba3D`).

**Rhino levels, with real replies**

`summary`: units, layers × types, extents.
```
doc 'untitled' units millimeters tol 0.001; 0 objects
next: query filter:'layer:X' (list) → level:'detail' → level:'verts'; or view.
```
`list`: one line per object, **with an oriented box**.
```
r72 polysurface solid [Slabs] "S_L1" 18600x12600x250 planar n+z @(9000,6000,13875)
```
Read it as: handle, type, layer, name, oriented box L×W×H, shape class (`linear` / `planar` / `block`) with axis, and centre.
- `3200x400x400 linear vertical` is a column.
- `13000x7000x250 planar n+z` is a slab.

`detail`: topology, faces grouped by normal, areas, user text. `verts`: vertices / control points, capped. This level is never reached unless the LLM asks for it.

**GH `query`** (see 04_shorthand for the grammar):
```
## Twist #FFD6AB (g15)
g11 = Loft (C=g18.G^f)
  ! Loft could not be constructed.
  => L:  {0}
```
`=>` lines are output data summaries, `!` lines are runtime messages. `detail` adds the ports (`inputs:` / `outputs:`), `$` state keys, the right-click menu and code. `data` lists the values per tree path.

---

## run — execute code in Rhino

| arg | meaning |
|---|---|
| `lang` | `py` (Python 3, default) · `cs` |
| `code` | source |
| `patch` | `[{find, replace}]` applied to the previous code of this language. Each `find` must match exactly once; failures explain why and suggest the closest text |
| `file` | run a file |
| `lib` + `args` (+ `dir`) | run a library script by name (from `dir` only, when given); `args` is a dict available as `args`; the script's `__file__` is set |
| `save_as` | on success, save to the library |
| `label` | name for the checkpoint |

**Helpers available in the code** (prelude): `doc`, `rg` (Rhino.Geometry), `h('r3'|'g5')` → object, `handle(obj)`, `q('layer:X bbox:…')` → objects (same filter language as `query`), `obb(obj)` → `{shape, L, W, H, axis, center, box}`, `ghdoc()`, `args`. Grasshopper is auto-imported.

**What a reply contains:** stdout, the Rhino delta, the GH delta (only if the code touched GH), errors, checkpoint id.

**Time guard (Python):** Python runs on Rhino's UI thread, and the call timeout only stops the *waiting*. So every Python run gets
a trace function from the prelude that stops the script with a `TimeoutError` after `run_guard_s` seconds (config, default 120,
`0` = off); it is checked on every line, so loops stop, and it is removed after the run (Grasshopper's Python components share the
interpreter). One long native call (a huge boolean) still runs to its end. Measured: an endless loop under a 5 s guard stopped
after 5.2 s and Rhino stayed responsive; `sys.gettrace()` is `None` again afterwards.
```
ok py 3921ms, checkpoint c2
stdout:
built 7
rhino delta +7:
+ r1 polysurface solid [Columns] 3200x400x400 linear vertical @(0,0,1600)
…
```
- With more than 12 changes the delta is **aggregated** into one line per (change, layer, type, shape, size) with handle ranges (`r1-r36`).
- Delta marks: `+` added, `~` modified, `-` deleted.
- On error, the failing line plus neighbours, and a one-line signature. The LLM fixes it with `patch`. The error is also auto-logged to `mistakes.log`.

---

## gh_edit — change the Grasshopper canvas

| arg | meaning |
|---|---|
| `ops` | shorthand lines |
| `script` | `{handle, code \| patch:[…] \| file \| mirror:true \| from_mirror:true}` edits one script component |
| `layout` | `auto` (default) · `tidy` · `tidy:<filter>` · `none`; plus `relays:true` for group interface params |
| `open`, `new`, `save` | document actions (no GH dialogs; save uses an archive write) |
| `bake` + `layer` | bake components' outputs to Rhino; returns new `r` handles |
| `solve`, `atomic`, `echo`, `show` | solve control; `atomic` = all or nothing; `echo` prints the resulting shorthand; `show` opens the editor |
| `plugin_docs` | `auto` / `hint` / `off` for this call |

**Flow** (`GhEditTool.Run`): checkpoint (GH archive) → parse → `Builder.Apply` (independent lines) → layout → one solve → report.

**Reply example**
```
ok: 14/14 lines applied (+14 nodes, 16 wires, 2 values, +4 groups), checkpoint c1
ids: n=g1 fh=g2 w=g3 tw=g4 ser=g5 …
groups: Inputs=g15 Floors=g16 Twist=g17 Massing=g18
note: L10: 'Rectangle' is ambiguous; used Curve/Primitive because its ports match P,X,Y
solved 12ms, no errors/warnings on affected nodes
results: g14.B: 1 Brep {0}
```
- Status line: `ok`, `partial` or `FAILED`.
- Failed lines: `L7 \`…\`: reason — valid alternatives`. Only these need fixing; the rest stays applied.
- After the solve: runtime errors of touched nodes and anything newly broken downstream. "Input parameter failed to collect data" is collapsed as a consequence, not a cause.
- `results:` summarises what the sinks produced (count, type, tree path).
- The first time a plug-in's components are used, its `## Rules` are appended once.

---

## ops — the typed function menu

The functions the Nexiy assistant decides from, open to every client (added to the bridge 2026-11-28). Each has a name, a group,
a description, what it acts on (`target`: objects, GH sliders / toggles / panels / canvas objects, or nothing) and typed slots
(`number` with unit, `vector`, `point(s)`, `choice`, `catalogue`, `boolean`, `free`).

| action | what it does |
|---|---|
| `list` | the menu (functions, workflows), the model's unit, its layers and the open definition's sliders / toggles / panels. `gh_add_component` lists Grasshopper's component catalogue only once Grasshopper runs (reading it loads Grasshopper, ~13 s); before that the component is a name in words, resolved by the shorthand |
| `elements` (`limit`) | the objects: handle, type, layer, name, selected, `size` [x,y,z] and lower corner `min` |
| `run` `{fn, args, targets}` | one call, checked, one checkpoint and one Rhino undo step; `targets` = handles, `[]` = the selection |
| `run` `{calls:[{fn, args, targets}, …]}` | several calls as ONE checkpoint and undo step; a target `"$2"` means the objects call 2 made; a failing call is reported and the others kept (`made 3 of 4`) |

Examples: `level_to {z:0, side:'bottom'}` (each object its own shift: "walls and columns end at z = 0"), `layer_material {layer:'Columns', material:'timber'}` and `set_material {material:'glass'}` (basic render materials, made once, undoable), `copy_next_to {side:'up', count:2}` (the distance is the objects' own size), `array_linear {count:9, step:[0,0,600],
turn:5}` (a twisted stack), `delete_layer {layer:'Old'}`, `add_layer {name:'A::B'}` (makes the parent). Code:
`src/Nextra.Engine/Core/OpsTool.cs`. Not in Ask mode (it changes the model).

Views, cuts and models from imports (added 2026-11-29, code `src/Nextra.Engine/Core/OpsModel.cs`):

| function | what it does |
|---|---|
| `view {view, mode, only}` | a standard view (top, front, perspective …), a display mode (shaded, rendered, ghosted …), `only` = this view alone, maximised |
| `view_normal_to` | the camera square on to the target surface (along its normal), the surface filling the view |
| `clipping_plane {height, keep}` | a clipping plane in every model view: level at `height`, or on the plane of the target planar surface; `keep` below (default) or above. Rhino keeps the side the plane's normal points to |
| `surface_from_curves` | closed planar curves → planar surfaces; a closed non-planar four-sided outline, or 2–4 edge curves → an edge surface (facade panels of a slanted building) |
| `connect_lines {tolerance}` | closes small gaps: ends that nearly meet move to their midpoint, a loose end near another curve snaps onto it. Default tolerance: 1 % of the median curve length, at most 50 mm, at least 10 × the model tolerance |
| `centre_line` | the centre line of long solids (columns, beams) along their main axis, on layer `Centre lines` |
| `structural_model {grids}` | from solids (an IFC import): long members → centre lines (`Structure::Members`), slabs and walls → mid-surfaces (`Structure::Plates`), grid lines through the columns (`Structure::Grids`) |

Materials (2026-12-01): `set_material` / `layer_material` take `material: "from context"`: each object (or the layer) gets the
material its layer path and name point to (a `Concrete` or `Slabs` layer → concrete, `Timber` / `CLT` → timber, `Glazing` → glass
…), and `neutral` when nothing tells; the reply says when neutral was used. The materials are physically based (roughness,
metallic; glass with opacity and IOR), so a Rendered view looks like the material, not a flat colour. `extrude` on points makes
vertical lines (a point swept up or down).

### Assistant-only functions (2026-12-01)

Listed only for the Nexiy assistant (`ops {action:'list', for:'assistant'}`), not for MCP clients: `zoom {layer}` (fit objects, a
layer or everything), `set_camera {from, to, lens, projection}`, `named_view {action: save | restore, name}`, `save_file {path}`.
Every reply says where the camera is now. Taken from RhinoAI's `set_camera` / `zoom_to_*` / `save_doc` and rhinomcp's `zoom_to`.

### `graph`: a typed geometry program (2026-12-01)

`ops {action:'run', fn:'graph', args:{nodes, expect}}` runs a small program of geometry operators in memory and adds only the
outputs marked `keep`, as ONE checkpoint and one Rhino undo step. It is not in `list`: it is written by the assistant's compiler,
not chosen from the menu. **For the decision-API assistant only for now** (the user, 2026-12-01: the main tools are redesigned
together later, see the plan [2026-12-01_architecture-restructure.md](../plan/2026-12-01_architecture-restructure.md)); the skill
and the MCP clients are not told about it.

- A node: `{id, op, in:{input: nodeId}, args:{…}, keep?, layer?}`. Nodes read earlier nodes by id.
- Every operator works on lists: two list inputs pair item by item, a single item is used for every item of the other
  (Grasshopper's longest list).
- `expect: {nodeId: {kind, count | min | max}}` is checked before anything is added. A program that would make the wrong kind or
  number makes nothing and fails, with each node's result in the hint.

| family | operators |
|---|---|
| source | `objects {handles}` or `{from:'selection'}` (model objects; their geometry is copied, `move` moves the objects themselves) |
| construct | `point {at}` · `line {a, b}` · `polyline {points, closed}` · `rectangle {width, depth, origin}` · `circle {radius, centre}` · `box {width, depth, height, origin}` · `planar_surface {curves}` |
| decompose | `corners {geom}` (polyline vertices, brep vertices) · `endpoints {curves}` · `midpoints {curves}` · `centre {geom}` (area / volume centroid) · `edges {geom}` · `segments {curves}` · `divide {curves, count}` |
| transform | `translate {geom, by}` (copies) · `move {geom, by}` (the model objects) |
| combine | `connect {a, b}` (lines pairwise) · `sweep {geom, by}`: a point becomes a line, a curve a surface (closed planar: capped), a one-face surface a solid · `loft {curves}` · `join {curves}` |
| collections | `array {geom, by, count}` · `array_polar {geom, count, angle, centre}` · `grid {nx, ny, sx, sy, origin}` · `divide_length {curves, length}` |
| more (from the survey) | `sphere {radius, centre}` · `cylinder {radius, height, base}` · `interp_curve {points}` · `pair {points, closed}` (consecutive lines) · `faces` · `border` · `control_points` · `closest_point {points, geom}` · `pipe {curves, radius}` · `revolve {curves, angle, axis_at}` · `section {geom, levels}` · `offset {curves, distance}` · `cap` · `boolean {a, b, mode}` · `sweep1 {profiles, rail}` · `project {geom, onto, dir}` · `split {curves, by}` · `intersect {a, b}` |

Example ("at each corner of the surface a line 1 m down"): `objects {handles:['r7']}` → `corners` → `sweep {by:[0,0,-1000]}`
(keep), expect 4 lines. Code: `src/Nextra.Engine/Core/OpsGraph.cs`.

## undo — revert

`undo {list:true}` · `undo {checkpoint:'c4'}` · `undo {steps:2}`.
Reverts from that checkpoint to now, newest first. See 05 §4.
Includes Rhino objects and layer/current-layer changes plus GH document archives. Script effects on external files, arbitrary document settings, materials, and other tables are outside the checkpoint contract.

```
reverted:
c4: gh: document restored (5 objects)
```

---

## memory — what the system keeps

| `action` | effect |
|---|---|
| `list` | prefs, learned rules, library index, recurring mistakes. Call at session start |
| `save_pref {text}` / `set_prefs` | add / replace compact `user/preferences.md` entries (`key: value` replaces an existing key) |
| `log_mistake {text, fix}` | manual lesson (errors are also auto-logged) |
| `compact` | groups the mistake log by signature, for the LLM to propose rules |
| `set_rules {text}` | write the rules file, **only after the user approves** |
| `save_script {name, code, doc, lang}` / `read_script` / `delete_script` | script library |
| `save_workflow {name, when, text}` / `save_guide {name = plug-in category, text}` | save verified reusable workflows and user-specific plug-in rules in the persistent user folder; the model reads full files on demand |
| `init` | creates the user folder (the host calls it at Rhino start; `NextraRhinoGhFolder` opens it) |

Details in 05 §9.
