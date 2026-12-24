# Without a Rhino window: MCP server and nextra-fem.exe
keywords: headless mcp server fem_build fem_open command line cli batch parameter study script exe no window hidden browser html

The Windows package holds `headless/nextra-fem.exe` (folder `%APPDATA%/McNeel/Rhinoceros/packages/8.0/nextra-fem/<version>/`).
It starts a hidden Rhino 8 (installed, with a licence), solves, answers in JSON and closes. It never touches the Rhino the
person is working in. Not on a Mac.

## Which one
| The person … | Use |
|---|---|
| has Grasshopper open and wants to see or change the definition | `run {lib:"nextra_fem", …}` of nextra-rhinogh |
| wants numbers, variants, a report or a picture | the MCP tools below, or the command line |

## MCP tools
`fem_status`, `fem_search {words, kind?}`, `fem_describe {name}`, `fem_build {spec}`, `fem_open {file, set?}`, `fem_check`,
`fem_results {what, case?, member?}`, `fem_view {file, case?, result?}`. Same arguments and answers as the calls of the same
name in `references/api/build.md` and `results.md`. Order: describe "build" → build → check → results / view. The first call
takes about 10 s (Rhino starts), later ones 1-3 s. The first `fem_open` can take a minute: Grasshopper loads all plug-ins.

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
nextra-fem run spec.json --view model.html --png model.png --result My --case G --results reactions --save model.gh
nextra-fem open model.gh --set "Span=8" --view span8.html
nextra-fem call describe "{\"name\":\"build\"}"
```
Each answer is one line of JSON on stdout: the build answer, the check (always, no option needed), then what was asked for
(`--results` summary | members | forces | reactions | displacements | log). Exit code 0 good, 1 an
error in an answer, 2 could not start.

## Parameter study
Many variants: one MCP session, `fem_build` with another `name` per variant (or `fem_open` with `set`); do not start the
program once per variant. Compare `max_displacement`, `design.max_util`, `optimized.weight_after`; show the best in a view.

## Not possible in the hidden Rhino
Rhino 8 script components (Python 3 / C#) in a `.gh` file do not run there, and components that wait for a window do not
finish: open such a file in Grasshopper.
