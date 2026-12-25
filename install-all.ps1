<#
.SYNOPSIS
  Builds from source (zero external SDK dependencies — uses built-in Windows
  .NET Framework 4.x csc.exe) and installs one or both Antigravity plugins into
  ~/.gemini/config/plugins/.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\install-all.ps1
  powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin hud
  powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -Plugin buddy
  powershell -ExecutionPolicy Bypass -File .\install-all.ps1 -BuildOnly
#>
param(
  [ValidateSet('all', 'hud', 'buddy')]
  [string]$Plugin = 'all',
  [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

function Invoke-PluginInstaller {
  param(
    [string]$Label,
    [string]$ScriptPath
  )
  Write-Host "`n=== $Label ===" -ForegroundColor Magenta
  if ($BuildOnly) {
    & $ScriptPath -BuildOnly
  } else {
    & $ScriptPath
  }
}

if ($Plugin -eq 'all' -or $Plugin -eq 'hud') {
  Invoke-PluginInstaller -Label 'Context & Usage HUD (context-usage-hud)' `
    -ScriptPath (Join-Path $root 'plugins\context-usage-hud\scripts\build-and-install.ps1')
}

if ($Plugin -eq 'all' -or $Plugin -eq 'buddy') {
  Invoke-PluginInstaller -Label 'Gemini Quota Buddy (gemini-quota-buddy)' `
    -ScriptPath (Join-Path $root 'plugins\gemini-quota-buddy\scripts\build-and-install.ps1')
}

Write-Host "`nDone! Restart or open Antigravity to use the installed plugin(s)." -ForegroundColor Green
