# Ready examples: the fastest start
keywords: example examples template start learn sample place language japanese units first quick ready definition

Component **Examples** (tab 01.Model): choose Language, Region (Europe / Japan) and Example, press **Place**. No wires needed.
The sheet has numbered steps, a note above each component, a part about units and "Try this". It comes in the current units.
The Japanese examples are the same structures as the European ones, with Japanese materials, sections, combinations and allowable stress design.
**When the person wants something like one of these, place the example and change its sliders and panels.** It is quicker and safer than building.

| Europe | Japan | Shows |
|---|---|---|
| 01_simply_supported_beam | J01_simply_supported_beam | one beam, qL²/8 by hand, units |
| 02_steel_portal_frame_ec3 | J02_steel_portal_frame | steel frame, combinations, steel check |
| 03_timber_floor_beam_ec5 | J03_timber_floor_beam | timber beam, deflection with creep |
| 04_concrete_slab_shell | J04_concrete_slab_shell | concrete slab as shell; Europe: EC2, Japan: the bars by the AIJ formula from the moments, because JP RC Design has no slabs |
| 05_3d_steel_frame | J05_3d_steel_frame | whole building, storeys by slider |
| 06_concrete_frame_ec2 | J06_concrete_frame | concrete frame, bars |
| 07_optimise_sections | J07_optimise_sections | the program chooses the sections |
| 08_membrane_roof_steel_arches | J08_membrane_roof_steel_arches | form finding + steel, see `gh/workflows/membrane.md` |
| 09_timber_gridshell_ec5 | J09_timber_gridshell | parametric timber gridshell from formulas, EC5, buckling factor |
| 10_steel_frame_yielding | J10_steel_frame_yielding | braced frame to collapse: Non-Linear Material, large deflection, tension rods, Load Carried |
| 11_concrete_slab_cracking | J11_concrete_slab_cracking | concrete slab with own bars that cracks and yields: Non-Linear Material with Reinforcement, Shell View Cracked, Load Carried |
| 12_concrete_beam_collapse | J12_concrete_beam_collapse | concrete beam with bars layer by layer: Bar Layers with its picture, collapse load, deflection with cracks, creep and shrinkage |
| 13_steel_bracket_yielding | J13_steel_bracket_yielding | bolted steel bracket (seat of a beam): back plate, seat, ribs as shells, bolts as Tension Only and contact with the column as Compression Only bars; Non-Linear elastic next to yielding, Equivalent Stress stops at f_y, plastic strain, bolt tension with prying and the EN 1993-1-8 check |
| 14_membrane_canopy_steel_frame | J14_membrane_canopy_steel_frame | small membrane canopy in a steel frame: form finding, membrane under snow, stress / strength of the membrane, its pull as loads on the steel, EC3 check; the short version of 08 |
| 15_membrane_steel_large_deformation | J15_membrane_steel_large_deformation | a cloth with bumps finds its shape (slider: iterations to watch), then tension-only membrane with Shell Load Prestress and the steel frame in one model, Manual Load Combinator, Non-Linear with Large deflection, stress / strength of the membrane, EC3 check; example 14 is the other way: reactions of the membrane as loads on the steel |

Without a window: `fem_open` with the path of the .gh file, then `fem_check` and `fem_results`. The files are in the folder `Examples` next to the plug-in (Japan: `Examples/JP`).
Language: the drop-down of the component is the same switch as menu Nextra.fem > Language. Units: menu Nextra.fem > Units; numbers already on the canvas are **not** converted.
