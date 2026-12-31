# API build: a whole structure in one call
keywords: spring hinge offset settlement temperature strain imperfection mass buckling modes frequency second order optimize build spec api members shells supports cases loads combinations design EC3 EC5 EC2 portal frame beam slab json one call JP Japan Japanese allowable stress 許容応力度 日本 鋼構造 木造 長期 短期 多雪区域

`run {lib:"nextra_fem", args:{call:"build", spec:{…}}}` places a grouped Grasshopper definition (Load Case, Element
1D/2D, Support, loads, Auto Load Combinations, Assemble Model, Linear, Model View → Beam/Shell View → design → Design
View), solves it and answers with the results. Then `{call:"check"}`. Values in the current units (default m, kN). Same `name` again =
the old group is replaced (so fix and rebuild freely).

## Spec
| Key | Value |
|---|---|
| `code` | `"EC"` (default) or `"JP"` = Japan, allowable stress: see "Japan" below |
| `name` | group title, and the key for `results {group}` |
| `members` | `[{id, lines:[[start,end],…] (three or more points = a polyline), section (library name, or a rectangle by size in mm: "140x400", "GL 140x400" - the larger value is the height), material, segments?=4, type?=beam, ky?, kz?, kltb?, auto?, rotation?}]` - one entry per kind of member (e.g. all columns `C`); type: beam, truss, tension, compression. Each line is one drawn piece: L_cr = k × its length (`references/start/members.md`); `auto: true` = L and k from supports / pins / kinks; `lcr_y` / `lcr_z` / `lcr_lt` = buckling lengths given directly (length unit); `rotation` = degrees about the member axis; `z_axis: [x,y,z]` = local z (section height) points along it; `release_start` / `release_end` = "pinned" (Ry, Rz free) / "fixed" / "000011" (Tx Ty Tz Rx Ry Rz, 1 = free) at the ends of each line; `deflection_span` = "auto" (between supports / columns, default) / "piece" (each line) / "polyline" |
| `shells` | `[{id, corners:[4 points], divisions?:[nu,nv], thickness, material}]` |
| `supports` | `[{points:[…] or shell_edges:"S1", fix:"fixed"\|"pinned"\|"roller_z"}]` or `dofs:"Tx Ty Tz Rx"` = the FIXED ones (global) |
| `cases` | `[{name, category, duration?}]` - category: Dead, A..H (imposed), **Snow_Low** (site up to 1000 m), **Snow_High** (above 1000 m), **Snow_Nordic** (FI, IS, NO, SE), Wind, Temperature. Do not write "Snow": Snow_Nordic is taken (other psi factors; the answer warns). Only the Dutch and UK annexes have one category `Snow` (search kind=category) |
| `loads` | see below; every load names its `case` |
| `combinations` | `auto` (default, EN 1990 from the categories) or `none` |
| `design` | `EC3` steel, `EC5` timber, `EC2` concrete, `none` |
| `rebar` | EC2: own bars to check, `[{on:"B1", top:"2H16", bottom:"4H20", side:"1H12", links:"H8@150"}]`; a part left out is chosen; `2x4H20` = two layers, `4H8@150` = 4 legs; slab `bottom:"H12@150/H10@200"` (x / y). Answer: `design.bars` |
| `design_view` | `{show: "ULS"|"SLS"|"Critical"|a case, result: "Utilisation"|"w_inst"|"w_fin"|"w_net,fin"|"w1"|"w2"|"w3"|"Reinforcement"}` - what Design View shows. EC3 has only `w_inst`; `w_fin`, `w_net,fin`, `w1`, `w2`, `w3` are EC5, `Reinforcement` is EC2 |
| `sls` | `true` (characteristic) or `"frequent"`, `"quasi"`, `"characteristic + quasi"` (EC5 with creep; EC2: cracks and steel stress), `"all"`: Auto Load Combinations makes ULS + SLS; the design sorts them (ULS checks on ULS combinations, deflection on SLS). Without it the answer says `sls: not checked` |

Supports: `fix` is a shortcut, `dofs` lists the fixed ones exactly (global): fixed = "Tx Ty Tz Rx Ry Rz",
pinned = "Tx Ty Tz", roller_z = "Tz". Use one of the two per support.

Not automatic: **self weight** (add `{case:"G", type:"self_weight"}`).

**Options of the check** (`design_options`; left out = the default):
| design | options |
|---|---|
| EC3 | `deflection_limit` (250 = L/250), `gamma_M0`, `gamma_M1` |
| EC5 | `service_class` (1; 2 = covered outdoors, 3 = wet), `default_load_duration`, `precamber`, `national_annex` |
| EC2 | `cover` (30 mm, all sides), `steel_fyk` (500), `creep_coefficient`, `max_crack` (0.3 mm), `calculated_deflection`, `cot_theta` |

