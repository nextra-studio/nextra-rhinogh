---
name: rhino-modelling
description: Use when creating, moving, copying, layering or deleting geometry in Rhino through the Nextra tools (boxes, columns, slabs, surfaces, frames, materials, views).
---
# Rhino modelling

The grammar and full recipes are in the main `nextra-rhinogh` skill (SKILL.md and workflows.md). Read it first.

## Which tool
- `ops` for plain edits: checked values, one undo step. `ops {action:'list'}` shows the functions, `elements` the targets, then `run {fn, args, targets}` or `run {calls:[...]}` (a target `"$2"` means what call 2 made).
- `run {lib, args}` when a library script fits (`query {scope:'library'}`).
- `run {code}` (Python 3, or `lang:'cs'`) for everything else. Fix errors with `patch:[{find,replace}]`, not a resend.

## Workflow
1. `memory {action:'list'}`: the user's units, layers and naming rules. They override this skill.
2. `query` (summary): units, layers, extents. Find targets with text, not pictures: `query {filter:'layer:Slabs'}`.
3. Edit. Give new objects layers and names.
4. Read the delta: `+` added, `~` modified, `-` deleted, plus a checkpoint id.
5. Verify (skill `model-verification`). Wrong: `undo {checkpoint:'cN'}`.

## In code
Helpers: `doc`, `rg`, `h('r3')`, `handle(obj)`, `q('layer:X')`, `obb(obj)`, `args`. A Python run is stopped after 120 s: do less per run.
Unsure of an API: `query {scope:'api', filter:'loft curves'}`, then `filter:'Brep.CreateFromLoft'`.
Rhino commands: `Rhino.RhinoApp.RunScript` with the dash form and every option inline; an open prompt blocks the bridge.

## Examples
- Stack copies, each turned 5 degrees: `ops {action:'run', fn:'array_linear', args:{count:9, step:[0,0,600], turn:5}, targets:['r1']}`
- Reusable script: `run {code:'...', save_as:'frame_building'}`, later `run {lib:'frame_building', args:{storeys:1, z0:10500}}`
