# Proves the Mac changes do not alter the Windows plug-in: builds the Windows host + engine from `main` and from the
# current checkout (same folder, so paths match), without debug info (line numbers move, IL must not), and compares bytes.
# Run from the repo root with a clean working tree:  powershell -File mac/tests/windows_unchanged.ps1 [-Base <ref>]
# Files changed since <ref> are switched to their <ref> version for the base build; files added since <ref> are moved
# aside for it (and files deleted since <ref> brought back); everything is put back afterwards, also on failure.
param([string]$Base = "main")
$ErrorActionPreference = "Stop"
if (git status --porcelain -- src) { throw "src/ has uncommitted changes: commit or stash them first" }
$changed = @(git diff --name-only $Base HEAD -- src)
$inBase = @($changed | Where-Object { git ls-tree --name-only $Base -- $_ })   # prints the path only if it exists at <ref>
$added = @($changed | Where-Object { $inBase -notcontains $_ })
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("nx-win-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
function Build($label) {
    foreach ($p in "Nextra.Host", "Nextra.Engine") {
        # -f: the projects build Windows and Mac since 2026-11-28; -o with two targets would mix both into one folder
        dotnet build "src/$p/$p.csproj" -f net8.0-windows -c Release -nologo -v q --no-incremental -p:DebugType=none -p:Deterministic=true -o "$tmp/$label" | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "$p build failed ($label)" }
    }
}
try {
    Build "branch"
    try {
        if ($inBase.Count) { git checkout $Base -- $inBase; if ($LASTEXITCODE -ne 0) { throw "could not check out the $Base versions" } }
        foreach ($f in $added) { Move-Item $f "$f.nx-aside" }
        Build "base"
    }
    finally {
        foreach ($f in $added) { if (Test-Path "$f.nx-aside") { Move-Item -Force "$f.nx-aside" $f } }
        if ($inBase.Count) { git checkout HEAD -- $inBase }
    }
    $bad = 0
    foreach ($f in "Nextra.Host.rhp", "Nextra.Engine.dll") {
        $a = (Get-FileHash "$tmp/branch/$f").Hash; $b = (Get-FileHash "$tmp/base/$f").Hash
        "{0,-18} {1}  {2}" -f $f, $(if ($a -eq $b) { "identical" } else { "DIFFERENT" }), $a.Substring(0, 16)
        if ($a -ne $b) { $bad++ }
    }
    "shared files changed vs ${Base}: " + ($changed -join ", ") + $(if ($added.Count) { " (added since: " + ($added -join ", ") + ")" } else { "" })
    if ($bad) { "FAIL: the Windows build changed"; exit 1 } else { "PASS: Windows host and engine are byte-identical to $Base" }
} finally { Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue }
