# Nexiy and the assistant: how to use them

NextraRhinoGh puts **Nexiy**, a small figure, in the bottom-right corner of Rhino. Nexiy shows whether Rhino is connected to
an AI app. Nexiy also opens an **optional assistant panel**: you type a request, and Rhino and Grasshopper change. The
assistant is off until you set it up, and it uses **your own** AI account or API key.

The same guide, with more pictures, is on the website:
[Nexiy assistant in Rhino](https://nextra.studio/journal/nexiy-assistant-in-rhino).

- [Nexiy](#nexiy)
- [Clicking Nexiy](#clicking-nexiy)
- [Set up the assistant](#set-up-the-assistant)
  - [Connect an account](#1-connect-an-account)
  - [Your own API key](#2-your-own-api-key)
  - [Your AI desktop app](#3-your-ai-desktop-app)
- [Use the assistant](#use-the-assistant)
  - [While Nexiy works](#while-nexiy-works)
  - [The answer](#the-answer)
  - [What you can ask](#what-you-can-ask)
- [Speech and who does what](#speech-and-who-does-what)
- [Pictures](#pictures)
- How it works inside (the decision chain, memory, Chat, accounts and desktop apps, voice, measured results): [How the assistant works](assistant-how-it-works.md)
- [Settings](#settings)
- [Skills, connectors and Nextra.fem](#skills-connectors-and-nextrafem)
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

  Nexiy only moves while the AI is working. When nothing happens, it sits still. On **Playful** and **Chaos**, Nexiy also
  jumps out of the chat header while the AI works on your request, and comes back when it is done.
- **Speed:** Slow, Normal (default) or Lively.
- **Hide:** Nexiy's menu, **Hide Nexiy**. To bring it back, run `NextraRhinoGh` and choose **Nexiy > Show**. The same command
  also sets the size.

## Clicking Nexiy

| You | Nexiy |
|---|---|
| **left click**, assistant not set up yet | opens the panel with the settings only; the chat appears once an account or a key is set up |
| **left click**, assistant set up | opens the assistant panel straight away. Click again to close it |
| **left click** while the panel is open but out of sight (Rhino was behind another program) | brings the panel to the front; it does not close it |
| **right click** | always shows the menu |
| click while the connection is down | shows the menu with **Restart server** |

"Set up" means: an account or an API key chosen for the chat, or a key saved for Quick.

The panel grows out of Nexiy and shrinks back into it when you close it (the **×**, Esc, or a click on Nexiy).

One click is always enough, also after Nexiy has fallen asleep. At the **Playful** and **Chaos** levels Nexiy walks around while
an AI works, and clicks pass through it while it moves; click it once it is back in its corner.

*Version 0.2.0 shows the menu on every click; choose **Open assistant** there. In 0.2.1, a click before setup shows the menu.*

## Set up the assistant

Click Nexiy and choose **Set up the assistant…**. Later, the settings button (the sliders, top right of the panel) opens the
settings; **← Chat** or Esc takes you back.

The first settings tab, **AI**, has two pages:

- **Nextra AI Chat:** chat with Nexiy inside Rhino, with an account or a key of your own.
- **External AI Apps:** install Nextra into an AI app you already use, and chat there.

Who answers and with which model is chosen at the text box, not in the settings (see [Use the assistant](#use-the-assistant)).
Chat with an account or your own key needs [Node.js](https://nodejs.org/en/download), a free program. These account and key
connections have not been tested on a Mac. If something does not work there, please
[report it](https://github.com/nextra-studio/nextra-rhinogh/issues).

### 1. Connect an account

On **AI > Nextra AI Chat**, press the button of your account. Nextra installs the program it needs if it is missing, opens the
provider's own sign-in page in your browser, and checks the connection. The first download can take a few minutes.

| Account | Button | Good to know |
|---|---|---|
| ChatGPT (OpenAI) | **Continue with ChatGPT** | works through Codex |
| Claude (Anthropic) | **Connect Claude Code** | runs the official Claude Code program on this computer, signed in by you |
| Google | **Continue with Google** | runs the official Antigravity program from Google on this computer, signed in by you |
| Mistral | not available yet | use a Mistral API key |

An account you connect is used at once only if nothing else is in use. Otherwise press **Use this**, or pick it in the menu
at the text box. **Disconnect** (under the three dots)
makes Nextra stop using it; it does not sign you out or remove the program. Nextra never switches from an account to a paid
API key by itself.

### 2. Your own API key

On **AI > Nextra AI Chat**, open **Advanced** (Use an API key). Choose the provider: OpenAI, Anthropic, Google, Mistral,
DeepSeek, Kimi (Moonshot), xAI, OpenRouter, Ollama (on your computer, no key) or a custom OpenAI-compatible server. Paste the
key and press **Save and test**. You can leave the model empty: Nextra then picks a suitable new one from the provider's own
list. A tested key does not replace an account in use: press **Use this key** or pick it in the menu at the text box. The
first time, Nextra sets up a small helper for these providers. This happens once and does not change your own programs. The
provider bills you for what you use.

**Keys for Quick and voice** are on their own tab, **Quick & keys**, under **API keys**: OpenAI, Gemini, Claude and Jev. Paste
a key and press **Save**; **Get a key** opens the provider's page. Quick needs an OpenAI, Gemini or Jev key, also when you chat
with an account. An OpenAI, Gemini or Claude key saved here can also be picked for chat. You can save these keys with the Rhino
command `NextraDecisionApi` too.

### 3. Your AI desktop app

![One click adds Nextra to your AI app](img/ai-app-one-click.gif)

On **AI > External AI Apps**, press **Connect** next to ChatGPT desktop, Claude / Cowork, Antigravity (Google) or Mistral
(Vibe). The app must already be on your computer (ChatGPT desktop with Codex; Claude desktop or Claude Code). If a step is left for
you, such as restarting the app, the card says so.

**Claude / Cowork:** Connect adds the plug-in to Claude Code, and the tools to the Claude desktop app. Then quit Claude
completely and open it again. For the guidance skills there too, install the plug-in under
**Customize > Plugins** instead of pressing Connect: it brings the tools and the skills.

For any other app that works with MCP, open **Universal integration** below the list: copy the MCP
configuration, the instructions or `SKILL.md`, or get the plugin package. You can also install the plug-in by hand (see the
[README](../README.md#install)). Nexiy shows when the app works in Rhino.

## Use the assistant

![The assistant panel](img/assistant/panel-hello.png)

Type a request and press **Enter** (Shift+Enter for a new line). **+** starts a new chat. Drag the header to move the panel;
drag any edge to make it wider or taller, or a corner for both.

The coloured button in the text box changes with what you can do:

| Button | When | What it does |
|---|---|---|
| **Send** | there is text or a file | sends it, also while Nexiy works |
| **Stop** | Nexiy works and the box is empty | stops the request (or press **Esc**) |
| Talk | the box is empty and [voice is set up](#speech-and-who-does-what) | starts a voice conversation |

Outside the text box, **Esc** closes the settings, ends a conversation, stops a request or closes the panel.

**Who answers.** The button in the text box shows who answers and with which model. Its menu has **Chat** and **Quick**, your
connected accounts and saved keys with their models, and **Connect another AI**. The model lists come live from your account
or provider. A long list has a filter box. Of the keys under **Advanced**, the menu shows only the last one you tested.

**Chat or Quick** (some messages in the panel still call Chat "LLM mode")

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
- **Chat** (default): a chat model works with all of NextraRhinoGh's tools, for open or multi-step work.

**Changes and where.** The second button in the text box has these choices:

- **Works in:** **Either** (as your words say), **Rhino** or **Grasshopper**.
- **Changes** (Quick only): **Make at once** (default), or **Ask me first**: each change waits until you press **Apply** (or
  **Discard**). Chat makes its changes at once.

Every change is one undo step.

### While Nexiy works

A line shows what Nexiy does now and for how long. Below it, a list grows with one line for each step, such as *Read the
model* or *Ran a script*. Click a line to see the details. Some models also show their thinking while they work. When the
answer is ready, the list folds to one line such as *Worked for 12 s, 3 steps*. Click it to open it again.

You can go on typing or talking while Nexiy works:

- In a Chat with an account, or with a key under **Advanced**, your words go into the running work. *Make that 8 m instead*
  reaches Nexiy before it finishes.
- In Quick, or in a Chat with a key from the **Quick & keys** tab, your words wait (**Next: …**) and are sent when the
  request ends. Messages with pictures or files also wait.
- **Stop** keeps what was already changed. **Undo** takes it back. Words that were still waiting go back into the box.

### The answer

The answer starts with the result in one short line. Chat answers then show what was made or found, often as a table. In a
table, **OK** is green, **FAIL** is red and a utilisation gets a small bar.

- **Check** (amber): assumptions or estimates for you to confirm.
- **Problem** (red): what is wrong or could not be done.
- **Next:** suggestions as buttons. Click one to ask it.
- **Copy** copies the answer.

When the model changed, a card under the answer says so, with **Undo**. It takes back everything that request changed.

### What you can ask

- about the model: object counts, layers, units, size, length, area, volume;
- select and change: move, copy, rotate, scale, mirror, arrays, delete, join, explode, offset, extrude, union;
- layers and tidying: set layer, colour, lock, isolate, on/off, rename, merge, delete empty layers, sort objects onto layers by
  type, delete duplicates;
- create: boxes, circles, lines, rectangles, column grids, floor slabs, building massings;
- Grasshopper: add a component from everything installed on your computer, wire, set sliders, group, select, tidy the canvas,
  recompute, bake; in Chat mode whole definitions in one go.

Examples:

| Request | Mode | Result |
|---|---|---|
| *Delete the empty layers*, *Delete duplicate objects*, *Tidy up: sort everything onto layers by type* | Quick | 4 empty layers removed, 3 duplicates deleted, 12 objects sorted onto Points / Curves / Solids layers |
| *Build a 4-storey building massing: 5 by 3 columns at 6 m spacing, storeys of 3.5 m, with floor slabs* | Chat | 15 columns and 4 slabs in 13 s |
| *In Grasshopper, build a definition: a circle with a radius slider, divided into 24 points, a vertical line from each point …* | Chat, Claude | the definition grouped and tidied, 24 lines baked, 17 s |

| Tidy-up in Quick | A massing in Chat mode | Grasshopper with Claude Code |
|---|---|---|
| ![](img/assistant/tidy-panel.png) | ![](img/assistant/massing-panel.png) | ![](img/assistant/gh-panel.png) |

![The Grasshopper definition it built](img/assistant/gh-canvas.png)

## Speech and who does what

![Settings: Voice](img/assistant/settings-voice.png)

Each job can come from a different provider:

- **Decided by** (Quick mode, **Quick & keys** tab): OpenAI, Jev or Gemini.
- Chat (Chat mode): the account or key chosen at the text box.
- **Speech to text** (**Voice** tab): OpenAI or Gemini.

**Set up voice.** Voice needs an OpenAI or Gemini API key. A ChatGPT, Claude or Google account cannot do it. Open
**Settings > Voice**. It says whether voice is ready. If not, press **Add an OpenAI key** or **Add a Gemini key**, or, with a
key saved already, **Turn on with OpenAI** or **Turn on with Gemini**. Until voice is set up, the panel shows no microphone
and no talk button. The provider charges speech to your key. Spoken answers use your computer's own voice, free of charge.
(Windows; on a Mac the microphone is not available in the panel yet.)

The default speech models are `gpt-transcribe` (OpenAI) and `gemini-3.5-transcribe` (Gemini). You can type another one under
**Transcription model**. Numbers you say become digits ("one hundred by two hundred" → "100 by 200").

**Dictate** with the **microphone** button: hold it while you speak and let go, or click once to start and again to stop. The
words land in the box for you to check and send. A ring around the button follows your voice. If it stays flat, the
microphone hears nothing.

**Talk** with the wave button (when the box is empty and voice is set up). Speak, and after a short pause your words are sent. Nexiy reads the
start of its answer aloud. You can talk at any time:

- add or correct something while Nexiy works;
- say *stop* to stop the work, or *undo* to take back the last change;
- speak over the spoken answer to interrupt it;
- while a proposal from Quick waits, say *apply* or *cancel*.

Use the two round buttons to mute or to end the conversation (or press **Esc**).

**Conversation settings** (Voice tab, shown when voice is on):

- **Send what you said at once** (on). Off: your words wait in the box and the conversation ends.
- **Pause that ends a request:** 0.6 to 2.5 s (default 1 s).
- **Sensitivity:** **Low** ignores more background noise, **High** hears quiet speech.
- **Stop after silence:** 1, 2, 5 or 10 min, or never (default 2 min).
- **Sleep instead, and wake on "Nexiy"** (off): after the silence time Nexiy sleeps and listens for its name. Say *Nexiy* or
  *Nexiy, make a box*. While it sleeps, only the first 2 seconds of each phrase go to speech-to-text. The rest goes only when
  the phrase starts with the name.
- **Input** and **Test:** choose the microphone and check its level.
- **Noise suppression**, **Echo cancellation**, **Automatic volume** (all on).

## Pictures

Show what you mean (0.2.1 and later):

- **Snip:** click the camera next to the text box. The panel steps aside and every screen freezes and dims. Drag a box
  over the part you mean, on any monitor. Esc or a right click cancels. If the snip covers a Rhino view, the Rhino
  objects in it come along with their handles, so a box drawn around one object tells the model exactly which one.
- **Draw on it:** the editor opens with the picture: pen, arrow, box, text, crop, six colours, undo (Ctrl+Z). **Use
  picture** puts it above the text box; click it there to draw again, × to remove it.
- **Paste, attach, drop:** Ctrl+V of a screenshot, the clip button, or drop an image file onto the panel. Up to 6
  pictures and files per message.

Pictures need a chat model that can see them. If the chosen model cannot, the camera is hidden and the model menu marks it
**no pictures**. A request with a picture always goes to the chat model, also in Quick mode. On a Mac the camera uses the system's own
snip (without the object names).

**Documents and the chat's memory.**

- **Documents:** drop or attach a PDF, Word (.docx), Excel (.xlsx) or text file.
  - With a key from the **Quick & keys** tab, Nexiy reads the text (about 100 kB per message) and sends the first pages of a PDF as pictures too, for drawings and scans.
  - With a connected account or a key under **Advanced**, the file is handed to the chat together with your request.
- **What the chat remembers:** the last 12 turns word for word, with their pictures and document text, so *what was in the first picture?* or *what span did B7 have in the PDF?* still works later on.
  - The 4 newest pictures and about 40 kB of document text stay attached; older ones are named in place, and Nexiy says when it needs one again.
  - Older turns are kept as a short summary.
  - **New chat** (+) starts empty.

## Settings

The settings button (sliders icon) opens the settings as a page of its own; **← Chat**, Esc or the settings button again
takes you back. There are five tabs:

| Tab | What you set there |
|---|---|
| **AI** | **External AI Apps** and **Nextra AI Chat** (accounts and your own key under **Advanced**), see [above](#set-up-the-assistant) |
| **Quick & keys** | API keys for Quick and voice; who decides in Quick mode and with which model; under **Fine-tuning**: **Decide at** (how sure the decision model must be before Quick acts, default 0.60; below that it asks you), the Quick time limit, how often it asks back, and extra models |
| **Voice** | set up voice, speech model, conversation and microphone, see [above](#speech-and-who-does-what) |
| **Nexiy** | Nexiy's liveliness, speed and size; **Notify me** (on by default): a Windows or Mac notification when a request is done, fails or asks you something, or a sign-in ends, while you are in another program |
| **Skills** | memory and vision, Nextra plug-ins, skills, connectors and your own functions (below) |

## Memory and vision

In **Settings > Skills > Memory and vision** (both on by default):

- **Remember my preferences:** Chat mode reads your `preferences.md` before every request and saves a lasting preference on its
  own (*remember: new lines go on Draft*, *from now on boxes start with BX-*). It says when it saved one.
- **Look at the view on its own:** Chat mode takes a picture of the Rhino view when a request is about how things look or what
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

Measured (December 2026, Chat mode, a fresh model between the two turns): with memory, a preference said once was applied
100% of the time, without it 0%. Looking before and after every placement doubled the mistakes on exact placements (70%
right against 85% without, and 41% slower), so it looks only when appearance or the screen matters (90% right).

## Skills, connectors and Nextra.fem

![Settings: Skills](img/assistant/settings-skills.png)

- **Skills** are instructions Chat mode reads when a request needs them. Add one by a GitHub repository or marketplace URL,
  with **File…**, or drop a `.zip`, `.skill` or `.md` onto the panel. Skills from a web address update themselves (checked once
  a day); **Check for skill updates** checks now. Switch a skill on or off, or remove it with ×.
- **Connectors** are MCP servers with tools from other apps (name + command). Dropping a plug-in with a `.mcp.json` adds its
  connector. They work in Chat mode, with an account or an API key; Nextra starts a connector when a chat needs it. Quick mode
  does not use connectors. Only connectors started by a command work for now (not web addresses).
- **Nextra.fem** (off by default): switch it on and Nexiy gets the guides and the tools of
  [Nextra.fem](https://nextra.studio/tools/fem), the structural analysis plug-in for Grasshopper. Install it with Rhino's
  `PackageManager` (`nextra-fem`) and open Grasshopper once. The guides come with the plug-in, so they always match its
  version. On Windows its tools also calculate without a Grasshopper window (the first saved definition takes about a minute).
- **Nextra Toolbox for AxisVM** (off by default, Windows): switch it on and Nexiy gets the guides and the tools of the
  [toolbox](https://nextra.studio/tools/axisvm-toolbox) for AxisVM: loads, panels, member checks, results, and the link with
  Rhino and Grasshopper. The toolbox is a separate program with its own installer (1.1.0 or newer); after you install it the
  switch can be used. When you update the toolbox, the guides here are updated too.
- **Nextra Design** has no switch any more. A connection you made before stays in the lists of skills and connectors: switch
  it off or remove it there.

## Your own functions

Give the assistant Python functions of your own, or ones a colleague wrote. They live in a folder you choose, not in the
plug-in. **Settings > Skills > Your own functions** (off by default):

1. Type the folder and switch **Use my Python functions** on. The list under it shows each function with how heavy it is.
2. **Put the template there** copies `_TEMPLATE.py` into the folder. Copy it to a new name (the file name is the function's
   name), fill in the header, and write the code under it.
3. Ask in Chat mode: *make the mid-surfaces of the slabs*. The assistant reads only the headers, picks the function that fits,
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
- With an account, the provider's own program uses its own sign-in. Your requests go to that provider, and no API key is used.
  In this chat it may only use the Nextra tools and your connectors, and read the files you attached.

## Troubleshooting

| Problem | Fix |
|---|---|
| Nexiy is red | Click it, **Restart server**. |
| Nexiy is gone | `NextraRhinoGh` > **Nexiy** > **Show**. |
| No microphone or talk button | Voice needs an OpenAI or Gemini key: open **Settings > Voice** and follow it. |
| No camera button | The chosen model cannot see pictures: pick another one. |
| A click shows the menu, not the panel | The assistant isn't set up yet: choose **Set up the assistant…** and connect an account or add a key. |
| Quick is greyed out | No decision key (OpenAI, Gemini or Jev) saved: add one under **Quick & keys**. |
| A key is refused | Check it at the provider (billing, rights for the model), paste it again and **Save**. |
| "Node.js is needed" | Install it from [nodejs.org](https://nodejs.org/en/download), then press **Check again**. |
| An account is not connected or not signed in | Open **AI > Nextra AI Chat** and press its button again. |
| The model button says **Choose a model** | Nothing is chosen for the chat: pick an account or key in its menu. |
| Google says your account is not eligible | Use a Gemini API key under **Advanced**. |
| Ctrl+C / Ctrl+V do nothing in the panel | Fixed in 0.2.1: Rhino took the keys as its own Copy / Paste. Update the plug-in. |
| Nexiy freezes while a long script runs | Rhino is busy; Nexiy moves again when it's done. |
| Nexiy is in the way | Make it Tiny, set Liveliness to Calm, or hide it. |
