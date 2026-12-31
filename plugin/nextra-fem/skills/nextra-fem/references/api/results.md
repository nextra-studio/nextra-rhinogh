# API results: forces, reactions, displacements, utilisation, logs
keywords: natural frequency frequencies vibration mode station midspan csv table check plausible view picture html png canvas results forces reactions displacements utilisation members log summary case combination read numbers JP long short 長期 短期

`run {lib:"nextra_fem", args:{call:"results", what:"…", group?:"…", case?:"…", member?:"…"}}` - default group = the
last build.

| what | gives |
|---|---|
| `summary` | as the build answer: max displacement, design max_util / governing / per member, warnings |
| `members` | per member id: elements, section, material, length, max utilisation |
| `forces` | per case (or one `case`), per member (or one `member`): max abs N, Vy, Vz, Mt, My, Mz |
| `reactions` | per case: sum of the reaction forces (should equal the total load, opposite sign) and up to 20 support nodes (F and M, global) |
| `displacements` | per case: largest node displacement, where, its x y z parts, and the largest along the members |
| `design` | per member max utilisation for `case` = Critical (default), ULS, SLS or one case / combination; lists the choices. Code JP: Critical, Long, Short, Deflection or a combination, and `members` = per member long, short, deflection, ok, check, combination; `not_checked`. The bars of JP RC are in `summary`: `design.bars` |
| `log` | assembly info, analysis log, design log (cut at 4000 characters), warnings; `member:"S"` = only that member's design checks (8000 characters) - use it to see why a member fails |

Cases: the load cases by name (G, W …) and the combinations by their formula ("1.35 x G + 1.5 x W"; code JP: "短期 地震時: G+P+Kx", or in ASCII
"JP Short Seismic: G+P+K", where each case is the letter of its kind if its own name is not ASCII); `summary`
lists them. Forces are local (see `references/start/axes.md`): My = about local y (a floor beam's sagging moment),
Vz goes with My. Units come with every answer. `forces` gives the largest value along each member, without
sign or place. At a place: `member:"B", at:[2.25, 3]` = the forces with their sign at these distances from the start of the member (My < 0 = sagging).
Largest sagging **and** hogging with place and combination, in one call: `{what:"forces", case:"envelope"}` (over all ULS combinations).

## Load that may stand on some spans only (pattern loading)
One case per span, `"combinations": "none"`, one `build`, then one call; no patterns and no combinations by hand:
```json
{"what": "forces", "case": "envelope", "member": "B", "always": {"G": 1.35}, "any": {"Q1": 1.5, "Q2": 1.5, "Q3": 1.5}}
```
`any` = each of these loads is added at every place where it makes the value larger. `My.min` = largest sagging, `My.max` = largest hogging. Linear analysis only.

As a table: `format:"csv"` or `file:"C:/…/x.csv"` → `references/api/change.md`.

Natural frequencies: `"modes": 5` in the spec. The answer has `frequencies_hz` and `modes_move_along` (the first mode is often **sideways**: take the
one along z for a floor) and `modes_mass`. Loads are no mass unless you say so: `"modes": {"count": 5, "mass": {"G": 1, "Q": 0.3}}`.
Cables, membranes, tension-only bracing: add `"state": "G"` (or the case with the prestress) = the load it stands under. Without it slack members count
(frequency too high) and prestress does not (far too low); a warning says so.

Linear `MaxD` (and build `max_displacement`) is the largest over **every** solved case and combination, also the
factored ULS ones - for a deflection to report use `displacements` with an SLS combination or the load case.

## check, view, and definitions made by hand
- `{call:"check"}` after every build: `{ok, problems [{check, found, fix}], fine}`. Repeat what is in `problems` to the person.
- `{call:"view", file:"C:/…/model.html", case:"G", result:"My"}` = a 3D view for any browser (all cases and results
  inside, one file, no internet needed); `.png` = a picture. result: none, displacement, utilisation, N, Vy, Vz, Mt, My,
  Mz, stress, reinforcement; from: iso, front, back, left, right, top.
- `result:"reinforcement"` (design EC2 or JP RC) = bars and links at their place, labels "4H20 / 2H16, H8@150" (bottom / top, side,
  links) per member, colour = required / provided steel, dark red = above 1 or the bars do not fit. In the .html a click on a
  member shows its section with all bars and areas. Slabs: one line per direction and face of each element, not every bar.
- `group:"canvas"` = the definition that is open now, also one the person made; or the name of a group on the canvas.

Checks worth doing before reporting:
- reactions `sum_F` z = total vertical load (e.g. 3 kN/m × 6 m = 18 kN for one case).
- simply supported beam: max My = qL²/8 (6 kN/m, 6 m → 27 kNm).
