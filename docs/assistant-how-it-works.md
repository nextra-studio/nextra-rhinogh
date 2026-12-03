# How the assistant works

This page explains what happens between your request and the change in Rhino: how Quick mode decides, how it remembers,
when it asks, how LLM mode, CLI mode and the desktop apps work, and how voice works. For setting it up and the panel's
buttons, see [The assistant](assistant.md).

Contents:

- [Three ways to connect](#three-ways-to-connect)
- [Quick mode: step by step (0.2.14)](#quick-mode-step-by-step-0214)
- [Quick mode: the planner and the chain of decisions](#quick-mode-the-planner-and-the-chain-of-decisions)
- [The shape of a request: one change, a list, or several steps](#the-shape-of-a-request-one-change-a-list-or-several-steps)
- [Memory: "it", "the same size", "next to it"](#memory-it-the-same-size-next-to-it)
- [Before it asks you](#before-it-asks-you)
- [LLM mode: a chat model with every tool](#llm-mode-a-chat-model-with-every-tool)
- [CLI mode and the desktop apps](#cli-mode-and-the-desktop-apps)
- [How it was decided](#how-it-was-decided)
- [Voice](#voice)
- [Connectors and skills](#connectors-and-skills)
- [Measured](#measured)
- [Good to know](#good-to-know)

## Three ways to connect

| Way | Who thinks | Quick mode | LLM mode | You need |
|---|---|---|---|---|
| **API keys** | the providers, with your keys | a decision model (OpenAI, Jev or Gemini) | a chat model (Claude, OpenAI or Gemini) | one or more keys |
| **CLI** | your own AI command-line tool, on your subscription | still a decision model (needs a decision key) | Claude Code, Codex or Gemini CLI | the CLI installed and signed in |
| **Desktop app** | Claude or ChatGPT on your desktop | – | – | the NextraRhinoGh plug-in in that app |

Each job can come from a different provider: for example Jev decides, Claude chats and OpenAI transcribes. The panel shows the
mix at a glance next to Quick / LLM ("Jev decides", "Claude chats", "OpenAI voice"), and in full in Settings under **In use
now**.

## Quick mode: step by step (0.2.14)

Every request in Quick mode goes first to a loop of small decisions:

```
 your request + what earlier requests made + the commands you typed in Rhino
    │
    ▼
 1. Steps        the request split into steps
    ▼
 2. Plan         ONE decision: the kind of every step
    │            create · move/copy · place · set · delete · view · geometry operation · question
    │            a step none of these can do ─────────────────────────────┐ (nothing changed yet)
    ▼  for each step                                                   │
 3. Look         the model as a numbered list; the code works out what  │
                 the words can mean: the lowest / middle / newest,      │
                 "it", an object's corners and centres, a direction     │
 4. Decide       ONE decision: only that kind's questions               │
                 (which objects, how far, which corner, …)              │
 5. Act          Rhino makes the change and looks again                 │
    │                                │                                  │
    ▼ all steps done                 ▼ stuck: everything is undone      ▼
  one undo step                    the request goes to the planner below, then to the chat model
```

- The decision model only picks among choices the code lists; it never makes up an object or a number.
- Each decision takes about 0.15–0.2 s. On our 90 test requests the loop finished 67 itself (65 right).
- A question (*how big is the table*, *how far apart are A and B*) is answered from the model, and nothing changes.
- The objects keep their numbers for the whole request, so *the copy* and *the original* never get mixed up.

What the loop hands on goes to the planner described next.

## Quick mode: the planner and the chain of decisions

**The planner reads the whole request at once, imagines, then acts:**

1. **Code lists the options from your words and the model:**
    - the groups you might mean (layers, types, names, the selection, what the last request touched);
    - the positions within them (westmost, 2nd from the west, top, middle);
    - the numbers you said, in the model's unit;
    - sizes, spacings and points of the objects you name.
2. **One round of decisions picks among them all at once:** the function, the objects, every value, and how many steps.
   The same decision model reads it a second time with the options in reverse order.
3. **The best readings are imagined on a copy of the model.** If the two readings agree, it acts. If they differ, the
   decision model compares what each would do and picks one.
4. **It applies (Auto) or proposes (Manual) as before.** A change of several steps is one batch and one undo.

It does not ask: what your words leave open is guessed from the model and said back ("assumed: …"). You correct it in your
next message: "a bit more", "200 instead", "no, the top one", "undo that". Column grids, floor slabs and frame buildings are
workflows: what you don't say takes a default (3 × 3 bays of 6 m, a 3.5 m storey, 300 columns, 250 slabs).

The chain of decisions below still answers a list of three or more items, your answer to one of its questions, and anything
the new reading finds no way for. LLM mode, pictures and voice are unchanged.

Quick mode uses a **decision model**: OpenAI's Decisions API (`gpt-6-luna`), Jev (`jev-latest`) or Gemini Decision
(`gemini-decision-1`). A decision model writes no text. It returns probabilities for fixed choices, in a few tenths of a
second. Quick turns your request into a change as a short chain of such decisions, over a menu of more than 60 typed Rhino
and Grasshopper functions (move, copy, array, layers, materials, boxes, column grids, Grasshopper components, …):

1. **What is it?** A change, a question about the model, or something open; which function makes the change (with many
   functions: the group first, then the function).
2. **Which objects?** Handles you name (r12), the selection ("the selected circle", "these"), what the last request made
   ("it"), or objects by layer, type or name ("the columns", "everything on Slabs"). With many candidates it goes from big to
   small: a layer or a type first, then the objects.
3. **Which values?** Each value is taken from your words:
   - numbers with their units ("500 mm", "6 m" in a millimetre model becomes 6000);
   - directions ("up" is +z, "in x");
   - names you give (layers, materials, Grasshopper components);
   - points you wrote ("at 0,0,0 and at 1000,0,0").

The decision model never makes up a number; it picks one you gave.

When the decision model is unsure, or a value is not in your words, that one piece goes a step up:

```
decision model  ->  small chat model  ->  large chat model  ->  one question to you
```

Only the open piece goes up, not the whole request. Values that only a chat model can give (a new name, for example) are
asked for at the same time as the decisions, not after them, so they do not add a wait. An optional value you did not
mention keeps its default (for a mirror, "replace" stays off; for a scale, the centre is the object's centre).

## The shape of a request: one change, a list, or several steps

Before it decides, Quick reads the **shape** of your request from its structure, not from keywords:

| Shape | Say for example | What happens |
|---|---|---|
| **One change** | *move the selected circle 500 mm up* | one function, one call |
| **A list**: the same change for several items | *create layers 01 to 04*, *add layers A, B and C*, *circles of radius 250 at 0,0,0 and at 1000,0,0*, *make 4 layers* | one call per item, all in **one undo step**. Lists are read as written: enumerations (A, B and C), ranges (01 to 04, Level 1 to Level 5) and points; a count without names (*make 4 layers*, *10 slabs of 2 × 2 m*) is planned: a chat model writes the steps, one per item |
| **Several steps** | *make a box, copy it 2 m up and put both on a new layer Stack* | a short plan, each step one function, built in order on what the step before made; **one undo step** for all |
| **All but some** | *delete all layers except Default*, *hide all layers apart from Slabs* | the list of the others; what you left out is never touched |
| **Each its own** | *give every layer a different colour* (or material) | one call per layer, each with its own value |
| **Open work** | *a freeform mesh*, *a twisting tower* | handed to the chat model (LLM mode's agent) |

After a list or a plan the result is checked: "made 3 of 4" says which one failed and why, instead of a silent miss.

## Memory: "it", "the same size", "next to it"

Quick keeps a short memory of what each request did: the function, the main values, the objects it made or changed and their
sizes. It is small on purpose (the last three requests in full, a few more in one line each, older ones dropped), so long
sessions stay fast and cheap. Objects you deleted drop out of it; **Undo** removes that request from it.

- **"it", "that", "the last one"** mean what the last request made, unless you say *selected*.
- **"the same size", "the same as before"** take the value from the earlier request.
- **"next to it", "beside it", "on top of it"** are worked out from the objects' sizes: *make another same size box next to
  it* places the copy beside the first with no number needed, and the result is checked for overlap.

What it assumed is written under the answer, for example *size from r4 (100 × 100 × 100), placed +x beside it*.

## Before it asks you

A question costs you time, so Quick looks for the answer itself first, cheapest first, and stops at the first sure answer:

1. your words;
2. the memory (the last objects, earlier values) and the selection;
3. the geometry (sizes, "next to", "on top of");
4. a small chat model, then a larger one, given only the open piece, the memory and the list of objects;
5. **one question to you**, naming exactly what is missing ("How far apart, in mm?").

If a chat model had to pick the objects and was not sure, the change is shown as a proposal (**Apply** / **Discard**) even in
Auto mode, with a note to check them. When you reply to a question, your reply continues the same request and keeps what
was already decided; if your reply is a new request instead, the question is dropped.

## LLM mode: a chat model with every tool

LLM mode skips the decisions. One chat model of your choice gets the same tools the desktop apps use:

| Tool | What it does |
|---|---|
| **ops** | the typed function menu (the same functions Quick uses), one undo step per change |
| **query** | reads the model, the Grasshopper definition, the component list, the guides |
| **run_python** | Python in Rhino for what no function does, stopped after 90 s if it runs away |
| **gh_edit** | builds and edits Grasshopper definitions with a short line-per-operation notation |
| **read_skill** | reads an installed skill before work it covers |
| **connector** | a tool of another app you connected (see below) |

It works in rounds (look, change, check) for up to 14 rounds and a fixed token budget per request; it says how far it got if
it stops. Older tool results are shortened to one line, so a long task does not resend everything every round. The whole
request is **one undo**.

When Quick hands a request over (open work), the chat model gets a compact handover: your request, what Quick already
decided, the functions that fit best and the memory, not the whole conversation.

## CLI mode and the desktop apps

**CLI mode:** your own Claude Code, Codex or Gemini CLI does LLM mode's work with your own sign-in and subscription. It works
Rhino through NextraRhinoGh's MCP bridge, as the desktop apps do. Only NextraRhinoGh's tools (and connectors you added) are
allowed; your request goes in directly, never through a command line. Its steps appear in the panel as they happen. Quick
mode still uses a decision key from the API keys view.

**Desktop app:** you chat in Claude or ChatGPT on your desktop with the NextraRhinoGh plug-in installed there. The panel then
has no chat; Nexiy shows when they work in Rhino.

Switching: Settings → Connection. Its three views (API keys, CLI, Desktop app) only show; **Use …** switches, and the one in
use has a ✓.

## How it was decided

Every Quick answer has **How it was decided** under it, closed. Its label tells the short story: the time and either
*decision API only* or *decision + chat model*. Open it to see each step: what was decided (the function, the objects, each
value), by whom (the decision model, a chat model, a rule, or you), how sure (p 0.97), how long (ms) and why (for example
*named in the request*, *the request means what is selected*, *started with the route*).

## Voice

With speech to text on (Settings → Voice), a microphone button appears next to the text box.

- **Models:** each provider's own speech-to-text model: OpenAI `gpt-transcribe`, Gemini `gemini-3.5-transcribe`. Both answer
  in about 1–2 s. Any model name can be typed.
- **Push to talk** (default): hold the button while you speak, let go; or click to start and click to stop. The words land in
  the box for you to check and send. A ring around the button follows your voice while it records.
- **Hands-free:** click once and speak. A speech detector in the panel (Silero, running on your computer) hears where each
  request starts and ends; after a pause the words are shown as your message and sent. Listening pauses while Nexiy works and
  stops when you click again or close the panel.
- **Details** (Voice tab): send at once on or off (off: the words wait in the box), the pause that ends a request (0.6–2.5 s),
  the detector's sensitivity, and the microphone's noise suppression, echo cancellation and automatic volume.
- **Numbers become digits:** "one hundred by two hundred" is written 100 by 200, so Quick reads it.
- **When nothing is heard** it says so: a muted microphone ("the microphone is muted …"), silence ("Nothing was heard …"),
  or no words in the recording. On Windows only for now.

## Connectors and skills

- **Connectors** are MCP servers with tools from other apps. In CLI mode your CLI runs them; with API keys the plug-in runs
  them itself, starts one the first time a request needs it, and stops it when you change it or close Rhino. LLM mode sees a
  short list of their tools and asks for a tool's details only when it uses it, so many connectors do not slow every
  request. Quick mode does not use them.
- **Skills** are instructions LLM mode reads when a request needs them. Add them from a GitHub address, a file or by dropping
  one onto the panel.

## Measured

Our checks on 28 November 2026, on a test model in a live Rhino:

| What | Result |
|---|---|
| 66 one-off requests, Quick, OpenAI deciding | 63 right; typical 0.49 s, 9 in 10 within 2.4 s |
| the same, Jev deciding | 59 right; typical 0.32 s |
| the same, Gemini deciding | 60 right; typical 0.50 s |
| 42 multi-step sessions (lists, follow-ups, plans, handovers), OpenAI | 42 of 42 |
| the first request after Rhino starts (*make a 100 × 100 × 100 box*) | 0.8 s |
| speech to text (a spoken request) | OpenAI 0.6–0.9 s, Gemini about 2 s |
| next version, 100 fresh requests of every kind, Jev deciding (30 November) | 79 right (76 within 4 s), typical 1.8 s; the chain before: 59 (41 within 4 s) |
| next version, 24 fresh requests of several steps, Jev | 18 right (17 within 4 s), typical 3.0 s; the chain before: 19, all over 5 s |

Step by step (0.2.14, 2–3 December 2026, Jev deciding), 90 requests of every kind, many of several steps:

| Version | Right | Time |
|---|---|---|
| 0.2.12 (planner, loop for chains only) | 71 of 90 | |
| 0.2.13 (look-ups, geometry operations) | 77 of 90 | |
| **0.2.14** (plan first, loop first, questions) | **87 of 90** | half within 0.72 s, 61 within 1 s; 72 needed no chat model |

"Right" means the change in Rhino was the one asked for, or a sensible question when the request left something open.

## Good to know

- Every change is one undo step; **Undo** under an answer undoes that whole request.
- Keys are stored by your operating system and go only to their own provider; the panel shows the last 4 characters.
- Quick works with what you wrote and what is in the model; for open, creative or many-step work use LLM mode (or let Quick
  hand it over).
- On a Mac the assistant is the same, except voice (not yet) and that it has not been confirmed on a real Mac.
