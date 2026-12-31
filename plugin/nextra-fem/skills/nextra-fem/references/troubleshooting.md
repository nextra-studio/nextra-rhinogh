# Troubleshooting
keywords: kinematic mechanism unstable moves freely segs truss error warning problem fails singular mechanism no free degrees conversion failed not found units wrong result zero

| Symptom | Cause | Fix |
|---|---|---|
| "No free degrees of freedom" / everything zero | a Support with unset DOF inputs (unset = fixed) on every node | set all six Tx..Rz on every Support |
| "The structure is kinematic … node 12 at (3, 0, 4) moves freely along X" | the message names the node and the direction that nothing holds: a missing support, or too many releases there | support that direction, or release less. The results of that case are not valid |
| kinematic along the direction across a flat frame (Y for a frame in x–z), or the named node changes each time you support one | the frame is flat but the model is 3D: it falls over sideways, and `pinned` hinges also turn out of the plane | joints `dofs "Ty Rx Rz"`, pinned feet `"Tx Ty Tz Rx Rz"`, hinges `"000010"` (My only) |
| kinematic, and a `Release` in mode Custom is used | up to 1.0.13 all six directions of Custom started free: ticking only `Ry` left the end loose | set all six; free only rotations for a hinge (`Tx Ty Tz` = false) |
| kinematic only in Non-Linear Analysis | the compression load is above the buckling load, or a truss bar is cut by `Segs` (the message says so) | stiffer member / smaller load; `Segs` = 1 for truss, tension and compression members |
| "kinematic" with version 1.0.13 or older on a sound structure | a fault of those versions: long or finely divided beams in mm, edge hinges and very stiff springs were judged wrongly, and the displacements were too small | update Nextra.fem and solve again; do not use the old numbers |
| "only 75 % of the load is carried" in Non-Linear Analysis | above that part the structure collapses, buckles or snaps through; a slender I beam also turns over sideways (lateral buckling) | the results are those at that part, not of the whole load. Stronger or stiffer members, or hold the beam sideways; more `Segs` for beams that bend strongly |
| "these members stay elastic" | the section is given by numbers only, so there are no fibres that can yield | a section of the library or with a shape |
| "these shells stay elastic" | their bending stiffness is given by numbers, or they are orthotropic or one-way and carry tension or compression only; the message comes with the reason in the log | give the thickness and a material; one of the two properties only |
| "the stress is above the strength in tension or shear" | timber breaks there, it does not yield; the calculation goes on elastic | read the load at which the message goes away, or a thicker plate |
| a concrete shell carries next to nothing | no bars: it cracks and bending without compression has nothing left | Non-Linear Material: Reinforcement, e.g. `top H12@150, bottom H12@150`, Cover |
| a concrete beam or slab is several times too soft in Non-Linear Analysis | cracked concrete carries no tension there | Non-Linear Material: Crack Strength (fctm); for the final deflection Creep and Shrinkage too. In a spec: `yield.crack_strength`, `creep`, `shrinkage` |
| a single beam on two pins spins about its axis | not held about x, but harmless without a twisting load | no message unless a moment turns it; fix Rx at one support |
| Element 1D "Data conversion failed" on Sec / Mat | the name is not in the library | `search {words, kind:"section"}` / `kind:"material"`; use the name it returns |
| Auto Load Combinations warns about a category | a variable load case without a category | `Load Case (N=…, Cat="Wind")` |
| Load Case warning "Category … is not in the list" | typo | the warning lists the allowed names |
| loads missing in the result | Beam Load lines not on the elements, or loads not wired into Assemble `Load` | wire the elements into `L/P/E`; check Assemble `Info` |
| support does nothing (shell) | the point is not on a mesh node | divide the edge with the mesh spacing |
| values 1000× off | units: the model is in m, kN (status → units) | give lengths in m, loads in kN/m |
| not sure whether the numbers make sense | | `{call:"check"}`: messages with advice, equilibrium, size of the displacements |
| API `E_GH` | Grasshopper not open | `run` code `Rhino.RhinoApp.RunScript("_Grasshopper", False)` |
| API `E_SPEC` | the spec: `where` names the key | change only that key (see `allowed`) and build again |
| design shows "no checked elements" | wrong material for the code (EC3 needs steel, EC5 timber, EC2 concrete) | match the design to the material |
| EC2: bars do not fit, utilisation 1.01 or more | clear distance max(bar, aggregate + 5, 20) mm (8.2(2)); chosen bars: two layers in beams, one in columns | larger bars or a larger section (`Logs` gives the most per layer for own bars) |
| "Reinforcement … is not used" | no concrete element of that kind has this ID (slab text `@` only fits shells), or another Reinforcement names them all | check `Elem`; a number finds only elements without an ID |
| "more than one Reinforcement fits" | two without `Elem`, or two naming the same element: the first is used | give each its element IDs |
