# 09 — Nexiy and the assistant (host side)

Nexiy is the small figure that floats over Rhino; one click opens the **assistant panel**. This chapter covers what the
plug-in's host (`src/Nextra.Host`) does for both. The panel's page (`assistant/assistant.html`) is built from a closed-source
project and is not described here beyond the messages it exchanges with the host.

User-facing docs: [docs/assistant.md](../../docs/assistant.md). Where each file sits: [02_file_map.md](02_file_map.md).

```
Rhino main window
 ├── Nexiy (StatusDot.cs + NexiyArt.cs)           an owned Eto Form, never takes the focus
 │     click ─────────────► AssistantPanel.Toggle / Front
 └── Assistant panel (AssistantPanel.cs)          borderless Eto Form + WebView, the page fills it
        page ⇄ host message queue (every 50 ms)
          ai / transcribe ──► AiProxy ──► OpenAI · Gemini · Jev · Anthropic   (the key is added here; KeyStore)
          tool ─────────────► Dispatcher.Call ──► the same 7 tools the MCP clients use
          cliStart / cliPoll ► CliRunner ──► claude · codex · gemini CLI (works Rhino through the MCP bridge)
          mcpTools / mcpCall ► McpClients ──► the person's MCP connectors (API mode)
          snip / capture ───► Snip / view capture        skills* / connectors* ► SkillStore
```

---

## Nexiy — `StatusDot.cs`, `NexiyArt.cs`

**The window.** An Eto `Form` owned by Rhino's main window: it floats over Rhino and never over other programs. It is
Topmost only while Rhino is in front (`WindowsQuirks` "app in front"; a no-op stand-in on Mac), and it never takes the focus.
Its home is stored as an offset from the owner window's bottom-right corner, so it follows Rhino when that window moves.

**Body colour = the link.** Lime: an AI client used Rhino in the last 90 s. Amber: the server is up, no client yet. Red with a
worried face: the server is down. `Asleep` (face + "z z z") = server up, nothing running, no activity for 120 s. Asleep is only
a look: a click works the same as when awake.

**Liveliness** (`nexiy_level` in config.json, set from the right-click menu or the panel's settings):

| level | what Nexiy does |
|---|---|
| 0 Calm | stays put: blinks, hops when a client connects, shakes when the server goes down |
| 1 Lively (default) | + acts in place (`Act`: Look, Stretch, Eat, Drink, Jump, Flip, Wave, Onigiri…); acts out the running tool (laptop, glasses, coffee); cheers (confetti) or cries at the result |
| 2 Playful | + while something runs: grows and dances along curved paths near its corner, then walks back |
| 3 Chaos | + bigger, laps across the whole Rhino window; the Grasshopper canvas gets a runner (`GhDot.cs`) |

It moves only while something runs. While it roams, clicks pass through it. Snack breaks (onigiri, sushi) are picked at random
in calm moments. Two timers drive it: `_timer` (0.3 s: link, state, the next act) and `_anim` (~25 fps, on only while something
moves).

**Drawing.** `NexiyArt.Draw` paints one frame from a `NexiyLook` (face, arms, prop, offsets) with plain Eto shapes, from the
same geometry as the website mascot. It scales from 16 to 96 px and looks the same on Windows and Mac. `StatusDot.Look()` turns
the state and the running act (its time since start) into that look.

**Clicks** (`OnDown` / `OnMove` / `OnUp`):

- Right click: the menu (open / set up the assistant, connection status, busy text, size, liveliness, speed, hide).
- A press that moves more than 4 px in either direction is a drag: it moves Nexiy and saves the new home. Anything less is a
  click (a hurried click that wobbles still counts).
- A click with the server down opens the menu.
- A click when the panel is open but out of sight (Rhino was behind another program at the last tick before the press,
  `_frontBefore`, or the panel is hidden) brings the panel to the front (`AssistantPanel.Front`).
- Any other click toggles the panel (`AssistantPanel.Toggle`). Before the assistant is set up, the panel shows only its
  settings.
- `nexiy_debug: true` in config.json writes one line per press and release to Rhino's command line (Rhino in front before the
  press, panel open, panel shown). It is for diagnosing clicks; leave it off otherwise.

---

## The panel — `AssistantPanel.cs`

**Window.** A borderless Eto `Form` that holds only a `WebView` (WebView2 on Windows, WKWebView on Mac). The page draws its own
header, close button and resize grip. On Windows 11 it is see-through with the acrylic backdrop behind a transparent WebView2
(`WindowsQuirks.Backdrop`); on Mac it uses window alpha. A move or resize is asked for by the page: Windows hands it to the
system's own move / size loop (`PlatformQuirks.SystemDrag`), and Mac moves the window by the pointer deltas the page sends
(`moveBy`).