An option that is not there is answered with the whole list. For this model only; for every model of the person: `library` (`api/library.md`).

**Unknown keys** give a warning with the nearest key, and the default counts: read `warnings`.

Which support (`dofs` = what is held):
| Structure | dofs |
|---|---|
| beam along x on two or more supports | first `"Tx Ty Tz Rx"`, others `"Ty Tz"` |
| cantilever | `fix:"fixed"` |
| column with a load on its top | bottom `"Tx Ty Tz Rz"`, top `"Tx Ty"` - never Tz at the top: the load would go straight into the support |
| flat frame or truss in x-z | feet `"Tx Ty Tz Rx Rz"`, every other joint `"Ty Rx Rz"` |

Held sideways by a deck or cladding ("held against lateral torsional buckling", "braced by the roof"): `"braced": true` on the member. No other key says it.

Loads (vectors global, down = negative Z):
- `{case, type:"self_weight"}` whole model; `on:"B1"` or `on:["B1","S1"]` = only these members / shells
- `{case, type:"line", on:"R", q:[0,0,-3]}` kN/m on every line of member R; `lines:[0]` = only its first line; `t0`, `t1` = part (0..1)
- `{case, type:"beam_point", on:"R", F:[0,0,-10], t:0.5}` kN at t along the line
- `{case, type:"node", at:[[3,0,4]], F:[0,0,-10], M?:[0,0,0]}` at line ends (nodes)
- `{case, type:"area", on:"S1", q:[0,0,-5]}` kN/m² on shell S1

"pinned" = Tx Ty Tz fixed, rotations free. A single straight beam on two pins can spin about its own axis: give one
end `dofs:"Tx Ty Tz Rx"` and the other `dofs:"Ty Tz"` (a roller along x).

A flat frame or truss stands in 3D and falls over sideways. Plane x-z: pinned feet `"Tx Ty Tz Rx Rz"`, every other joint
`{"points":[…], "dofs":"Ty Rx Rz"}`, hinges `"000010"`. This does not change L_cr: set `kz` to the real bracing.

`shell_edges:"S1"` holds **all edges** of that shell, for a wall also the sides and the top. For a wall base give the mesh nodes:
corners [0,0,0]..[6,0,3], divisions [12,6] → `"points": [[0,0,0],[0.5,0,0], … ,[6,0,0]]`. A slab on walls: usually the slab alone,
`shell_edges` "pinned"; walls as shells only when they matter themselves. Shells that meet need the same nodes on the common edge.

## More members, supports, loads and analyses
| Where | Key |
|---|---|
| member | `offset:[x,y,z]` (local) or `offset_global`: rigid distance of the axis from the drawn line, e.g. a beam under a slab |
| support | `k:[kx,ky,kz]`, `kr:[…]` springs (kN/m, kNm/rad); `x_axis`, `y_axis` = own axes (inclined roller): the fixed DOFs then count along them |
| `springs` | `[{id, lines, ct:[3], cr?:[3]}]` spring elements: stiffness along / about the local axes (x = the line) |
| `hinges` | `[{line:[[…],[…]], release:"000100"}]` hinge line between shells, on mesh edges, x along the line; or `stiffness:[6 values per length]` |
| load `line` | also `q_end` (grows linearly to it), `m` = moment per length |
| load `temperature` | `on`, `dT`, `grad_y`, `grad_z` (K, K/m); on a shell `dT` only |
| load `strain` | `on`, `eps`, `kappa_y`, `kappa_z` = initial strain (prestress, shrinkage), curvature |
| load `imperfection` | `on`, `sway:[x,y,z]` rad, `bow:[x,y,z]` 1/m about the local axes; only acts with `analysis:"second_order"` |
| load `settlement` | `at`, `u:[x,y,z]`, `r:[x,y,z]`: given movement of a supported point |
| load `mass` | `at`, `weight` (kN): extra mass for `modes`, no load |
| `analysis` | `"linear"` or `"second_order"` (P-Delta, members that only take tension / compression) |
| `nonlinear` | `{large_deflection, material, contact, p_delta, load_steps, max_iterations}`: more than `second_order`. Large deflection = balance in the deformed place (cables, slender frames, snap-through); material = members and shells with `yield` yield. Any mix acts in one calculation → `load_carried` per case (1 = all of it; less = collapse or buckling above it), `yielded_part_of_section`. Beams, trusses, cables and shells; several `segments` per member, `divisions` fine enough that a shell element turns less than about 15° against the next |
| member, shell `yield` | `true` = strength of the material, a stress, or `{tension, compression, hardening, max_strain}` (stress unit, no safety factor; tension 0 = cracks, the default of concrete). Concrete also has bars. Rectangular member: `rebar:{top:"2H16", bottom:"4H20(55)+2H16(110)", side:"1H12", links:"H8@150"}`, layers from the outside, (55) = mm from the edge to the bar centre, optional. Shell: `rebar:{top:"H12@150", bottom:"H16@150/H12@200"}` (x / y of the shell; one text = both faces; D13@200 too), `cover` (mm, 30), `bar_yield` (500 N/mm2, D bars 345) → `cracked_part_of_thickness`. Members do not use bars. Switches the material part on |
| `buckling` | `true` or a case name → `buckling_load_factors` (below 1 = buckles under that load) |
| `modes` | number → `frequencies_hz` |
| `optimize` | `true` or `{per:"member"\|"id"\|"all", max_util:0.95, sections:[…]}` → `optimized {sections, weight_before, weight_after}`: smallest sections of the same family that pass EC3 / EC5. Concrete (EC2) too: `concrete:{size:"both"\|"height"\|"width"\|"square"\|"keep", b:[mm], h:[mm], rho_l:1.0, rho_w:0.3, cover:30, bar:16, link:8, fyk:500}` = smallest b x h with at most rho_l % longitudinal steel and rho_w % links → `optimized.concrete {volume_m3, steel_kg, kg_per_m3, max_rho_l_percent, max_rho_w_percent}` |
| `canvas` | `false` = hidden, nothing on the person's canvas; `save:"C:/…/x.gh"` keeps the definition |

