---
name: grasshopper-data-trees
description: Use when Grasshopper results have the wrong count or pairing, or a definition needs flatten, graft, simplify, or tree and list inputs on script components.
---
# Grasshopper data trees

Grammar: `shorthand.md` of the main `nextra-rhinogh` skill.

## See the tree before changing it
- `query {scope:'gh', filter:'g11'}`: `=>` lines summarise output data with tree paths, `!` lines are runtime messages.
- `query {scope:'gh', filter:'g11', level:'data'}`: values per tree path.
- After `gh_edit`, `results:` gives count, type and tree path of the sinks.

## Change the structure on a port
Flags follow the value, or stand alone:
- `^f` flatten, `^g` graft, `^s` simplify, `^r` reverse
- `^e(x*2)` input expression, `^x` clear all flags
- output port: `(>R=^g)`

Examples: `g12 (C=^f)`, `lft = Loft (C=rot.G^f)`, `ang = Range (D=0..1, N=n^e(x-1))`

## Script components
Declare access on each input, `name[:item|list|tree]=source`:
```
py = Python 3 Script (pts:list=g3, n=5) -> (a) {code="""
a = pts[:int(n)]
"""}
```
On a new script the declared inputs are the exact input set.

## Workflow
1. Read the branch paths of both inputs that should pair up.
2. Change one flag at a time.
3. Check `results:` counts against what you expect before going on. Wrong: `undo {checkpoint:'cN'}`.
