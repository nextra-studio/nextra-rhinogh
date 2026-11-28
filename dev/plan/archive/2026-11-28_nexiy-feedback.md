# Plan: Nexiy feedback round (2026-11-28) — finished, archived

> Done the same day (dev build, not released). The one open item it found is carried in [STATUS.md](../STATUS.md).

The user tested 0.2.2 in Rhino. This plan collects the five points, what happens today and why, and what changes.
Planned on 2026-11-28 and **implemented the same day** (status per item below; measured in section D). The assistant's front end is closed source, so the front-end
items are described by behaviour here; the detailed plan is in the private repo `nextra-assistant-rhino`
(`plan/2026-11-28_quick-memory-plans-handover.md`). Host, engine and bridge items are in full here.

## The user's words

1. "still quick one is not really working well for several work lets say i asked create 4 layers name 01,02,03,04 or whatever then it created one layer and stopped. can you improve better plz."
2. "not really well remember privous operation or previously created objects so not really working well on that concequtive task." Example: *make 100x100x100 cube* → done (0.82 s, decision API only). *make another same size box next to it* → "copy … how large and which way?" (0.31 s). Answer *1000* → copied by 1000 mm in x (2.40 s; a small chat model had to guess which object).
3. "way more improvement of decision api smart way better architecture? or if not enough info or so then automatically get more relevant info from viewport or whatever works? like more like autonomous automatic architectuere"
4. "after handover all the things will be done without decision api right? still can integrate to speedup or better not since commucncication cost?" Example: *create freeform mesh* → handed over (0.49 s), the chat model made it with one Python run (15.9 s).
5. "always once it gets sleep or whatever then need to double click to open not one click, is it on purpose?"

Follow-up decisions (2026-11-28): several items must be handled **by structure, not by adding keywords**; memory and handover must **not let tokens grow** with the session; the assistant should **resolve from the model before asking**, by a fixed, rigorous order.

## What happens today, and why

| # | Today | Why |
|---|---|---|
| 1 | one layer made | `add_layer` takes one name; Quick reads "the same change on many things" as one change; one request → one function call |
| 2 | "next to it" asks for a distance | Quick keeps no record of earlier turns; "it" means only the selection; the objects' sizes are not in what the decision model sees; a number never said cannot be chosen |
| 3 | missing value → question at once | the ladder is decision model → chat model → ask; it never looks at the model or earlier turns first |
| 4 | handover = full chat agent with the raw text | what Quick decided (likely functions, values) is dropped; the decision API is not used after the handover — that part is right (see below) |
| 5 | first click after sleep does nothing | **not on purpose.** Sleep is only the face. Likely the first click only activates Nexiy's window (Rhino not in front; nothing handles the activating click). To confirm first (step N1) |

**Answer to 4:** after a handover the chat model works alone with the typed functions (`ops`), `query`, Python and `gh_edit`.
Calling the decision API inside the chat model's loop would add a round trip per step and save nothing: the chat model already
chooses well when it has few, typed functions. The decision API is used *before* the loop (route, shape, plan), and the handover
will pass on what it decided.

## Planned changes

### A. Engine (this repo, hot-reloaded)
- [x] **A1 Batch run:** `ops {action:'run', calls:[{fn, args, targets}, …]}` runs N calls as **one checkpoint, one undo step**, and replies per call (made / failed + why). Generic: no function needs its own list argument.
- [x] **A2 Sizes in `ops elements`:** bounding-box size (and centre) per object, compact (rounded to the model unit), so "same size" and "next to it" have values.
- [x] **A3 Place beside:** `copy_next_to` (and `move_next_to`): direction (+x, −y, up …) and gap (default 0); the offset is worked out from the bounding box. "Next to it" then needs no number.
- [x] **A4 Last result:** the `run` reply already lists created / changed handles with their size (`+ r12 extrusion solid [A] 100x100x100 …`); the front end now keeps them instead of dropping them.
- [x] **A5 Layer paths:** `add_layer` / `set_layer` with `A::B` create the parent when missing (check; probably fails today).
- [x] Smoke cases for A1–A5 + `delete_layer` (added: delete one layer and its objects) in `test/assistant/ops_smoke.py`.

