# Components (inputs and outputs)
keywords: components inputs outputs ports nickname list all reference tab menu

Generated from the plug-in (`describe {name}` gives the same live, with the menu items). `?` = optional input. Units in brackets are the current units (default m, kN).

## 01.Model
- **Examples** (Examples): Example definitions of Nextra.fem: choose Europe or Japan, pick an example and click Place to put it on this canvas, or Open to open a copy as a new Grasshopper document. In: E?, Place?, Open? → Out: L, P
- **Global Settings** (Settings): Solver settings for Assemble Model: the solver engine (CPU sparse direct solver, or the experimental Nvidia Warp GPU solver, for Linear and P-Delta, faster from about 20,000 beams) and whether analyses run in the background. In: Engine?, Style?, Async? → Out: Settings

## 02.Element
- **Assemble Model** (Assemble): Builds the analysis model from elements, supports, loads and load combinations: merges coincident nodes, splits beams where supports or point loads sit on them, and reports anything that could not be applied. In: Tol?, Elem?, Supp?, Load?, Set?, Combo? → Out: Model, Info, Time
- **Deconstruct Element** (DeconElem): Deconstructs a Nextra 1D Element back into its constituent properties (Geometry, Material, Section, Releases, and Buckling Parameters) for inspection or modification. In: E → Out: G, M, S, Ra, Rb, ID, Rot, ky, kz, kltb, Units, OffL, OffG
- **Deconstruct Model** (DeconModel): Deconstructs a compiled Nextra Model back into its fundamental constituent parts: Nodes, Elements, Vectors, and scalar data. In: M → Out: N, E, S, F, D, Nx, Units, W, COG
- **Deconstruct Shell** (DeconShell): Deconstructs a Nextra 2D Shell Element back into its constituent properties (Mesh face, Material, Section, Orientation) for inspection or modification. In: S → Out: F, M, S, ID, 1W, Ang, Units
- **Element 1D** (Elem1D): Converts parametric Line or Polyline geometries into structural 1D Elements (Beams, Trusses). In: ky?, kz?, kltb?, Auto?, Segs?, Rot?, R_A?, R_B?, Type?, Line/Pline?, ID?, Mat?, Sec?, LZ? → Out: Elems
  - modes: Beam, Truss, TensionOnly, CompressionOnly (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Element 2D** (Elem2D): Converts a continuous Rhino Mesh surface into discrete structural 2D Elements (Shells, Membranes, Plates). In: Type?, Beh?, M, ID?, Mat?, Sec?, 1W?, Rot?, SR? → Out: Shells
- **Modify 1D Element** (Mod1D): Modifies properties of an existing 1D Element. In: ky?, kz?, kltb?, Auto?, Segs?, Rot?, OrientZ?, R_A?, R_B?, Elem, ID?, Mat?, Sec?, OffL?, OffG? → Out: Elem
- **Modify 2D Element** (Mod2D): Modifies properties of an existing 2D Shell Element. In: 1W?, Rot?, SR?, Elem?, ID?, Mat?, Sec? → Out: Elem
- **Spring Element** (Spring): Connects two points with a spring that has its own stiffness in each local direction (bearing, connector, bolt group, elastic coupling). In: L, ID?, Ct?, Cr?, Z? → Out: Elem

## 03.Material
- **Bar Layers** (Bars): Bars of a concrete beam or column, one list item for each layer: face, number of bars, size, and the distance from the edge to the centre of the bars. In: Face, n, Bar, a?, Links?, c, Sec?, Elem? → Out: Rebar, Table
- **Deconstruct Material** (DeconMat): Deconstructs a Nextra Material into its mechanical and physical properties (Moduli, Poisson's Ratio, Density, Strengths). In: M → Out: Name, Fam, Ortho, Col, E1, E2, G12, G31, G32, Nu12, Nu21, Rho, a1, a2, fy, ft0, fc0, ft90, fc90, fv, Hypo, Code, Kind, F, Ft, Fb, Fs, Wet, tmin, tmax, f12, fyt, fyc, Eh, epsu, Bars, c, fyk, fct, phi, ecs
- **Material** (Mat): Creates a custom Nextra Material from user-defined physical properties. In: Fam, N, C, E, G, G3, gamma, alphaT, ft, fc, Hypo → Out: Mat
  - modes: Isotropic, Orthotropic (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Material (JP)** (Mat JP): Japanese materials 材料: steel and bars with F, timber (製材, 集成材, LVL) with Fc, Ft, Fb, Fs, concrete Fc18 to Fc60. In: Search?, Wet?, Shear?, E? → Out: M, F, Info
- **Non-Linear Material** (NLMat): Lets a material yield in Non-Linear Analysis (tick Material non-linear there). In: Mat, fyt?, fyc?, Eh?, epsu?, Rebar?, c?, fyk?, fct?, phi?, ecs? → Out: Mat
- **Select Material** (SelMat): (EC) Selects a standard Material from the built-in Nextra library. In: Ctry?, Fam?, Name? → Out: M

## 04.Cross Section
- **Cross Section** (Sec): Creates a custom parametric Cross Section for Beam and Shell Elements. In: Prof?, N, A, Iyy, Izz, J → Out: Sec
- **Cross Section (JP)** (CS JP): Japanese sections 断面: H (JIS), □ BCP, angles, channels and common timber sizes. In: Search? → Out: S, Info
- **Deconstruct Section** (DeconSec): Deconstructs a Nextra Cross Section into its geometrical and mechanical properties (Area, Inertia, Section Moduli) for inspection or custom calculations. In: S → Out: Name, Type, A, Iyy, Izz, J, Iw, Wely, Welz, Wply, Wplz, H, W, tw, tf, t, z_top, z_bot, y_right, y_left
- **Select Cross Section** (SelSec): (EC) Selects a standard Cross Section from the built-in Nextra library. In: Ctry?, Shape?, Fam?, Name? → Out: S

## 05.Load
- **Auto Load Combinations** (GenCombo): Automatically generates structural Load Combinations based on Global Design Code presets (e.g., Eurocode). In: LS?, Loads? → Out: Combos, Excel, Info
- **Basic Load** (BasicLd): Self-weight, point loads, support movements and point masses, each in a load case. In: IDs?, Case?, Dur?, Type?, Cat?, Grav → Out: L
  - modes: Gravity, NodePoint, SupportMovement, PointMass (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Beam Load** (BeamLd): Creates 1D Element loads: distributed (uniform, partial or linearly varying), point, prestress, temperature, initial strain and imperfection. In: IDs?, Case?, Dur?, Type?, Cat?, L/P/E, F, t0, t1, Dir, F1?, M? → Out: L
  - modes: Distributed, PointLoad, Prestress, Temperature, InitialStrain, Imperfection (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Deconstruct Load** (DeconLoad): Deconstructs a Nextra Load object to read its Type, Geometry (Point, Line, or Surface), Force Vector, and Moment Vector. In: L → Out: T, G, F, M, Case, Dir
- **Load Case** (LoadCase): Sets up a load case: name, load category (for the load combinations) and load duration (for timber design). In: N?, Cat?, Dur? → Out: Case
- **Load Case (JP)** (LC JP): Japanese load case (施行令83条): name and kind, G 固定 dead, P 積載 live, S 積雪 snow, W 風 wind or K 地震 seismic. In: N?, Kind? → Out: Case
- **Load Combinations (JP)** (LCombo JP): Japanese allowable stress combinations (許容応力度, 施行令82条) from loads with Load Case (JP): 長期 G+P; 短期 G+P+S, G+P+W, G+P+K; in a 多雪区域 also 長期 G+P+0.7S and 0.35S with wind and earthquake. In: Loads?, HSnow, RevW, RevK, PUp?, KDir, PDefl? → Out: Combos, Excel, Info, Long, Short
- **Load Info** (LoadInfo): Provides detailed information on load categories, descriptions, and Psi combination factors based on the active Global Design Code (e.g. In: Cat? → Out: Cat, Desc, P0, P1, P2
- **Manual Load Combinator** (ManualCombo): Manually defines a single structural Load Combination for a specified Limit State. In: LS?, Name?, Loadcases, Factors → Out: Combo, Excel
  - modes: EQU, ULS, SLS_char, SLS_frequent, SLS_quasi, GEO (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Shell Load** (ShellLd): Area loads on shells or beams (mesh, 1-way and 2-way panel), shell prestress and temperature. In: IDs?, Case?, Dur?, Type?, Cat?, M, F, Ray, Dir → Out: L
  - modes: MeshLoad, Panel1W, Panel2W, Prestress, Temperature (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)

## 06.Support & Joint
- **Deconstruct Support** (DeconSup): Deconstructs a Nextra Support into its location and fixed Degrees of Freedom (Tx, Ty, Tz, Rx, Ry, Rz). In: Sup → Out: Pt, Tx, Ty, Tz, Rx, Ry, Rz, Ax
- **Edge Hinge** (EdgHng): Defines an edge hinge (Line-Joint) along a line or polyline for a shell element, releasing internal forces/moments along the element boundary. In: L/P, ID?, J → Out: Hng
- **Release** (Rel): Creates a 1D Element End Release or 2D Edge Hinge Condition. In: Tx?, Ty?, Tz?, Rx?, Ry?, Rz? → Out: Rel
  - modes: Pin, Fix, Custom, Semi-Rigid (graph: "mode"; gh_edit: right-click switch; build: the load/member type picks it)
- **Support** (Supp): Nodal support: fixes the checked degrees of freedom (Tx Ty Tz translations, Rx Ry Rz rotations, global axes) at a point, or makes them elastic with spring stiffnesses (Options). In: K?, Kr?, Tx?, Ty?, Tz?, Rx?, Ry?, Rz?, P, Ax? → Out: Supp

## 07.Analysis
- **Buckling Analysis** (Buckling): Linear (Euler) buckling analysis of beams and shells: critical load factors (multipliers on the selected load case) and the corresponding buckling modes. In: Iters?, Case?, Model → Out: Mode, Lambda, Log, Time, Lambdas
- **Eigen Solver** (Eigen): Modal analysis: natural frequencies and mode shapes with the mass of the self-weight and point masses (weight / g); loads count as mass only when their case is given in Mass Cases. In: Model, MassC?, StateC? → Out: ModeModels, Hz, Time, Log, Part
- **Linear** (Linear): Linear static analysis. In: Model → Out: SModel, Log, Time, MaxD
- **Non-Linear Analysis** (NonLinear): Iterative static analysis of all load cases: tension-only / compression-only members (trusses, cables, struts, membranes) are switched off when their force has the wrong sign, a tension-only membrane that wrinkles keeps the tension along its wrinkles (tension field), and optional second-order P-Delta effects are included through the geometric stiffness. In: Model → Out: SModel, Log, Time, Factor, Yield, Crack

## 08.Result
- **Beam Displacements** (BDisp): Displacements along every beam element at evenly spaced stations, including the deflection between the nodes. In: Case?, n?, Model → Out: U, u, Sag, Pts, Case
- **Beam Force Envelope** (BEnv): Largest and smallest section forces of every beam element over several load cases, with the case that governs. In: Cases?, Model → Out: Max, Min, MaxCase, MinCase, Comp
- **Beam Forces** (BForce): Section forces of every beam element at evenly spaced stations (start and end included), in model units. In: Case?, n?, Model → Out: Model, Nx, Vz, Vy, Mt, My, Mz, Case, Pts
- **Beam View** (BView): Shows beam results: rendered cross sections on the deformed axes, section-force diagrams (N, Vy, Vz, Mt, My, Mz) with values, and colouring by displacement or stress. In: Case?, DefScale?, FS?, MS?, Mode?, Diag?, HNode?, HElem?, Mesh?, Vals?, Model → Out: Model, Mesh, Axes, LCol, LTag
- **Deformation Energy** (Energy): Elastic energy stored in every beam and shell element for one load case: high values show where more stiffness helps most, low values where material can go. In: Case?, Model → Out: EN, EM, ES, Total, Case
- **Extract Matrices** (ExtMat): Shows the element stiffness matrix of one element exactly as the solver uses it (beams: local 12x12 after release condensation; shells: global 6 DOF/node). In: Model, Index → Out: K_e, T, P
- **Legend Settings** (Legend): Legend of the result views (Beam View, Shell View, Design View) in this document: switch all legends on or off and set their position on the viewport (pixels from the top-left corner) and size. In: On?, X?, Y?, S? → Out: -
- **Model View** (View): Previews a Nextra model in the Rhino viewport: elements, supports, loads, support reactions and the deformed shape of the selected load case. In: Case?, DefScale?, DispScale?, Elements?, Reactions?, Loads?, Supports?, Local Axes?, Joints?, Section Tags?, Material Tags?, Releases?, Hover Node?, Hover Element?, SModel → Out: Model, DefMesh, MaxDef
- **Nodal Displacements** (NDisp): Translation and rotation of all nodes, or of the nodes nearest to given points, for one load case in global axes. In: Case?, Pts?, Model → Out: Pts, U, Rot, Max, Node, Case
- **Reaction Forces** (React): Reaction force and moment of every support (fixed, spring and rotated supports) for one load case, in global axes, with their sum for the equilibrium check. In: Case?, Model → Out: Pts, R, M, Sum R, Sum M, Node, Case
- **Shell Forces** (SForce): Shell results per element (at the element centroid, in the element local axes): principal or local membrane forces and moments, transverse shear forces, or stresses at the top / middle / bottom layer. In: Case?, Typ?, Pos?, Model → Out: Model, n1, n2, m1, m2, vx, vy, Case, X
- **Shell Section Cut** (SCut): Shell forces along a line drawn on the shells, and their resultant over the cut: moment of a slab strip, force in a wall, load on a line support. In: Case?, n?, Model, Crv → Out: Pts, n, nt, m, mt, v, Res, Case
- **Shell View** (SView): Contour plots for shell elements: principal and equivalent (von Mises) stresses at a chosen layer, stress/strength utilisation, thickness and displacement, plus principal stress directions. In: Stripes?, Case?, DefScale?, Mode?, AxScale?, HNode?, HElem?, Model → Out: Model, Mesh, LCol, LTag, Vals

## 09.Design
- **Design View** (DView): Visualizes beams and shells coloured by their design utilisation. In: Model, Utils?, Case?, Tags? → Out: Mesh
- **EC2 Concrete Design** (EC2): Eurocode 2 (EN 1992-1-1) design of concrete beams, columns and shells: reinforcement, cracking and deflection. In: RigorousCrack?, RigorousBiaxial?, PrefTop?, PrefBot?, PrefShear?, g_c?, g_s?, a_cc?, CovT?, CovB?, CovS?, RebarDia?, MaxWk?, MaxLd?, SModel, ULS?, SLS_Char?, SLS_Quasi?, phi?, fyk?, cot?, dg?, Rebar?, CalcDefl?, L/x?, ecs?, ShrCr?, CrSteel? → Out: MModel, Info, Logs, Util, As_Top, As_Bot, Asw, Prov_Top, Prov_Bot, Prov_Shear, L/d, Wk, Pass, Report, Prov_Side, Defl
- **EC3 Steel Design** (EC3): Eurocode 3 (EN 1993-1-1) design of steel members: section class, resistance, buckling and deflection. In: RigorousAnnexB?, Gamma M0?, Gamma M1?, Gamma M2?, E [MPa]?, G [MPa]?, SModel, ULS?, SLS?, L/x? → Out: MModel, Info, Logs, MaxUtil, Class, Report
- **EC5 Timber Design** (EC5): Eurocode 5 (EN 1995-1-1) design of timber members with moisture, load duration and creep. In: Rigorous?, Gamma M?, k mod?, k def?, k h?, k sys?, k cr?, SModel, ULS?, SLS?, NA?, SC?, LDC?, LTBPos?, SLS_Quasi?, w_c? → Out: MModel, Info, Logs, MaxUtil, Report
- **JP RC Design** (JP RC): Japanese allowable stress check (許容応力度計算) of rectangular concrete beams and columns (鉄筋コンクリート造): bending, axial force with bending, shear with links, minimum steel, bar distances, deflection (告示1459). In: SModel, Combos?, L/x?, Main?, Link?, MGrade?, LGrade?, Cover?, Agg?, Cracks?, n?, MidHoop?, Rebar?, wmax?, Shrink? → Out: MModel, Info, Logs, Max, Long, Short, OK, NotChk, Report, Top, Bot, Side, Links, pg, kg/m3
- **JP Steel Design** (JP Steel): Japanese allowable stress check (許容応力度計算) of steel members (鋼構造): axial force, bending with lateral buckling, shear, combined stresses, slenderness, width-thickness ratios (幅厚比), deflection (告示1459). In: SModel, Combos?, L/x?, fb2005? → Out: MModel, Info, Logs, Max, Long, Short, OK, NotChk, Report
- **JP Timber Design** (JP Timber): Japanese allowable stress check (許容応力度計算) of timber members (木造) with a rectangular section: sawn timber (製材), glulam (集成材), LVL. In: SModel, Combos?, L/x?, Depth?, GL>1?, kLVL?, SysF?, kA?, kZ?, Le?, kN? → Out: MModel, Info, Logs, Max, Long, Short, OK, NotChk, Report
- **Optimize Cross Section** (OptSec): Chooses the lightest cross section that passes for every steel (EC3), timber (EC5) and rectangular concrete (EC2) beam, and solves the model again after each change. In: Model, CS?, MaxUtil, L/x, Iter, ULS?, SLS?, RcCS?, b?, h?, h/b?, RhoL?, RhoW?, Cover?, Bar?, Link?, fyk?, NA?, SC?, LDC?, k sys?, Gamma M0?, Gamma M1?, AnnexB?, LTBPos? → Out: Model, CS, Util, W, Log, Rebar, RhoL, RhoW, Vc, Ws
- **Optimize Cross Section (JP)** (OptSec JP): 断面最適化: chooses the lightest section that passes the Japanese allowable stress check (許容応力度計算) for every steel (鋼構造), timber (木造) and rectangular concrete (鉄筋コンクリート造) beam and column, in all 長期 and 短期 combinations and for the deflection (告示1459), and solves the model again after each change. In: Model, CS?, MaxRatio, Iter, Combos?, L/x?, fb2005?, Depth?, kLVL?, kA?, kZ?, Le?, GL>1?, SysF?, kN?, RcCS?, b?, h?, Step?, h/b?, RhoL?, RhoW?, Main?, Link?, MGrade?, LGrade?, Cover?, Agg?, Cracks?, n?, MidHoop?, wmax?, Shrink? → Out: Model, CS, Max, W, Log, NotChk, Rebar, RhoL, RhoW, Vc, Ws
- **Reinforcement** (Rebar): Your own bars for concrete beams, columns or slabs. In: Top?, Bot?, Side?, Links?, Elem? → Out: Rebar
- **Reinforcement (JP)** (Rebar JP): Your own bars (配筋) for concrete beams and columns, JIS sizes D10 to D41. In: Top?, Bot?, Side?, Links?, Elem? → Out: Rebar
- **Report** (Report): HTML design report of the EC2, EC3 and EC5 checks, opened in the browser. In: Data?, Show, Model? → Out: Report
- **Report (JP)** (Report JP): Report of the Japanese allowable stress checks (許容応力度計算) as a web page, in the order of a calculation document (構造計算書): summary, combinations, every member with its checks, assumptions, what was not checked (検定対象外). In: Data?, Show, Model?, Project? → Out: Report, Path

## 10.Form Finding
- **Assemble Form Finding** (AssembleFF): Assembles structural elements, Form Finding goals, and loads into a unified Nextra Model ready for the Dynamic Relaxation solver. In: Elems?, Goals?, Set? → Out: Model
- **Decon Form Found Model** (DeconFFM): Deconstructs a Form-Found Nextra Model to extract its equilibrium geometry, locked-in prestress loads, and support reactions for subsequent structural analysis. In: FFModel → Out: Lines, Meshes, Prestress, React, ReactPts
- **Deconstruct Goal** (DeconGoal): Deconstructs a Form Finding Goal to read its Target Type, Values, and Assigned Elements. In: Goal → Out: Type, V1, V2, Elems, Shells, Pt, V
- **Explicit Handoff** (Handoff): Converts a form-found model (output of Form Finding) into an assembled structural model on the form-found geometry. In: Model → Out: PModel, Log, Time
- **Form Finding** (FormFind): Performs goal-based topological form-finding using a Kinetic Dynamic Relaxation solver to find the equilibrium shape. In: Iters?, Conv?, dt?, Model → Out: FModel, Log, Time
- **Goal Anchor** (GoalAnchor): Creates an Anchor goal for form finding that fixes points in space with a specified stiffness. In: Pts?, K? → Out: Goal
- **Goal Gravity** (GoalGrav): Creates a Gravity load goal for form finding acting globally on the structure. In: F → Out: Goal
- **Goal Length** (GoalLen): Creates a Target Length goal for 1D elements during form finding. In: Elems?, Len? → Out: Goal
- **Goal Length Ratio** (GoalRatio): Creates a Length Ratio goal (rest length / drawn length) for elements during form finding. In: Elems?, R? → Out: Goal
- **Goal Point Load** (GoalLoad): Creates a Point Load goal acting as an external force during form finding. In: Pt?, F? → Out: Goal
- **Goal Point Target** (GoalTarget): Creates a Point Target goal that pulls nodes towards a specific target coordinate with a defined stiffness. In: Pt?, Tgt?, K? → Out: Goal
- **Goal Pressure** (GoalPres): Creates a Surface Pressure goal acting normally on 2D mesh/shell elements during form finding. In: S?, P? → Out: Goal
- **Goal Tension** (GoalTens): Keeps a constant tension in bars, or surface tension in membranes, during form finding. In: Elems?, T? → Out: Goal

## 11.Utility
- **AI Setup** (AI): Connects AI apps (ChatGPT, Claude, Antigravity, Mistral Vibe) to Nextra.fem: click Set up AI apps. In: - → Out: S
- **Benchmark Suite** (Benchmark): Runs linear, non-linear, buckling and modal analyses on the model and reports time and key results as CSV. In: Model, Run → Out: Rpt
- **Interactive Modifier** (Modifier): Allows interactive viewport editing of element properties such as releases, sections, materials, and buckling parameters. In: M, E, SR → Out: MM
- **Interactive Select** (Select): Click beams and shells of the model in the Rhino viewport (Enable = true) to see their results and change the end releases of beams. In: Model, On → Out: ModModel, Sel, Info
- **System Info** (Info): Displays hardware capabilities and System Information for the Nextra FEM Engine, including GPU detection. In: - → Out: V, S, GPU
- **Unit Converter** (Units): Converts a value between unit systems. In: Sys?, Qty?, V → Out: R
