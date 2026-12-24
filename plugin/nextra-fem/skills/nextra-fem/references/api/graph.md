# graph: any component by name, without the canvas
keywords: graph component node wire any grasshopper form finding membrane cable section cut envelope beam forces station report geometry custom section slider read output nodes change gh file

`build` makes normal structures. `graph` (MCP `fem_graph`, command line `nextra-fem graph`) is for the rest: every component of Nextra.fem
and of Grasshopper, set, wired, solved and read in one call. It also opens what others made: `name` of a built model, `file` of a .gh file.

## Way of working
1. `search {words: "form finding", kind: "component"}`, then `describe {name: "Form Finding"}` for its inputs, modes and menus. Do not guess names of ports.
2. One call with all `nodes` and `read`.
3. Corrections **and more nodes**: `{name, change: [{id, in: {…}}], read}`; `nodes` always starts a new graph. Do not send the whole graph again. An error keeps nothing of the call.

## Take a model from build and look into it
Nodes of a model of `build` have ids: `{name: "beam"}` lists them. Add to it with `change`, for example its internal forces at 5 places:
```json
{"name": "beam",
 "change": [{"id": "bf", "component": "Beam Forces", "in": {"Model": {"from": "linear.SModel"}}}],
 "read": ["bf"]}
```

## Form finding: a membrane between four corners (tested, 1 call)
```json
{"name": "hypar",
 "nodes": [
  {"id": "e", "component": "Element 2D", "in": {"Type": 0, "M": {"mesh": {"corners": [[0,0,0],[8,0,3],[8,8,0],[0,8,3]], "divisions": [8,8]}}}},
  {"id": "anchor", "component": "Goal Anchor", "in": {"Pts": {"mesh_edge": {"corners": [[0,0,0],[8,0,3],[8,8,0],[0,8,3]], "divisions": [8,8]}}}},
  {"id": "tension", "component": "Goal Tension", "in": {"Elems": {"from": "e.Shells"}, "T": 2}},
  {"id": "ff", "component": "Assemble Form Finding", "in": {"Elems": {"from": "e.Shells"}, "Goals": {"from": ["anchor.Goal", "tension.Goal"]}}},
  {"id": "solve", "component": "Form Finding", "in": {"Model": {"from": "ff.Model"}}},
  {"id": "shape", "component": "Decon Form Found Model", "in": {"FFModel": {"from": "solve.FModel"}}}],
 "read": ["shape.Meshes", "solve.Log"], "at": [[4, 4]]}
```
`at` = the height of the found mesh at these places in plan. Edges held only at the corners: `Pts` = the four corners, and a cable along each edge (Element 1D as
cable with its own Goal Tension). The same tension both ways gives the soap film. Then loads, steel and checks: `references/gh/workflows/membrane.md`.

## Values
| Input | write |
|---|---|
| number, text, true / false | as they are; a list `[1, 2]`; `null` empties the input |
| point, vector | `[x, y, z]` |
| line, polyline | `[[0,0,0], [6,0,0]]` |
| output of another node | `{"from": "b.Elems"}`, several `{"from": ["a.L", "b.L"]}`, with `"flatten": true` or `"graft": true` |
| geometry on a generic input | `{"point": […]}`, `{"line": […]}`, `{"plane": {…}}`, `{"mesh": {"vertices": […], "faces": […]}}` |
| mesh between four corners; the points of its edge | `{"mesh": {"corners": [4 points], "divisions": [8,8]}}`; `{"mesh_edge": {same}}` |
| branches | `{"tree": {"0": […], "1": […]}}` |

`mode` = the kind of the component (Beam Load: Distributed, PointLoad …), `menu` = `{control: value}` for its drop-downs and check boxes; both are in `describe`.
Also: `Number Slider`, `Panel`, `Boolean Toggle`, `Value List`, and Grasshopper components by name (`Construct Point`).

When a model is in the graph, `check`, `results` and `view` work on it by its name, and `sweep` takes `"node.input"` as a path.
