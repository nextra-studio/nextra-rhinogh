# Ready examples: the fastest start
keywords: example examples template start learn sample place language japanese units first quick ready definition

Component **Examples** (tab 01.Model): choose Language, Region (Europe / Japan) and Example, press **Place**. No wires needed.
The sheet has numbered steps, a note above each component, a part about units and "Try this". It comes in the current units.
**When the person wants something like one of these, place the example and change its sliders and panels.** It is quicker and safer than building.

| Europe | Japan | Shows |
|---|---|---|
| 01_simply_supported_beam | - | one beam, qL²/8 by hand, units |
| 02_steel_portal_frame_ec3 | J1_steel_frame | steel frame, combinations, steel check |
| 03_timber_floor_beam_ec5 | J2_timber_floor | timber beam, deflection with creep |
| 04_concrete_slab_shell | - | concrete slab as shell, EC2 |
| 05_3d_steel_frame | - | whole building, storeys by slider |
| 06_concrete_frame_ec2 | J3_concrete_frame | concrete frame, bars |
| 07_optimise_sections | J4_optimise_sections | the program chooses the sections |
| - | J5_heavy_snow_frame | heavy snow area (多雪区域) |
| 08_membrane_roof_steel_arches | J6_membrane_roof_steel_arches | form finding + steel, see `gh/workflows/membrane.md` |
| 09_timber_gridshell_ec5 | - | parametric timber gridshell from formulas, EC5, buckling factor |
| 10_steel_frame_yielding | - | braced frame to collapse: Non-Linear Material, large deflection, tension rods, Load Carried |
| 11_concrete_slab_cracking | - | concrete slab with own bars that cracks and yields: Non-Linear Material with Reinforcement, Shell View Cracked, Load Carried |

Without a window: `fem_open` with the path of the .gh file, then `fem_check` and `fem_results`. The files are in the folder `Examples` next to the plug-in (Japan: `Examples/JP`).
Language: the drop-down of the component is the same switch as menu Nextra.fem > Language. Units: menu Nextra.fem > Units; numbers already on the canvas are **not** converted.
