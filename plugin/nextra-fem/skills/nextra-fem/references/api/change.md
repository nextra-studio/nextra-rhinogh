# Change a model, many variants, tables: edit, sweep, CSV
keywords: edit change modify replace section load add remove variant variants sweep parameter study compare lightest cheapest optimise table csv excel semicolon decimal comma export before after

Calls: MCP tools `fem_edit`, `fem_sweep`, `fem_results`; command line `nextra-fem sweep`, `--set`, `--csv`; API `{call:"edit", …}`.
Both `edit` and `sweep` work on a model made by `build` (by its name, or the last one).

## Which one
| You want | Call |
|---|---|
| one model with something changed | `edit` - never send the whole spec again |
| before **and** after | read the numbers of the first answer, then `edit`; `as: "new name"` keeps the old model |
| the same model with several sections, loads or spans | one `sweep` - not many `build` or `edit` |
| only "the smallest section that passes" | `sweep` over the sections, or `optimize` in the spec (every member its own) |

## Paths
A path is the way to a value in the spec, with dots. An entry of a list: its `id` or `name`, its number (0 = the first) or `*` (all).
| Path | is |
|---|---|
| `members.B.section`, `members.*.material` | section of member B, material of every member |
| `loads.0.q.2` | third number (z) of `q` of the first load; down is negative: `-8` |
| `members.B.lines.0.1` | end point of the first line of B: `[8, 0, 0]` |
| `supports.1.dofs`, `design`, `annex` | any other key |

`edit {name: "beam"}` alone returns the spec with all its values: look there when a path is not found.

## edit
```json
{"name": "beam", "set": {"members.B.section": "IPE 330", "loads.0.q.2": -8},
 "add": {"loads": [{"case": "G", "type": "beam_point", "on": "B", "F": [0, 0, -15], "t": 0.5}]}, "remove": ["loads.2"]}
```
Answer: `changed` (old and new value of every path), then the same as `build`. After an error nothing is changed.
A longer span: the line **and** the support at its end, in one path with a comma: `"members.B.lines.0.1, supports.1.points.0": [8, 0, 0]`.

## sweep
```json
{"base": "beam", "vary": {"members.B.section": ["IPE 300", "IPE 330", "IPE 360"], "loads.0.q.2": [-6, -8]}, "out": "C:/work/study.csv"}
```
`vary` = every combination of the values. `table` = only these variants: `[{"members.B.section": "IPE 300", "loads.0.q.2": -6}, …]` or the
path of a .csv file with the paths in its first line. Several spans: `"members.B.lines.0.1, supports.1.points.0": [[5,0,0], [6,0,0], [7,0,0]]` in `vary`
(both places get the value). `base` = name of a model, or a whole spec, or a graph; `file` = a .gh file (columns = slider names).
Answer: `lightest_that_passes` {values, max_util, weight} and `csv` with a row for each: max_displacement, max_util, uls_max, sls_max, governing
member, check, weight, problem. `max_displacement` is the largest of all combinations, factored ones too.
The base model stays as it is: take the values you choose over with `edit`.

## Tables of results
`results {what: "reactions", format: "csv"}` gives a table in the answer; `file: "C:/work/r.csv"` writes it whole.
| what | rows |
|---|---|
| `members` | one per member: section, length, utilisation |
| `forces` | start, middle and end of every element, with x along the member and X, Y, Z: N, Vy, Vz, Mt, My, Mz |
| `reactions` | every support node in every case |
| `displacements` | every node in every case |
| `design` | utilisation per member, one column per case |

European Excel: `separator: ";"` also writes decimal commas. Without it: comma and decimal point.

## A value at one place of a beam
`results {what: "forces", member: "B", at: [2.25, 3, 4.5], case: "G"}` = N, Vy, Vz, Mt, My, Mz with their sign at these distances from the start of the
member. Without `at` it is the largest value anywhere on the member. In the table of `forces`: `x along line` and the point X, Y, Z.
