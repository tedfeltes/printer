#Requires -RunAsAdministrator
param([string]$InstallDir = "$env:ProgramFiles\PNC1050", [switch]$RemoveSettings)
$ErrorActionPreference = 'Stop'
Write-Host "Uninstalling PNC-1050 driver..."
if (Test-Path $InstallDir) { Remove-Item $InstallDir -Recurse -Force }
$sm = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\PNC-1050'
if (Test-Path $sm) { Remove-Item $sm -Recurse -Force }
if ($RemoveSettings -and (Test-Path "$env:ProgramData\PNC1050")) {
  Remove-Item "$env:ProgramData\PNC1050" -Recurse -Force
}
Write-Host "Uninstall complete. Remove PNC-1050.pc3 / PNC-1050.ctb from Autodesk folders if desired."
