# dev/plan — where the project stands and what comes next

| file | what |
|---|---|
| [STATUS.md](STATUS.md) | the current state: releases, what is done, what is open. Start here |
| [2026-11-28_backlog.md](2026-11-28_backlog.md) | **live plan**: the backlog (ops in the bridge, dev docs for Nexiy, Mac tab, MCP connectors in API mode, one host project, Mac dialogs, Nexiy off the UI thread, real Mac run), one item at a time, with a log |
| [2026-12-01_architecture-restructure.md](2026-12-01_architecture-restructure.md) | **plan for review** (not implemented): the restructure after a survey of RhinoAI and the community Rhino MCP servers: one operator registry, typed geometry programs for Rhino and Grasshopper, phases with gates |
| [archive/](archive/) | finished plans, kept for history |

Archive:

| file | what |
|---|---|
| [archive/Nextra.zero_RhinoGh_Plan.md](archive/Nextra.zero_RhinoGh_Plan.md) | the original plan the build started from (Japanese, Oct 2026) |
| [archive/2026-11-28_nexiy-feedback.md](archive/2026-11-28_nexiy-feedback.md) | the user's test of 0.2.2 (several items in one request, follow-ups, handover, Nexiy click): what was wrong, what changed, the measured before / after |
| [archive/BUILD_PLAN_2026-10-11_to_2026-11-13.md](archive/BUILD_PLAN_2026-10-11_to_2026-11-13.md) | the build checklist, sections A–M: tools, GH shorthand, tests, benchmarks, `.ghs`, tool audit, Mac, Eto UI, up to release 0.1.9. Its open items moved to STATUS.md |

## How plans are kept

- One file per piece of work: `<date>_<topic>.md`, with the request (in the user's words), the decisions, and `[ ]` / `[x]` items.
- An item is `[x]` only when it is done **and checked** (live in Rhino, a test, or a measured run). Say how it was checked.
- When every item is done (or moved on), the file goes to `archive/` and STATUS.md is updated.
- The Nexiy assistant's front end is closed source. Its detailed plans and measurements live in the private repo
  `nextra-assistant-rhino` (`plan/`, `report/`). The plans here describe behaviour and the parts in this repo (host, engine, bridge).