`type:"truss"`, `"tension"`, `"compression"`: leave `segments` out (1); a cut bar is a chain of hinges.
Tension-only and compression-only need `"analysis": "second_order"`: a linear analysis lets them carry both signs, **without a
message**. A tension-only membrane that wrinkles carries tension in one direction (thin web in shear: 2F/b at 45 degrees). Round bars are `"D8"` to `"D50"`, e.g. `"D20"` (diameter in mm).

## Japan: `"code": "JP"` (許容応力度計算)
Everything in the spec is then Japanese: library, cases, combinations, design. One spec never mixes the codes; the error
(E_SPEC) names the place and the fix. The rest (lines, supports, loads, analyses, results) is as above.

| Key | Value with code JP |
|---|---|
| `material` | full name in the Japanese library: `"SN400B"`, `"BCR295"`, `"すぎ E70"` (スギ is read too), `"集成材 対称異等級 E95-F270"`, `"Fc24"`; or `{name, E?, wet?, shear?}`: `E` in the stress unit (無等級 timber has none in the table), `wet:true` = 常時湿潤 (x 0.7), `shear` = species of glulam or class of LVL (left out: the lowest Fs, said in `design.assumed`) |
| `section` | size in mm: `H-400x200x8x13` (H x B x web x flange), `□-300x300x12` or `BOX-…`, `φ216.3x8.2`, `C-100x50x5x7.5`, `L-100x100x10`, timber `120x300` = width x depth. **The order counts** (the Eurocode path takes the larger value as height, this one does not). A full size outside the table is calculated, so a wrong digit gives no error |
| `cases` | `[{name, kind}]`, kind `G` 固定, `P` 積載, `S` 積雪, `W` 風, `K` 地震; no `duration`. `kind` may be left out when the name is the letter. Several G, P or S cases are added, several W or K cases are alternatives |
| `combinations` | `"auto"` = 令82条: 長期 G+P; 短期 G+P+S, G+P±W, G+P±K. Or options: `{heavy_snow:true` (多雪区域: also 長期 G+P+0.7S, and 0.35S with W and K)`, reverse_wind:false, reverse_seismic:false` (no -W, -K)`, seismic_directions:"45"` ("each"; "45" = also 0.707 of both K cases, 告示594; "1.25" = each x 1.25, allowed instead; "100+30", no rule of the law; "45" and "100+30" need two K cases)`, p_uplift:0` (one more set of wind combinations with this factor on P)`, p_deflection:0.44}` (deflection check only: live load of 令85条 (は) / your P, 告示1459; left out = G+P. Never invent it: ask for the room and both loads). `"none"` = cases only, without design |
| `design` | `"JP steel"`, `"JP timber"`, `"JP RC"` (concrete: rectangles, `section:"300x600"` = width x depth), `"none"` |
| `rebar` | JP RC: own bars to check, `[{on:"B1", top:"2-D22", bottom:"4-D22+2-D19", side:"2-D13", links:"D10@100"}]`. `4-D22+2-D19` or `2x4-D22` = two layers; `side` = each side face; links `D10@100` = 2 legs, `4-D13@100` = 4, `4x3-D13@100` = 4 legs for Vz and 3 for Vy. A part left out is chosen, without `on` = all members, without `rebar` = all bars chosen |
| `optimize` | `true` or `{per:"member"\|"id"\|"all", max_ratio:0.95, sections:[…]}` = lightest sections that pass; without `sections` the family of the present one (e.g. all H 細幅; timber: other depths). `max_ratio` counts for the stresses, the deflection limit stays. Concrete is chosen too: `concrete:{size:"both"\|"height"\|"width"\|"square"\|"keep", b:[mm], h:[mm], step:50, max_ratio:3, rho_l:1.0, rho_w:0.3}` = smallest b x h that passes JP RC and needs at most rho_l % main bars and rho_w % links (`max_ratio` in it = longer / shorter side; `concrete:"keep"` = concrete keeps its size). Cover, bar sizes and grades: `design_options`. Bars of `rebar` are not used for the choice. With `max_ratio` below 1 the design can show fewer bars and a ratio above it: it chooses its bars for 1.0 |
| `design_options` | options of the design component, also used by `optimize`: see below |
| `design_view` | show: Critical, Long, Short, Deflection or a combination |

