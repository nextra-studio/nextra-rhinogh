# Design checks: EC3, EC5, EC2 - which combinations, ULS and SLS
keywords: design EC3 EC5 EC2 steel timber concrete ULS SLS deflection serviceability w_inst w_fin k_def utilisation MaxUtil combinations quasi characteristic reinforcement rebar bars links cover aggregate Japan JP optimise

Wire the design after the last view: `ec5 = EC5 Timber Design @Nextra.fem (SModel=bv.Model)`, then
`Design View (Model=ec5.MModel)`. A design only checks its own material (EC3 steel, EC5 timber, EC2 concrete).

European I sections of the library (IPE, HEA, HEB, HEM) are three plates without the rounded corners: area about 4 % below the
catalogue (IPE 200: 27.2 cm2, catalogue 28.5), on the safe side. The class check does use the catalogue radius.

## Which load cases are checked
Every combination keeps the limit state it was made with. **Auto Load Combinations** > Limit State: a ULS set, an
SLS set, or **"ULS + SLS"** (the first ULS set and the SLS drop-down: Characteristic (default), Frequent,
Quasi-permanent, Characteristic + quasi-permanent, All three). SLS names start with "SLS char: ", "SLS freq: ",
"SLS qp: ". With the design's ULS / SLS inputs empty the design sorts them: ULS checks on the ULS combinations,
deflection on the SLS ones (EC5: characteristic for w_inst, quasi-permanent for the creep part of w_fin). The plain
load cases are checked too, only so Design View can show one; they do not count in ULS / SLS / Critical.

Wired inputs win (the table below is the behaviour when nothing is wired and the model has no limit states, e.g. load
cases only):
| Input | Empty (nothing wired) | Wired |
|---|---|---|
| `ULS` | **every** case and combination of the model (also the unfactored ones; the factored ones govern) | only those combinations |
| `SLS` (EC5, EC3; EC2 `SLS_Char`) | **no deflection check** | deflection check with these (characteristic) combinations |
| `SLS_Quasi` (EC5) | w_qp = w_inst | quasi-permanent combinations for the creep part of w_fin |

So a design with only `SModel` wired is a **ULS** check (strength, buckling, LTB). For deflection, make SLS
combinations (Auto Load Combinations with the SLS limit state, or Manual Load Combinator `SLS_char`) and wire them
into `SLS`.

## EC5 (timber)
- ULS: bending, shear, compression / tension, buckling (k_c with ky / kz lengths), lateral-torsional buckling
  (kltb), combined N + M; k_mod from the load duration of the case (Load Case `Dur`, or the component default),
  service class 1-3 on the component.
- SLS: w_inst = max over the characteristic combinations; w_qp from the quasi-permanent one;
  w_fin = w_inst + k_def w_qp = w_G(1 + k_def) + w_Q1(1 + psi2,1 k_def) + sum w_Qi(psi0,i + psi2,i k_def) (EN 1995 2.2.3(5));
  w_net,fin = w_fin - w_c (EN 1995 7.2; w_c = precamber, EC5 setting "Precamber" [mm], default 0).
  Limits L / ratio from the library (EN: w_inst L/300, w_net,fin L/250, w_fin L/150), span or cantilever per design member.
  Characteristic only: w_qp = w_inst (psi2 taken as 1, on the safe side). Quasi-permanent only: nothing is checked
  (all three need w_inst).
  For the exact formula make "Characteristic + quasi-permanent" (API `"sls": "characteristic + quasi"`).
- **NA = NL**: the deflection limits are those of NEN-EN 1990/NB A1.4.3 instead: w2 + w3 <= 3/1000 l_rep (frequent
  combinations, else characteristic; w2 = k_def w_qp, w3 = without the permanent load) and w_max <= l_rep/250 (quasi-permanent);
  l_rep = 2L for a cantilever. Give the permanent load cases the duration Permanent, or w1 counts as 0 (safe side).
- Only rectangular and circular timber sections are checked (others: a warning).
- Not checked: bearing, connections, vibration.

## EC3 (steel)
ULS cross-section (class 1-4), flexural buckling (ky, kz), LTB (kltb, C1 from the moment diagram), N + M
interaction (Annex A / B). SLS (when wired): w_max vs L / limit (2L / limit for a cantilever, limit on the component).
`Logs` lists every check per element with L_cr. Angles buckle about the minor principal axis over the longer L_cr; slender webs
get shear buckling (EN 1993-1-5, no stiffeners); class 4 tubes are skipped with a warning. Not checked: connections, patch loads.

## EC2 (concrete)
- Beams: As top / bottom / side, links, torsion, biaxial (5.39). Slabs: Wood-Armer per direction, shear without links: above
  V_Rd,c the slab **fails** ("Shear reinforcement required"); at a column or point load check punching by hand.