### B. Assistant behaviour (front end, closed source — details in the private plan)
- [x] **B1 Shape of a request:** every request is handled as *single*, *repeat* (same function, N value sets) or *plan* (different functions in order), by structure, not by keywords: the decision model's own "several changes / a task" outcome, a count with a plural noun, and a progression ("each … more than the one before") decide it. Lists are read by fixed rules (enumerations, ranges, counts, numbered names); a count without names gets exactly N names, checked. After applying: N made, or "made 3 of 4" with the reason.
- [x] **B2 Session memory with a fixed budget:** one compact entry per applied turn (function, values, objects made, sizes, checkpoint); last 3 in full, 4–10 one line each, older dropped (≈400 tokens at most); undone or deleted objects pruned. "It / that / the last one" with nothing selected = the last entry's objects; "same size / as before" = the earlier value.
- [x] **B3 Resolve before asking:** a missing piece is looked for in a fixed order — the words, the session memory, the selection, geometry (size, beside, on top; the object list now carries every object's size, so no separate read is needed), a small chat model — and only then one question; a question nobody can usefully answer (which function?) goes to the chat model instead. Every assumption is shown ("it = r4 (from the last request)"); objects picked by an unsure chat model become a proposal even in Auto. After applying: a batch says "made k of N", and a copy beside is checked not to overlap the original.
- [x] **B4 Handover with a token budget:** the chat model gets the request, what Quick decided, only the likely functions and the session memory; one short call when one function is enough, the full agent only for real tasks. Shorter agent instructions (functions as one line each, details and guides on demand), old tool outputs shrunk to a line.
- [x] **B5** A new message while Quick waits for an answer is taken as a new request when it is one.
- [x] **B6** Done messages show lengths in the model unit ("1000 mm in +x", not "1.000, 0, 0").

### C. Nexiy click (host)
- [x] **N1 Diagnose:** temporary log lines in `StatusDot.OnDown` / `OnUp` (`_dragged`, `AssistantPanel.IsOpen`); wait > 2 min with another program in front; click once. No `OnDown` → the click only activated the window; `_dragged` true → drag threshold; `IsOpen` true → a hidden panel was still open.
- [x] **N2 Fix** what N1 shows:
  - activation: answer the activating click (`WM_MOUSEACTIVATE` → activate *and* deliver) in `WindowsQuirks.cs`, with the Mac stand-in in `mac/MacPlatform.cs` (one behaviour on both systems);
  - drag: use the system drag size (about 4 px per axis) instead of 2 px in total;
  - hidden panel: `IsOpen` also checks that the panel is visible; a failed close clears the instance.
  - Also: at Playful / Chaos, clicks pass through Nexiy while it roams (for 8 s after any tool call). Show that in the docs, or let a click on the roaming Nexiy still open the panel.
- [x] **N3 Test:** real clicks with another program in front: `test/assistant/click_test.py` (4/4 pass: opens; brings an open panel to the front; closes when Rhino is in front; a 3 px wobble is a click).

### D. Measure (before and after)
- [x] **D1** New graded cases that run several requests in a row on the live test model, each applied before the next: several items (4 layers, 3 boxes, layers A, B and C), follow-ups (same size beside it, move it up 500, make it red, the same for the circle, 200 instead), handovers. Written once; a part is never tuned on, to show the fix is not keyword creep.
- [x] **D2** Score today's 0.2.2 on them first; then after B1–B6; plus the 66 existing requests per decider (OpenAI, Jev, Gemini).
- [x] **D3** Tokens per turn over a 20-turn session stay flat (memory + summary ≤ about 700 tokens).

### N1 result (2026-11-28)
Logged with `nexiy_debug` on: the first click **does** reach Nexiy while another program is in front (`down` / `up` logged,
`dragged: False`). The double click came from the panel: it was **open behind the other program**, so the first click closed
it (unseen) and the second opened it again. Fix: a click while Rhino was not in front, or while the panel is hidden, brings
the panel forward; plus the drag threshold (4 px per axis) and a close that never finished no longer blocks later clicks.
The user's Nexiy is at Chaos, where clicks pass through while it roams (documented in docs/assistant.md).

## Results (2026-11-28)
Measured on the live test model, every step applied in Rhino and graded by reading the model (26 sequences: 12 several-items,
10 follow-ups, 4 handovers):

| Decider | 0.2.2 | Now | Several items | Follow-ups | Handovers |
|---|---|---|---|---|---|
| OpenAI | 6 / 26 | **26 / 26** | 2 → 12 | 0 → 10 | 4 → 4 |
| Jev | 5 / 26 | **26 / 26** | 2 → 12 | 0 → 10 | 3 → 4 |
| Gemini | 2 / 26 | **26 / 26** | 2 → 12 | 0 → 10 | 0 → 4 |

- Final numbers: one clean run per decider on the final build (all 26 / 26), after a typed twist (`array_linear` `turn`), a list-position fix and a "choose a default" rule for the chat model.
- 66 one-off requests (OpenAI): 63 / 66, was 61. 20-request session: 20 / 20 applied, tokens per request about level
  (6,040 first five, 7,265 last five), memory at most 825 characters.
- 11 cases were held out; three of them were looked at while fixing, eight stayed untouched and pass for every decider.
- Engine: `test/assistant/ops_smoke.py` all pass; Nexiy: `test/assistant/click_test.py` 4/4; regression suite **239/239**.
- Also done after the first measurement: one short chat call with only the 1–3 functions that fit before the full agent; a
  check after a copy / move beside (the copy must not overlap the original); a progression goes to the chat model. The
  twisted-tower check was made strict and the results corrected (Jev 0.2.2: 5, not 6).

### New open item found while measuring
- [x] **A chat model's Python can freeze Rhino.** On the twisted-tower case, a chat model's script never finished (277 s+);
  Rhino's UI thread was blocked until the person closed Rhino. `run` times out the wait, not the script.
  Done for the assistant: every Python script its chat model writes runs under a time guard (a trace function stops it after
  90 s). Checked in Rhino: an endless loop under a 5 s guard stopped after 5.2 s and Rhino stayed responsive; the tower case and
  the other Python handovers pass with the guard.
- [x] Done later the same day: the engine's Python prelude has the same time guard for every client (config `run_guard_s`,
  default 120 s). → carried to [STATUS.md](../STATUS.md): one long native call (a huge boolean) still runs to its end.

## Order
D1 + D2 baseline → A1–A4 → B2, B3 (biggest effect on point 2) → B1 → B4–B6 → N1–N3 → D2 / D3 again → release notes, docs/assistant.md, journal.
