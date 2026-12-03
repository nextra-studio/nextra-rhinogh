# Status (2026-11-28)

Latest release: **0.2.18** (2026-12-03): Yak (Windows + Mac).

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
| 0.2.5 | 2026-11-30 | Quick mode on the nextra-agent v5 decision framework: one wide decision round, imagined results, act and say what was assumed; requests of several steps as one batch; column grid / floor slabs / frame building with defaults; 100 new requests: 79 right (76 within 4 s) vs 59 (41) for 0.2.4 |
| 0.2.6 | 2026-12-01 | Quick in 0.3-0.8 s (one decision round, the model read once); guesses and says what it assumed instead of asking; requests Quick cannot do go straight to the chat model; new add_point; "again" no longer read as undo |
| 0.2.7 | 2026-12-01 | geometry compiler (v6) the default; Quick time limit and Ask back settings; two-step requests, sizes and places from the model |
| 0.2.8 | 2026-12-01 | fix "process is not defined" in Quick; undo / apply / discard only when the words say so |
| 0.2.9 | 2026-12-01 | second reader (program writer) in Quick; properties of what is made; resize; several layers per request |
| 0.2.10 | 2026-12-02 | many new assistant operations (DupBorder, DupEdge, Divide, Silhouette, ExtractSrf, ExtractPt, SetPt, boolean difference / intersection, thicken, fillet / chamfer edges, split / trim, ArrayCrv, contour, project, match properties, distribute, cap, ungroup); a second set of objects per operation; the objects fed to each step fixed; gpt-6.1-terra second reader by default |
| 0.2.11 | 2026-12-02 | Quick uses the conversation and Rhino's history ("create line between", "the points I made first", objects made by hand); every object of a request remembered (a \r\n parsing bug kept only the last); points at several places; no zero-length lines; a failing second reader skipped; Quick time limit 8 s by default; bridge port 47823 by default |
| 0.2.12 | 2026-12-02 | Quick "step by step" for chains and placements (one small decision per part on the real model; ~0.8 s; 90 requests: same accuracy as before, 27 done this way, 23 right); placements against other objects; the second reader without long reasoning (gpt-6-luna, low) and switched by measured time; the words' check and the decision API's yes / no; budgets instead of fixed limits; exact positions (were 4 digits) |
| 0.2.13 | 2026-12-02 | Quick step by step with the conversation (what each request made: "it", "what I just made"), worked-out groups (lowest / highest / middle / newest), points of an object (corner onto corner, centred on, concentric, scale about a corner), geometry operations (Offset, PlanarSrf, Loft, booleans, Split, DupBorder ...), view-aware with tagged capture; 90 requests: 77 right (0.2.12: 71), the loop does 44 itself, 41 right |
| 0.2.14 | 2026-12-03 | Quick plan round (one decision names each step's operation family; unknown steps go to the pipeline before anything changes), the loop first for every request, ASK questions answered from the model, first-to-newest pairs, empty new layers, r425 / upward / on top / layer said first / named curves; model menus with Load models and their source; 90 requests: 87 right (0.2.13: 77), 72 with no chat model, median 0.72 s |
| 0.2.15 | 2026-12-03 | Memory and vision in LLM mode: remember (saves "remember / always / from now on" to preferences.md; saved lines repeated next to the request; fresh-conversation test 0/4 -> 4/4) and look (a picture of the view when looks matter; positions from query: looking at every placement 7/10 vs 17/20 never), switches in Settings > Skills; Windows / Mac notifications (done, asks, failed) while another program is in front; Quick answers as Markdown with maths; plug-in instructions: preferences first, save and look on their own |
| 0.2.16 | 2026-12-03 | Live model lists without a button: API keys (provider list) and the signed-in CLI's own list (Claude Code: stream-json initialize; Codex: app-server model/list; no model called), the CLI's default named, kept 12 h, Refresh; the model that really answered under each answer (provider response / CLI init), also without tool calls; Gemini CLI personal sign-in no longer accepted by Google (key still works) |
| 0.2.17 | 2026-12-03 | Chat memory: 12 turns word for word, the 4 newest pictures and ~40 kB of document text kept, older turns summarized; PDFs (pdf.js: text + first pages as pictures), Word and Excel in the API-key chat; CLI runs get earlier files in earlier/ (6-turn check: picture, PDF fact and code recalled, API and Claude Code); reply layout (bold line, table, Check) with spacing; Undo button under CLI answers (checkpoints made during the run); resize the panel from any edge or corner |
| 0.2.18 | 2026-12-03 | Structure check: query scope structure (columns with no column below, loose member ends, beams on a level of their own, duplicates; slabs and X-bracing handled); LLM mode runs it after every change and sends unreported problems back for Check; look with grid, tags only when uncrowded, the view's text, view / zoom / ghosted on request; SKILL.md and MCP instructions; 4 hidden frame faults: 0% -> 100% reported, exact placements unchanged |
| 0.2.4 | 2026-11-29 | decisions instead of word rules (group first, the selection, never the same question twice); new functions (views, clipping planes, camera, facade surfaces, gaps, centre lines, structural model); your own Python functions; voice: microphone test, Unmute, silence cut-off, wake on "Nexiy", apply / cancel / undo by voice; Stop; CLI setup + Test; fixed Gemini CLI and Nextra Design |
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
- **Assistant, evening round 2026-11-28** (the user's notes U1–U11, all done, logged in the backlog): the chat stays when the
  panel closes (+ resets); the 12 example requests (12/12); typed model names with clear errors; settings as its own page with
  ← Chat, "In use now" and tabs; providers mixed by role; faster decisions (first request 19.5 s → 0.8 s); speech to text
  (gpt-transcribe / gemini-3.5-transcribe) with push to talk or hands-free (Silero VAD) and voice details; role chips in the
  header; [How the assistant works](../../docs/assistant-how-it-works.md).
- **U13** (2026-11-29): "assign material to all layers" works: "all layers" means every layer (one undo step), an answer to a
  question is folded into the request ("concrete", "all"), questions read properly ("Which material? (timber, concrete, …)");
  5/5 new cases, the user's case 2.2 s; regression 46/47 (the miss is older, now part of U15) and 63/66.
- **Decision framework v2** (2026-11-29, U15 + U18; private repo, paper in its plan/): the word rules are gone; which layers /
  objects, "each its own value", what a request acts on and new names are chosen by decisions, group first then deeper; a
  narrower decision before any chat model. Same 62 sequences before → now: OpenAI 58 → 62, Jev 57 → 58, Gemini 57 → 59; 66
  one-off requests 63 → 63, 59 → 63, 60 → 60; OpenAI p90 2.3 → 1.7 s. Open: F (U14's new functions).
- **U17** (2026-11-29): every eval run is recorded (accuracy, time, tokens, price per request; prices from the providers'
  pages) and summarised as Quick vs LLM mode on the same 47 sequences, with a plain-results section for a journal post (in the
  private assistant repo, a summary page). First result: Quick 45/47, 2.9 s, $2.28 per 1000; LLM 44/47, 7.7 s, $0.55.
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
## Backlog (open) — live plan: [2026-11-28_backlog.md](2026-11-28_backlog.md), worked one item at a time with a log

- [x] "delete all layers except for Default" deleted Default (user, 16:39; it was the latest 0.2.3): exclusions are read now, and an
  edit never acts on what was excluded. 12/12 new exclusion cases on three deciders (dev build; next release).

Carried over from the archived build checklist and the Nexiy plan of 2026-11-20:
- [x] **L6 / M7d** (B3, live 2026-11-28 on /tools/rhino-gh/install) website Mac install tab: `.env.local` is now on this PC, so `scripts/update-rhinogh-mac.mjs` can be run. Not yet confirmed live: check the Install section of nextra.studio/tools/rhino-gh with a Mac user agent.
- [x] **L7** (closed for this plan by the user, 2026-11-29; the real-Mac run is a separate future task) first run on a real Mac (smoke test in `mac/README.md`). Blocked: needs a Mac. Mac builds and PortScan re-checked 2026-11-29 with all of today's changes: 0 errors, PASS.
- [x] **L9** Mac dialog detection written (B6, 2026-11-28: `MacDialogProbe.cs`, compiled + scanned, waits for the first real-Mac test, L7) and ~~one multi-targeted host project~~ done (B5, 2026-11-28: `src/` projects build `-f net8.0-windows` and `-f net7.0`; Windows outputs byte-identical).
- [x] (closed, the user's decision 2026-11-28: leave it) Nexiy keeps moving while Rhino is busy (B7): a second UI thread inside Rhino crashes Rhino's Python (bisected: a bare Eto window on its own thread is enough). Only way left: a helper program outside Rhino — the user's decision. The "crash on exit" was my Python restart line (C# exit: 0 crashes), not the plug-in.
- [x] MCP connectors in API mode: a small stdio MCP client in the plug-in (`McpClients.cs`), one `connector` tool in LLM mode (B4, 2026-11-28; tests 10/10 + 3/3, regression 239/239). Remote URL servers not yet.
- [x] `ops` through the MCP bridge (7th tool; 2026-11-28, regression 239/239). Ships with the next release.
- [x] Dev docs: a chapter on Nexiy and the assistant host side: [guide/09_nexiy_assistant.md](../guide/09_nexiy_assistant.md) (B2, 2026-11-28).

Done from the Nexiy plan (2026-11-20): panel grows out of Nexiy and shrinks back; pictures with markup; chat follows its end; one click opens the panel.


## Additional
(the user's notes; each is planned and logged in [2026-11-28_backlog.md](2026-11-28_backlog.md), worked one at a time; done
items move to "Done" above)

- [x] **U14** (done 2026-11-29 as step F of Decision framework v2: seven new functions, documented in dev/guide/03_tools.md;
  13 graded requests pass 12–13 / 13 on three deciders; regression checked) (left over from the user's U2 list; U2 did the first 12 and the rest was never planned) Rhino: boundary surfaces as
  facade walls of a slanted building · clipping plane at 4 m / on a slanted plane · camera perpendicular to the selected surface ·
  top view only · render view · connect the building's lines (tolerance gaps) · centreline from a brep · IFC breps into a
  structural model (lines, surfaces, grids). nextra.design list (IP200, end releases, loads, analysis, optimisation, CLT / studs,
  PDF plans): these belong to nextra.design, not RhinoGh; kept here so they are not lost.
- [x] **U15** (done in framework v2: speed steps, small model gpt-6-luna, narrower decisions; p90 2.3 → 1.7 s) (user, after U13) decision api style, speed also matters so do not or get that and paralle l somehow if can make use of it the nto make it accurate and fast thats great.
- [x] **U16** (done 2026-11-29: the cause on this PC was Windows' mute switch on at 94 % volume; the old message pointed at the
  volume. Settings > Voice now has a microphone list, a Test with a live level, and an Unmute it button when Windows' switch is
  on; tested with the real microphone. Please try Settings > Voice > Test once) (user) microphone problem settled down well? last time did not work cuz of issue saying microphone soulnd is not or so on even though setting is not wrong. and try to seutp based on what it error says but not possible.
- [x] **U18** (done in framework v2: no word rules left; decisions, group first then deeper; checked on three deciders) (user, 2026-11-29) make use of decision api a lot: "all" decided by the decision API, many objects grouped and
  chosen group first then deeper, no keywords; framework refactor with a performance review every time to decide if it is
  really better. (Plan: [2026-11-28_backlog.md](2026-11-28_backlog.md) U18.)
- [x] **Decision framework v2** (user, 2026-11-29: "make a better framework of the decision api with U14, U15, U18 considered
  together"): U14 + U15 + U18 as one plan (item 15 in the backlog): shape by decisions instead of word rules, group first then
  deeper for every long choice, a narrower decision before a chat model, speed, then U14's new functions on it; every step
  measured and kept only if better. Done 2026-11-29: A–G all done (F = U14; 66 one-off: 64 / 62 / 62, from
  63 / 59 / 60 before v2). Details: [2026-11-28_backlog.md](2026-11-28_backlog.md), "Stopped here".

- [x] (done 2026-11-29 as "Your own functions", backlog item 16: a folder of Python functions with a header template, off by
  default, LLM mode uses them by their cost; rhino_python_util/functions has six wrappers; website page drafted, not published)
  (answered 2026-11-29, measured: no, F was written new. The util is far better for structural models: members split at
  nodes, true mid-surfaces, levels. But it read sketch objects too. Recommendation: hybrid; waiting on the user: ship the util
  inside the public plug-in, or keep it separate. See backlog "rhino_python_util against the new functions".) did you refer to "C:\Users\tatsu\OneDrive\Digitalization\nextra.zero\rhino_python_util" to make severa new tools? if current tool is better then keep it tell me how its working and if the util pyhon is better restrucure or hybrid approach or so on. noticed currnt exampoe not include surface center surface extraction or soo n on fre form or normal planar srf.i mean no need to prep rigid function one function todo but some fundamental function give them so that can use to do stuff. elgonomic style of structural engineering software keybouard layered keyboard style and can do any operations from there, which is amazing.

- [x] (done 2026-11-29, backlog item 17: Settings > Connection > CLI shows install and sign-in steps with Copy, a Test button,
  and errors read into what to do plus the CLI's own words; the Test found Gemini CLI mode broken by Gemini CLI 0.41, now fixed;
  Codex / Claude Code / Gemini CLI tested OK) cli setup case or these things teaching well to user how to setup and need login as well ther eright? all these stuff? well? and return error dclearly what to do if not ?


- [x] (done 2026-11-29: the cause is Windows' mute switch, on at 94 % volume, for the default microphone; hands-free now says so
  in the chat with an **Unmute it** button (and Settings > Voice > Test has it too); the message no longer points at the volume.
  Tested with the real microphone) ![alt text](image-2.png) microhpone shit.



- [x] (done 2026-11-29, backlog item 18: Voice tab "Stop after silence" (default 2 min) and "wake on Nexiy" (off by default;
  asleep, only the first 2 s of a phrase are sent, to hear the name); tested with a fake microphone in Rhino) one more refactor, microphone keep on right, so add cutoff time if silent for few times and cutoff and is it possible to add if user say nexiy and wakeup and it will start microphone. when auto microphone is on then. apply or cancel undo also allow text or voice base as well. (done 2026-11-29, backlog item 21: say or type apply / cancel / undo; decided by the decision API, 36/36 on three deciders; tested in Rhino) 

- [x] (fixed 2026-11-29, backlog item 19: the plug-in started Nextra Design's server in a way its current version cannot run, so
  the connector was always "unavailable"; it now starts by its own entry point, and an LLM request used its tools) nextra.desing skill not working at all. The current model contains 93 structural member lines and 16 grid lines, spanning about 6.66 × 2.53 × 2.09 m. It’s isolated to the Structure layers; I can’t verify member strength or deflection because the Nextra Design connector is unavailable.

How it was decided · 0.00 s · decision API only
2 tool calls · 10.5 s · gpt-6-luna
This is not structural model at all.

You’re right—I mislabeled it. Those 93 member lines and 16 grid lines are only geometric linework, not an analytical model with structural properties, supports, load cases, or design checks. The Nextra Design connector is unavailable here, so I can’t turn it into or verify a true Nextra model right now.

1 tool call · 6.0 s · gpt-6-luna
read_skill
read nextra-design
Can you make the structure next to design model?

I checked: the file currently contains only the 109 structural line objects; the reclaimed-timber and forged-steel design layers are empty, so there’s no design model to place the structure beside. I haven’t duplicated or shifted the linework, since that would only create a second copy of the lines—not a structural model beside the bridge design.

5 tool calls · 16.4 s · gpt-6-luna


- [x] (done 2026-11-29, backlog item 20: a Stop button while working (and Esc anywhere), which now really stops (2.5 s);
  sleep counts only phrases with words, so background noise no longer keeps it awake) sleep not really working well?
and no cancel button voice and also normally chat case if user want to cancel stop then?

- [x] (done 2026-11-29, backlog item 22: never the same question twice: an answer it cannot match goes to the chat model, which acts or
  asks one narrower question quoting the answer; the chat model no longer guesses which layer, it asks) improve the quick mode not ask same question again again to user, it happen before which layer then user said layer which include sturcre in name but then ask back which layer same quetion really annoying and bad.



## Decision API (the user's notes, 2026-12-01; worked first)

The user's full notes with the reference text are kept in the private assistant repo. Plan: Quick mode is rebuilt as a
**geometry compiler** (the decision API decides the meaning, the plug-in computes the geometry). Items, from the user's test of 0.2.6:

- [x] (2026-12-01: `set_material` / `layer_material` take "from context": each object's material from its layer and name, neutral
  when nothing tells, said in the reply; physically based materials; a value chosen below 50 % is said as a guess; two readings
  that differ only in a material are no longer merged; live-checked) **Material that makes sense**: "add material so the render looks realistic" put white plaster on one object, and a second
  reading said timber; a weak reading passed. Materials from the object's name / layer / role, a neutral preset with the
  assumption said when nothing tells.
- [x] (G6 dev L3: "create a point" makes one at the origin and says so, 0.5 s) **A point at once**: "create a point" asked for values; it should just place one (at the construction plane's origin) and say so.
- [x] (2026-12-01, Quick v6 = a geometry compiler: the whole sequence right, each step 0.5-0.8 s, no chat model; failures show
  "Failed"; measured in G6, see below) **A sequence on a 2 m × 2 m surface** (each should take about 1 s, no chat model):
  - "make 2m x 2m surface" made a rectangle curve, not a surface;
  - "at each corner add points" went to the chat model (24 s);
  - "extrude the points downwards 1m" said Done, then "nothing extruded (curves needed)": an error must show as failed, and
    points swept along a vector are lines;
  - "move these 4 points downwards and create line between" moved them, then made an unrelated line at the origin;
  - "create vertical lines 4 lines" made one horizontal line;
  - "create line from selected points to above 1m" needed the chat model (5 tool calls).
- [x] (2026-12-01, panel switch beside Quick / LLM and Manual / Auto; Quick's menu and the chat model follow it) **Rhino / Grasshopper / Auto** switch in the panel (default Auto), so a request meant for Rhino does not end up in Grasshopper.
- [x] (2026-12-01) **No step limit** for the chat model ("say go on" after 14 steps, and the token cut-off, removed; Stop still stops).
- [x] (2026-12-01, one soft paragraph in the chat model's instructions) **Grasshopper: native components first**: when asked to build in Grasshopper, prefer native components over Python / C#
  script components, and explain a little (said softly, not as a rule).
- [ ] Rhino now has its own AI: the assistant should not compete with it but use the decision API well (fast, exact, typed operations).
- [ ] Recreate the framework better: many more useful operations (geometry: construct / decompose / evaluate / transform /
  combine / collections), each working on one object or many, composable, quick.
- [ ] do bench mark with the nextra-agent example benchmarking as well.
- [ ] way more tools from the reference mcp gitrepo or rhinoai repo or so on to make it accurate right?
  (2026-12-01, the user: these operations for the decision API only for now; RhinoGh's main tools are thought through together
  later.) Added for the assistant only: the geometry operators the survey found useful (place at points, pipe, loft, revolve,
  sweep along a rail, project, split, intersect, section, offset, cap, boolean, polar array, divide by spacing, faces, border,
  control points, closest point, curve through points) and RhinoAI's viewport functions (zoom, set camera, named views, save).
  MCP clients do not see them. Measured: see the G6 results below.
  (2026-12-01, a capability audit: does Quick pick the right operation and feed it the right objects, made FROM existing
  geometry.) Added for the assistant: `dup_border`, `dup_edge`, `divide_curve` (a count or a spacing), `silhouette` (the
  outline from the top, at the underside), and the geometry program's `outline` and segment midpoints. Fixed: the program's
  `edges` gave nothing for a closed solid; "duplicate the border" was copied 1 m up; joining one curve failed. The audit went
  from 20 to 26 of 26 (explode, DupBorder, DupEdge, corner / end / middle points, intersections, divide, offset, extrude,
  loft, pipe, planar surfaces, a shape at each corner, silhouette, join, two-step requests). Then an independent set of 30
  (written by another model, Rhino command names and free wording) went from 12 to 24 of 30, with `extract_faces` (ExtractSrf
  top / bottom / sides) added and the objects fed to each step fixed: a step after DupBorder / DupEdge / ExtractSrf acts on
  what was made, a named object is the source ("Plate's corners"), the kind the words name must be among the targets ("the
  circle"), "keep …" / "no helper dots" are conditions, not steps, straight edges are lines, copies do not take the source's
  name. A general held-out set of 60 stayed the same (47 → 48). Open: three-step requests that need two linked results
  (copy, then loft between the original and the copy), "the L" for a polyline.
  Also added (the user's questions, 2026-12-01): `extract_points` (ExtractPt: vertices, control points, cloud points, curve
  ends; no doubled points) and `set_point` (SetPt: x / y / z to a value; curves, points, meshes and surfaces are flattened,
  solids moved, and an object that flattening would collapse is moved instead; only the axes the words name change).
  Probe: 5 of 5 through Quick.
## Additional architecture (the user's note, 2026-12-01; plan only, not implemented)

- [ ] Restructure RhinoGh, looking at McNeel's RhinoAI and the community Rhino MCP servers: which tools they have, which are
  worth taking over (useful ones only: more is not better), and the architecture. Plan first, worked deeply; no code yet.
  Plan written 2026-12-01 for review: [2026-12-01_architecture-restructure.md](2026-12-01_architecture-restructure.md).


# BUg
- [x] ![alt text](image-3.png), maybe privous push? right side and chat model can not select even cli setup alread y for claude tho.![alt text](image-4.png)
  - Fixed 2026-12-01 (assistant panel, installed in the 0.2.6 package):
    - Header: the switch row now wraps, and the decider/chat chips move onto their own line instead of being squeezed at the right edge.
    - "Chats with" now also lists each installed CLI as "Claude (CLI, no key needed)" and so on. Choosing one switches LLM mode to that CLI; decisions keep using the Jev API key. A note under it says who decides and offers a way back to API chat.
    - Still to check: close and reopen the panel in Rhino and confirm both. The CLI appears only if Claude Code is on PATH, the same detection the Connection page uses.
- [x] 0.2.7: "mirror the curve copy" → *Something went wrong: process is not defined*. Fixed in 0.2.8 (debug switches now read the environment safely inside the panel).
- [x] 0.2.7: "mirror" right after a change → *Undone.*; other requests sometimes undid the last change too. Fixed in 0.2.8: undo, apply, discard and "correct the last action" happen only when the words say so (*undo*, *take that back*, *yes / apply*, *no / cancel*, *no, the other one*, *200 instead*, *I meant …*).
- [x] "create two curves" → one line. Fixed in 0.2.9: a count the words give for new objects is kept (the rest made beside the first, said as an assumption).
- [x] 0.2.9: "create 4 layers with different colours" did not work well (it recoloured the existing layers). Fixed for the next release: the words create layers, so it makes them; a count of new layers without names makes that many ("Layer 01", "Layer 02" …, never a taken name), and "different colours" gives each its own colour.
- [x] (fixed in 0.2.9: "another … somewhere else" lands beside the existing objects) "Can you make another line on the different location?" → the line is made at the default place again (from the origin, 1 m along x), on top of the earlier one. "Another … somewhere else / a different location" should not land where earlier objects are.
- [x] 0.2.10: "create a point 0,0,0", "create point 10,0,0", "create line between" → a line from (10,0,0) to (10,0,0), after
  6 s. Quick knew only its last action, not the history. Fixed in 0.2.11 (also: the conversation so far, every object of a
  request remembered, "add points at A and B" makes both):
  - the model listing now gives the order objects were made in (by any command, also typed in Rhino) and Rhino's recent
    command history; "between them", "the last two", "those" find the newest objects;
  - a line from a point to the same point is refused;
  - "between" means through two or more things;
  - "the last two points" names existing points, not two new ones;
  - a second reader that fails for good (no credits, no key) is skipped for 10 minutes instead of waited for.
  Checked on a test instance: the sequence above, and three points made with Rhino's Point command followed by "connect the
  last two points with a line" / "draw a line between them".
- [ ] "a line from the first point to the newest one": first / newest in the order things were made is not understood yet
  (the reading takes the centre of all the points).