**Page address.** On Windows the page is served from a private https address, `https://nexiy.assistant/assistant.html`
(`WindowsQuirks.ServeSecure`, WebView2's virtual host mapped to the page's folder). The browser offers the microphone only to a
secure page; a page loaded from a string has no origin. The navigation guard lets through only that host, loopback,
`about:` and `data:`. Anything else opens in the system browser. `WindowsQuirks.AllowMicrophone` grants WebView2's permission
request for the microphone only. Mac stand-ins: `ServeSecure` returns false (the page is loaded as a string), and there is no
microphone hook (the page hides the button where the API is missing).

**Open, close, keep.** `Toggle()` grows the panel out of Nexiy, or, when it is open, shrinks it back. Closing only hides it:
the page, the chat, the session memory and a pending question stay. Opening again shows the same page at its last bounds and
calls `window.__nxShown()` so the page reads its settings again. The page's **+** starts a new chat. `IsOpen` means "visible
and not closing". `Shown` also requires it not to be minimised. A close whose animation never finished is cleared after 1 s, so
it cannot swallow later clicks.

**Message queue.** The page has no network access of its own. It queues messages; the host drains the queue every 50 ms
(`window.__nxDrain`, URL-encoded JSON) and answers each one by id (`window.__nxReply`). A message the host cannot handle is
answered with the error, never dropped (the page would otherwise wait for ever).

| kind | handled by |
|---|---|
| `ai` | `AiProxy.Forward`: provider + endpoint from a fixed list, the person's key added in the host |
| `transcribe` | `AiProxy.Transcribe`: recorded audio → text (OpenAI audio transcriptions, or Gemini with the audio inline) |
| `tool` | `Dispatcher.Call`: the same queue and the same 7 tools the MCP clients use (`ops`, `query`, `run`, `gh_edit`, `view`, `undo`, `memory`) |
| `cliStart` · `cliPoll` · `cliCancel` · `cliDetect` | `CliRunner` (CLI mode) |
| `settings` · `assistantSet` · `savePrefs` · `keySet` · `keyRemove` | `AssistantSettings` (config.json) and `KeyStore` |
| `nexiyLevel` · `nexiySpeed` · `state` | Nexiy's liveliness and speed; `state` tells Nexiy the panel is thinking / done / failed |
| `snip` · `capture` · `ghOpen` | a screen snip (`Snip`), a view capture, open Grasshopper |
| `skills` · `skillAdd` · `skillToggle` · `skillRemove` · `skillRead` · `skillsUpdate` | `SkillStore` |
| `connectors` · `connectorAdd` · `connectorRemove` · `connectorToggle` · `integrations` · `integrationSet` | the person's MCP connectors (`Connectors` in `CliRunner.cs`, config `assistant_connectors`) and integrations; a change stops the running connector clients |
| `mcpTools` · `mcpCall` | `McpClients`: the connectors' tools and a call, for LLM mode with API keys (see below) |
| `activate` · `close` · `drag` · `resize` · `moveBy` · `openUrl` | the window itself; links open in the system browser |

**Threading.** The WebView calls back on the UI thread, and `Dispatcher.Call` waits for the UI thread. So every `ai`, `tool`
and `transcribe` message runs on a background task and only its reply is marshalled back. Otherwise Rhino deadlocks.

---

## Keys and the AI proxy — `KeyStore.cs`, `WindowsSecrets.cs`, `AiProxy.cs`

- **Keys** (bring your own key) are stored by the operating system's secret store: Windows DPAPI for the current user
  (`WindowsSecrets.cs`, `secrets.json` in the app folder, readable only by that Windows account), and the Mac Keychain
  (`mac/Nextra.Host.Mac/MacPlatform.cs`). A key never goes to config.json, the user folder, memory, logs, the MCP server or the
  page. The page sees only the last 4 characters ("saved: …abcd").
- **AiProxy** is the page's only way out. Per provider it has a constant upstream base and an exact list of endpoints
  (`openai`: models, responses, chat/completions, decisions; `gemini`: models, chat/completions, decisions; `jev`: systemone;
  `anthropic`: models, messages). The upstream URL is that base plus the matched entry, never the path as sent. Anything
  key-like in an error body is masked. It runs in the plug-in process only: nothing is added to the 127.0.0.1 server, so no
  other program can spend the key. Calls run off the UI thread with up to 5 minutes for long reasoning calls.
- **Settings** (`DecisionApiDialog.cs`, class `AssistantSettings`): `assistant_mode` (api | cli | desktop), the decider
  (openai | jev | gemini), the chat provider, the CLI and its model, speech to text (`assistant_transcribe`: off | openai |
  gemini, plus `assistant_transcribe_model`). Each job can come from a different provider. Model names are free text; the page
  checks one with a tiny request when it changes.

