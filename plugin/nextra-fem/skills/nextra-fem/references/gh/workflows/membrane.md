# Tensile membrane on steel: form finding, loads, steel check (tested)
keywords: membrane tensile tent fabric form finding prestress soap film goal tension length ratio pressure snow wind arch cable steel explicit handoff workflow reactions

Ready to use: component **Examples** > `08_membrane_roof_steel_arches` (EC3) or Japan > `J08_membrane_roof_steel_arches`.
**Start from that example and change its sliders** instead of building it: it has more than 100 parts. Read this page to explain or change it.

## The chain (four parts, always in this order)
| Part | Components | Notes |
|---|---|---|
| 1 Find the shape | mesh → Element 2D → Goal Anchor + **Goal Tension** (T in kN/m) → Assemble Form Finding → Form Finding | shape does not depend on E. Every edge needs anchors or an edge cable |
| 2 Load the membrane | found mesh (`2D Geometry`, Mesh Join) → new Element 2D → Goal Anchor + **Goal Length Ratio** + Goal Gravity (+ Goal Pressure) → a second Form Finding | ratio = 1 − T (1 − ν) / (E t): cut smaller = prestress. One run for each: prestress, + snow, + wind |
| 3 Membrane check | Explicit Handoff → Linear → Model View → Shell View, `Stress/Strength Ratio` | needs the strength in Material: strength per metre / thickness |
| 4 Steel | **minus** `Reactions` at `Reaction Points` → Basic Load (input `Location`) on arches drawn through the same points → combinations → Assemble Model → Linear → EC3 / JP Steel Design | loads of snow alone = run with snow − run without snow |

## The check that makes it practical: does the steel hold still?
Part 2 calculates the membrane on edges that **do not move**. That is only right when the steel hardly moves. Compare:
- change of the width between the edges under snow or wind (Nodal Displacements at the points of both arches, case S or W);
- stretch of the prestress over the width = T (1 − ν) / (E t) × width (3 kN/m, E t 1000 kN/m, 12 m: 25 mm).

The first has to be clearly smaller (up to about 1/4), else the membrane goes slack and the forces are wrong. The example: two free arches CHS 457 moved
10 cm; with three struts and two diagonals between them CHS 273x10 is enough and the width changes by 3 mm. So: struts, ties or stays before thicker tubes.

## Look at the shape before you give numbers
Compare the start mesh with the found one: the middle has moved clearly (example: 1.3 m on 12 m), with two curves that run against each other (a saddle).
**People ask "why does it sag when it is in tension?"** It is not weight: form finding has no load. Along a curved edge the tension pulls inwards; only an
opposite curve across can balance it. Equal tension both ways = equal radii: check with the dip found (1.3 m): across 12² / (8 × 1.3) = 14 m,
along the middle of the membrane (span 20 m, rise 6 - 1.3 = 4.7 m) 13 m. Not the radius of the arch itself (10.5 m).
Between flat edges the film is flat. Do not write "hangs" or "sags": say "is pulled inwards".
A flat membrane has no stiffness: the forces under snow become very large. Draw the steel to true scale (Model View, `Deformation` = 1), not with Auto Scale.
By hand: force across ≈ load × radius; radius = width² / (8 × sag). Here 0.6 × 12² / (8 × 1.3) ≈ 8 kN/m; the program gives a little more, because of the prestress.

Sign of Goal Pressure: positive = along the normal of the mesh. After the run check the reactions: suction must give negative vertical
reactions; if not, reverse the mesh (`Flip Mesh`) or use a minus.

Displacement of the membrane: compare the found shapes of the runs (part 2). The displacement of the Linear Analysis after Explicit Handoff means nothing for a
bare membrane (no stiffness square to itself); only its stresses count. Show it with Model View `Deformation` = 0.

## Mesh
Mesh Surface on a Ruled Surface between the edges (Equalize = True) gives a regular mesh whose edge points lie on Divide Curve of the same count.
Delaunay Mesh gives thin triangles at narrow ends. Number of parts = fields × parts per field, so that struts meet mesh points.

## Values for a first design
E t 500-1500 kN/m, prestress 1-5 kN/m, allowed force about 1/4 to 1/5 of the breaking force (PVC / polyester type II: 80 kN/m).
Ask the person for the data sheet of the membrane, and **say** which values you assumed.

## Mistakes
- Goal Tension in part 2: the tension would stay the same under every load, so no stiffness. Part 2 needs Goal Length Ratio.
- Reactions used without the minus sign: the arches are pulled outwards instead of inwards.
- Buckling length of an arch between struts: cut it at the struts, one PolyLine per field, Element 1D on "whole polyline" (`$BucklingRefY/Z/Ltb=1`). Example 08:
  fields of 6.6 m, kz = 1.0, ky = 1.5 (the struts do not hold the arch in its own plane). Only with diagonals between the arches: without them both lean over together (14 m).
- Two arches wired into one PolyLine: one line through both. One PolyLine for each arch.
- Differences of the runs are added in the combinations: fine for a first design; say that the final design needs one run per combination.
