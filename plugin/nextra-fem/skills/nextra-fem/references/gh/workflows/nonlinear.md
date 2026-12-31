# Beyond linear: yielding, cracked concrete, large deflection, collapse load (tested)
keywords: nonlinear non-linear yield plastic collapse load factor crack cracked concrete slab bars rebar large deflection cable membrane snap-through fibre section layer Non-Linear Material pushover limit load

`nonlinear` in the spec of `build` = component Non-Linear Analysis. Four switches, any mix, all act together:
`contact` (one-sided members, on), `p_delta` (on), `large_deflection` (off), `material` (off; on by itself when something has `yield`).

| What | Yields / cracks how |
|---|---|
| beams, columns | the section is cut into fibres: N, My and Mz together. Sections given by numbers only stay elastic |
| trusses, cables | the axial force only |
| shells of steel | von Mises in layers over the thickness |
| shells of concrete | cracks when pulled, is crushed at fck; bars of `yield.rebar` in x and y, top and bottom, yield |
| shells of timber (orthotropic) | yields in compression along and across the grain; above the strength in tension or shear a warning: it breaks there |
| one-way, tension-only, compression-only shells | along the span; the wrinkled sheet; the open joint |

**Not in it:** bars in beams and columns (concrete beams: design with EC2 and linear forces), creep, shrinkage, any tension of the concrete: a slab under a light load, which hardly cracks in reality, comes out several times too soft (deflection to report: EC2 Concrete Design),
safety factors: the strength is used as given. For a design value give the design strengths yourself (`"compression": 20e3, "bar_yield": 435e3`).

## Concrete slab with own bars
```json
{"name": "slab", "canvas": false,
 "shells": [{"id": "S1", "corners": [[0,0,0],[6,0,0],[6,5,0],[0,5,0]], "divisions": [12,10], "thickness": 0.18, "material": "C30/37",
             "yield": {"rebar": {"top": "H10@150", "bottom": "H12@150"}, "cover": 30}}],
 "supports": [{"shell_edges": "S1", "dofs": "Tz"}, {"points": [[0,0,0]], "dofs": "Tx Ty"}, {"points": [[6,0,0]], "dofs": "Ty"}],
 "cases": [{"name": "G", "category": "Dead"}, {"name": "Q", "category": "A"}],
 "loads": [{"case": "G", "type": "self_weight"}, {"case": "G", "type": "area", "on": "S1", "q": [0,0,-1.5]}, {"case": "Q", "type": "area", "on": "S1", "q": [0,0,-5]}],
 "combinations": "auto", "nonlinear": {"material": true, "p_delta": false}}
```
Answer: `load_carried` 1 in every combination, `cracked_part_of_thickness` S1. Displacement of 1.35 G + 1.5 Q: 0.036 m (upper limit, see above). With Q 30 instead of 5: 0.90, a total of 48 kN/m² (yield lines by hand: 46).
The walls hold the slab in Tz only, two corners hold it in plan. With Tx Ty Tz along every edge it carries much more, like a flat arch: only when the walls can take the push.
Try other bars: `edit {name:"slab", set:{"shells.S1.yield.rebar.bottom":"H16@150"}}`; the collapse load: raise `loads.2.q.2` until `load_carried` is below 1.

## Steel beam up to its collapse
```json
{"name": "collapse", "canvas": false,
 "members": [{"id": "B", "lines": [[[0,0,0],[6,0,0]]], "section": "IPE 300", "material": "S235", "segments": 12, "yield": true}],
 "supports": [{"points": [[0,0,0],[6,0,0]], "fix": "fixed"}],
 "cases": [{"name": "G", "category": "Dead"}], "combinations": "none",
 "loads": [{"case": "G", "type": "line", "on": "B", "q": [0,0,-80]}], "nonlinear": {"material": true, "p_delta": false}}
```
Answer: `load_carried` 0.786 = 63 kN/m (by hand 16 M_pl / L²). Results are those at that part of the load, not of the whole load.

## Cable with a load
```json
{"name": "cable", "canvas": false,
 "members": [{"id": "C", "type": "tension", "lines": [[[0,0,0],[2.5,0,-0.5]],[[2.5,0,-0.5],[5,0,-0.7]],[[5,0,-0.7],[7.5,0,-0.5]],[[7.5,0,-0.5],[10,0,0]]], "section": "D20", "material": "S355"}],
 "supports": [{"points": [[0,0,0],[10,0,0]], "fix": "pinned"}, {"points": [[2.5,0,-0.5],[5,0,-0.7],[7.5,0,-0.5]], "dofs": "Ty"}],
 "cases": [{"name": "G", "category": "Dead"}], "combinations": "none",
 "loads": [{"case": "G", "type": "node", "at": [[2.5,0,-0.5]], "F": [0,0,-10]}], "nonlinear": {"large_deflection": true}}
```
Answer: 0.277 m; a linear analysis of a cable gives nonsense.

## Mistakes
- Results of non-linear cases must not be added up: ask for the combination itself (each one is solved on its own).
- `load_carried` below 1 is an answer (the limit load), not a fault. Report it.
- A concrete shell without bars carries next to nothing in bending. Give `rebar`.
- Beams need 8 or more `segments`, slabs about 10 `divisions` per span: yielding starts in a small zone.
- By hand in Grasshopper: material → `Non-Linear Material` (Mat, Rebar="top H10@150, bottom H12@150", c=30) → Element 2D; Non-Linear Analysis: tick Material non-linear. Colours: Beam View / Shell View > Yielded, Cracked. Example `11_concrete_slab_cracking`, `10_steel_frame_yielding`.
