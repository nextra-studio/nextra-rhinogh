# Nexiy and the assistant: how to use them

NextraRhinoGh puts **Nexiy**, a small figure, in the bottom-right corner of Rhino. Nexiy shows whether Rhino is connected to
an AI app. Nexiy also opens an **optional assistant panel**: you type a request, and Rhino and Grasshopper change. The
assistant is off until you set it up, and it uses **your own** AI key or AI command-line tool.

The same guide, with more pictures, is on the website:
[Nexiy assistant in Rhino](https://nextra.studio/journal/nexiy-assistant-in-rhino).

- [Nexiy](#nexiy)
- [Clicking Nexiy](#clicking-nexiy)
- [Set up the assistant](#set-up-the-assistant)
  - [API key](#1-api-key)
  - [CLI (your own AI command-line tool)](#2-cli)
  - [Desktop app](#3-desktop-app)
- [Use the assistant](#use-the-assistant)
- [Speech and who does what](#speech-and-who-does-what)
- [Pictures](#pictures)
- How it works inside (the decision chain, memory, LLM / CLI / desktop, voice, measured results): [How the assistant works](assistant-how-it-works.md)
- [Settings](#settings)
- [Skills, connectors and Nextra Design](#skills-connectors-and-nextra-design)
- [Keys and privacy](#keys-and-privacy)
- [Troubleshooting](#troubleshooting)

## Nexiy

![Nexiy: connected, ready, not connected](img/assistant/nexiy-states.png)

| Nexiy | Meaning |
|---|---|
| green | an AI app (ChatGPT, Claude, a CLI or the assistant) used Rhino in the last 90 seconds |
| amber | ready, no AI app connected yet |
| red, worried | the connection is down. Click Nexiy, then **Restart server** |

Nexiy blinks, falls asleep after a quiet while, and acts a little while the AI works: it types (hands on the keyboard, code
appearing on a small screen), reads, drinks a coffee, dances. Between jobs it takes a snack break: a piece of sushi, or an
onigiri it shapes with both hands and then eats. It celebrates when a job is done and cries for a moment when a job fails.

![Some of Nexiy's acts](img/assistant/nexiy-acts.gif)

- **Move it:** drag it. The spot is remembered.
- **Size:** Tiny 16 px, Small 24 px (default), Medium 40 px, Large 64 px.
- **Liveliness:** how much Nexiy moves while the AI works.

  | Level | What Nexiy does |
  |---|---|
  | Calm | never moves |
  | Lively (default) | little acts in place |
  | Playful | dances and grows while working |
  | Chaos | runs all over Rhino and the Grasshopper canvas while working |

  Nexiy only moves while the AI is working. When nothing happens, it sits still.
- **Speed:** Slow, Normal (default) or Lively.
- **Hide:** Nexiy's menu, **Hide Nexiy**. To bring it back, run `NextraRhinoGh` and choose **Nexiy > Show**. The same command
  also sets the size.

## Clicking Nexiy

| You | Nexiy |
|---|---|
| **left click**, assistant not set up yet (or Desktop app mode) | opens the panel with the settings only: the connection and Nexiy's liveliness and speed, no chat |
| **left click**, assistant set up | opens the assistant panel straight away. Click again to close it |
| **left click** while the panel is open but out of sight (Rhino was behind another program) | brings the panel to the front; it does not close it |
| **right click** | always shows the menu |
| click while the connection is down | shows the menu with **Restart server** |

"Set up" means: a key saved in **API key** mode, or a CLI chosen in **CLI** mode. In **Desktop app** mode you chat in Claude or
ChatGPT, so the panel shows only the settings.

The panel grows out of Nexiy and shrinks back into it when you close it (the **×**, Esc, or a click on Nexiy).

One click is always enough, also after Nexiy has fallen asleep. At the **Playful** and **Chaos** levels Nexiy walks around while
an AI works, and clicks pass through it while it moves; click it once it is back in its corner.

*Version 0.2.0 shows the menu on every click; choose **Open assistant** there. In 0.2.1, a click before setup shows the menu.*

## Set up the assistant

Click Nexiy, choose **Set up the assistant…**, then the settings button (the sliders, top right of the panel). Settings
opens as a page of its own: **← Chat** (top left) or Esc takes you back to the chat. The **In use now** card on top always
shows the connection and who does what, with which model; **change** next to a line opens the tab where it is set.

On the **Connection** tab, pick one of three ways. Its three views (API keys, CLI, Desktop app) only show; **Use …**
switches, and the one in use has a ✓. So you can add a key while a CLI is in use without changing anything else.

| Way | Who does the thinking | You need |
|---|---|---|
| **API key** | the AI provider, with your key | an OpenAI, Gemini, Claude or Jev key |
| **CLI** | your own AI command-line tool and its subscription | Claude Code, Codex or Gemini CLI installed |
| **Desktop app** | Claude or ChatGPT on your desktop | the NextraRhinoGh plug-in in that app (see the [README](../README.md#install)) |

### 1. API key

![Settings: API keys](img/assistant/settings-api-keys.png)

1. Paste a key next to **OpenAI**, **Gemini**, **Claude** or **Jev** and press **Save**. **get a key** opens the provider's
   key page. If API keys are not in use yet, press **Use API keys**.
2. On the **Models** tab, **Decides with:** the model that picks what to do in Quick mode (OpenAI, Gemini or Jev).
3. **Chats with:** the model for LLM mode and for the parts a decision can't choose (OpenAI, Gemini or Claude). Jev only
   decides; it can't chat.

Which key?

- **One key for everything:** OpenAI.
- **Fastest:** Jev to decide, plus an OpenAI, Gemini or Claude key to chat.
- **Fewest chat calls:** Gemini.

You can also save keys with the Rhino command `NextraDecisionApi`.

### 2. CLI

![Settings: CLI](img/assistant/settings-cli.png)

Your own AI command-line tool does the work through NextraRhinoGh, in the same chat panel. No API key is needed for LLM mode:
the CLI uses your own sign-in and subscription.

1. Install one and sign in once in a terminal:

   | CLI | Install | Version |
   |---|---|---|
   | Claude Code | `npm install -g @anthropic-ai/claude-code`, then `claude` and sign in | 2.1.300 or newer |
   | Codex (OpenAI) | `npm install -g @openai/codex`, then `codex login` | 0.170 or newer |
   | Gemini CLI | `npm install -g @google/gemini-cli` | the latest. With a Gemini key saved under API key, the CLI uses that key |

   Update an older one with the same `npm install -g …` command.
2. In the panel: **Connection** tab, the **CLI** view, pick the CLI, then **Use CLI**. **Look for CLIs again** if you
   installed one with Rhino open. **How to install and sign in** there shows the same commands, each with a Copy button.
3. **Test** sends the picked CLI a one-word request. It checks that the CLI is installed *and* signed in. It answers "works", or
   says what to do, followed by the CLI's own words:
   - not signed in: the sign-in command;
   - a newer or older version that does not accept the plug-in's call: the update command;
   - your plan's limit;
   - Google no longer accepting a Gemini CLI sign-in for your kind of account: save a Gemini key under API keys instead.

   The same messages appear when a request fails in the chat.
4. **CLI model** (optional, Models tab): empty uses the CLI's default, for example `claude-sonnet-5-5`, `gpt-6-luna` or
   `gemini-3.8-flash`.

Quick mode still needs a decision key (API keys view). Without one, the panel stays in LLM mode.

### 3. Desktop app

![Desktop app mode](img/assistant/panel-desktop-mode.png)

You chat in Claude or ChatGPT on your desktop, with the NextraRhinoGh plug-in installed there. The panel then only shows how
to connect, and Nexiy shows when they work in Rhino.

## Use the assistant

![The assistant panel](img/assistant/panel-hello.png)

Type a request and press **Enter** (Shift+Enter for a new line). **Esc** stops a running request. Outside the text box, Esc closes the panel.
**+** starts a new chat. Drag the header to move the panel; drag any edge to make it wider or taller, or a corner for both.

**Quick or LLM**

- **Quick:** fast (most requests under a second) and cheap. A decision model, which writes no text and only picks among
  choices, works through your request step by step (0.2.14 and later):
  1. One quick decision names the kind of every step: create, move or copy, place against another object, set a layer, name
     or colour, delete, the view, a geometry operation (Offset, PlanarSrf, Loft, booleans, Split, DupBorder …) or a question.
  2. For each step, the code lists exactly what your words can mean: *the lowest slab*, *the newest three points*, *it* (what
     the last request made), *its south-west corner*, *2000 west plus 1000 north*. The decision model picks.
  3. Rhino makes the change and looks again, so the next step can use what this one made.

  For example: *copy the lowest slab 3000 up, then put a circle r425 on its top*; *move Outline so its lower corner sits on
  the rectangle's lower corner*; *trace Plate's perimeter then inset that trace 300*. Questions are answered from the model
  and change nothing: *what is the top slab's elevation*, *how far apart are A and B*, *how many chairs*. The whole request
  is one undo step. A step Quick cannot do this way goes, with the whole request, to the fuller planner, and open work
  (*a freeform mesh*) to the chat model.
  - **Lists:** *create layers 01 to 04*, *add layers A, B and C*, *circles of radius 250 at 0,0,0 and at 1000,0,0*: one call
    per item, one undo step.
  - **Follow-ups:** Quick remembers the last requests. *make a 100 x 100 x 100 box*, then *make another same size box next to
    it*, *move it up 500*, *put it on layer Boxes*. "It" means what the last request made (unless you say *selected*). What it
    assumed is written under the answer.
  - **Several changes in one sentence:** *make a box, copy it 2 m up and put both on a new layer Stack* is planned as fast
    steps, one undo step. Open work (*a freeform mesh*) goes to the chat model.
- **LLM** (default): a chat model works with all of NextraRhinoGh's tools, for open or multi-step work.

**Manual or Auto**

- **Manual:** each change is shown first, with **Apply** and **Discard**.
- **Auto** (default): changes are made at once.

Every change is one undo step, and every answer has **Undo**. **How it was decided** shows the steps: which model, how sure,
how long.

What you can ask:

- about the model: object counts, layers, units, size, length, area, volume;
- select and change: move, copy, rotate, scale, mirror, arrays, delete, join, explode, offset, extrude, union;
- layers and tidying: set layer, colour, lock, isolate, on/off, rename, merge, delete empty layers, sort objects onto layers by
  type, delete duplicates;
- create: boxes, circles, lines, rectangles, column grids, floor slabs, building massings;
- Grasshopper: add a component from everything installed on your computer, wire, set sliders, group, select, tidy the canvas,
  recompute, bake; in LLM mode whole definitions in one go.

Examples:

| Request | Mode | Result |
|---|---|---|
| *Delete the empty layers*, *Delete duplicate objects*, *Tidy up: sort everything onto layers by type* | Quick | 4 empty layers removed, 3 duplicates deleted, 12 objects sorted onto Points / Curves / Solids layers |
| *Build a 4-storey building massing: 5 by 3 columns at 6 m spacing, storeys of 3.5 m, with floor slabs* | LLM | 15 columns and 4 slabs in 13 s |
| *In Grasshopper, build a definition: a circle with a radius slider, divided into 24 points, a vertical line from each point …* | LLM, Claude Code CLI | the definition grouped and tidied, 24 lines baked, 17 s |

| Tidy-up in Quick | A massing in LLM mode | Grasshopper with Claude Code |
|---|---|---|
| ![](img/assistant/tidy-panel.png) | ![](img/assistant/massing-panel.png) | ![](img/assistant/gh-panel.png) |

![The Grasshopper definition it built](img/assistant/gh-canvas.png)

## Speech and who does what

![Settings: Voice](img/assistant/settings-voice.png)

Each job can come from a different provider; the **In use now** card shows the mix:

- **Decides with** (Quick mode, Models tab): OpenAI, Jev or Gemini.
- **Chats with** (LLM mode, Models tab): Claude, OpenAI or Gemini, or your CLI in CLI mode.
- **Speech to text** (Voice tab): off, OpenAI or Gemini. With speech on, a **microphone** button appears next to the text box.
  The default models are the providers' own speech-to-text models, `gpt-transcribe` (OpenAI) and `gemini-3.5-transcribe`
  (Gemini); both answer in about 1–2 s. (Windows; on a Mac the microphone is not available in the panel yet.)
- **Voice mode** (Voice tab):
  - **Push to talk** (default): hold the microphone button while you speak and let go; or click once to start and again to
    stop. The words land in the box for you to check and send. While it records, a ring around the button follows your
    voice; if it stays flat, the microphone hears nothing. A recording with only silence is not sent ("Nothing was heard …").
  - **Hands-free**: click the microphone once and just speak. A speech detector in the panel (Silero VAD, running on your
    computer) hears where each request starts and ends; after about a second of quiet the words are shown as your message
    and sent. Listening pauses while Nexiy works and stops when you click the microphone again or close the panel.
  - **Silence cut-off:** with nobody speaking for a while (Voice tab, **Stop after silence**: 1, 2, 5 or 10 min, or never;
    default 2 min), hands-free stops by itself and says so.
  - **Wake on "Nexiy"** (Voice tab, off by default): instead of stopping, hands-free goes to sleep (the microphone button turns
    grey). Say *Nexiy* to wake it, or *Nexiy, make a box* to wake it and ask in one go. While it sleeps, only the first
    2 seconds of each phrase are sent to speech-to-text, to hear the name; the rest of a phrase is sent only when it starts
    with the name.
  - Numbers you say become digits ("one hundred by two hundred" → "100 by 200"), so Quick can read them.
  - **Answer by voice or text:** while a proposal waits, say or type *apply* / *yes, do it*, or *no* / *cancel*; *undo* takes
    back the last change. The decision model reads what you meant (no fixed words). Anything else is a new request.
  - **Stop:** while Nexiy works, the send button is a **Stop** button (or press Esc). What was already changed stays;
    Undo takes it back.
- **Voice details** (Voice tab): **Send what you said at once** (hands-free; off: the words wait in the box), the **pause that
  ends a request** (0.6–2.5 s, default 1 s), the detector's **sensitivity** (low ignores more background, high hears quiet
  speech), and the microphone's **noise suppression**, **echo cancellation** and **automatic volume** (each on by default).
- **Who does what, at a glance:** next to Quick / LLM the panel shows one small chip per provider with its jobs, e.g.
  "OpenAI decides chats voice" or "Jev decides" + "Claude chats". The job of the mode you are in is highlighted; hover for
  the exact models; click to open Settings > Models.

For example: Jev decides, Claude chats and OpenAI transcribes. Every model field takes any model name: type it, and it is checked
with a tiny request ("works", or what to fix).

## Pictures

Show what you mean (0.2.1 and later):

- **Snip:** click the camera next to the text box. The panel steps aside and every screen freezes and dims. Drag a box
  over the part you mean, on any monitor. Esc or a right click cancels. If the snip covers a Rhino view, the Rhino
  objects in it come along with their handles, so a box drawn around one object tells the model exactly which one.
- **Draw on it:** the editor opens with the picture: pen, arrow, box, text, crop, six colours, undo (Ctrl+Z). **Use
  picture** puts it above the text box; click it there to draw again, × to remove it.
- **Paste, attach, drop:** Ctrl+V of a screenshot, the clip button, or drop an image file onto the panel. Up to 6
  pictures per message.

Pictures need a model that sees: in API key mode the chat model (OpenAI, Gemini or Claude), in CLI mode your CLI. A
request with a picture always goes to the chat model, also in Quick mode. On a Mac the camera uses the system's own
snip (without the object names).

**Documents and the chat's memory.**

- **Documents:** drop or attach a PDF, Word (.docx), Excel (.xlsx) or text file.
  - In API key mode, Nexiy reads the text (about 100 kB per message) and sends the first pages of a PDF as pictures too, for drawings and scans.
  - In CLI mode, your CLI reads the file itself.
- **What the chat remembers:** the last 12 turns word for word, with their pictures and document text, so *what was in the first picture?* or *what span did B7 have in the PDF?* still works later on.
  - The 4 newest pictures and about 40 kB of document text stay attached; older ones are named in place, and Nexiy says when it needs one again.
  - Older turns are kept as a short summary.
  - **New chat** (+) starts empty.

## Settings

The settings button (sliders icon) opens the settings as a page of its own; **← Chat**, Esc or the settings button again
takes you back. On top, **In use now**; below, five tabs (the open one is underlined):

| Tab | What you set there |
|---|---|
| **Models** | who decides (Quick) and who chats (LLM), each model from a menu (each list is read live: from your API key, or from the CLI you are signed in to (Claude Code, Codex), with the CLI's default named; **Refresh** reads it again; **Other…** for any name). Under each answer: the model that actually answered, **Decide at** (how sure the decision model must be before Quick acts, default 0.60; below that it asks you) |
| **Connection** | API keys, CLI or Desktop app (above) |
| **Voice** | speech to text: provider and model |
| **Nexiy** | Nexiy's liveliness and speed, as in Nexiy's menu; **Notify me** (on by default): a Windows or Mac notification when a request is done, fails or asks you something, while you are in another program |
| **Skills** | memory and vision, Nextra plug-ins, skills, connectors and your own functions (below) |

![Settings: Models](img/assistant/settings-models.png)

## Memory and vision

In **Settings > Skills > Memory and vision** (both on by default):

- **Remember my preferences:** LLM mode reads your `preferences.md` before every request and saves a lasting preference on its
  own (*remember: new lines go on Draft*, *from now on boxes start with BX-*). It says when it saved one.
- **Look at the view on its own:** LLM mode takes a picture of the Rhino view when a request is about how things look or what
  is on the screen. The picture has a grid; objects are tagged when there are few, so a busy model stays readable. Nexiy can
  ask for a front, side or top view, zoom into part of the picture, or show members hidden behind others. Positions and
  sizes come from the model's exact numbers.
- **Open my folder** (or the command `NextraRhinoGhFolder`): `preferences.md`, `workflows/`, `plugins/` (your plug-in rules)
  and `scripts/` (your script library). Plain text: edit it by hand any time. Plug-in updates never touch it.

**Structures.** After a change to a frame or any structure with many members, Nexiy checks it from its numbers: columns
with no column below, member ends that touch nothing, beams on a level of their own, and members placed twice. Problems
appear under **Check** with their handles (*r11: beam is 400 mm above the other members at level 2*). Nexiy fixes what it
made itself and asks before changing what was there before. In a test with four hidden faults in a two-storey frame, it
found 100% of them (0.2.17: 0%).

The NextraRhinoGh plug-ins for Claude and ChatGPT read and write the same folder, and look and remember on their own.

Measured (December 2026, LLM mode, a fresh model between the two turns): with memory, a preference said once was applied
100% of the time, without it 0%. Looking before and after every placement doubled the mistakes on exact placements (70%
right against 85% without, and 41% slower), so it looks only when appearance or the screen matters (90% right).

## Skills, connectors and Nextra Design

![Settings: Skills](img/assistant/settings-skills.png)

- **Skills** are instructions LLM mode reads when a request needs them. Add one by a GitHub repository or marketplace URL,
  with **File…**, or drop a `.zip`, `.skill` or `.md` onto the panel. Skills from a web address update themselves (checked once
  a day); **Check for skill updates** checks now. Switch a skill on or off, or remove it with ×.
- **Connectors** are MCP servers with tools from other apps (name + command). Dropping a plug-in with a `.mcp.json` adds its
  connector. They work in both modes: in **CLI mode** your CLI runs them; with **API keys**, LLM mode runs them itself (the
  plug-in starts a connector the first time a request needs it, and stops it when you change or switch off a connector or
  close Rhino). Quick mode does not use connectors. Only connectors started by a command work for now (not web addresses).
- **Nextra Design** (off by default): switch it on and Nexiy gets Nextra Design's structural guides and tools, from the official
  skill at [nextra.studio/tools/design/install](https://nextra.studio/tools/design/install). It updates itself.
  **Download the AI skill (ZIP)** gets the same skill for your own AI app; **Install page** opens the install guide.

## Your own functions

Give the assistant Python functions of your own, or ones a colleague wrote. They live in a folder you choose, not in the
plug-in. **Settings > Skills > Your own functions** (off by default):

1. Type the folder and switch **Use my Python functions** on. The list under it shows each function with how heavy it is.
2. **Put the template there** copies `_TEMPLATE.py` into the folder. Copy it to a new name (the file name is the function's
   name), fill in the header, and write the code under it.
3. Ask in LLM mode: *make the mid-surfaces of the slabs*. The assistant reads only the headers, picks the function that fits,
   and runs it. What it changed is one undo step.

The header comes first in the file, as `key: value` lines in the docstring:

```python
"""
what: The mid-surface of wall and slab solids, openings cut, on '<layer>::base'.
args:
  ids: list of handles (r12) or ids; default: the selected objects
  layer: text, a layer name: its objects (instead of ids)
returns: one surface per wall / slab; prints how many
cost: medium (about 0.2 s per flat plate)
pros: real mid-surfaces for curved plates too, openings kept
cons: needs closed solids
when: mid-surfaces for an analysis model; not for surfaces that already exist
"""
```

- **cost** decides how freely the assistant uses a function. It uses `light` ones freely and `medium` ones when they fit. It
  uses `heavy` ones only when a request needs exactly what they do, and says so in its answer. Be honest here.
- The code gets `args` (a dict), `doc`, `rg` (Rhino.Geometry) and `h("r12")` (an object by its handle). What it prints is
  what the assistant reads back, so print a short result.
- A file whose name starts with `_` is not listed (the template, helper modules), and cannot be run by name.
- A run is stopped after 120 s (config `run_guard_s`). A function whose cost is `heavy` gets 900 s (config
  `run_guard_heavy_s`; 0 = no limit).
- The same folder works for Claude, Codex and other clients through the bridge. Add it to `library_dirs` in the config, then
  call `run {lib:'name', args:{…}}`.

## Keys and privacy

- Keys are stored by your operating system: Windows encrypts them for your user account, a Mac keeps them in the Keychain.
- A key goes only from your computer to the provider it belongs to. It is never written to logs, to the model, to Nextra or
  to the page.
- The panel shows only the last 4 characters of a saved key.
- In CLI mode the CLI uses its own sign-in. Your requests go to that CLI's provider, as when you use it in a terminal.

## Troubleshooting

| Problem | Fix |
|---|---|
| Nexiy is red | Click it, **Restart server**. |
| Nexiy is gone | `NextraRhinoGh` > **Nexiy** > **Show**. |
| A click shows the menu, not the panel | The assistant isn't set up yet: choose **Set up the assistant…** and save a key or pick a CLI. |
| Quick is greyed out | No decision key (OpenAI, Gemini or Jev) saved, or Desktop app mode. |
| A key is refused | Check it at the provider (billing, rights for the model), paste it again and **Save**. |
| The CLI isn't found | Install it, sign in once in a terminal, then **Look for CLIs again**. On a Mac, restart Rhino after installing. |
| Gemini CLI says the model is retired or the login isn't eligible | Update the CLI, and save a Gemini key under **API key**: the CLI then uses that key. |
| Ctrl+C / Ctrl+V do nothing in the panel | Fixed in 0.2.1: Rhino took the keys as its own Copy / Paste. Update the plug-in. |
| Nexiy freezes while a long script runs | Rhino is busy; Nexiy moves again when it's done. |
| Nexiy is in the way | Make it Tiny, set Liveliness to Calm, or hide it. |
