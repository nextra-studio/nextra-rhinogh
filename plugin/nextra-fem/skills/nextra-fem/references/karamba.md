# Karamba3D and Nextra.fem: what is called what
keywords: karamba karamba3d equivalent convert translate compare difference line to beam assemble analyze thii beam view utilization optimize cross section

For people who know Karamba3D, or to rebuild a Karamba definition. This page holds the main functions.

| Karamba3D | Nextra.fem |
|---|---|
| Line to Beam / Line to Truss | Element 1D (mode Beam, Truss, TensionOnly, CompressionOnly; section, material and buckling lengths are inputs there) |
| Mesh to Shell / Membrane | Element 2D |
| Cross Section Selector, Material Selection | the name as text on the element (`Sec="IPE 200"`, `Mat="S355"`), or Select Cross Section / Select Material |
| Spring cross section | Spring Element |
| Beam-Joints | Release → `R_A`, `R_B` of Element 1D |
| Line-Joint | **Edge Hinge** (a Release goes into its `J`), wired into the Elements of Assemble Model |
| Eccentricity on Beam | Modify 1D Element: Offset Local / Global |
| Support (with plane) | Support (`Ax` = own axes; springs `K`, `Kr`). An unset direction is FIXED here |
| Loads: Gravity, Point, Prescribed displacement, Point-Mass | Basic Load: Gravity, NodePoint, SupportMovement, PointMass |
| Loads: uniform, trapezoid, concentrated, temperature, strain, imperfection | Beam Load: Distributed (`F1` = end value), PointLoad, Temperature, InitialStrain, Imperfection |
| MeshLoad | Shell Load |
| Load-Case Combinator | Auto Load Combinations (EN 1990 from the categories) or Manual Load Combinator |
| Assemble | Assemble Model |
| Analyze / AnalyzeThII / Tension-Compression Eliminator | Linear / Non-Linear Analysis (P-Delta; one-sided members) |
| Buckling Modes, Natural Vibrations | Buckling Analysis, Eigen Solver |
| Optimize Cross Section | Optimize Cross Section (EC3, EC5, and EC2 with target steel ratios; per member, ID or model) |
| Utilization | EC3 Steel Design / EC5 Timber Design / EC2 Concrete Design → Design View |
| Model View, Beam View, Shell View | the same names, chained: Linear → Model View → Beam View → design → Design View |
| Beam Forces, Reaction Forces, Nodal / Beam Displacements, Deformation-Energy | the same names in 08.Result (Deformation Energy) |
| Shell Sections | Shell Section Cut |
| BESO for Beams / Shells | none; Optimize Cross Section only picks sections |

## Not the same
- Units: here m and kN everywhere (also section sizes given as numbers); Karamba uses cm for sections and kN/cm² for strength.
- Karamba's segments per beam only refine the output; `Segs` here cuts the analysis model (not for truss bars).
- Second-order results, energies, in-span displacements and frequencies agree; buckling factors here are up to 5 % lower
  for short columns (shear flexibility counts).
- Not in Nextra.fem: BESO, large-deformation analysis (form finding covers cables and membranes), export to other programs.
