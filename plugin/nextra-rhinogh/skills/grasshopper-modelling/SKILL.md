---
name: grasshopper-modelling
description: Use when building, editing, tidying, baking or saving a Grasshopper definition, including its script components and groups, through the Nextra tools.
---
# Grasshopper modelling

Read `shorthand.md` of the main `nextra-rhinogh` skill before the first `gh_edit` of a session (or `query {scope:'docs', filter:'shorthand'}`). It holds the grammar.

## Workflow: new definition
1. Unsure of a component or its ports: `query {scope:'components', filter:'loft, divide curve'}`.
2. One `gh_edit {ops}` with `##` groups: inputs, logic, geometry, output. A slider for every number the user may tune.
3. Read the reply: `ids:` maps your local names to handles. Fix only the failed lines. Check `results:` counts and types.
4. `view {target:'gh'}`, and `view {target:'gh_preview'}` for the geometry.

## Workflow: change one part
`query {scope:'gh', filter:'group:Twist'}`, then small ops on the handles. Never rebuild what works.
Delete dead ends only when the user agrees.

## Other actions of gh_edit
- Script component code: `script:{handle:'g7', patch:[{find,replace}]}`.
- `layout:'tidy'` (`relays:true` adds group interface params).
- `bake:['g27'], layer:'Fins'` returns new Rhino handles.
- `open`, `new`, `save` (`.gh`, `.ghx`, or `.ghs` = the definition as readable text).
- Rhino geometry as input: `crv = Curve {ref=[r3,r4]}`.

## Example
```
## Inputs #DBABFF
n = Number Slider {v=10, r=2..50, int} "Count"
r = Number Slider {v=5, r=1..20} "Radius"
## Points #ABDBFF
c = Circle (P=XY, R=r)
dv = Divide Curve (C=c, N=n)
## Out #B2FAB4
ln = Line (A=dv.P, B={0,0,10})
```
Then modify with handles, for example `g4 (N=g1^e(x*2))`.
