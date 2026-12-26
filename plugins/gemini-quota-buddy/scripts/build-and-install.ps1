<#
.SYNOPSIS
  Compiles gemini-buddy.exe (native WPF Gemini Catgirl Quota Companion) and installs
  the standalone plugin into ~/.gemini/config/plugins/gemini-quota-buddy/.
#>
param(
  [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'

$pluginRoot = Split-Path -Parent $PSScriptRoot
$overlayDir = Join-Path $pluginRoot 'sidecars\buddy\overlay'
$outExe     = Join-Path $overlayDir 'gemini-buddy.exe'
$fwDir      = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc        = Join-Path $fwDir 'csc.exe'

if (-not (Test-Path $csc)) { throw "Missing csc.exe at $csc" }

Write-Host '[1/3] Compiling gemini-buddy.exe (WPF + Win32)...' -ForegroundColor Cyan
# Record running sidecar parent PIDs BEFORE stopping gemini-buddy.exe so we can cleanly reload updated .mjs backend!
$sidecarPids = @()
Get-CimInstance Win32_Process -Filter "Name='gemini-buddy.exe'" -ErrorAction SilentlyContinue | ForEach-Object {
  if ($_.CommandLine -match '--parent-pid\s+(\d+)') { $sidecarPids += [int]$Matches[1] }
}
Get-Process -Name 'gemini-buddy' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

$sources = @(
  (Join-Path $overlayDir 'Models.cs'),
  (Join-Path $overlayDir 'Theme.cs'),
  (Join-Path $overlayDir 'WindowTracker.cs'),
  (Join-Path $overlayDir 'BuddyEffectsLayer.cs'),
  (Join-Path $overlayDir 'BuddyWindow.cs'),
  (Join-Path $overlayDir 'QuotaPopoverWindow.cs'),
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

$cscArgs = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', "/out:$outExe")
foreach ($r in $refs) { $cscArgs += "/r:$r" }
$cscArgs += $sources

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }

$info = Get-Item $outExe
Write-Host ("Compiled OK: {0} ({1:N1} KB)" -f $info.FullName, ($info.Length / 1KB)) -ForegroundColor Green

if ($BuildOnly) { exit 0 }

Write-Host '[2/3] Installing plugin to ~/.gemini/config/plugins/gemini-quota-buddy ...' -ForegroundColor Cyan
$installRoot = Join-Path $env:USERPROFILE '.gemini\config\plugins\gemini-quota-buddy'
foreach ($sub in @('', 'assets', 'sidecars\buddy', 'sidecars\buddy\overlay', 'sidecars\buddy\overlay\assets')) {
  New-Item -ItemType Directory -Force (Join-Path $installRoot $sub) | Out-Null
}

$files = @(
  'plugin.json',
  'README.md',
  'assets\logo.svg',
  'sidecars\buddy\sidecar.json',
  'sidecars\buddy\package.json',
  'sidecars\buddy\config-store.mjs',
  'sidecars\buddy\agy-quota.mjs',
  'sidecars\buddy\usage-ledger.mjs',
  'sidecars\buddy\server.mjs',
  'sidecars\buddy\overlay\gemini-buddy.exe',
  'sidecars\buddy\overlay\assets\gemini-chibi.png'
)

foreach ($rel in $files) {
  Copy-Item -Path (Join-Path $pluginRoot $rel) -Destination (Join-Path $installRoot $rel) -Force
}

# Stop old Node sidecar process so Antigravity immediately respawns with the freshly installed .mjs backend
foreach ($spid in ($sidecarPids | Select-Object -Unique)) {
  Stop-Process -Id $spid -Force -ErrorAction SilentlyContinue
}

Write-Host "[3/3] Installed cleanly to $installRoot" -ForegroundColor Green