`design_options` = the inputs in the Options menu of the design component; a key that is left out has the default:

| Design | Keys (default) |
|---|---|
| all | `deflection_limit` (250 = L/250, with the factor for creep) |
| `JP steel` | `fb_aij_2005` (false = Notice 1024, true = AIJ 2005) |
| `JP timber` | `depth_factor` (0 = lower of both rules, 1 = (150/h)^0.2, 2 = (300/h)^(1/9), 3 = none), `glulam_above_1` (false), `size_factor_lvl` (none), `system_factor` (1; 1.15 or 1.25 = 並列材), `net_area`, `net_modulus` (1 = no 断面欠損), `le_factor` (1.9) |
| `JP RC` | `main_bar` ("D22"), `link_bar` ("D10"), `main_grade` ("SD345"), `link_grade` ("SD295"), `cover` (40 mm, to the links), `aggregate_size` (20 mm), `long_shear_cracks` (false), `seismic_factor_n` (1.5), `column_middle_hoops` (false), `crack_width_limit` (mm, beams under 長期; none = not checked, often 0.3), `shrinkage_strain` (0.0003) |

Not for JP: `sls` (the deflection under G+P is always checked, 告示1459).
Answer `design`: `{code, max_util, max_long, max_short, max_deflection, ok, governing, governing_check, governing_combination,
elements_over_1, members_over_1, members_not_ok?, per_member, not_checked, assumed?}`; JP RC also `bars` (per member
"top …, bottom …, side …, links …", chosen or your own; pieces with different bars apart, separated by "|"),
`steel_ratio_percent` (all main bars / b D) and `steel_kg_per_m3` (without laps and hooks). `optimize` → `optimized {sections,
weight_before, weight_after, unit, not_checked?, note?, concrete? {volume_m3, steel_kg, kg_per_m3, max_rho_l_percent, max_rho_w_percent}}`
(rho = steel that the checks need; `steel_ratio_percent` = steel that is placed); the design checks the chosen sections. **Repeat `not_checked` to the person**, and that only the
allowable stress was checked, not 保有水平耐力. `ok` counts the rules without a stress too (slenderness, bar
distances): `members_not_ok` names the members, also those with a ratio below 1.

Tested: rafter hinged at both ends, G + P = 8 kN/m → long 1.121 (bending, fb = 66.75 N/mm²), short 0.934 (G+P+S):
```json
{"name": "JP portal", "code": "JP",
 "members": [{"id": "C", "lines": [[[0,0,0],[0,0,4]], [[6,0,0],[6,0,4]]], "section": "H-200x200x8x12", "material": "SN400B"},
             {"id": "R", "lines": [[[0,0,4],[6,0,4]]], "section": "H-300x150x6.5x9", "material": "SN400B", "release_start": "000010", "release_end": "000010"}],
 "supports": [{"points": [[0,0,0],[6,0,0]], "fix": "fixed"}],
 "cases": [{"name": "G", "kind": "G"}, {"name": "P", "kind": "P"}, {"name": "S", "kind": "S"}, {"name": "Kx", "kind": "K"}],
 "loads": [{"case": "G", "type": "line", "on": "R", "q": [0,0,-5]}, {"case": "P", "type": "line", "on": "R", "q": [0,0,-3]},
           {"case": "S", "type": "line", "on": "R", "q": [0,0,-2]}, {"case": "Kx", "type": "node", "at": [0,0,4], "F": [8,0,0]}],
 "combinations": {"heavy_snow": false}, "design": "JP steel"}
```

