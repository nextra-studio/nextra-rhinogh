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
## Backlog (open) — live plan: [2026-11-28_backlog.md](2026-11-28_backlog.md), worked one item at a time with a log

- [x] "delete all layers except for Default" deleted Default (user, 16:39; it was the latest 0.2.3): exclusions are read now, and an
  edit never acts on what was excluded. 12/12 new exclusion cases on three deciders (dev build; next release).

Carried over from the archived build checklist and the Nexiy plan of 2026-11-20:
- [x] **L6 / M7d** (B3, live 2026-11-28 on /tools/rhino-gh/install) website Mac install tab: `.env.local` is now on this PC, so `scripts/update-rhinogh-mac.mjs` can be run. Not yet confirmed live: check the Install section of nextra.studio/tools/rhino-gh with a Mac user agent.
- [ ] **L7 / B8** first run on a real Mac (smoke test in `mac/README.md`, now with a dialog step): **blocked, needs a Mac**; everything for it is ready (Mac build, scan, package).
- [x] **L9** Mac dialog detection written (B6, 2026-11-28: `MacDialogProbe.cs`, compiled + scanned, waits for the first real-Mac test, L7) and ~~one multi-targeted host project~~ done (B5, 2026-11-28: `src/` projects build `-f net8.0-windows` and `-f net7.0`; Windows outputs byte-identical).
- [x] (closed, the user's decision 2026-11-28: leave it) Nexiy keeps moving while Rhino is busy (B7): a second UI thread inside Rhino crashes Rhino's Python (bisected: a bare Eto window on its own thread is enough). Only way left: a helper program outside Rhino — the user's decision. The "crash on exit" was my Python restart line (C# exit: 0 crashes), not the plug-in.
- [x] MCP connectors in API mode: a small stdio MCP client in the plug-in (`McpClients.cs`), one `connector` tool in LLM mode (B4, 2026-11-28; tests 10/10 + 3/3, regression 239/239). Remote URL servers not yet.
- [x] `ops` through the MCP bridge (7th tool; 2026-11-28, regression 239/239). Ships with the next release.
- [x] Dev docs: a chapter on Nexiy and the assistant host side: [guide/09_nexiy_assistant.md](../guide/09_nexiy_assistant.md) (B2, 2026-11-28).

Done from the Nexiy plan (2026-11-20): panel grows out of Nexiy and shrinks back; pictures with markup; chat follows its end; one click opens the panel.


## Additional
(→ planned as U1–U5 in [2026-11-28_backlog.md](2026-11-28_backlog.md), worked one at a time; progress is logged there)
- [x] (U4, done: speech to text OpenAI / Gemini with a microphone button, providers mixed by role incl. CLI + decision key, clear connection in use; tests 6/6, screenshots in docs/img/assistant) add transcribe gpt and gemini option and when its selected or setup then microphone mark comeup and usre can use it as well. and because of this is it possbile to mix so transcribe is gpt and decision is jev and chatmode is claude or so on? so setting panel need to be changed well ui cuz now also not really clear cli and apikey tab and the current tab is the selected but its not really clear now. fix
- [x] (U1, done) when close the chatpanel then conv is gone, but keep it and once user + then all finish and reset plz. → closing hides the panel now; the chat and memory stay; + resets (test 5/5).
- [x] (U3, done: typed names with suggestions, checked on change, clear errors, models shown in the header; test 4/4) model name input part user can select defalt but its always changing so usre can also put string from the website or whatever and it should work well as well. the model name strings. and current model picking is notreally clear, fix that. if user put something whihc is not correct string or cli then the model is not there then retur nthat error in a clear way and say to user what to check what to do well.
- [x] (U5, done: chat-model fills start with the decision, defaults instead of a chat model when "not said" is likeliest; slow tail shorter, same scores; first request after a Rhino start 19.5 s → 0.8 s: the Grasshopper catalogue is read only once Grasshopper runs) desiion api, can consider parallel exexution or decision to speedup?
- [x] (U2, done: 12/12 on OpenAI, U12 fixed for Jev / Gemini with the new `level_to`; materials, "every layer a different colour / material", polyline into lines) check decision api with these examples as well:
    - delete all layers except for one
    - create a layer
    - put material to the layer
    - all layer should have differnt material
    - all layer should have differnt colour
    - move point
    - selected polyline into line
    - make this surface into planer
    - make timber skyscraper
    - select all vertical element
    - free form surface create
    - move the all control points so that all the walls and columns end align at z=0
    - boundary surface to the slanted buidling as facade walls create.
    - cut this building at 4m (clipping plane)
    - camera move to perpendicular to the selected surface
    - show top view only
    - show render view
    - clipping plane to the slanted plane.
    - connect all the lines of the building(assuming few cont acutally connected well beam column or so on tolerance issues as well)
    - get centerline from brep
    - from ifc added model (brep) into struurral model line and surface plz. with grids.


    nextra.design
    - assing IP200 to all polyline
    - assing material to polyline
    - select member with IP200
    - select member with end release pin
    - change all beams end release into pin
    - run anlaysis and find select the critical member
    - add member to make the strucure rigid, just one member to optimize the strucure
    - optimize all the member sections
    - add load dl1kpa sdl 2kpa ll1.75kpa
    - add wind load in 0 and 90 degree
    - add snow load on roof
    - add support at the bottom of the columns
    - create studs wall and run analysis and find the deflection, 3 storey studs wall
    - create clt walls 10m and find optimal thickness of the clt
    - floor timber deflectin and vibration check well all and make section that pass these
    - make section that pass only uls
    - from floor plan and elevation pdf(find some example online), assing add columns beams walls reasonable one and assing material seciton and do seciton optimzation timber case and rc case then compare mki.
    - from floor plan pdf, create exact strucurla model and run analysis nad optimzatio nas well.

- [x] (U6, done: the microphone never stays silent (silence / empty / errors said), live level; Voice mode: push to talk or hands-free with Silero VAD (local), each spoken request shown and sent; spoken numbers become digits; tests 6/6 + 2/2) voice mode still seems not working well: and my recocomendation, user can setup push to talk or automatic mode:![alt text](image.png)
- [x] (U7, done: settings is its own page with ← Chat, an "In use now" card (connection, who decides / chats / transcribes, models), tabs Models · Connection · Voice · Nexiy · Skills; the connection views only show, "Use …" switches; test 9/9) still the ui of setting is really bad make one more tab used model or so then inside two tab cli and api key so that it will beocme clear and now when setting view is open user do not know how to go back to the chat, since top part keep showing always same htings ui can you improve that well, user experince consider more and more. problem is that top showing llm or quick or these things always shown even in setting page which is really wired. 
- [x] (U8, done: one small chip per provider with its jobs, the mode's job highlighted, models on hover) now top right showing gpt or used model right, can you change better way still want to show which is used for what well, can you better small is fine tho.
- [x] (U9, done: send at once on/off, pause 0.6-2.5 s, sensitivity, noise suppression / echo cancellation / automatic volume) detail setting of voice also add plz in setting like auto sending stuff how long pose and so on. and if use noise isolation or these things.
- [x] (U10, done: gpt-transcribe and gemini-3.5-transcribe, the providers' own speech-to-text models, checked on their docs and with the keys; ~1-2 s) model is worng transcribe model should be right? not flash model or so right.![alt text](image-1.png). check website in detail which and string of model names gemini and open ai both.
- [x] (U11, done: docs/assistant-how-it-works.md, live on nextra.studio/tools/rhino-gh/docs/assistant-how-it-works) made whole assistant decision api style doc? all framework in detail plz. including the setting of cli api and also voice one.

- [ ] still decision api not perfect? Hi! Tell me what to change in Rhino or Grasshopper.

How many objects are there?
Delete the empty layers
Move the selected 1 m up
Add a Divide Curve in Grasshopper
assign maerirl to all layers

Which material should I assign to all layers?

How it was decided · 17.15 s · decision + chat model
decided
function unsure: layer_material / ask_model / set_material
route · p 0.55 · gpt-6-luna · 1297 ms
small model
function = layer_material
route · gpt-6.1-terra · 2218 ms · the decision model was unsure (layer_material 0.55, under 0.6)
decided
layer not said · material not said
slots · p 0.64 · gpt-6-luna · 1372 ms
decided
layer = not said
slots · p 0.63 · gpt-6-luna · 266 ms
small model
layer = all layers · material = concrete
slots · gpt-6.1-terra · 3699 ms · not in the request: layer, material
large model
layer = All layers · material = concrete
slots · gpt-6-luna · 6502 ms · the small model was unsure
you
asks: Which material should I assign to all layers?
slots · gpt-6.1-terra · 1675 ms · the chat models were unsure of layer, material
you decide

Which layer should receive the material: Default, Columns, Beams, or Slabs?

How it was decided · 5.54 s · decision + chat model
decided
function unsure: layer_material / ask_model / set_material
route · p 0.55 · gpt-6-luna · 1297 ms
small model
function = layer_material
route · gpt-6.1-terra · 2218 ms · the decision model was unsure (layer_material 0.55, under 0.6)
decided
layer not said · material not said
slots · p 0.64 · gpt-6-luna · 1372 ms
decided
layer = not said
slots · p 0.63 · gpt-6-luna · 266 ms
small model
layer = all layers · material = concrete
slots · gpt-6.1-terra · 3699 ms · not in the request: layer, material
large model
layer = All layers · material = concrete
slots · gpt-6-luna · 6502 ms · the small model was unsure
you
asks: Which material should I assign to all layers?
slots · gpt-6.1-terra · 1675 ms · the chat models were unsure of layer, material
decided
layer not said · material open
slots · p 0.42 · gpt-6-luna · 188 ms
decided
layer = not said
slots · p 0.60 · gpt-6-luna · 202 ms
small model
material = concrete · layer = all layers
slots · gpt-6.1-terra · 3127 ms · not in the request: layer; the decision could not choose: material
you
asks: Which layer should receive the material: Default, Columns, Beams, or Slabs?
build · gpt-6.1-terra · 1883 ms · Which the layer? (Default, Columns, Beams, Slabs)
all

Could you tell me Which the layer? (Default, Columns, Beams, Slabs)?

How it was decided · 7.91 s · decision + chat model
decided
function unsure: layer_material / ask_model / set_material
route · p 0.55 · gpt-6-luna · 1297 ms
small model
function = layer_material
route · gpt-6.1-terra · 2218 ms · the decision model was unsure (layer_material 0.55, under 0.6)
decided
layer not said · material not said
slots · p 0.64 · gpt-6-luna · 1372 ms
decided
layer = not said
slots · p 0.63 · gpt-6-luna · 266 ms
small model
layer = all layers · material = concrete
slots · gpt-6.1-terra · 3699 ms · not in the request: layer, material
large model
layer = All layers · material = concrete
slots · gpt-6-luna · 6502 ms · the small model was unsure
you
asks: Which material should I assign to all layers?
slots · gpt-6.1-terra · 1675 ms · the chat models were unsure of layer, material
decided
layer not said · material open
slots · p 0.42 · gpt-6-luna · 188 ms
decided
layer = not said
slots · p 0.60 · gpt-6-luna · 202 ms
small model
material = concrete · layer = all layers
slots · gpt-6.1-terra · 3127 ms · not in the request: layer; the decision could not choose: material
you
asks: Which layer should receive the material: Default, Columns, Beams, or Slabs?
build · gpt-6.1-terra · 1883 ms · Which the layer? (Default, Columns, Beams, Slabs)
decided
layer open · material open
slots · p 0.53 · gpt-6-luna · 519 ms
decided
layer = Default
slots · p 0.52 · gpt-6-luna · 273 ms
small model
layer = all · material = concrete
slots · gpt-6.1-terra · 4095 ms · the decision could not choose: layer, material
you
asks:
build · gpt-6.1-terra · 2922 ms · Which the layer? (Default, Columns, Beams, Slabs)