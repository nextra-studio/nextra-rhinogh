# NextraRhinoGh on Mac

The main projects build both systems: `src/Nextra.Host` and `src/Nextra.Engine` target `net8.0-windows` and `net7.0`
(`src/Directory.Build.props`; since 2026-11-28, before that `mac/` held overlay projects). `mac/` keeps the Mac tests,
the portability scan, the packaging and the output folder `mac/out/`.

| Part | Windows | Mac |
|---|---|---|
| Host `.rhp` | `src/Nextra.Host` `-f net8.0-windows` (UI in Eto) | `src/Nextra.Host` `-f net7.0`: same sources and Eto UI minus 3 Windows-only files (dialog probe, window details, DPAPI key store); stand-ins in `MacPlatform.cs` |
| Engine | `src/Nextra.Engine` `-f net8.0-windows` | `src/Nextra.Engine` `-f net7.0`: **all** engine sources, unchanged |
| Bridge (Node) | `bridge/server/index.js` | same file: looks in `~/Library/Application Support/NextraRhinoGh` on macOS |
| Yak package | `tools/package.ps1` → `-rh8_0-win.yak` | `mac/package_mac.ps1` → `-rh8_0-mac.yak` |

## What changed in shared files

- `src/Nextra.Host/Server.cs`, `HostPlugIn.cs`: three `#if NEXTRA_MAC` blocks. The symbol is only defined for the
  `net7.0` target, so the Windows compiler never sees them.
  - The Mac data folder is fixed to `~/Library/Application Support/NextraRhinoGh`. On macOS, .NET 7 maps
    `ApplicationData` to `~/.config` and .NET 8 maps it to `~/Library/Application Support`, so a fixed path stops
    host and bridge from looking in different places.
  - Opening the folder uses `open` (Windows: `explorer.exe`). The clipboard is Eto on both systems.
- `bridge/server/index.js` (+ the copy in `plugin/`): when `APPDATA` is not set and the platform is macOS, it uses the
  folder above. `APPDATA` is always set on Windows, so the Windows path expression is unchanged.

## Mac stand-ins (`src/Nextra.Host/MacPlatform.cs`)

| Windows feature | Mac behaviour |
|---|---|
| Dialog detection/dismiss (user32 + UI Automation) | `MacDialogProbe.cs` (since 2026-11-28): Rhino's modal window and sheets through the Objective-C runtime (title, labels, buttons; Cancel / Esc button, else abort the modal session or close). Compiled and scanned, **not yet run on a Mac** |
| Switching off Eto.Wpf's blur-behind on the transparent dot (`WindowsQuirks.cs`) | not needed (no-op) |

Everything else is the same code as on Windows: the status dot and the Grasshopper canvas dot (Eto), the clipboard,
the server, token, per-instance `server-<pid>.json`, engine hot reload, and all six tools.

## Proof (what has been verified without a Mac)

| Check | How | Result |
|---|---|---|
| Builds without any Windows SDK | `mac/tests/linux_build.sh` in `mcr.microsoft.com/dotnet/sdk:8.0` (Linux) | 0 warnings, 0 errors |
| No Windows-only dependencies | `mac/tools/PortScan check`: assembly refs + P/Invokes read from metadata | PASS: no P/Invokes at all; host references BCL, RhinoCommon, Grasshopper, Eto 2.7 / Rhino.UI and Grasshopper's WinForms/Drawing types |
| WinForms / Drawing the engine needs exist on Mac | engine refs `System.Windows.Forms 7.0.0.0` and `System.Drawing.Common 7.0.0.0`, the exact identities the cross-platform RhinoCommon (net7.0, the same binary Rhino Mac runs) references | match |
| Bridge finds a Mac Rhino and relays calls | `node mac/tests/bridge_mac.js`: real bridge process, macOS platform, fake home and fake Rhino host, MCP over stdio. Run on Windows Node 24 and Linux Node 20 (Docker) | PASS (also for the `plugin/` copy) |
| Windows bridge unchanged | same test with `APPDATA` set, plus `node test/regress/bridge_checks.js` | PASS |
| **Windows plug-in unchanged** | `mac/tests/windows_unchanged.ps1`: builds host + engine from a base commit and from the current checkout, compares bytes (run before and after the merge into `main`) | **byte-identical** up to the Eto UI change (negative control: run against `-Base 116db1b`, it correctly reports the host as DIFFERENT). The Eto change alters the Windows host on purpose and was verified live in Rhino instead (`dev/guide/08_mac.md` §10) |
| Mac Yak package | `mac/package_mac.ps1` | `nextra-rhinogh-0.1.9-rh8_0-mac.yak` |

