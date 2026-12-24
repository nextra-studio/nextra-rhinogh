<img src="docs/img/icon.png" alt="" width="64" align="right">

# NextraRhinoGh: Rhino 8 + Grasshopper

Seven token-lean tools let an LLM build and change Rhino models and Grasshopper definitions. It works from ChatGPT desktop / Codex, Claude Desktop, Claude Code, or any MCP client. Replies say what changed, images carry tags the model can point at, and model and definition edits receive undo checkpoints.

**[Install in about 3 minutes](#install)** · **[Download Setup (Node.js)](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/NextraRhinoGh-Setup.bat)** · **[Download Claude ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-plugin.zip)** · **[Download ChatGPT/Codex ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-gpt-plugin.zip)**

## Install

**About 3 minutes, no hassle:** run one setup file, install from Rhino’s PackageManager, add the plugin to your AI app. Nothing to host, no extra subscription: ChatGPT works on any plan, also the free one; Claude needs a paid plan (Pro or higher), because plug-ins run in Cowork.

**Windows or Mac · Rhino 8 · Node.js 18 or newer.** Mac support is new (beta); see [On a Mac](#on-a-mac-beta) for the differences.

### 1. Node.js

The AI apps start the Rhino connection with Node.js. Setup installs it for you.

**Windows**

1. **[Download NextraRhinoGh-Setup.bat](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/NextraRhinoGh-Setup.bat)**.
2. Double-click it. If your browser asks, choose **Keep**. If Windows asks whether to run it, click **Run** (or **More info → Run anyway**). Allow the Node.js installer when Windows asks.
3. Restart your AI app when it finishes.

Setup does nothing if Node.js 18 or newer is already installed. It installs Node.js LTS with winget, or downloads the official installer from nodejs.org if winget is missing.

**If setup cannot install it:** download the **LTS** Windows Installer (.msi) from **<https://nodejs.org/en/download>**, run it with the default options, then restart your AI app.

**Mac** (no commands)

1. Open **<https://nodejs.org/en/download>** and download the **LTS** macOS Installer (.pkg).
2. Open it and click through with the default options.
3. Quit your AI app (**⌘ Q**) and open it again.

If you prefer Terminal, this does the same:

1. Open **Terminal**: press **⌘ Space**, type `Terminal`, press **Return**.
2. Paste this line and press **Return**:

   ```sh
   curl -fsSL https://raw.githubusercontent.com/nextra-studio/nextra-rhinogh/main/NextraRhinoGh-Setup.command | bash
   ```

3. When it asks for your **Mac password**, type it and press **Return**. Nothing shows while you type; that is normal.
4. Quit your AI app (**⌘ Q**) and open it again.

Setup ([NextraRhinoGh-Setup.command](NextraRhinoGh-Setup.command)) does nothing if Node.js 18 or newer is already installed. Otherwise it downloads the official Node.js LTS installer from nodejs.org and runs it.

### 2. Rhino

Open **PackageManager** in Rhino → search **Nextra-RhinoGh** → **Install** → restart Rhino. This is the same on Windows and Mac; Rhino picks the right version for your computer.

![Install NextraRhinoGh in Rhino Package Manager](docs/img/install/rhino-package-manager.svg)

### 3. Your AI app

Choose your AI app below. For ChatGPT/Codex and Claude, **install from this GitHub marketplace** for the easiest update path, or **download the ZIP**. These are two ways to install the same plugin; choose one.

```text
https://github.com/nextra-studio/nextra-rhinogh
```

The pictures are simplified guides based on the app menus. Labels can vary by version.

<details open>
<summary><strong>ChatGPT desktop (work)</strong></summary>

**Plan:** any ChatGPT plan works, also the free one.

**Find Plugins:** click the **Plugins icon** in the far-left navigation rail (highlighted below), then click **Add** at the top right.

![OpenAI: click the Plugins icon in the far-left rail, then Add at the top right](docs/img/install/openai-plugins.svg)

<details open>
<summary><strong>Install from marketplace (recommended)</strong></summary>

1. Open **Add → Create plugin → Add a marketplace** where available.
2. In **Add plugin marketplace**, fill in the fields exactly as follows, then click **Add marketplace**:

   | Field | Enter |
   |---|---|
   | **Source** | `https://github.com/nextra-studio/nextra-rhinogh` |
   | **Git ref** | `main` |
   | **Sparse paths** | Leave empty |

   Leave **Sparse paths** empty so the marketplace catalog and the plugin folder are both included.

3. Open **NextraRhinoGh**, select **NextraRhinoGh**, and click **Install** (or **+**).

![ChatGPT Desktop marketplace setup with Source URL, Git ref main, empty Sparse paths, and Add marketplace](docs/img/install/openai-marketplace.svg)

**Add marketplace fails or says it cannot clone from Git?** This sometimes happens in ChatGPT. Close ChatGPT completely. On Windows, open **Task Manager** (type it in the Windows search), search **ChatGPT**, select it and click **End task**. On a Mac, press **⌘ Q** in ChatGPT; if it does not quit, use **Apple menu → Force Quit → ChatGPT**. Then start ChatGPT again and add the marketplace again.

</details>

<details>
<summary><strong>Download and upload ZIP</strong></summary>

1. **[Download the ChatGPT/Codex plugin ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-gpt-plugin.zip)**. Keep it zipped.
2. From **Add**, open **Create plugin → Upload plugin archive**. If your version shows **Upload plugin** directly, choose it.
3. Select `nextra-rhinogh-gpt-plugin.zip`, then complete the upload and installation.

![OpenAI ZIP installation: open the plugin uploader, choose the GPT ZIP, then complete the upload](docs/img/install/openai-upload.svg)

</details>

For a managed workspace, an admin can use **Admin → Plugins → Add → Import marketplace** with the same repository URL; leave **Path** empty. See [OpenAI's marketplace import guide](https://learn.chatgpt.com/docs/enterprise/plugin-management).

After installing, keep Rhino open and start a new session in **Work** (or Codex) on the desktop app. **Use Work, not Chat**: plugin tools do not run in Chat. In the message box, type `@NextraRhinoGh` to attach the plugin, then your request.

![ChatGPT desktop: switch the top toggle from Chat to Work](docs/img/install/openai-work.png)

</details>

<details>
<summary><strong>Claude Desktop</strong></summary>

**Plan:** needs a paid Claude plan (Pro, Max, Team or Enterprise). Plug-ins run in **Cowork**, which the free plan does not have. No paid plan? Use ChatGPT.

**Find Plugins:** open **Customize** in the left sidebar → **Plugins** → **+ Add**.

![Claude: find Customize in the sidebar, select Plugins, then Add](docs/img/install/claude-plugins.svg)

<details open>
<summary><strong>Install from marketplace (recommended)</strong></summary>

1. Choose **+ Add → Add marketplace → Add from a repository**.
2. Enter `nextra-studio/nextra-rhinogh` in the **URL** field, then click **Sync**.
3. Open the **NextraRhinoGh** marketplace, select **nextra-rhinogh**, and click **Install**.

![Claude marketplace installation: Add marketplace, Add from a repository, enter the repository, Sync, then Install](docs/img/install/claude-marketplace.svg)

</details>

<details>
<summary><strong>Download and upload ZIP</strong></summary>

1. **[Download the Claude plugin ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-plugin.zip)**. Keep it zipped.
2. Choose **+ Add → Upload plugin**.
3. Browse for `nextra-rhinogh-plugin.zip` (or drag it into the file area), then click **Upload** and finish installation.

![Claude ZIP installation: Add, Upload plugin, choose the ZIP, then Upload](docs/img/install/claude-upload.svg)

</details>

Start a new **Cowork** session with Rhino open to use the local Rhino tools. In the first message of each session, start with `/nextra-rhinogh` (once per session; later messages do not need it).

</details>

<details>
<summary><strong>Claude Code</strong></summary>

**Plan:** Claude Code needs a paid Claude plan (Pro or higher) or an API key.

<details open>
<summary><strong>Install from marketplace (recommended)</strong></summary>

Run these commands in a terminal:

```text
claude plugin marketplace add nextra-studio/nextra-rhinogh
claude plugin install nextra-rhinogh@nextra-rhinogh
```

The first command adds this repository as a marketplace. The second installs its plugin. [Claude Code marketplace guide](https://code.claude.com/docs/en/plugin-marketplaces).

</details>

<details>
<summary><strong>Download and load ZIP</strong></summary>

1. **[Download the Claude plugin ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-plugin.zip)** and extract it.
2. Start Claude Code with `claude --plugin-dir PATH_TO_EXTRACTED_PLUGIN`.

</details>

</details>

<details>
<summary><strong>Other AI agents</strong></summary>

**[Download the general agent kit ZIP](https://github.com/nextra-studio/nextra-rhinogh/releases/latest/download/nextra-rhinogh-agent-kit.zip)**. It contains shared skills, the MCP server, and workspace configuration. Extract it and open the kit as your agent's workspace. Setup information is in `AGENTS.md`.

</details>

Both plugin ZIPs include the **Rhino tools and NextraRhinoGh skills**.

<details>
<summary><strong>Claude desktop, Antigravity or Mistral Vibe: add it by hand (if the Connect button fails)</strong></summary>

Try **Settings > AI > External AI Apps > Connect** first. If it fails, add the tools yourself:

- Server file, Windows: `%APPDATA%\NextraRhinoGh\bridge\index.js`
- Server file, Mac: `~/Library/Application Support/NextraRhinoGh/bridge/index.js`

**Antigravity:** open `~/.gemini/config/mcp_config.json` (Windows: `%USERPROFILE%\.gemini\config\mcp_config.json`). Add the entry inside `mcpServers`, keep your other entries, and restart Antigravity. Use the full path to the server file, with `/`.

```json
{ "mcpServers": { "nextra-rhinogh": { "command": "node", "args": ["C:/full/path/to/index.js"] } } }
```

**Mistral Vibe:** open `~/.vibe/config.toml` (Windows: `%USERPROFILE%\.vibe\config.toml`), add this at the end, and restart Vibe. In the Vibe desktop app, choose **Code** at the top left: Nextra does not work under **Work**.

```toml
[[mcp_servers]]
name = "nextra-rhinogh"
transport = "stdio"
command = "node"
args = ["C:/full/path/to/index.js"]
```

**Claude desktop:** open `claude_desktop_config.json` (Claude: **Settings > Developer > Edit Config**), add the same entry inside `mcpServers` as for Antigravity, then quit Claude completely and open it again. ChatGPT: follow the steps above.

</details>

### Nextra.fem: structural analysis

This marketplace also has the skill and the MCP server of [Nextra.fem](https://nextra.studio/tools/fem), the finite element plug-in for Grasshopper (frames, shells, form finding, Eurocode and Japanese design).

1. In Rhino's **PackageManager** install **nextra-fem**, then restart Rhino.
2. In your AI app install **Nextra.fem** from the same marketplace, next to NextraRhinoGh. In Claude Code:

   ```text
   claude plugin marketplace update nextra-rhinogh
   claude plugin install nextra-fem@nextra-rhinogh
   ```

On Windows the AI can then build and check structures without a Rhino window open (Rhino 8 with a licence must be installed). To let it work in your open Grasshopper, install the NextraRhinoGh plugin too; on a Mac this is the only way. The **AI Setup** component of Nextra.fem does these steps with one click. If you use only the assistant panel inside Rhino, switch on **Settings > Skills > Nextra.fem** there instead.

### Try it

Keep Rhino 8 open first. In ChatGPT make sure the top toggle is on **Work**: the Chat button does not run the plugin, and it is the one people click first. Then send the same example in both apps (it is the plugin's built-in example prompt):

| App | Message |
|---|---|
| ChatGPT / Codex desktop (**Work**, not Chat) | `@NextraRhinoGh Create a timber skyscraper in Rhino` |
| Claude Desktop (Cowork) / Claude Code | `/nextra-rhinogh Create a timber skyscraper in Rhino` (`/nextra-rhinogh` is needed only in the first message of a session) |

### Nexiy and the assistant

**Nexiy**, the small figure in the bottom-right corner of Rhino, shows the connection: green = an AI app is working in Rhino,
amber = ready, red = down (click it to restart).

Nexiy also opens an **optional assistant panel** inside Rhino. Chat there with your own ChatGPT or Claude account, or your
own API key. A button in the text box shows who answers and with which model.

- While it works, you see each step. The answer starts with the result, and a change to the model has an **Undo** card.
- You can add or correct something while it works.
- You can talk to it, or dictate. Voice needs an OpenAI or Gemini API key (**Settings > Voice**).

The same panel can install Nextra into ChatGPT desktop, Claude / Cowork, Antigravity or Mistral Vibe (**Settings > AI >
External AI Apps**), as another way than the steps above. In the Claude desktop app, Connect adds the tools: quit Claude and
open it again. For the guidance skills there too, install the plugin
under **Customize > Plugins** instead of pressing Connect: it brings the tools and the skills. Chat needs Node.js, and it is off until you set it up. Signing in with a
Mistral account is not available yet: use an API key. The Mac version has not been tested on a real Mac yet: please report problems.

How to set it up and use it: **[docs/assistant.md](docs/assistant.md)**.

![The assistant panel in Rhino](docs/img/assistant/panel-hello.png)

<details>
<summary>Troubleshooting</summary>

| Problem | Fix |
|---|---|
| Add marketplace fails in ChatGPT, or it says it cannot clone from Git | Close ChatGPT completely. Windows: open **Task Manager** (type it in the Windows search), search **ChatGPT**, click **End task**. Mac: **⌘ Q**, or **Apple menu → Force Quit**. Start ChatGPT again and add the marketplace again. |
| No Rhino tools | Confirm the plugin is installed, then restart the AI app and start a new session. |
| “node” not found, or the plugin fails to start | Node.js is missing. Run the setup from [step 1](#1-nodejs) (Windows: NextraRhinoGh-Setup.bat; Mac: the Terminal line), or install the LTS from <https://nodejs.org/en/download>, then restart the AI app. |
| Mac: Rhino is open but the AI says it is not reachable | Type `NextraRhinoGh` in Rhino: it shows whether the connection is on. Choose **On** if it is off. Then start a new chat. |
| AI says the tools are missing or Rhino is not reachable, though Rhino is open | The app had not linked the session to your computer yet. Make sure the Claude desktop app is open on the computer running Rhino, then reply “check computer status and retry” (Claude: start it with `/nextra-rhinogh`). ChatGPT: make sure you are in **Work**, not Chat. |
| PackageManager or Nextra-RhinoGh not found | Try updating Rhino 8: **Help → Check for Updates**. Restart Rhino, then search again. |
| No Nexiy in Rhino | Restart Rhino, then enable the connection with `NextraRhinoGh` → `On`. Hidden? `NextraRhinoGh` → `Nexiy` → `Show`. |
| “Transport closed” in Codex/ChatGPT | The app dropped its link to the plugin; retrying in the same chat won't help. Start a new chat (or restart the app); Rhino can stay open. |
| Nexiy is red | Click Nexiy, then **Restart server**. |
| Multiple Rhino windows | Specify the file, for example “Use house.3dm.” |

</details>

### On a Mac (beta)

The Mac version is new and **has not been tested on a real Mac**. If something does not work, please [report it](https://github.com/nextra-studio/nextra-rhinogh/issues). It should work the same as on Windows, with these differences:

- **Nexiy and the assistant:** the same as on Windows (keys in the Keychain), but not yet confirmed on a real Mac. Type `NextraRhinoGh` any time to see the state on the command line.
- **Dialogs.** The plug-in now looks for a Rhino dialog that blocks the work (its title, text and buttons) and can cancel it, as on Windows. This part has not been tried on a real Mac yet: if the AI just waits, answer the dialog in Rhino yourself.
- **Your folder** is `~/Library/Application Support/NextraRhinoGh` (Windows: `%APPDATA%\NextraRhinoGh`). The `NextraRhinoGhFolder` command opens it in Finder.

Something not working on your Mac? Please [open an issue](https://github.com/nextra-studio/nextra-rhinogh/issues). Include what the `NextraRhinoGh` command shows.

The Mac plug-in is built from the same source code as the Windows one.

## Tools

| tool | what it does |
|---|---|
| `view` | Rhino or GH canvas image with an 8×8 grid and short handle tags (`r12`, `g4`). Region-first: a crowded view returns per-cell counts, then `focus:'C3:E5'` zooms in. Also shows GH preview geometry in Rhino. |
| `query` | Text, cheapest first. **Rhino:** summary → one line per object with an oriented box → detail → vertices. **GH:** the definition as shorthand. Also searches installed components (with ports), the **API reference** (RhinoCommon, Grasshopper SDK, rhinoscriptsyntax), the docs, your workflows, the script library and status. |
| `run` | Python 3 / C# in Rhino with helpers (`h('r3')`, `q('layer:X')`, `obb()`, `ghdoc()`). Supports patch edits. Replies with the Rhino + GH delta, errors at your own line numbers, and a checkpoint. |
| `gh_edit` | Shorthand diffs: create, modify, wire, group, and component state (dropdowns, on-component toggles, right-click menu, clicks). Also script components, layout/tidy (with group interface relays), and open/save/bake. Definitions can be saved as **`.ghs`**: the same shorthand as readable, diffable text that opens back into an identical canvas. |
| `ops` | A typed menu of small Rhino / Grasshopper functions (move, copy, copy next to, arrays with a turn per copy, layers, boxes, GH sliders / wires / bake …). Values are checked, every call is one undo step, and `calls:[…]` runs several as one (`"$2"` = what call 2 made). The Nexiy assistant decides from the same menu. |
| `undo` | Revert to a checkpoint (Rhino objects, layers/current layer + GH document), independent of Rhino's own undo stack. |
| `memory` | Your preferences and workflows, learned rules (user-approved), mistake log, script library. |

## Benchmarks

**Tokens.** All three MCPs were measured live in the same Rhino. Input and output are counted separately, including schemas and docs. Each result was checked neutrally, and every case gave the same correct model on all three.

**v3** covers 19 cases in one session. They include:
- Rhino frames
- GH towers and fins
- Python and C# components
- Karamba beam, house FE and shell
- data trees, a messy canvas, a freeform canopy, and a 1,224-object model

| one session | NextraRhinoGh | McNeel Rhino-MCP-Platform | RhinoMCP |
|---|---|---|---|
| tool calls (Python fallbacks) | **43 (0)** | 108 (34) | 96 (32) |
| total tokens | **≈ 16.2k** | ≈ 77.0k (4.8×) | ≈ 237.7k (14.7×) |
| billed input, no cache | **≈ 0.43M** | ≈ 4.12M (9.7×) | ≈ 11.46M (27×) |

The earlier v2 benchmark (office, facade and gridshell) gave 3.6× and 7.1× fewer tokens than the other two.

**Testing.** A regression suite runs every case in one Rhino session and checks the results: 239 steps, all passing.

## Your own instructions

The plug-in creates a folder at first start, `%APPDATA%\NextraRhinoGh\user`; the Rhino command `NextraRhinoGhFolder` opens it. It holds:

| file / folder | what the AI does with it |
|---|---|
| `preferences.md` | AI-saved and manually edited preferences; a compact version is read at the start of every session. |
| `workflows/<name>.md` | Each starts with a `when:` line; only the index loads at session start, then the AI opens a matching workflow. |
| `plugins/<Category>.md` | Your guide takes priority over the bundled one; only short rules attach automatically when its components are used. |
| `scripts/` | Your scripts, available to `run`. |

The AI can save a lasting preference or a verified reusable workflow in this folder. It works however the skill is installed, including as a zip uploaded to claude.ai, because the plug-in serves it through the tools. Plug-in updates never touch it. The README in the folder explains how to write each file. `memory {action:'list'}` reports its path. `NextraRhinoGh` → `Off` persists across Rhino restarts; `NextraRhinoGh` → `On` starts the bridge again and checks the folder. All Rhino commands: [wiki](https://github.com/nextra-studio/nextra-rhinogh/wiki/Rhino-commands). On first start after upgrading, the plug-in copies its old `%APPDATA%\Nextra` settings and user files into the new folder without deleting the originals.

**Config** is in `%APPDATA%/NextraRhinoGh/config.json`:

| key | meaning |
|---|---|
| `port` | server port |
| `enabled` | start the server with Rhino |
| `plugin_docs` | `auto`, `hint` or `off` |
| `library_dirs` | extra script folders |
| `user_dir` | location of your folder |
| `memory_dir` | location of the AI's memory |
| `auto_dismiss` | dialog titles to close automatically |
| `capture_copy_dir` | extra copy location for captured images |
| `run_guard_s` | seconds a Python `run` may take before it is stopped (default 120; `0` = no limit) |

## Repository

The folder names serve different roles:

| Folder | Purpose |
|---|---|
| `.claude-plugin/` | Claude's marketplace catalog. |
| `plugin/nextra-rhinogh/.claude-plugin/` | Claude's plugin manifest inside the installable package (MCP launch in `plugin/nextra-rhinogh/.mcp.json`). |
| `plugin/nextra-fem/` | The Nextra.fem skill and MCP server as their own plugin. |
| `.agents/` | Shared agent resources. OpenAI also discovers `.agents/plugins/marketplace.json` here. |
| `plugin/nextra-rhinogh/.codex-plugin/` | OpenAI's native plugin manifest inside the installable package. |
| `.codex/config.toml` | Optional local Codex workspace configuration for MCP (in the agent kit). This is separate from a plugin manifest. |

The marketplace catalog tells the app where to find plugins. `.codex-plugin/plugin.json` describes an installable plugin and its bundled skills and MCP configuration. `.codex/config.toml` configures a particular Codex workspace; the general agent kit includes it so that workspace can connect directly to the MCP server. [OpenAI package format](https://developers.openai.com/plugins/build/plugins).

The plugin folder carries its own `.claude-plugin/plugin.json` and `.mcp.json`, the same shape as Anthropic's own marketplace. Claude Desktop's marketplace sync fails on a manifest-free plugin folder, even though Claude Code accepts one. The standalone ZIPs are the same folder, zipped. [Claude marketplace manifest rules](https://code.claude.com/docs/en/plugins/marketplace-reference#how-an-entry-combines-with-pluginjson).



## Source

This repository holds the free downloads only: the plug-in for Claude and ChatGPT / Codex (`plugin/`), the two
marketplace catalogs, the Setup files and the docs. The source code is kept private; NextraRhinoGh stays free to use.
Questions or problems: [open an issue](https://github.com/nextra-studio/nextra-rhinogh/issues).

## License

[Apache License 2.0](LICENSE). Free to use, including commercially. Keep the copyright and license notice ([NOTICE](NOTICE)) and mark any changes you make. The license also grants a patent right to use the code.

Exception: `plugin/nextra-fem/` is not under the Apache license. It is free to use together with Nextra.fem.
