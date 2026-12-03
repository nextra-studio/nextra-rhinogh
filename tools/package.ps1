# Release packaging: Yak package (Rhino) + .mcpb (Claude Desktop). Output in dist/.
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$ver = "0.2.18"
$dist = Join-Path $repo "dist"
$stage = Join-Path $dist "yak"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null

dotnet build "$repo\src\Nextra.Host\Nextra.Host.csproj" -f net8.0-windows -c Release -v q -nologo | Out-Null
dotnet build "$repo\src\Nextra.Engine\Nextra.Engine.csproj" -f net8.0-windows -c Release -v q -nologo | Out-Null
Copy-Item "$repo\src\Nextra.Host\bin\Release\Nextra.Host.rhp" $stage
Copy-Item "$repo\src\Nextra.Engine\bin\Release\Nextra.Engine.dll" $stage
# skill docs travel with the plug-in so `query {scope:'docs'}` works for any LLM (engine looks in %APPDATA%/NextraRhinoGh/skill or skill_dir)
Copy-Item "$repo\skill\nextra" (Join-Path $stage "skill") -Recurse
# plug-in guides (plugins/Karamba3D.md, _TEMPLATE.md …) belong to the skill only, not to the Rhino plug-in
Remove-Item (Join-Path $stage "skill\plugins") -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item "$repo\bridge" (Join-Path $stage "bridge") -Recurse
# the decision-API assistant page (closed source: built by nextra-assistant-rhino into assistant/, git-ignored here)
if (-not (Test-Path "$repo\assistant\assistant.html")) { throw "assistant/assistant.html missing: run 'node build.mjs' in nextra-assistant-rhino first" }
New-Item -ItemType Directory -Force (Join-Path $stage "assistant") | Out-Null
Copy-Item "$repo\assistant\assistant.html" (Join-Path $stage "assistant\assistant.html")
# hands-free voice: the speech detector's files next to the page (assistant/vad/: onnxruntime wasm, Silero model, worklet, notices)
if (-not (Test-Path "$repo\assistant\vad\ort-wasm-simd.wasm")) { throw "assistant/vad/ missing: run 'node build.mjs' in nextra-assistant-rhino first" }
Copy-Item "$repo\assistant\vad" (Join-Path $stage "assistant\vad") -Recurse
# attached PDFs in the API-key chat: pdf.js next to the page (assistant/pdf/)
if (-not (Test-Path "$repo\assistant\pdf\pdf.min.js")) { throw "assistant/pdf/ missing: run 'node build.mjs' in nextra-assistant-rhino first" }
Copy-Item "$repo\assistant\pdf" (Join-Path $stage "assistant\pdf") -Recurse
# Package Manager icon (Nextra N; made by tools/make_icon.py)
Copy-Item "$repo\docs\img\icon.png" (Join-Path $stage "icon.png")
@"
---
name: Nextra-RhinoGh
version: $ver
authors:
- Tatsuki
description: NextraRhinoGh for Rhino 8 + Grasshopper. Seven token-lean tools (view, query, run, gh_edit, ops, undo, memory) for any MCP client.
url: https://nextra.studio/
icon: icon.png
keywords: [mcp, llm, ai, grasshopper]
"@ | Set-Content -Encoding utf8 (Join-Path $stage "manifest.yml")

$yak = "C:\Program Files\Rhino 8\System\Yak.exe"
Push-Location $stage
$ErrorActionPreference = "Continue"
& $yak build --platform win 2>&1 | Out-Host
$ErrorActionPreference = "Stop"
Pop-Location
Get-ChildItem $stage -Filter *.yak | Move-Item -Destination $dist -Force

# skill .zip for claude.ai "Upload a skill" (a folder with SKILL.md at its top). User-specific instructions do not go
# in here: they live in the user's NextraRhinoGh folder and reach the model through the tools, so the uploaded skill stays generic.
python "$repo\tools\make_skill_zip.py"

# plug-in folder for Claude Code + Codex / ChatGPT desktop (bridge + skill in one install)
python "$repo\tools\make_plugin.py"
if ($LASTEXITCODE -ne 0) { throw "Plugin generation failed" }
python "$repo\tools\verify_plugin.py"
if ($LASTEXITCODE -ne 0) { throw "Plugin verification failed" }

# .mcpb = zip of bridge (manifest.json + server/), forward-slash entries
python "$repo\tools\make_mcpb.py"
Get-ChildItem $dist -File | Select Name, Length