Tested: concrete beam 300 x 650, 6 m, G + P = 24 kN/m → bars "top 2-D22, bottom 3-D22, side -, links D10@200", long 0.839 (bending):
```json
{"name": "JP RC beam", "code": "JP",
 "members": [{"id": "B", "lines": [[[0,0,0],[6,0,0]]], "section": "300x650", "material": "Fc24"}],
 "supports": [{"points": [[0,0,0]], "dofs": "Tx Ty Tz Rx"}, {"points": [[6,0,0]], "dofs": "Ty Tz"}],
 "cases": [{"name": "G"}, {"name": "P"}],
 "loads": [{"case": "G", "type": "line", "on": "B", "q": [0,0,-14]}, {"case": "P", "type": "line", "on": "B", "q": [0,0,-10]}],
 "design": "JP RC", "design_options": {"main_bar": "D22", "cover": 40}}
```

## Tested examples (answers checked)
Simply supported IPE 200, 6 m, 6 kN/m → max displacement 0.0264 m (5qL⁴/384EI = 0.0248 m + shear):
```json
{"name": "Beam 6 m",
 "members": [{"id": "B", "lines": [[[0,0,0],[6,0,0]]], "section": "IPE 200", "material": "S355", "segments": 8}],
 "supports": [{"points": [[0,0,0]], "dofs": "Tx Ty Tz Rx"}, {"points": [[6,0,0]], "dofs": "Ty Tz"}],
 "cases": [{"name": "G", "category": "Dead"}],
 "loads": [{"case": "G", "type": "line", "on": "B", "q": [0,0,-6]}],
 "combinations": "none", "design": "none"}
```
Portal frame 6 × 4 m, HEA 200 columns, IPE 200 rafter, fixed bases, roof G 3 kN/m, wind 2 kN/m on the columns, EC3 →
max displacement 0.00955 m, max utilisation 0.468 (rafter R):
```json
{"name": "Portal",
 "members": [{"id": "C", "lines": [[[0,0,0],[0,0,4]], [[6,0,0],[6,0,4]]], "section": "HEA 200", "material": "S355", "segments": 4},
             {"id": "R", "lines": [[[0,0,4],[6,0,4]]], "section": "IPE 200", "material": "S355", "segments": 8}],
 "supports": [{"points": [[0,0,0],[6,0,0]], "fix": "fixed"}],
 "cases": [{"name": "G", "category": "Dead"}, {"name": "W", "category": "Wind"}],
 "loads": [{"case": "G", "type": "line", "on": "R", "q": [0,0,-3]},
           {"case": "W", "type": "line", "on": "C", "q": [2,0,0]}],
 "combinations": "auto", "design": "EC3"}
```
Slab 6 × 4 m, 200 mm C30/37, pinned edges, 5 kN/m² → max displacement 0.00044 m:
```json
{"name": "Slab",
 "shells": [{"id": "S1", "corners": [[0,0,0],[6,0,0],[6,4,0],[0,4,0]], "divisions": [12,8], "thickness": 0.2, "material": "C30/37"}],
 "supports": [{"shell_edges": "S1", "fix": "pinned"}],
 "cases": [{"name": "G", "category": "Dead"}],
 "loads": [{"case": "G", "type": "area", "on": "S1", "q": [0,0,-5]}],
 "combinations": "none", "design": "none"}
```

## The answer
`{group, units, model {nodes, elements, shells, cases}, max_displacement {value, unit, case},
design {max_util (critical), uls_max, sls_max or sls "not checked", governing, elements_over_1, members_over_1, per_member}, warnings, next}`.
`max_displacement` is the largest over **every** case and combination, also factored ULS ones - not the deflection to
report: that is `deflection_to_report` (the largest of the SLS combinations, or of the load cases alone). `uls_max` / `sls_max` are utilisations (sls = deflection / limit), not lengths; the deflections in mm are in
`results {what:"log"}` (EC5: w_inst, w_fin, w_net,fin lines). Report max_util, the governing member, members
over 1, max displacement (with its unit). Warnings: read them; a missing section/material or a mechanism shows there.
More: `references/api/results.md`.
