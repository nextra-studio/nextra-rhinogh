# Architecture restructure (plan only, not implemented)

**Request** (the user, 2026-12-01, STATUS "Additional architecture"): "let's restructure our RhinoGh considering checking RhinoAI
as well, and other repo and see available tools and copy and use, but adding a lot does not mean good, adding useful one and
architecture. This one do not implement yet, let's make plan and deeply work on it." Related notes from the same day: "Rhino
itself has AI now, so I do not want to be a competitor; use the decision API well", and "recreate the framework better … add more
and more functions … quickly do stuff well".

Status: **plan for review**. Nothing here is built. Each phase ends at a measured gate. Decisions that are the user's are listed
at the end.

## 1. What the others do (survey of 2026-12-01)

Read from source and docs: McNeel **RhinoAI** (`mcneel/RhinoAI`; in the Rhino 9 beta as `AI`, `MCPStart`, `MCPConnect`;
"Rhino-MCP-Platform" for Rhino 8), **rhinomcp** (jingcheng-chen, about 60 typed tools, the most used), **EaseHee/rhino-mcp**
(247 tools), **hov172/rhino_mcp** (358 tools), **kbangaru-cyber/Rhino-mcp** (105 tools), and on Grasshopper **Cordyceps**
(7 tools with about 100 actions) and alfredatnycu/grasshopper-mcp.

| | RhinoAI | rhinomcp | EaseHee / hov172 | NextraRhinoGh today |
|---|---|---|---|---|
| geometry made by | **code** (`run_python`, `run_csharp`, `run_command`) | typed tools + code | hundreds of typed tools + code | 7 tools; `ops` typed menu; `graph` typed program; code |
| composition | Grasshopper graphs with keys | GH graphs; batches without references | batches, no references between steps | `ops` batch with `$k`; `graph` with typed references, in memory |
| undo | one record per turn (its own panel only) | one per command + undo groups | partly | one checkpoint per call / batch / graph, rollback on failure |
| what comes back | ids, JSON, viewport JPG + camera metadata | ids + `_delta` + `_health` (validity) | ids, JSON | deltas, short handles, checkpoints, tagged views |
| tool surface | small typed + code | ~60 | 247–358 (hov172 hides them behind 3 meta-tools) | 7 tools, the menu read on demand |

What the survey says, put plainly:
- **Nobody decomposes geometry as typed lists** (faces, edges, vertices with indices), and nobody chains typed operations **in
  memory** before adding objects. That is exactly what `graph` started on 2026-12-01, and what a decision API needs.
- **Long flat catalogues hurt**: rhinomcp's own notes (from recorded use) argue a long tool list makes choosing worse; hov172 had to
  hide its 358 tools behind 3 meta-tools. The two largest catalogues have 3 stars each.
- **RhinoAI is code-first.** Its typed tools are context, view and Grasshopper; geometry is generated Python / C#. Competing on
  "an LLM writes RhinoCommon code" means competing with McNeel inside Rhino. Not competing means doing what code generation
  is bad at: **fast, exact, checked, typed operations chosen by decisions**, with one undo, under a second.

## 2. Position

NextraRhinoGh is the **typed, composable, checked** layer for Rhino and Grasshopper:
1. **For decision APIs** (Nexiy Quick): a closed vocabulary of operators that a decision can choose and a compiler can wire, in
   one round, under 1 s.
