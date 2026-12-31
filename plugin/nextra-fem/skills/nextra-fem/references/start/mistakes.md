# Mistakes assistants make, and how to avoid them
keywords: mistake mistakes wrong silent default guess guessed name index sign sagging hogging units combinations quasi check verify review before answer pitfalls hand calculation

Collected while assistants tested the plug-in, and from its faults and wrong hints. **Silent** = no message, the numbers are just wrong: check these yourself.

## Before you answer (5 checks)
1. **Inputs taken?** Read the material and section back from the *result* (`{call:"check"}`, or the text of the element
   "Nextra Beam [L=6 m, IPE 200, Steel S355]"). A refused input falls back to a default (S235, HEA 100, C30/37).
2. **Load total** = sum of reactions, per load case. Self-weight only counts when there is a Gravity load.
3. **One number by hand**: qL²/8, 5qL⁴/384EI, N/A. More than 5 % off = find out why; do not explain it away.
4. **Which case** does the number belong to? `MaxD` is over all cases, factored combinations too. Deflection: an SLS case.
5. **Every member checked?** Read `Logs`, warnings and "not checked"; a member without a check is not a member that passes.

## Names and inputs
| Mistake | What happens | Right | Silent |
|---|---|---|---|
| Name of an input, output or component guessed (`Cross Section` for the output `Section` of Select Cross Section) | "has no output …" | `describe {name}` first, use the names as they are written | no |
| Name given to a drop-down input that counts entries (menu "Input Controllers": Category, Load Type, Type …) | "Data conversion failed from Text to Integer"; the menu's entry goes on | `describe` shows whether the input takes a number (counted from 0) or a text; on Element 1D / 2D give `Sec="IPE 200"`, `Mat="S355"` as text | the parts behind it: yes |
| Width and height swapped | the rectangle lies flat | Eurocode path `"140x400"`: the larger value is the height, whatever the order. Code JP `"120x300"`: **the order counts**, width x depth | yes |
| True on a Release read as fixed | the joint is loose | Support: True = **fixed**. Release: True = **free** | yes |
| Key guessed inside a member, load or support of a Eurocode spec | not used, the default counts; `warnings` names it | read `warnings`; only keys of `api/build.md` | warning |
| "Held against lateral torsional buckling" in the question, nothing in the spec | utilisation 2 to 4 times too high | `"braced": true` on the member | yes |
| Point load on top of a column whose top holds Tz | the column carries nothing, utilisation 0.00 | top `"Tx Ty"`, bottom `"Tx Ty Tz Rz"` | warning, `check` |
| `max_displacement` reported as the deflection | it is the largest of the factored combinations too, about 1.4 times too much | `deflection_to_report`, or `results {what:"displacements", case}` | yes |
| First natural frequency reported for a floor | it is often the sideways mode, with the self-weight only | the mode that moves along z; loads as mass: `"modes": {"count": 5, "mass": {"G": 1, "Q": 0.3}}` | says so |
| Column split at the brace **and** `kz: 0.5` | L_cr is a quarter | one of the two | yes |
| Release `000111` taken for a hinge | torsion is loose too; at both ends the bar spins | hinge in both planes `000011`, in the plane of My only `000010` | often |
| Joint of an Edge Hinge without Rx | the slab stays rigid there | a line hinge turns about its own direction: Release, Custom, Rx (or the word `Pin`) | warning |
| Menu of Material (JP), Cross Section (JP), Load Case (JP) read as the choice while `Search` or `Kind` is wired | the menu keeps showing its own row (SS400, H-100, G) | the wired input wins; read the output `Info` or the text under the component | yes |
| Search `C24` in Material (JP) | concrete Fc24 came out | C24 is Eurocode timber (Select Material); Japanese timber: `すぎ E70`, `無等級 べいまつ` | warning |
| E, strengths and sizes typed in N/mm2 or mm in a model in m, kN | 1000 times or more off | E, strengths, sizes: **model units**. Always mm: covers, bar sizes, bar spacing, aggregate, precamber. Read the hover text | partly |

## Wiring in Grasshopper
| Mistake | What happens | Right | Silent |
|---|---|---|---|
| Section name that is not in the library (`CHS 323.9x10`) | up to 1.3.1 a flat bar 323.9 x 10; now CHS / PIPE makes the tube, other unknown names are refused | read the section back; `search kind=section` gives the names | up to 1.3.1: yes |
| Two curves or two lists of points wired into one PolyLine | one line through all points | one PolyLine for each | yes |
| `Point` looked for on Basic Load | "has no input" | the point input is called `Location` | no |
| Profile of Cross Section chosen, its sizes wired in the same edit | the size inputs appear only after a solution | set `Profile`, solve, then wire (2 = pipe, 7 = shell thickness) | no |
| `Max Utilizations` read as one number | it is a list, one value for each element | take the largest | yes |
| Triangles from Delaunay Mesh with almost no area | form finding ran away (up to 1.3.1) | now left out with a remark; a mesh from a surface is better | up to 1.3.1: no |
| Component taken by its name only (`Line`, `Support`, `Mesh Triangulate`) | another plug-in's component comes | `Name @Nextra.fem`, `Line @Curve` | often |
| Large definition built part by part although an example has it | many calls, many mistakes | `gh/examples.md`: place the example, change its sliders | - |

