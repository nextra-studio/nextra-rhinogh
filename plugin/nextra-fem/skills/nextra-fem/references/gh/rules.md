# Grasshopper rules (gh_edit shorthand)
keywords: grasshopper shorthand gh_edit rules chain wiring ports component names Element 1D Support Load Case Beam Load Assemble Linear Model View Design View text inputs

The chain:
```
Load Case ──► Beam Load / Shell Load / Basic Load ──► Auto Load Combinations
Element 1D / Element 2D, Support, loads, combos ──► Assemble Model ──► Linear ──► Model View
  ──► Beam View / Shell View ──► EC3 / EC5 / EC2 Design ──► Design View
```
1. Pin names to the plug-in: `Model View @Nextra.fem`, `Support @Nextra.fem`, `Line @Curve` (other plug-ins use the
   same names).
2. Sections and materials **as text** on Element 1D / 2D: `Sec="IPE 200"`, `Mat="S355"`, shell `Sec=0.2`
   (thickness). Names: `search kind=section / material`. Timber / concrete rectangles by size in mm: `Sec="140x400"`
   (larger value = height h, along local z). No Select Cross Section drop-downs needed.
3. **Support: set all six** `Tx Ty Tz Rx Ry Rz` (true = fixed). An unset one is FIXED. Fixed: all true. Pinned:
   `Tx=true, Ty=true, Tz=true, Rx=false, Ry=false, Rz=false` (+ `Rx=true` at one end of a single beam).
4. **One Load Case per case**: `Load Case (N="W", Cat="Wind")` wired into the loads' `Case`. Same name = added
   together. Cat: Dead, A..H, Snow_Low (up to 1000 m), Snow_High, Snow_Nordic, Wind (`search kind=category`). Dur (timber): Permanent … or Auto.
5. Load vectors are global and per length / area: `Unit Z (F=-3)` = 3 kN/m down. Wire the elements (or lines) into
   Beam Load `L/P/E`, a mesh into Shell Load `M`.
6. Views are chained (each takes the previous view's `Model`), never all from Linear. The design takes the last view's
   `Model`; Design View takes the design's `MModel`. Hide Beam View when Design View shows (one colour at a time).
7. Ports with `/` work as written: `Line/Pline=ln`, `L/P/E=e`.
8. Read numbers with `query {scope:"gh", filter:"g11", level:"data"}` (Linear `MaxD`, EC3 `MaxUtil` one per element,
   `Logs`). Panels: `p = Panel` then `g11.MaxD > p`.
9. Results come right after the solve (no extra run). Warnings on Assemble Model / Linear say what is wrong.

Workflows (tested): `gh/workflows/first-beam.md`, `portal-frame.md`, `slab.md`. One component: `describe {name}`.

## Menu settings with gh_edit (`$` keys, tested)
Prefer text inputs where they exist (Sec, Mat, Cat, Dur, LZ, w_c). For menus: `query {scope:"gh", filter:"g13", level:"detail"}`
lists every `$` key of a component; set one with `gN {$Key=value}`.
| Component | Setting | Key |
|---|---|---|
| Design View | Show: Critical / ULS / SLS / a case or combination | `{$DesignShow="SLS"}` |
| Design View | Result: Utilisation / w_inst / w_fin / w_net,fin / w1 / w2 / w3 | `{$DesignResult="w_fin"}` (not `$MenuDropDown[…]`) |
| Element 1D | buckling reference of ky / kz / kltb: 0 drawn piece, 1 whole polyline, 2 the value is the buckling length | `{$BucklingRefY=2}`, `$BucklingRefZ`, `$BucklingRefLtb` |
| Element 1D | deflection span: 0 auto (supports / columns), 1 drawn piece, 2 whole polyline | `{$DeflectionRef=1}` |
| Element 1D | orientation: 0 auto, 1 roll (Rot input), 2 local z towards a vector (LZ input) | `(Rot=90) {$Orientation=1}`, `(LZ={0,1,0}) {$Orientation=2}` |
| Element 1D | Rot (roll mode, `$Orientation=1`) / local z input LZ (vector mode, `$Orientation=2`; wins over the towards list) | `{$Orientation=1}` + `Rot=15`, or `{$Orientation=2}` + `LZ={0,1,0}` |
| Model / Beam / Shell / Design View | check boxes (Legend, 3D Section, …) | `{$Checkbox[n]/Active=true}` - n from the detail listing (Model View 3D Section = `$Checkbox[11]`) |
| Auto Load Combinations | limit state (EU): 0 EQU, 1 ULS 6.10, 2 6.10a, 3 6.10b, 4 GEO, 5 SLS char, 6 SLS frequent, 7 SLS quasi, 8 ULS + SLS | `{$MenuDropDown[1]/ActiveItemIndex=8}` |
| Auto Load Combinations | SLS type with ULS + SLS: 0 Characteristic, 1 Frequent, 2 Quasi-permanent, 3 Char. + quasi, 4 All | `{$MenuDropDown[2]/ActiveItemIndex=3}` |
| Load Case | category / duration | inputs `Cat="Wind"`, `Dur="Short"` (not the drop-downs) |