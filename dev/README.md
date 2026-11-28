# dev/ — developer guide to Nextra RhinoGh

Read this folder to understand how the system is built and how to change it.
The user-facing docs are elsewhere: `README.md` covers install and the tool overview, and `skill/nextra/` holds what the LLM reads.

```
dev/
├── README.md     this index
├── guide/        how the system is built and how to change it (read in order)
├── plan/         where the project stands (STATUS.md), the live plan, archive/ of finished plans
├── reports/      dated reports with their images and evidence
└── reference/    earlier code the design learned from
```

**Start here:** [plan/STATUS.md](plan/STATUS.md) for the current state, then the guide.

### guide/

| file | read it when you want to know… |
|---|---|
| [01_architecture.md](guide/01_architecture.md) | how a request travels from the LLM to Rhino and back, the threads, hot reload, instance binding, status dots |
| [02_file_map.md](guide/02_file_map.md) | what every file and folder in the repo is for, and which file to open for a given change |
| [03_tools.md](guide/03_tools.md) | the 7 tools: every argument, what each one does inside, real example replies |
| [04_shorthand.md](guide/04_shorthand.md) | the GH shorthand in depth: grammar, how Parser → Builder → Writer work, worked examples, `.ghs` files |
| [05_internals.md](guide/05_internals.md) | the subsystems behind the tools: handles, deltas, checkpoints, oriented boxes, vision, layout, component state, scripts, memory, plug-in guides |
| [06_workflow.md](guide/06_workflow.md) | building, hot reload, testing with `nx.py`, packaging, adding features, debugging, known pitfalls |
| [07_plugins_and_marketplaces.md](guide/07_plugins_and_marketplaces.md) | Claude and OpenAI folder rules, marketplace discovery, ZIP layout, workspace settings, and implementation audit |
| [08_mac.md](guide/08_mac.md) | the Mac version (beta): one plug-in with two `.rhp` builds, the `mac` branch overlay, what differs on a Mac, evidence, open risks, and how to release both distributions |
| [09_nexiy_assistant.md](guide/09_nexiy_assistant.md) | Nexiy and the assistant panel, host side: the window, liveliness and clicks, the page ⇄ host message queue, keys and the AI proxy, CLI mode, skills, snip, the Python time guard, the live tests |

### plan/, reports/, reference/

| path | what |
|---|---|
| [plan/STATUS.md](plan/STATUS.md) | releases, what is done, what is open |
| [plan/archive/2026-11-28_nexiy-feedback.md](plan/archive/2026-11-28_nexiy-feedback.md) | the last plan (Nexiy feedback round, finished) |
| [plan/archive/](plan/archive/) | finished plans: the original plan, the build checklist up to 0.1.9 |
| [reports/2026-10-13-tool-audit.md](reports/2026-10-13-tool-audit.md) | reproduced tool bugs, repairs, before/after images, verification, remaining limits |
| [reference/](reference/) | old nextra.gh, rhino_tools vision/OBB, Shiba Tidy |

**Where new docs go:** a guide chapter → `guide/NN_topic.md` (and a row above); a plan → `plan/<date>_<topic>.md`, moved to
`plan/archive/` when finished; a report → `reports/<date>-<topic>.md` with its pictures in `reports/images/<topic>/`. Nothing
loose in `dev/` except this README.

This folder is information only. It is not part of the skill: the skill is `skill/nextra/`, synced to `.claude/skills/`, and served by `query {scope:'docs'}`. Nothing here is loaded by the LLM or the plug-in.

## The system in one picture

```
 LLM client (Claude Code / Desktop / any MCP)
      │  stdio JSON-RPC (MCP): 7 tools
      ▼
 bridge/server/index.js          Node, zero dependencies
      │  HTTP POST 127.0.0.1:<port>/call  + X-Nextra-Token
      │  (port/token read from %APPDATA%/NextraRhinoGh/server-<pid>.json;
      │   Mac: ~/Library/Application Support/NextraRhinoGh/)
      ▼
 Nextra.Host.rhp  (inside Rhino)  server thread → Dispatcher → Rhino UI thread
      │  reflection call Entry.Call(tool, argsJson, state)
      ▼
 Nextra.Engine.dll (hot-reloaded) view · query · run · gh_edit · undo · memory
      │  RhinoCommon / Grasshopper / RhinoCode APIs
      ▼
 Rhino document + Grasshopper document
```

Every call returns `{ok, text, images[]}`. The `text` is what the LLM reads, so the whole design aims to keep it short, exact and actionable.

## Design rules the code follows

1. **Text first, cheapest level first.** Summaries come before detail; vertices and full data only on request.
2. **Short handles, never GUIDs.** `r12` is a Rhino object and `g4` is a GH object.
3. **Every edit reports its own effect** (a delta), so the LLM never has to re-list the model to check.
4. **Every edit is reversible** through a checkpoint `cN`.
5. **Errors are answers.** A failure says what failed, why, and what to do next. No raw stack traces.
6. **Never block Rhino and never guess.** Calls have timeouts, dialogs are named, and with several Rhino instances the bridge refuses until one is chosen.
7. **The host is thin and the engine is hot-reloaded**, so almost all changes need only a rebuild, not a Rhino restart.
