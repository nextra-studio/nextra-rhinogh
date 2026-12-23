---
name: scripting
description: Use when writing, fixing, saving or reusing Python or C# code for Rhino or for Grasshopper script components.
---
# Scripting

Cheat sheets are in `api/` of the main `nextra-rhinogh` skill. Look up the installed API instead of guessing: `query {scope:'api', filter:'loft curves'}`, then `filter:'Brep.CreateFromLoft'`, or `'rs.AddLoftSrf'`.

## Prefer, in this order
1. `ops` or Grasshopper shorthand
2. a saved script: `query {scope:'library'}`, then `run {lib:'name', args}`
3. new code

## Rhino scripts (`run`)
- Python 3 by default, `lang:'cs'` for C#.
- Helpers: `doc`, `rg`, `h()`, `handle()`, `q()`, `obb()`, `ghdoc()`, `args`.
- Fix with `patch:[{find,replace}]`; each `find` must match exactly once.
- Python is stopped after 120 s: fewer objects per call, no unbounded loops.
- Reuse: `save_as:'name'` on success, with a one-line docstring and `args`.

## Grasshopper script components
- Create with shorthand, edit with `gh_edit {script:{handle, patch}}`.
- Long code: `script:{handle, mirror:true}` writes a file (path in the reply); edit it, then `script:{handle, from_mirror:true}`.
- C#: write the `RunScript(...)` signature in `code`; the ports follow it.

## Workflow
Run a small step, read stdout and the delta, patch the failing lines, verify (skill `model-verification`).

## Example
```
run {code:'for i in range(int(args.get("n",3))):\n    doc.Objects.AddPoint(rg.Point3d(i*1000,0,0))', args:{n:3}, save_as:'point_row'}
run {lib:'point_row', args:{n:10}}
```