- Columns and other compression members: imperfection l_0/400, minimum eccentricity and, when slender, the second-order moment
  (nominal curvature). l_0 comes from ky / kz or the buckling lengths of Element 1D: set them. A Non-linear (P-Delta) analysis
  replaces the second-order moment.
- SLS needs SLS combinations: cracks (quasi-permanent), steel stress (characteristic). Span / depth is checked always, for beams.
- API: `"sls": "characteristic + quasi"`. `"quasi"` alone has no characteristic combinations for the steel stress; `true` checks cracks
  on the characteristic ones.
- Cracks: `RigorousCrack=False` (default of new components) = bar size or bar distance by Tables 7.2N / 7.3N with the minimum steel of
  7.3.2; `True` = calculated w_k (7.3.4). Limit `MaxWk`. `CrSteel=True` adds bars until it passes.
- Deflection: span / depth (default) or `CalcDefl=True`: long-term deflection with cracks, creep (`phi`) and shrinkage
  (`ecs`, per mille) against `L/x` = 250 (7.4.3), output `Defl` [mm]. Needs SLS combinations (quasi-permanent).
- **Slabs:** False = span / depth (7.4.2) per part between the supports, K in the log (0.4 cantilever, 1.0 simple or unsure, 1.3 / 1.5 held at
  one / both supports, 1.2 flat slab with the longer side). It fails often for thin slabs: a thicker slab or more bars than required help. True solves the model again with
  cracked stiffness until it settles (takes several analyses); relative to the supports, span = short side, diagonal of a flat slab, or
  between beams. Log "Not checked: deflection" = no span or a wall: do not report it as passed. Displacements: case `EC2_SLS_Cracked`.
- The elastic displacement of a concrete slab is not its deflection: cracked and with creep it is often 3 to 8 times larger.
- Not checked: punching.

### Bars (EC2)
Without your own bars the design chooses them: diameters from `PrefTop`, `PrefBot`, `RebarDia` (side bars) and
`PrefShear` (links). Output: `Prov_Top`, `Prov_Bot`, `Prov_Shear` and (last) `Prov_Side`, per side face.
To check your own bars:
```
rb = Reinforcement @Nextra.fem (Top="2H16", Bot="4H20", Links="H8@150")
ec2 = EC2 Concrete Design @Nextra.fem (SModel=bv.Model, Rebar=rb.Rebar)
```
| Input of Reinforcement | Written as |
|---|---|
| `Top`, `Bot` (beam, column) | `4H20`; `2x4H20` (two layers); `4H20+2H16` (second layer 2H16; outer layer first) |
| `Side` (beam, column) | `2H12`: per side face, one layer |
| `Links` (beam, column) | `H8@150` (2 legs), `4H8@150` (4 legs) |
| `Top`, `Bot` (slab) | `H12@150` (x and y), `H12@150/H10@200` (x / y; x = outer layer, local x) |
| `Elem` | element IDs, element numbers or elements with an ID; empty = all concrete beams and columns (or all slabs) |

- See the bars: Design View > `Result` = **Reinforcement** (bars and links in 3D, a label per member: bottom / top, side, links;
  colour = required / provided steel, dark red = above 1 or the bars do not fit). Report draws the section of each member.
  Required / provided is per face; for own bars the utilisation (all bars at their place) decides.
- An empty part is chosen by the design. Text with `@` in `Top` / `Bot` means slab bars (no `Side` or `Links` then).
- Several Reinforcement components go into `Rebar` together. One that names an element wins over one for all. A number
  finds only an element **without** an ID (the number in `Logs`).
- `Aggregate Size` (`dg`, default 20 mm): clear distance between bars = max(bar, aggregate + 5 mm, 20 mm) (8.2(2)).
- Chosen bars: beams at most **two layers** (d follows the centre of gravity), columns **one layer** per face. Own bars
  may have more layers.
- Links (beams): spacing <= 0.75 d and 600 mm (9.2.2(6)), legs across <= 0.75 d and 600 mm (9.2.2(8)); with torsion
  also u / 8 and the smaller side (9.2.3(3)).
- Links (columns): spacing <= min(20 x smallest bar, smaller side, 400 mm), 0.6 x that at the ends (only shown, as
  "@... at the ends"; for own links a note in `Logs`); diameter >= max(6 mm, largest bar / 4) (9.5.3). Ties for bars more than 150 mm from a held bar
  are only a note.
- Torsion: below (6.31) minimum steel only; above it the longitudinal torsion steel is included in the required areas.
- Own bars on beams and columns: utilisation = the largest of bending with N at the real bar positions (x/d <= 0.45 in
  beams, 0.35 above C50), links, struts and minimum steel. They are also used for crack width, steel stress and L/d.
- Own bars on slabs: required / provided steel, besides bending and shear; spacing <= min(3t, 400 mm), secondary bars min(3.5t, 450 mm); a note above the closer limits for places
  with the largest moments (9.3.1.1(3)); chosen bars <= min(2t, 250 mm);
  clear distance as above. D bars (Japanese sizes) are refused here.