## Bridge

The bridge fix is on `main`, so the Claude / ChatGPT marketplace plug-in finds a Mac Rhino too. Note that the `.mcpb`
release asset only gets the fix with the next release that rebuilds it.

## Not proven yet (needs a real Mac)

- Rhino for Mac actually loading `Nextra.Host.rhp` from the Yak package. McNeel documents Yak `--platform mac`
  packages. Their older docs describe Mac `.rhp` folder bundles, so a plain `.rhp` file is the main open question.
- `CaptureToBitmap` + PNG save, and label drawing with `System.Drawing` (Rhino Mac ships its own implementation).
  The labels ask for "Segoe UI", which a Mac does not have, so a fallback font will be used.
- Grasshopper menu automation (`MenuIO`: component context menus through WinForms types on Grasshopper for Mac).
- The RhinoCode Python 3 / C# runner (`run`): `~/.rhinocode` exists on Mac too.
- The process-name check: the Mac executable is `Rhinoceros`, which starts with "Rhino" as the check expects.

## 10-minute smoke test on a Mac

1. Copy `nextra-rhinogh-0.1.9-rh8_0-mac.yak` to the Mac. Install it with Rhino's Package Manager or the `yak` CLI
   inside the Rhino app bundle (exact steps not verified; e.g. `find "/Applications/Rhino 8.app" -name yak` then
   `<that path> install <file>`), then restart Rhino. If neither works, unzip the `.yak` (it is a zip) and drag
   `Nextra.Host.rhp` onto Rhino. `Nextra.Engine.dll` must sit next to it.
2. The command line should say `NextraRhinoGh: ready on 127.0.0.1:47823 …`. If it doesn't, run `NextraRhinoGh` and copy
   the message.
3. `ls ~/Library/Application\ Support/NextraRhinoGh/` should show `server-<pid>.json` and `bridge/index.js`.
4. Point Claude at the bridge: `NextraRhinoGh > CopyBridgePath` puts the path on the clipboard. MCP server = `node <path>`.
5. Ask Claude, in this order:
   - `query {scope:'instances'}`
   - `view` (Rhino viewport image)
   - `run` with a 1-line Python script
   - open Grasshopper, then `gh_edit` with `n = Number Slider`
   - `view {target:'gh'}`
6. Dialogs (MacDialogProbe.cs, never run on a Mac before): in Rhino open a modal dialog (e.g. `Options`) and leave it open,
   then ask Claude for `query {scope:'status'}`: it should name the dialog (title, text, buttons). Then
   `query {scope:'status', dismiss_dialog:true}`: the dialog should close as if Cancel was pressed. Note what it said if not; also whether Rhino
   stayed responsive (the probe waits at most 1.5 s for Rhino's main thread).
7. Logs: `~/Library/Application Support/NextraRhinoGh/logs/`.

## Building

```sh
# Windows (uses C:\Program Files\Rhino 8\System\Rhino.Runtime.Code.dll for compiling only)
dotnet build src/Nextra.Host/Nextra.Host.csproj -f net7.0 -c Release
dotnet build src/Nextra.Engine/Nextra.Engine.csproj -f net7.0 -c Release      # -> mac/out/Release/
powershell -File mac/package_mac.ps1                                          # -> mac/dist/*.yak

# Mac / Linux: pass a Rhino.Runtime.Code.dll (from a Rhino 8 install), or put one in mac/refs/
dotnet build src/Nextra.Engine/Nextra.Engine.csproj -f net7.0 -c Release -p:RhinoCodeDll=/path/to/Rhino.Runtime.Code.dll

# checks
node mac/tests/bridge_mac.js
dotnet run --project mac/tools/PortScan -- check mac/out/Release/Nextra.Host.rhp mac/out/Release/Nextra.Engine.dll
powershell -File mac/tests/windows_unchanged.ps1
```
