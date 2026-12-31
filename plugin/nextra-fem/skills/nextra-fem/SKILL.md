---
name: nextra-fem
description: Structural finite element analysis and Eurocode design (EC3 steel, EC5 timber, EC2 concrete) with the Nextra.fem Grasshopper plug-in in Rhino 8, through the nextra-rhinogh tools (run, gh_edit, query, view) or, without a Rhino window, its own fem_* MCP tools. Use it whenever the person wants to build or analyse a structure in Nextra.fem - beams, columns, frames, trusses, slabs, supports, load cases, loads, load combinations, second-order and non-linear analysis (large deflection, yielding, cracked concrete slabs with bars, collapse load), buckling, natural frequencies, form finding of membranes and cables, section optimisation, parameter studies, tables for Excel, section forces, reactions, deflections or utilisation - with the fem_* tools, the command line nextra-fem, one API call (library script "nextra_fem") or Grasshopper components (gh_edit shorthand).
---

# Nextra.fem (with nextra-rhinogh)

Nextra.fem is a finite element plug-in for Grasshopper: members and shells → supports → load cases and loads →
combinations → linear analysis → views → design by Eurocode or Japanese allowable stress (許容応力度計算). You drive it with the nextra-rhinogh tools (the person sees the definition), or with the
`fem_*` tools of its own MCP server (hidden Rhino, nothing on the canvas).

## Which tools do you have?
| You have | Use | The person sees |
|---|---|---|
| tools named `fem_build`, `fem_edit` … | these: a hidden Rhino, nothing to open | your answer, a .html / .png view, a .gh file if you save one |
| `run`, `gh_edit`, `query`, `view` of nextra-rhinogh, and the person works in Grasshopper | `run {lib:"nextra_fem", args:{call:"build", …}}` | the definition on the canvas |
| both | `fem_*` for numbers, studies and reports; nextra-rhinogh when the person wants to see or change the canvas | |
| only a terminal | write the spec to a file, `nextra-fem run spec.json --text`; more numbers: `nextra-fem results spec.json forces --member B`. **Every command starts new**: always give the file, there is no model of the last command → `references/headless.md` | files |

The calls are the same everywhere: `fem_edit {name, set}` = `run {lib:"nextra_fem", args:{call:"edit", name, set}}`.

## The loop
1. `describe {name: "build"}` once: how a spec is written, with examples. Do not guess keys.
2. `build` → 3. `check` (after every build or change) → 4. `results` for the numbers you report.
5. Another section or load: `edit`, never the whole spec again. Several variants: one `sweep`.
6. Something `build` does not have (form finding, section cuts, envelopes, any Grasshopper component): `graph`.

## Keep it small
- Do not read every page: search, then read only the 1-3 pages you need. Search: `fem_search {words}`, or `python scripts/search.py <words>`.
- `results` for numbers; a picture (`view`) only when the person needs it.
- An error names the place (`where`), what is `allowed` and the `fix`: correct only that and call again.

## Where to start
| Task | Read |
|---|---|
| How to call anything, units | `references/start/tools.md` |
| Like a normal building part (beam, frame, floor, slab, membrane): start from a ready example | `references/gh/examples.md` |
| New structure from coordinates (fastest) | `references/api/build.md` (tested specs) |
| Yielding, cracked concrete slab with bars, collapse load, cables, large deflection | `references/gh/workflows/nonlinear.md` (tested specs) |
| Numbers: forces, reactions, utilisation | `references/api/results.md` |
| Change a model, before / after, many variants, "lightest that passes", CSV and Excel | `references/api/change.md` |
| Form finding, section cuts, any other component, a .gh file from somebody | `references/api/graph.md` |
| "Our office uses gamma_M1 = 1.1", own sections and materials, Dutch or UK annex | `references/api/library.md` |
| Grasshopper by hand / change a definition | `references/gh/rules.md`, then `gh/workflows/first-beam.md`, `portal-frame.md`, `slab.md`, `membrane.md` |
| One component's inputs, outputs, menus | `run {lib:"nextra_fem", args:{call:"describe", name:"Beam Load"}}` or `references/gh/components.md` |
| Local / global axes, My vs Mz, buckling about y / z | `references/start/axes.md` |
| Line vs polyline, Segs, design member, buckling length, Auto | `references/start/members.md` |
| Design: which cases, ULS vs SLS (deflection), EC3 / EC5 / EC2 | `references/gh/design.md` |
| No Rhino window: MCP tools `fem_*`, command line, parameter studies | `references/headless.md` |
| Something fails, "kinematic" | `references/troubleshooting.md` |
| Before you give numbers to the person: silent mistakes assistants make | `references/start/mistakes.md` |

## Rules that matter most
1. Units: the current units (`status`), default **m and kN**; down = negative Z; thickness 0.2 = 200 mm.
2. Sections and materials by library name (`"IPE 200"`, `"S355"`, `"C30/37"`, `"GL24h"`); find them with
   `search kind=section / material`. Rectangles by size in mm: `"140x400"` (larger value = height).
3. Every load belongs to a load case with a category (Dead, A..H imposed, Snow_Low / Snow_High /
   Snow_Nordic - not "Snow" -, Wind); same case name = added.
4. Supports: say which DOFs are fixed (API: `fix` "fixed" | "pinned" | "roller_z", or `dofs` "Tx Ty Tz Rx" = the fixed
   ones). In Grasshopper an unset Support DOF is FIXED - set all six.
5. Views are chained: Model View → Beam / Shell View → design → Design View.
6. "About y" ≠ "along y": My bends the member along local z; buckling about z (kz) is the weak-axis bow along y.
7. A drawn line / polyline piece is cut into `Segs` elements (finer analysis only); L_cr = k × the drawn piece
   (default) - not × the element. Auto = L from supports / pins / kinks. Design members are found from the geometry.
8. Design: a design with only SModel wired is a ULS check; deflection (SLS) needs SLS combinations (API `"sls": true`).
   Design View / `results {what:"design", case}` show Critical, ULS, SLS or one combination.
9. Report: max displacement with unit, max utilisation, governing member and check, members over 1, what you built or
   changed. Check one number by hand (qL²/8, total load = sum of reactions) when you can.
