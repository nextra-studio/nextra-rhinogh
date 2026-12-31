# Beyond linear: yielding, cracked concrete, large deflection, collapse load (tested)
keywords: creep shrinkage tension stiffening crack strength fctm long-term deflection RC beam nonlinear non-linear yield plastic collapse load factor crack cracked concrete slab bars rebar large deflection cable membrane snap-through fibre section layer Non-Linear Material pushover limit load

`nonlinear` in the spec of `build` = component Non-Linear Analysis. Four switches, any mix, all act together:
`contact` (one-sided members, on), `p_delta` (on), `large_deflection` (off), `material` (off; on by itself when something has `yield`).

| What | Yields / cracks how |
|---|---|
| beams, columns | the section is cut into fibres: N, My and Mz together. Sections given by numbers only stay elastic |
| trusses, cables | the axial force only |
| shells of steel | von Mises in layers over the thickness |
| beams and columns of concrete, rectangular | cracks when pulled, is crushed at fck; bars of `yield.rebar`, counted, layer by layer, each at its place; `cracked_part_of_section` |
| shells of concrete | cracks when pulled, is crushed at fck; bars of `yield.rebar` in x and y, top and bottom, yield |
| shells of timber (orthotropic) | yields in compression along and across the grain; above the strength in tension or shear a warning: it breaks there |
| one-way, tension-only, compression-only shells | along the span; the wrinkled sheet; the open joint |

**Strength or deflection** of concrete with bars: two materials, two models.
- Strength, collapse load: nothing more than `rebar`. The concrete carries no tension; a slab under a light load comes out several times too soft.
- Deflection: add `"crack_strength": true` (fctm of the concrete, or a stress), `"creep": 2`, `"shrinkage": 0.0004` to `yield`. They need `rebar` and count in **every** case and combination, also the ULS ones: look at the SLS case.

How good is it, against EN 1992-1-1, 7.4.3: beams and one-way slabs that are well cracked within about 10 %. Just above cracking it is smaller, in thin slabs far smaller (a 200 mm slab cracks at about 1.3 to 1.4 fctm here): for concrete that has been cracked by an earlier load give less than fctm, or nothing.
Two-way slabs: 1.35 to 1.65 times the calculated deflection of EC2 Concrete Design. That one takes the stiffness in twist down by cracks as much as the bending stiffness; here it falls to about 0.4 of the cracked bending stiffness. Report the larger one.
Every case starts from the slab without cracks: what an earlier, larger load has cracked is not known.

**Not in it:** failure in shear, slip of the bars, safety factors: the strength is used as given. For a design value give the design strengths yourself (`"compression": 20e3, "bar_yield": 435e3`).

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

With `"crack_strength": true` this slab does not crack under 1.35 G + 1.5 Q: 3.5 mm. With creep 2 it does: 29 mm, and with shrinkage 0.0004 too: 54 mm. So close to cracking the answer jumps: give the range, not one number.

## Concrete beam with bars layer by layer: collapse load, then deflection
```json
{"name": "rcbeam", "canvas": false,
 "members": [{"id": "B", "lines": [[[0,0,0],[6,0,0]]], "section": "300x500", "material": "C30/37", "segments": 12,
              "yield": {"rebar": {"top": "2H16", "bottom": "4H20(55)+2H16(110)", "links": "H8@150"}}}],
 "supports": [{"points": [[0,0,0]], "dofs": "Tx Ty Tz Rx"}, {"points": [[6,0,0]], "dofs": "Ty Tz Rx"}],
 "cases": [{"name": "G", "category": "Dead"}], "combinations": "none",
 "loads": [{"case": "G", "type": "line", "on": "B", "q": [0,0,-90]}], "nonlinear": {"material": true, "p_delta": false}}
```
Answer: `load_carried` 0.806 = 72.5 kN/m (by hand 72.6). Then the deflection in use: q -25 and `yield` with `"crack_strength": true, "creep": 2, "shrinkage": 0.0004` as well: 17.9 mm.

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
- Concrete without bars carries next to nothing in bending. Give `rebar`. Shell: `H12@150`. Member: `{top:"2H16", bottom:"4H20(55)+2H16(110)", side:"1H12", links:"H8@150"}`, layers from the outside, (55) = mm from the edge to the centre of the bars. On the canvas: component Bar Layers, which draws the section; box Bars in Model View shows them in 3D.
- No failure in shear and no slip of the bars: check shear with EC2 Concrete Design.
- Beams need 8 or more `segments`, slabs about 10 `divisions` per span: yielding starts in a small zone.
- By hand in Grasshopper: material → `Non-Linear Material` (Mat, Rebar="top H10@150, bottom H12@150", c=30) → Element 2D; Non-Linear Analysis: tick Material non-linear. Has it yielded, and is the stress at most f_y: Shell View > Equivalent Stress (compare this one with f_y, not a principal stress), Plastic Strain (more than 0 = yielded there), Princ. Strain 1 / 2 in 1/1000; Beam View > Stress, Strain. Colours: Beam View / Shell View > Yielded, Cracked. Examples `12_concrete_beam_collapse`, `11_concrete_slab_cracking`, `10_steel_frame_yielding`.
- By hand, for the deflection: Non-Linear Material > Crack Strength `fct`, Creep `phi`, Shrinkage `ecs`. A button at the bottom of Bar Layers, Non-Linear Material and the section components opens a picture (closed at first).
