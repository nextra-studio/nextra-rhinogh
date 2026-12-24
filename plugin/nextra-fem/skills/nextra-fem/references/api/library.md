# Own sections, materials, partial factors, load factors: library, annex
keywords: library own custom user section material partial factor gamma gamma_M0 gamma_M1 psi national annex dutch uk settings change default office standard warning confirm welded

`library` (MCP `fem_library`) keeps values of the **person** in their own files, for every later model. The tables of the plug-in are never changed.

**Always in two steps, because it changes every later calculation:**
1. Call it with the change. Nothing is written: the answer is a preview (`old`, `new`, `warning`, `done: false`).
2. Show the preview and the warning to the person and **stop**. Only when they answer yes: the same call with `confirm: true`.
"Set gamma_M1 to 1.1 for me" is the request, not yet the yes to the preview.

```json
{"kind": "sections", "add": [{"name": "WI 500x200", "shape": "I", "h": 500, "b": 200, "tw": 10, "tf": 16}]}
{"kind": "materials", "add": [{"name": "Steel old", "like": "Steel S235", "strength": 220}]}
{"kind": "ec3", "set": {"Gamma_M1": 1.1}}
{"kind": "ec3", "remove": ["Gamma_M1"]}
```
- `library {}` = what the person has; `library {kind: "ec3"}` = the names of all values and what they are now.
- Sections in mm: shapes I, C, Box, L, Rect, Pipe (d, t), Rod (d). Not needed for plain sizes: `RHS 200x100x8`, `SHS 100x5`, `CHS 168.3x6.3` and `140x400` are understood in a spec.
- Materials: steel and concrete, `like` = the one it starts from; strengths and E in MPa, rho in kN/m³.
- Results that use such values say so in `own_values`: repeat it in your answer.

## Only for one model
Load factors and psi of a country: `"annex"` in the spec of `build` = `EU` (recommended values), `Dutch_Annex`, `UK_Annex`, `UserDefined` (the
values of `library {kind: "combinations"}`). It does not change what the person has set.