## Loads and combinations
| Mistake | What happens | Right | Silent |
|---|---|---|---|
| Load upwards (positive Z) | hogging instead of sagging | down = negative Z | yes |
| Design with only the solved model | only ULS, on the combinations found | wire ULS and SLS combinations; deflection and cracks need SLS (EC2: quasi-permanent, EC5: characteristic + quasi-permanent) | partly |
| Load without category or duration | wrong psi, gamma or k_mod | one Load Case per case with `Cat`, for timber also `Dur` | partly |
| Category `"Snow"` in the Eurocode | Snow_Nordic is taken, psi 0.7 / 0.5 / 0.2 instead of 0.5 / 0.2 / 0 | Snow_Low up to 1000 m, Snow_High above, Snow_Nordic (FI, IS, NO, SE); ask for the site | API: warning |
| Tension-only or compression-only bars with a linear analysis | they carry both signs | `"analysis":"second_order"` / Non-Linear Analysis | yes |
| `shell_edges` for a wall base | all edges are held, the top too | list the base mesh nodes in `points` | yes |
| Characteristic and design loads mixed (loads already times 1.35) | factor counted twice | loads are characteristic; the combination has the factors | yes |

## Results
| Mistake | What happens | Right | Silent |
|---|---|---|---|
| Sign of My | sagging taken for hogging, bars at the wrong face | **My negative = sagging** (tension at the bottom) in Beam Forces and the diagrams; N tension positive. API `forces` gives largest absolute values: no sign, so not the face | yes |
| Results per segment read as per member | a maximum in the middle is missed or counted twice | `Segs` cuts a member; take the maximum of its elements | yes |
| Results of non-linear load cases added up | wrong: the structure behaves differently under both together | read the combination itself, it is solved on its own | yes |
| A concrete slab calculated linear and its deflection reported | cracks make it several times softer | `yield` with `rebar` (`gh/workflows/nonlinear.md`) or the EC2 deflection | yes |
| Order of a list assumed | the value of another member | read the ID with the value | yes |
| Hand value compared with a different theory | "fault" of 2 to 5 % in short beams | the plug-in includes shear deformation; second order only in Non-Linear | - |
| Moments or a design check asked of a form-found model | it has only N; the checks refuse it | Explicit Handoff + Linear Analysis first | no |
| Membrane calculated on fixed edges, the steel behind it moves | the prestress is lost in reality, forces wrong | compare the change of the width with the stretch of the prestress: `gh/workflows/membrane.md` | yes |
| A membrane or deflection picture judged with Auto Scale on | an exaggerated, crooked shape | Model View `Deformation` = 1 | yes |
| Film (Goal Tension) with a free edge without an edge cable | the edge shrinks, "NOT CONVERGED" | an edge cable or a frame along every edge | no |
| Pressure on a film above 2 T / r | no form exists, error | r p / 2 < T: more tension or less pressure | no |
| Size of a buckling or vibration mode read as a displacement | the mode is scaled to 1, it has no unit | only its shape and the load factor or frequency count | yes |
| Utilisation above 1 called a fault of the program | - | the member fails: say so, give the governing check | - |
| `V_z` or `Shear` read from the EC3 / EC5 design log as the largest | 0.000: the line belongs to the governing station, often midspan | the largest values are in Report Data (`Util_Vz`) | yes |
| `Concrete Utilization` of EC2 read as bending and shear | it is the largest of ULS **and SLS** (cracks, steel stress, span/depth) | read the design log of the element for each check | yes |
| Elastic displacement of a concrete slab given as its deflection | long-term with cracks it is often 5 to 8 times larger | EC2 `Calculated Deflection` = True, output `Deflection (mm)` | yes |
| Bars found, so the beam passes | the deflection can still fail; more bars do not help | read OK and Max Ratio; take a deeper section | warning |

## Eurocode and Japan
| Mistake | What happens | Right | Silent |
|---|---|---|---|
| Parts of both codes in one model (S355 into JP Steel Design, SN400B into EC3) | refused or warned | Japan: every part with (JP) in its name / `code: "JP"`: material, section, load case, combinations, check. Never convert a grade | no |
| EC2 with `"sls":"quasi"` | the steel stress has no characteristic combinations | `"characteristic + quasi"` | partly |
| gamma and k_mod used with allowable stress | safety counted twice | Japan checks **allowable stress** (許容応力度): unfactored combinations; long term (長期) and short term (短期) change the allowable stress | yes |
| Heavy snow area (多雪区域) not switched on | the long term check with 0.7 S and the 0.35 S with wind and earthquake are missing | `combinations:{heavy_snow:true}`; ask the person where the building stands | yes |
| Bars: `4D19` for EC2, `4H20` for JP RC | refused with an example | EC2: `4H20`, links `H8@150`; Japan: `4-D19`, links `D10@100` | no |
| JP RC taken as an ultimate check | - | 保有水平耐力 (ultimate lateral capacity) is **not** checked: say so | - |
| Free-standing concrete column with the default buckling factors | l0 = L instead of 2L, the second order moment is too small | set ky = kz = 2 on the beam | warning |
| Concrete beam (Japan) shallower than span/10 judged by bending and shear only | the deflection x 8 (Notice 1459) decides | estimate 8 x elastic deflection against L/250 first | no |
| A Japanese load case with loads in the model but not wired into Load Combinations (JP) | in no combination, so not checked | wire the same loads into Assemble Model **and** Load Combinations (JP) | warning |

## Habits
- Error or warning: read the whole text; it names the member, the input and mostly the way out. Change one thing, solve again.
- Do not change the model until the check passes: report what fails and propose the change.
- An assumption the person did not give (restraint, service class, cover, exposure): use the default **and say it** in the answer.
- "Not checked" and "I assumed" belong in the answer; "should be fine" does not.
