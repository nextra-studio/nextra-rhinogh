# Without a Rhino window: MCP server and nextra-fem.exe
keywords: headless mcp server fem_build fem_edit fem_sweep fem_graph fem_library fem_open command line cli terminal batch parameter study script exe no window hidden browser html

The Windows package holds `headless/nextra-fem.exe` (folder `%APPDATA%/McNeel/Rhinoceros/packages/8.0/nextra-fem/<version>/`).
It starts a hidden Rhino 8 (installed, with a licence), solves, answers in JSON and closes. It never touches the Rhino the
person is working in. Not on a Mac.

## Which one
| The person … | Use |
|---|---|
| has Grasshopper open and wants to see or change the definition | `run {lib:"nextra_fem", …}` of nextra-rhinogh |
| wants numbers, variants, a report or a picture | the MCP tools below, or the command line |

## MCP tools
| Tool | for |
|---|---|
| `fem_status` | units, versions, models built so far |
| `fem_search`, `fem_describe` | find a section, material, component, page; everything about one. `fem_describe {name: "build"}` = how a spec is written |
| `fem_build` | a structure from one spec, solved |
| `fem_edit` | change a part of it; `fem_sweep` = many variants in one call → `references/api/change.md` |
| `fem_check` | plausible? after every build |
| `fem_results`, `fem_view` | numbers (also as .csv), pictures (.html, .png) → `references/api/results.md` |
| `fem_graph` | any other component: form finding, section cuts, envelopes … → `references/api/graph.md` |
| `fem_open` | solve a saved .gh file, sliders changed |
| `fem_library` | own sections, materials, partial factors of the person; asks first → `references/api/library.md` |

The first call takes about 10 s (Rhino starts), later ones 1-3 s. The first `fem_open`, or the first Grasshopper component in `fem_graph`, can take
a minute: Grasshopper loads all plug-ins. The models stay until the assistant ends.

Connect it once, then the app starts the server by itself; Rhino need not be open:
- Component **AI Setup** (tab 11.Utility) > **Set up AI apps** > Connect: ChatGPT / Codex and Claude, from the GitHub marketplace
  `nextra-studio/nextra-rhinogh` (plug-ins `nextra-fem` and `nextra-rhinogh`). The plug-in finds the installed version, so a
  Nextra.fem update needs no new setting. Google Antigravity and Mistral Vibe get an entry in their settings and the skill from
  Nextra.fem itself. The same button updates later.
- Assistant panel of nextra-rhinogh: Settings > Skills > **Nextra.fem**.
- Another client: a stdio server (the path changes with every version):
```json
{"mcpServers": {"nextra-fem": {"command": "C:/…/headless/nextra-fem.exe", "args": ["mcp"]}}}
```

## Command line
```
nextra-fem run beam.json --text                                   build, solve, check; an answer to read
nextra-fem run beam.json --set members.B.section="IPE 330" --results forces --csv forces.csv --view beam.html --png beam.png
nextra-fem results beam.json forces --member B --at 2.25,3        only these numbers; also reactions, design, log ... (it solves the file again)
nextra-fem results beam.json forces --case envelope --always G=1.35 --any Q1=1.5,Q2=1.5      largest sagging and hogging, load on any span
nextra-fem check beam.json                                        plausible, does it pass? exit code 1 when not
nextra-fem sweep beam.json --vary "members.B.section=IPE 300|IPE 330|IPE 360" --out study.csv
nextra-fem sweep hall.gh --vary "Span=6|7|8"                      a Grasshopper file, by its sliders
nextra-fem open hall.gh --set Span=8 --view span8.html
nextra-fem graph graph.json --read lin.U --save out.gh            any component by name
nextra-fem search IPE 300 --kind section                          then: nextra-fem describe "Beam Load" --text
nextra-fem help run                                               every option of one command
```
Answers are one line of JSON each (`--text` = to read). Exit code 0 good, 1 an error or a problem in an answer, 2 it could not start.
Every command starts a Rhino of its own (about 10 s) and forgets the model at the end: keep the spec in a file, use `sweep` for variants
and one `run` with several options instead of several runs. `--separator ";"` = a table for a European Excel.

## Not possible in the hidden Rhino
Rhino 8 script components (Python 3 / C#) in a `.gh` file do not run there, and components that wait for a window do not
finish: open such a file in Grasshopper.