- Not checked: anchorage, laps, curtailment, shift of the tension force (8.4, 8.7, 9.2.1.3).
- **Fails**: any utilisation above 1 (ULS or SLS), or biaxial (5.39) not satisfied (try `RigorousBiaxial`). Detailing
  faults give at least 1.01 and `WARNING:` in `Logs`: bars do not fit or layers overlap (8.2(2)), fewer
  than 2 bars in the outer layer, links too far apart, too few legs or too thin, steel above 4 % of the section
  (9.2.1.1(3), 9.5.2(3)), slab bars too close or too far apart. The component gives a warning with the first one.

## Japan (JP Steel, JP Timber, JP RC Design)
Allowable stress (許容応力度), 長期 and 短期, on the combinations of Load Combinations (JP); no ULS / SLS sets. Only parts with (JP) in their name (in the normal tabs; hidden when Nextra.fem > Japan components is off).
`rc = JP RC Design @Nextra.fem (SModel=bv.Model)`: rectangular beams and columns, bars `4-D19`, links `D10@100`; own bars with
Reinforcement (JP). Crack width of beams only with `Crack Width Limit [mm]` (often 0.3). Not checked: bond, anchorage, 保有水平耐力.
Load Combinations (JP), `KDir`: 1 = earthquake also at 45°, 2 = x 1.25 (告示594, 4 storeys or more or above 20 m with a corner column that carries 20 %): ask the user, the model does not tell.

**Optimize Cross Section (JP)** (model of Assemble Model, before the analysis) chooses steel, timber and concrete in one run:
- Concrete: the smallest b x h that passes JP RC and needs at most `RhoL` = 1.0 % main bars and `RhoW` = 0.3 % links. Sizes: `Step` 50 mm,
  or own `b`, `h`, `RcCS`; the menu keeps the section, b, h, or makes squares.
- Its outputs `RhoL`, `RhoW` are the steel that the checks **need**; `Rebar` and `Ws` [kg] are the bars that are placed (more: whole bars, hoop spacing).
- Bars of Reinforcement (JP) are not used for the choice. Non-rectangular concrete keeps its section and is named as not checked.
- `MaxRatio` below 1: JP RC Design after it chooses its bars for 1.0 and can show fewer bars and a higher ratio.
- A definition of version 1.2.0 keeps its concrete sections until the menu is changed.

## Show: Critical, ULS, SLS or one case (Design View)
Design View's Display menu has **Show**: **Critical** (default: the highest of ULS and SLS per element = `MaxUtil`),
**ULS** (strength and stability), **SLS** (deflection; only when SLS combinations were checked), or **one load case /
combination** (e.g. "1.35 x G + 1.5 x W"). The legend title and the component message name the choice. API:
`results {what:"design", case:"ULS"}` (or "SLS", "Critical", a combination name) → max utilisation per member.
With no combinations at all the design checks the load cases as they are (no partial factors) and says so in a remark.

## Deflection (SLS): what is measured
- **Vertical only**: the global Z part of the deflection. Columns (members steeper than 45°) are not checked; sideways
  movement (wind on a column) is not a deflection here.
- **Relative**: from the straight line between the span's displaced ends (support settlement does not count); a
  cantilever from its supported end (that end's rotation included).
- **Per span**, not per drawn line or polyline piece: a span runs between supports, columns, kinks, section changes or
  free ends. Beams framing in from the side do **not** cut it (a primary beam carrying secondary beams is one span);
  a secondary beam spans between the beams it sits on. The limit uses the span length (cantilever: 2L for EC3).
  Element 1D Options **deflection span**: auto (this rule, default) / piece (each drawn line or polyline piece) /
  polyline (the whole polyline, split where it turns > 45°); gh_edit `{$DeflectionRef=1}` (0 auto, 1 piece, 2 polyline).
- Station by station along the span: EC5 w_fin(x) = w_inst(x) + k_def w_qp(x), w_net,fin(x) = w_fin(x) - w_c.
- EC5 parts (EN 1990 A1.4.3 as EC5 reads them): w1 = permanent + quasi-permanent variable (the quasi-permanent
  combination), w2 = k_def w1 (creep), w3 = w_inst - w1 (rest of the variable load); w_fin = w1 + w2 + w3. All in the log.
- **Design View > Result**: Utilisation (default) or the checked deflection w_inst (EC3: only this) / w_fin / w_net,fin / w1 / w2 / w3 as a contour
  along the beams, with a tag at the largest ("w_fin = 7.1 mm = L/706"); legend in mm. Not-checked members are grey.

## Reading the result
`MaxUtil` = one value per element (max over checks and cases); Design View colours it; `Logs` says which check
governs. API: `results {what:"summary"}` → max_util, governing, per_member.
