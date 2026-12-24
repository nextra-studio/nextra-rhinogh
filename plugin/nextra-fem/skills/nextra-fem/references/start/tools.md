# Tools: the API, gh_edit and search
keywords: tools api library script nextra_fem run gh_edit query search describe status units install python clr FemApi

Nextra.fem is a Grasshopper plug-in (finite elements + Eurocode checks). You reach it through the nextra-rhinogh tools.
Two ways to build a structure - pick one:

| Way | When | How |
|---|---|---|
| **API build** (one call) | a new structure from coordinates; fastest, fewest mistakes | `run {lib:"nextra_fem", args:{call:"build", spec:{…}}}` → `references/api/build.md` |
| **gh_edit shorthand** | change a definition, wire to the person's own geometry or sliders | `gh_edit {ops:"…"}` → `references/gh/rules.md` + a workflow |

Both make the same normal Grasshopper components; an API build can be changed with gh_edit afterwards (its group is
named after `spec.name`).

## The library script `nextra_fem`
```
run {lib:"nextra_fem", args:{call:"status"}}                         units, design code, Grasshopper open?
run {lib:"nextra_fem", args:{call:"search", words:"point load beam"}}  components, sections, materials, categories, pages
run {lib:"nextra_fem", args:{call:"search", words:"HEA", kind:"section"}}
run {lib:"nextra_fem", args:{call:"describe", name:"Beam Load"}}       inputs, outputs, menu items of one component
run {lib:"nextra_fem", args:{call:"describe", name:"build"}}           the full build spec
run {lib:"nextra_fem", args:{call:"build", spec:{…}}}
run {lib:"nextra_fem", args:{call:"edit", name:"…", set:{"members.B.section":"IPE 330"}}}      change a part, solve again → api/change.md
run {lib:"nextra_fem", args:{call:"sweep", base:"…", vary:{"members.B.section":["IPE 300","IPE 330"]}}}   variants in one call
run {lib:"nextra_fem", args:{call:"graph", name:"…", nodes:[…]}}        any component, not on the canvas → api/graph.md
run {lib:"nextra_fem", args:{call:"library"}}                           own sections, materials, factors → api/library.md
run {lib:"nextra_fem", args:{call:"results", what:"forces", case:"G"}}
run {lib:"nextra_fem", args:{call:"check"}}                             plausible? run it after every build
run {lib:"nextra_fem", args:{call:"view", file:"C:/x/model.html"}}      3D view for a browser, or .png
run {lib:"nextra_fem", args:{call:"open", file:"C:/x/a.gh", set:{"Span":8}}}   solve a saved file, sliders changed
```
Without a Rhino window: the MCP tools `fem_build`, `fem_check` … or `nextra-fem.exe` → `references/headless.md`.

kinds for search: component, section, material, category, api, page. The answers are small JSON; errors are
`{error, where, got, why, allowed, fix}` - read `allowed` and `fix`, correct only that part, call again.

"library script 'nextra_fem' not found": the plug-in installs it into `%APPDATA%/NextraRhinoGh/user/scripts` when
Grasshopper loads; open Grasshopper once (`run` code `Rhino.RhinoApp.RunScript("_Grasshopper", False)`), or call the API
directly in `run` code:
```python
import System, json
api = [a for a in System.AppDomain.CurrentDomain.GetAssemblies() if a.GetName().Name == "Nextra.fem"][0].GetType("Nextra.fem.Api.FemApi")
print(api.GetMethod("Status").Invoke(None, None))
```

## Units
Everything is in the **current units** (`status` → units). Default **m and kN**: lengths m, line loads kN/m, area loads
kN/m², point loads kN, moments kNm, stresses kN/m². Section sizes by name ("IPE 200"), shell thickness in the length
unit (0.2 = 200 mm). Down = negative Z. Never change the units unless the person asks.

## Several Rhino windows
`query {scope:"instances"}` then `query {..., instance:"<pid or file>"}` once; it sticks for run, view and gh_edit.
