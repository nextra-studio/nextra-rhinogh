---
name: nextra-fem
description: Structural finite element analysis and Eurocode design (EC3 steel, EC5 timber, EC2 concrete) with the Nextra.fem Grasshopper plug-in in Rhino 8, through the nextra-rhinogh tools (run, gh_edit, query, view) or, without a Rhino window, its own fem_* MCP tools. Use it whenever the person wants to build or analyse a structure in Nextra.fem - beams, columns, frames, trusses, slabs, supports, load cases, loads, load combinations, second-order analysis, buckling, natural frequencies, section optimisation, section forces, reactions, deflections or utilisation - by one API call (library script "nextra_fem") or with Grasshopper components (gh_edit shorthand).
---

# Nextra.fem (with nextra-rhinogh)

Nextra.fem is a finite element plug-in for Grasshopper: members and shells → supports → load cases and loads →
combinations → linear analysis → views → design by Eurocode or Japanese allowable stress (許容応力度計算). You drive it with the nextra-rhinogh tools (the person sees the definition), or with the
`fem_*` tools of its own MCP server (hidden Rhino, nothing on the canvas).

## Keep it small
- Do not read every page: `python scripts/search.py <words>` or the live search
  `run {lib:"nextra_fem", args:{call:"search", words:"…"}}`, then read only the 1-3 pages you need.
- `build`, then `check`, then `results`: that is the whole loop.
- One `build` call instead of many edits; `results` for numbers; a screenshot (`view`) only when the person needs it.

## Where to start
| Task | Read |
|---|---|
| How to call anything, units | `references/start/tools.md` |
| Like a normal building part (beam, frame, floor, slab, membrane): start from a ready example | `references/gh/examples.md` |
| New structure from coordinates (fastest) | `references/api/build.md` (tested specs) |
| Numbers: forces, reactions, utilisation | `references/api/results.md` |
| Grasshopper by hand / change a definition | `references/gh/rules.md`, then `gh/workflows/first-beam.md`, `portal-frame.md`, `slab.md`, `membrane.md` |
| One component's inputs, outputs, menus | `run {lib:"nextra_fem", args:{call:"describe", name:"Beam Load"}}` or `references/gh/components.md` |
| Local / global axes, My vs Mz, buckling about y / z | `references/start/axes.md` |
| Line vs polyline, Segs, design member, buckling length, Auto | `references/start/members.md` |
| Design: which cases, ULS vs SLS (deflection), EC3 / EC5 / EC2 | `references/gh/design.md` |
| No Rhino window: MCP tools `fem_*`, command line, parameter studies | `references/headless.md` |
| The person knows Karamba3D, or has a Karamba definition | `references/karamba.md` |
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
