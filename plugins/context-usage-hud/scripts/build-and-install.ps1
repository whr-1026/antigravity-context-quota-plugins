<#
.SYNOPSIS
  Compiles the native Windows WPF HUD overlay (hud-overlay.exe) using built-in
  .NET Framework 4.x csc.exe (zero SDK dependencies) and installs the complete
  Context & Usage HUD plugin into ~/.gemini/config/plugins/context-usage-hud/.
#>
param(
  [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$overlayDir = Join-Path $repoRoot 'sidecars\hud\overlay'
$outExe = Join-Path $overlayDir 'hud-overlay.exe'
$fwDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fwDir 'csc.exe'

if (-not (Test-Path $csc)) {
  throw "Could not find .NET Framework C# compiler at $csc"
}

Write-Host '[1/3] Compiling hud-overlay.exe (WPF + Win32)...' -ForegroundColor Cyan

# Record running HUD sidecar parent PIDs BEFORE stopping hud-overlay.exe so updated .mjs backend reloads cleanly
$sidecarPids = @()
Get-CimInstance Win32_Process -Filter "Name='hud-overlay.exe'" -ErrorAction SilentlyContinue | ForEach-Object {
  if ($_.CommandLine -match '--parent-pid\s+(\d+)') { $sidecarPids += [int]$Matches[1] }
}

# Stop any running hud-overlay instance before replacing the binary
Get-Process -Name 'hud-overlay' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

$sources = @(
  (Join-Path $overlayDir 'Models.cs'),
  (Join-Path $overlayDir 'Theme.cs'),
  (Join-Path $overlayDir 'WindowTracker.cs'),
  (Join-Path $overlayDir 'PillWindow.cs'),
  (Join-Path $overlayDir 'PopoverWindow.cs'),
  (Join-Path $overlayDir 'TrayManager.cs'),
  (Join-Path $overlayDir 'Program.cs')
)

$refs = @(
  (Join-Path $fwDir 'WPF\PresentationCore.dll'),
  (Join-Path $fwDir 'WPF\PresentationFramework.dll'),
  (Join-Path $fwDir 'WPF\WindowsBase.dll'),
  (Join-Path $fwDir 'System.Xaml.dll'),
  (Join-Path $fwDir 'System.Windows.Forms.dll'),
  (Join-Path $fwDir 'System.Drawing.dll'),
  (Join-Path $fwDir 'System.Runtime.Serialization.dll'),
  (Join-Path $fwDir 'System.Net.Http.dll')
)

$cscArgs = @(
  '/nologo',
  '/target:winexe',
  '/optimize+',
  '/platform:anycpu',
  "/out:$outExe"
)
foreach ($r in $refs) { $cscArgs += "/r:$r" }
$cscArgs += $sources

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
  throw "csc.exe compilation failed with exit code $LASTEXITCODE"
}

$exeInfo = Get-Item $outExe
Write-Host ("Compiled OK: {0} ({1:N1} KB)" -f $exeInfo.FullName, ($exeInfo.Length / 1KB)) -ForegroundColor Green

if ($BuildOnly) {
  exit 0
}

Write-Host '[2/3] Installing plugin to ~/.gemini/config/plugins/context-usage-hud ...' -ForegroundColor Cyan
$installRoot = Join-Path $env:USERPROFILE '.gemini\config\plugins\context-usage-hud'

# Ensure target directories exist
foreach ($sub in @('', 'assets', 'scripts', 'sidecars\hud', 'sidecars\hud\overlay')) {
  New-Item -ItemType Directory -Force (Join-Path $installRoot $sub) | Out-Null
}

$filesToCopy = @(
  'plugin.json',
  'hooks.json',
  'README.md',
  'assets\logo.svg',
  'scripts\run-hook.cmd',
  'scripts\hook-track.mjs',
  'sidecars\hud\sidecar.json',
  'sidecars\hud\package.json',
  'sidecars\hud\config-store.mjs',
  'sidecars\hud\telemetry.mjs',
  'sidecars\hud\titles.mjs',
  'sidecars\hud\agy-quota.mjs',
  'sidecars\hud\server.mjs',
  'sidecars\hud\overlay\hud-overlay.exe'
)

foreach ($rel in $filesToCopy) {
  $src = Join-Path $repoRoot $rel
  $dst = Join-Path $installRoot $rel
  Copy-Item -Path $src -Destination $dst -Force
}

# Stop old Node sidecar process so Antigravity immediately respawns with the freshly installed .mjs backend
foreach ($spid in ($sidecarPids | Select-Object -Unique)) {
  Stop-Process -Id $spid -Force -ErrorAction SilentlyContinue
}

Write-Host "[3/3] Installed cleanly to $installRoot" -ForegroundColor Green
