#Requires -RunAsAdministrator
<#
.SYNOPSIS
  PNC-1050 Windows 11 installer (PowerShell stage).
  Builds a professional install layout; wrap with WiX/MSIX for production signing.
#>
param(
  [string]$SourceDir = "$PSScriptRoot\..\publish",
  [string]$InstallDir = "$env:ProgramFiles\PNC1050",
  [ValidateSet('Replace','Keep','AsCopy')]
  [string]$CtbConflict = 'Keep'
)

$ErrorActionPreference = 'Stop'
Write-Host "PNC-1050 Windows 11 Native Plotting Driver — Installer"
Write-Host "======================================================="

function Install-AutodeskFile {
  param([string]$Source, [string[]]$TargetDirs, [string]$FileName, [string]$ConflictMode)
  foreach ($dir in $TargetDirs) {
    if (-not (Test-Path $dir)) { continue }
    $dest = Join-Path $dir $FileName
    if ((Test-Path $dest) -and $FileName -like '*.ctb') {
      switch ($ConflictMode) {
        'Replace' { Copy-Item $Source $dest -Force }
        'Keep'    { Write-Host "Keeping existing $dest" }
        'AsCopy'  { Copy-Item $Source (Join-Path $dir 'PNC-1050-2.ctb') -Force }
      }
    } else {
      New-Item -ItemType Directory -Force -Path $dir | Out-Null
      Copy-Item $Source $dest -Force
      Write-Host "Installed $dest"
    }
  }
}

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
New-Item -ItemType Directory -Force -Path "$env:ProgramData\PNC1050\spool" | Out-Null
New-Item -ItemType Directory -Force -Path "$env:ProgramData\PNC1050\logs" | Out-Null

Copy-Item -Path (Join-Path $SourceDir '*') -Destination $InstallDir -Recurse -Force

$plotStyles = @(
  "$env:APPDATA\Autodesk\C3D 2026\enu\Plotters\Plot Styles",
  "$env:APPDATA\Autodesk\AutoCAD 2026\R25.0\enu\Plotters\Plot Styles",
  "$env:APPDATA\Autodesk\AutoCAD 2026\enu\Plotters\Plot Styles"
)
$plotters = @(
  "$env:APPDATA\Autodesk\C3D 2026\enu\Plotters",
  "$env:APPDATA\Autodesk\AutoCAD 2026\R25.0\enu\Plotters",
  "$env:APPDATA\Autodesk\AutoCAD 2026\enu\Plotters"
)

$ctb = Join-Path $SourceDir 'assets\ctb\PNC-1050.ctb'
if (Test-Path $ctb) {
  Install-AutodeskFile -Source $ctb -TargetDirs $plotStyles -FileName 'PNC-1050.ctb' -ConflictMode $CtbConflict
}

$pc3 = Join-Path $SourceDir 'assets\pc3\PNC-1050.pc3'
if (Test-Path $pc3) {
  Install-AutodeskFile -Source $pc3 -TargetDirs $plotters -FileName 'PNC-1050.pc3' -ConflictMode 'Replace'
}

# Register App Paths / Start Menu shortcuts (simplified)
$sm = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\PNC-1050'
New-Item -ItemType Directory -Force -Path $sm | Out-Null

Write-Host ""
Write-Host "Detecting COM ports..."
[System.IO.Ports.SerialPort]::GetPortNames() | ForEach-Object { Write-Host "  $_" }

Write-Host ""
Write-Host "Next: run PNC1050.ConfigUtility.exe to select COM port and Test Connection."
Write-Host "Then start PNC1050.Spooler.exe --watch"
Write-Host "Done."