## CLI mode — `CliRunner.cs`

The person's own AI command-line tool (Claude Code `claude`, OpenAI `codex`, Google `gemini`), on their own subscription, does
the thinking. It works Rhino through NextraRhinoGh's MCP bridge, as the desktop apps do. Only the NextraRhinoGh MCP tools (and
connectors the person added) are pre-approved: `--allowedTools mcp__…` for claude; read-only sandbox, approval "never" and
per-server tool approval for codex; `--allowed-mcp-server-names` for gemini. The request goes in on stdin, never on a command
line. The CLI's JSON event stream comes back as steps the panel shows (`cliPoll`). On Windows an npm `.cmd` shim is resolved
to `node <script>` so that every argument is passed intact.

## Connectors in API mode — `McpClients.cs`

In CLI mode the CLI runs the connectors. With API keys the plug-in runs them itself: a small MCP client, stdio servers only
(remote URL servers are not supported yet).

- One process per connector, started on the page's first `mcpTools` / `mcpCall` and kept; started again if it has exited.
  The command is resolved as in CLI mode (PATH lookup, npm `.cmd` shim → `node <script>`, the login shell's PATH on a Mac).
  Start-up may take 90 s (a first `npx -y` downloads the package); each call has 60 s.
- JSON-RPC 2.0, one message per line, UTF-8 without BOM both ways: `initialize` → `notifications/initialized` →
  `tools/list` (all pages) and `tools/call`. Replies are matched by id, so calls can overlap. The server's notifications are
  ignored, its `ping` is answered and its other requests are refused. stderr is read all the time (a full pipe would block
  the server).
- A result's text blocks are joined; images are named, not sent; `isError` is kept.
- The whole process tree is stopped when a connector is added, removed or switched, when the mode changes away from API, and
  when Rhino closes (`TurnOff`). A connector's `env` never leaves the plug-in.
- The page gives the model ONE `connector` tool (describe / call). The enabled tools are listed in the system message as
  `server/tool` plus one line, capped at 40 tools or 1,500 characters; a tool's schema comes on demand. That keeps many
  connector tools from growing every request.

## Skills — `SkillStore.cs`

Skills for LLM mode: folders with a `SKILL.md` (front matter name + description, then instructions), the same format as
Claude's skills. They live in the user folder (`user/skills/<name>/`), so they survive updates. They can be added from a
dropped or picked file (.zip, .skill, .md) or a URL (a GitHub repository or marketplace, a .zip / .skill, a raw SKILL.md).
Every `SKILL.md` inside becomes one skill. Nothing is run on install: a skill is text the model reads when a request needs it.
Skills are switched on and off per skill (`assistant_skills_off`).

## Snip — `Snip.cs`

A screen snip for the chat. On Windows, every monitor freezes and dims (one overlay per monitor over a frozen picture,
`PlatformQuirks.GrabScreens`), the person drags a box on any of them, and the PNG comes back with its place on the screen, so
the engine can say which Rhino objects are in it. On Mac it uses the system's interactive capture (`screencapture -i`),
without the place. Esc or a right click cancels.

## The Python time guard — `src/Nextra.Engine/Core/RunTool.cs`

The assistant's agent (and any client) can send Python that never ends. Since 0.2.3 the Python prelude sets a trace function,
on `sys.settrace` and on the script's own top-level frame (`f_trace`). It stops the script after `run_guard_s` seconds
(config, default 120, 0 = off) with a `TimeoutError` that says so. The guard is cleared after every run (`ClearGuard`). A plain
wait timeout would stop only the waiting while the script kept Rhino busy.

## Testing these parts

| test | what it checks (live Rhino) |
|---|---|
| `test/assistant/click_test.py` | real clicks on Nexiy: one click opens, one closes, after sleep too (skips when another window covers the corner) |
| `test/assistant/keep_chat_test.py` | closing hides the panel and keeps the chat and the session memory; **+** clears it |
| `test/assistant/model_names_test.py` | free model names, checked; a wrong model gives a clear error |
| `test/assistant/speech_test.py` | transcription (OpenAI, Gemini), the microphone button follows the setting, microphone permission, "who does what" |
| `test/assistant/ops_smoke.py` | the `ops` functions the panel decides from |
| `test/assistant/mcp_test.py` | the MCP client against `fake_mcp.js` (stderr flood, banner, notifications, ping, overlapping calls, error results, crash and restart, switched off, no process left) |
| `test/assistant/connector_llm_test.py` | LLM mode with API keys uses a connector end to end; Quick mode starts none |
| `test/assistant/make_nexiy_gifs.py` | renders Nexiy's acts to GIFs (docs) |

Each test saves and restores the settings it changes, and closes the page before restoring (a hidden page would otherwise
save its settings again).