2. **For any LLM client** (Claude, ChatGPT, CLIs, also RhinoAI's own agent through MCP): the same operators as a few tools, so a
   model composes instead of writing scripts; code stays as the escape hatch.
3. **Next to RhinoAI, not against it**: both can run in one Rhino (ports differ; McNeel's `MCPStart` already coexists today).
   Nothing here depends on RhinoAI.

## 3. Target architecture

```
          clients:  Nexiy Quick (decisions)   Nexiy LLM / Claude / ChatGPT / CLIs (MCP)   RhinoAI agent (MCP)
                               |                                   |
   tools (7, unchanged):  view · query · run · gh_edit · undo · memory · ops
                               |
   ops:         menu functions (document level: layers, materials, views, selection, workflows)
                graph          (geometry: a typed program of operators, in memory, one commit)
                operators      (NEW action: the operator table with types, generated for clients)
                               |
   ONE OPERATOR REGISTRY (engine): name, family, typed inputs / outputs, list rule, defaults, risk, RhinoCommon body,
                               |   and its Grasshopper equivalent (native component + wiring)
          +--------------------+---------------------+
     Rhino target: evaluate in memory,          Grasshopper target: the same graph written
     commit kept outputs, one undo,             as NATIVE components and wires (gh_edit
     delta + validity report                    shorthand), for "do it in Grasshopper"
```

Main points:
- **One registry, three uses.** Each operator is declared once in the engine and used by `graph`, by `ops {action:'operators'}`
  (its types, generated for clients; the assistant's compiler then reads the table instead of keeping its own copy), and by
  the Grasshopper writer. Adding an operator is one entry, tested once.
- **Grasshopper as a second target of the same graph.** `corners` → *Deconstruct Brep*, `sweep` of points → *Line SDL*,
  `divide` → *Divide Curve*, `connect` → *Line*, `translate` → *Move*. A request in Auto or GH mode can come out as a native
  definition the person can read and edit. This answers the user's note on native components over scripts, and makes the
  panel's Rhino / GH / Auto switch mean "same program, other target".
- **Write path guarantees** (taken from rhinomcp and Cordyceps): every write returns the delta (made, changed, gone), a validity
  report of what it made (`IsValid`, open / closed, naked edges for solids), and rolls back fully on failure. Views come back
  with camera and bounds metadata so an empty frame is explained without another capture.
- **The tool surface stays small.** No new MCP tools; growth is operators inside `ops` / `graph`, listed by family on demand.

## 4. Which operators (useful ones only)

Chosen by three tests: the survey's evidence of real use (rhinomcp's measured list, operators present in most servers), the gaps
nobody fills (decomposition, evaluation), and the requests in our own evals and the user's logs. Batched over lists, as in §3.

| phase | family | operators | why |
|---|---|---|---|
| **A** | decompose | `faces`, `edges`, `vertices` (with indices), `segments`, `control_points`, `border` | the gap in every project; "each face", "the top edge" |
| A | evaluate | `closest_point`, `point_at` (curve parameter / length / surface uv), `normal_at`, `tangent_at`, `length`, `area`, `volume`, `bbox` | to place things ON geometry without code; measures check results |
| A | collections | `divide_length`, `array_polar`, `array_curve` (along a curve), `pair` / `shift` (consecutive pairs: a polyline's edges, a truss) | lists are where typed composition beats code |
| **B** | combine | `boolean {mode: union / difference / intersection}`, `loft`, `sweep1`, `sweep2`, `pipe`, `revolve`, `cap`, `offset_curve`, `offset_surface` | the most used in rhinomcp's measured list; one op per idea with a mode, not three tools |
| B | cut | `split`, `trim`, `intersect` (curve-curve, brep-brep, brep-plane), `section` (plane / levels → curves) | sections and openings, read-only checks |
| B | construct | `sphere`, `cylinder`, `cone`, `arc`, `interp_curve` (through points), `plane` | primitives every server has |
| **C** | Grasshopper target | the writer of §3 for the operators of A and B | native definitions from the same program |
| C | write report | `_delta` and validity on every write; view metadata | trust and self-checking |

Not planned (and why): wrappers for render engines and third-party plug-ins (V-Ray, Enscape, Ladybug: large, they cost context on
every turn, and plug-in guides already cover them), mesh repair suites, AI text-to-3D, three hundred flat tools. Code (`run`)
stays the escape hatch for the rest.

## 5. Engine code layout (a restructure, no behaviour change on its own)

Today `Core/` holds the tools and the whole `ops` menu (`OpsTool.cs` ~1,300 lines, `OpsModel.cs`, `OpsGraph.cs`). Proposed:

```
src/Nextra.Engine/
  Tools/        Entry, Args, the seven tools (View, Query, Run, GhEdit, Undo, Memory, Ops)  — the MCP surface
  Ops/          the menu functions by group (Transform, Edit, Layers, Materials, Views, Workflows, Grasshopper, Query)
  Geometry/     Registry (operator declarations), Evaluate (in-memory graph), Commit, Report (delta + validity),
                operator bodies by family (Construct, Decompose, Evaluate, Transform, Combine, Cut, Collections)
  GhTarget/     operator -> native component mapping, graph -> shorthand writer
  Rh/ Gh/       as today (selection, deltas, Grasshopper core, shorthand)
```

Checks for the move: the regression suite (`test/regress/regress.py`) unchanged and green before and after, and the same `ops list`
output byte for byte.

## 6. Phases and gates

| phase | what | gate (measured, kept only if met) |
|---|---|---|
| 0 | restructure only (§5) | regression suite green; `ops list` identical |
| A | registry + `operators` action; decompose / evaluate / collections | per-operator tests live in Rhino; G6-style cases for the new families: Quick right ≥ 90 %, median ≤ 1 s; 100 general requests not worse |
| B | combine / cut / construct | the same, plus a fresh held-out set written before tuning |
| C | Grasshopper target; write report | "do it in Grasshopper" cases produce native definitions without errors (query gh); LLM clients use fewer `run` calls on the benchmark tasks (tokens and time, v3 benchmark) |
| D | docs (skill, guide, website tool page) and release | user's review |

## 7. For the user to decide

Decided 2026-12-01 (the user): "these operations for the decision API only for now; the RhinoGh main tools we think together, not
yet." So the operators of §4 phases A and B, and RhinoAI's viewport functions, are built **for the assistant only** (`graph`, and
`ops list` with `for:'assistant'`); the MCP tool surface, the skill and phase C wait for that joint design.

- [ ] Agree to the position in §2 (typed operators and decisions, not code generation; coexist with RhinoAI).
- [ ] Phase order: A (decompose / evaluate) before B (combine / cut)? A unlocks most of the user's composition requests.
- [ ] Grasshopper target (phase C): native definitions from the same program. Worth it now, or after A and B?
- [ ] The restructure of §5 is internal only; do it first (phase 0) or along the way?
