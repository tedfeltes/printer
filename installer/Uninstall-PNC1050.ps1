#Requires -RunAsAdministrator
<#
.SYNOPSIS
  Uninstall PNC-1050 — reverses Install-PNC1050.ps1 (binaries, Start Menu, logon spooler).
  Optionally removes ProgramData settings and device CopyFiles payload.
#>
param(
  [string]$InstallDir = "$env:ProgramFiles\PNC1050",
  [switch]$RemoveSettings
)

$ErrorActionPreference = 'Stop'
Write-Host 'Uninstalling PNC-1050 driver...'

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Get-ItemProperty -Path $runKey -Name 'PNC1050Spooler' -ErrorAction SilentlyContinue) {
  Remove-ItemProperty -Path $runKey -Name 'PNC1050Spooler' -ErrorAction SilentlyContinue
  Write-Host 'Removed spooler logon entry.'
}

if (Test-Path $InstallDir) {
  Remove-Item $InstallDir -Recurse -Force
  Write-Host "Removed $InstallDir"
}

$sm = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\PNC-1050'
if (Test-Path $sm) {
  Remove-Item $sm -Recurse -Force
  Write-Host 'Removed Start Menu shortcuts.'
}

if ($RemoveSettings -and (Test-Path "$env:ProgramData\PNC1050")) {
  Remove-Item "$env:ProgramData\PNC1050" -Recurse -Force
  Write-Host 'Removed ProgramData settings / spool / logs.'
} else {
  Write-Host 'Kept %ProgramData%\PNC1050 (pass -RemoveSettings to delete).'
}

Write-Host 'Uninstall complete. Remove PNC-1050.pc3 / PNC-1050.ctb from Autodesk Plotters folders if desired.'
Write-Host 'Note: Windows default COM config from SetDefaultCommConfig is left as-is (re-run installer or Device Manager to change).'
