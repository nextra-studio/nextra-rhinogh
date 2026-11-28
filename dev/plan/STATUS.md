# Status (2026-11-28)

Latest release: **0.2.3** (2026-11-28): Yak (Windows + Mac) and GitHub release `v0.2.3` (Latest). Website journal post and Nexiy GIFs live.

## Releases

| version | date | what |
|---|---|---|
| 0.1.0 – 0.1.2 | 2026-10-12 | first Yak release; public repo; marketplaces for Claude Code and Codex / ChatGPT; `.mcpb` for plain chat |
| 0.1.4 – 0.1.7 | Oct 2026 | homepage → nextra.studio; repo moved to `nextra-studio`; status-dot tooltip fix |
| 0.1.8 | 2026-10-29 | stale instance files ignored; Mac build (beta) on Yak |
| 0.1.9 | 2026-11-13 | one Eto status dot for Windows and Mac; new plug-in icon |
| 0.2.0 | 2026-11-20 | **Nexiy** replaces the dot; the optional **assistant** (API key / CLI / desktop app; Quick and LLM modes); skills and connectors; `ops` typed function menu (engine tool) |
| 0.2.1 | 2026-11-20 | pictures in the chat (snip, draw, paste / attach / drop); one click on Nexiy opens the assistant; Ctrl+C/V in the panel |
| 0.2.2 | 2026-11-20 | before setup the panel shows the settings only; CLI model dropdown; Claude tool schemas; Nexiy floats only over Rhino |
| 0.2.3 | 2026-11-28 | Quick does lists, follow-ups, several changes and twisted stacks (26 request sequences: 0.2.2 2–6, now 26 for every decider); Python time guard for every client; one click on Nexiy always shows the panel; Nexiy typing redrawn, sushi and onigiri snack breaks |

## Done (by area)

- **Core tools** (`view`, `query`, `run`, `gh_edit`, `undo`, `memory`): short handles, deltas, checkpoints, vision with grid and tags, API reference, user folder, plug-in guides. Regression suite `test/regress/regress.py` (239 steps).
- **Grasshopper shorthand** and the `.ghs` file format; tidy / layout; component state (sliders, panels, Karamba menus).
- **Benchmarks**: v2 and v3 three-way comparisons (`test/v2`, `test/v3`): about 4–15× fewer tokens than the other Rhino MCPs.
- **Tool audit** (2026-10-13): [report](../reports/2026-10-13-tool-audit.md).
- **Mac (beta)**: overlay build, Yak `rh8_0-mac`, Mac Node.js setup. See [08_mac.md](../guide/08_mac.md).
- **Eto UI**: one implementation for Windows and Mac (dot, GH dot timer, clipboard).
- **Nexiy**: figure, states, sleep, liveliness levels, roaming, sizes, hide, right-click menu; GH canvas keeps the dot.
- **Assistant** (front end closed source, host side in this repo): key dialog `NextraDecisionApi`, DPAPI / Keychain keys, WebView panel that opens out of Nexiy, API / CLI / desktop modes, Quick (decision API) and LLM modes, Auto / Manual, Undo per turn, pictures, skills and connectors. Measured on 66 graded requests (61–63 right in Quick mode, under 0.7 s median) and 8 multi-step LLM tasks (8 of 8).
- **Docs**: [docs/assistant.md](../../docs/assistant.md) (how-to with pictures), README section, website tool page and six journal posts (2026-11-20).

## The 2026-11-28 plan (finished)

From the user's test of 0.2.2 (plan, archived: [archive/2026-11-28_nexiy-feedback.md](archive/2026-11-28_nexiy-feedback.md)), **done and released as
0.2.3 (2026-11-28)**:
- [x] Several items in one request: 12/12 for every decider (was 2/12). Overall 26 sequences: 2–6 → 26 of 26 for every decider (clean runs on the final build).
- [x] Follow-ups: 10/10 for every decider (was 0/10).
- [x] Resolve before asking (memory, selection, object sizes; no "which function?" questions when a chat model can read).
- [x] Bounded handover (decided values passed on, guide on demand, tool output shrunk, 120k token cap per request).
- [x] Nexiy's first click: the panel was open behind another program; one click now brings it forward (real-click test 4/4, again on the final build).
- [x] A chat model's Python could freeze Rhino: the assistant's scripts now run under a 90 s time guard.
- [x] Python `run` from any client (Claude, ChatGPT, CLIs, the assistant) has a time guard: config `run_guard_s`, default 120 s.
- [x] GitHub release v0.2.3 (both .yak, plug-in ZIPs, .mcpb, setup script), 2026-11-28.
- [x] Yak push of both 0.2.3 `.yak` files (Windows + Mac); Package Manager lists 0.2.3.
- [x] Website: journal branch merged and deployed (review post, Meet Nexiy with sushi / onigiri, new GIFs live on nextra.studio).
- [x] Website docs pages (Rhino & Grasshopper > Nexiy, Assistant) updated to 0.2.3 (`update-rhinogh-docs.mjs --apply`, read back live).

Known limits (not plan items; documented in `dev/guide/03_tools.md`):
- One long native call inside a script (a huge boolean) runs to its end: the Python time guard acts between lines, and
  RhinoCommon's geometry calls take no cancellation. A script that loops is stopped; a single slow call is not.
## Backlog (open; not part of the 2026-11-28 plan; the next plan starts here)

Carried over from the archived build checklist and the Nexiy plan of 2026-11-20:
- [ ] **L6 / M7d** website Mac install tab: `.env.local` is now on this PC, so `scripts/update-rhinogh-mac.mjs` can be run. Not yet confirmed live: check the Install section of nextra.studio/tools/rhino-gh with a Mac user agent.
- [ ] **L7** first run on a real Mac (smoke test in `mac/README.md`).
- [ ] **L9** later: Mac dialog detection; one multi-targeted host project.
- [ ] Nexiy keeps moving while Rhino is busy (draw it off the UI thread; Mac needs a helper process).
- [ ] MCP connectors in API mode (a small MCP client in the plug-in), not only in CLI mode.
- [ ] `ops` through the MCP bridge, so Claude / ChatGPT / CLIs get the typed menu too. (The 0.2.0 notes say any AI client can use `ops`; the bridge does not list it yet.)
- [ ] Dev docs: a chapter on Nexiy and the assistant host side (`guide/01_architecture.md` and `guide/05_internals.md` do not cover them yet; `guide/02_file_map.md` lists the files).

Done from the Nexiy plan (2026-11-20): panel grows out of Nexiy and shrinks back; pictures with markup; chat follows its end; one click opens the panel.
