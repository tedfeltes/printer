#Requires -RunAsAdministrator
<#
.SYNOPSIS
  PNC-1050 installer — same operational flow as the classic Roland Driver Installer:

  setup.ini → [ROLAND] model → Port / TimeOut / CopyFiles / DataSection
  → copy payloads → EnumPorts (COM/LPT/USB) → SetDefaultCommConfig(Port=,9600,N,8,1,H)
  → devices.json → Start Menu / optional spooler at logon

.PARAMETER Model
  Display name from [ROLAND], default "Roland CAMM-1 PNC-1050".
#>
param(
  [string]$SetupIni = "$PSScriptRoot\setup.ini",
  [string]$SourceDir = "$PSScriptRoot\..\publish",
  [string]$InstallDir = "$env:ProgramFiles\PNC1050",
  [string]$Model = 'Roland CAMM-1 PNC-1050',
  [string]$PortName = '',
  [ValidateSet('Replace', 'Keep', 'AsCopy')]
  [string]$CtbConflict = 'Keep',
  [switch]$StartSpoolerAtLogon,
  [switch]$NonInteractive,
  [switch]$SkipCommConfig,
  [switch]$TestConnection
)

$ErrorActionPreference = 'Stop'
$ProductTitle = 'PNC-1050 Windows 11 Native Plotting Driver'

# Single P/Invoke surface (SetDefaultCommConfig + EnumPorts), matching installer COM apply path.
if (-not ('PNC1050Install.Native' -as [type])) {
  Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

namespace PNC1050Install {
  public static class Native {
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern uint GetPrivateProfileString(string section, string key, string def, StringBuilder ret, int size, string path);

    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool EnumPorts(string name, uint level, IntPtr buf, uint cb, out uint needed, out uint returned);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct PORT_INFO_1 { public string pName; }

    [StructLayout(LayoutKind.Sequential)]
    public struct DCB {
      public uint DCBlength; public uint BaudRate; public uint Flags; public ushort wReserved;
      public ushort XonLim; public ushort XoffLim; public byte ByteSize; public byte Parity; public byte StopBits;
      public byte XonChar; public byte XoffChar; public byte ErrorChar; public byte EofChar; public byte EvtChar; public ushort wReserved1;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct COMMCONFIG {
      public uint dwSize; public ushort wVersion; public ushort wReserved; public DCB dcb;
      public uint dwProviderSubType; public uint dwProviderOffset; public uint dwProviderSize;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool GetDefaultCommConfig(string name, IntPtr cc, ref uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetDefaultCommConfig(string name, IntPtr cc, uint size);

    public static string ReadIni(string path, string section, string key, string defVal) {
      var sb = new StringBuilder(1024);
      GetPrivateProfileString(section, key, defVal ?? "", sb, sb.Capacity, path);
      return sb.ToString();
    }

    public static List<string> EnumPortNames() {
      var list = new List<string>();
      uint needed = 0, returned = 0;
      EnumPorts(null, 1, IntPtr.Zero, 0, out needed, out returned);
      if (needed == 0) return list;
      IntPtr buf = Marshal.AllocHGlobal((int)needed);
      try {
        if (!EnumPorts(null, 1, buf, needed, out needed, out returned)) return list;
        int stride = Marshal.SizeOf(typeof(PORT_INFO_1));
        for (int i = 0; i < returned; i++) {
          var pi = (PORT_INFO_1)Marshal.PtrToStructure(IntPtr.Add(buf, i * stride), typeof(PORT_INFO_1));
          if (!string.IsNullOrEmpty(pi.pName)) list.Add(pi.pName.TrimEnd(':'));
        }
      } finally { Marshal.FreeHGlobal(buf); }
      return list;
    }
  }
}
"@
}

function Write-Step([int]$N, [string]$Text) {
  Write-Host ""
  Write-Host ("[{0}] {1}" -f $N, $Text) -ForegroundColor Cyan
}

function Get-IniValue([string]$Path, [string]$Section, [string]$Key, [string]$Default = '') {
  $v = [PNC1050Install.Native]::ReadIni($Path, $Section, $Key, $Default)
  if ([string]::IsNullOrEmpty($v)) { return $Default }
  return $v
}

function Get-RolandModelSection([string]$Path, [string]$ModelName) {
  $direct = Get-IniValue $Path 'ROLAND' $ModelName
  if ($direct) { return $direct }
  # Quoted keys: parse file text
  $in = $false
  foreach ($line in Get-Content -LiteralPath $Path) {
    $t = $line.Trim()
    if ($t -match '^\[(.+)\]$') { $in = ($Matches[1] -eq 'ROLAND'); continue }
    if (-not $in -or $t.StartsWith(';') -or -not $t) { continue }
    if ($t -match '^"([^"]+)"\s*=\s*(.+)$' -and $Matches[1] -eq $ModelName) { return $Matches[2].Trim() }
    if ($t -match '^([^=]+)=(.*)$' -and $Matches[1].Trim().Trim('"') -eq $ModelName) { return $Matches[2].Trim() }
  }
  return $null
}

function Parse-RolandPortString {
  param([Parameter(Mandatory)][string]$PortString)
  $parts = $PortString.Split(',')
  if ($parts.Count -lt 6) {
    throw "Invalid Port string '$PortString'. Expected ,baud,parity,databits,stop,handshake"
  }
  $parityChar = $parts[2].Trim().ToUpperInvariant()
  $stopRaw = $parts[4].Trim()
  $hs = $parts[5].Trim().ToUpperInvariant()
  [pscustomobject]@{
    PreferredPort = $parts[0].Trim()
    BaudRate      = [int]$parts[1].Trim()
    Parity        = $(switch ($parityChar) { 'N' { 'None' } 'O' { 'Odd' } default { 'Even' } })
    DataBits      = [int]$parts[3].Trim()
    StopBits      = $(switch ($stopRaw) { '1' { 'One' } '1.5' { 'OnePointFive' } default { 'Two' } })
    FlowControl   = $(switch ($hs) { 'H' { 'Hardware' } 'X' { 'XOnXOff' } default { 'None' } })
    Raw           = $PortString
  }
}

function Set-DefaultCommFromPortString {
  param([string]$ComPort, $Parsed)
  if ($ComPort -notmatch '^COM\d+') {
    Write-Host "Skipping SetDefaultCommConfig for non-COM port '$ComPort'."
    return
  }

  $size = [uint32]0
  [void][PNC1050Install.Native]::GetDefaultCommConfig($ComPort, [IntPtr]::Zero, [ref]$size)
  if ($size -lt 64) { $size = [uint32]512 }

  $ptr = [Runtime.InteropServices.Marshal]::AllocHGlobal([int]$size)
  try {
    [Runtime.InteropServices.Marshal]::WriteInt32($ptr, [int]$size)
    if (-not [PNC1050Install.Native]::GetDefaultCommConfig($ComPort, $ptr, [ref]$size)) {
      throw "GetDefaultCommConfig failed for $ComPort (Win32=$([Runtime.InteropServices.Marshal]::GetLastWin32Error()))"
    }

    $ccType = [PNC1050Install.Native+COMMCONFIG]
    $dcbType = [PNC1050Install.Native+DCB]
    $cc = [Runtime.InteropServices.Marshal]::PtrToStructure($ptr, $ccType)
    $dcb = $cc.dcb
    $dcb.DCBlength = [uint32][Runtime.InteropServices.Marshal]::SizeOf($dcbType)
    $dcb.BaudRate = [uint32]$Parsed.BaudRate
    $dcb.ByteSize = [byte]$Parsed.DataBits
    $dcb.Parity = [byte](@{ None = 0; Odd = 1; Even = 2 }[$Parsed.Parity])
    $dcb.StopBits = [byte](@{ One = 0; OnePointFive = 1; Two = 2 }[$Parsed.StopBits])
    $dcb.XonLim = 100
    $dcb.XoffLim = 100
    $dcb.XonChar = 0x11
    $dcb.XoffChar = 0x13

    # Same flag branches as installer: H → 0x202c, X → 0x320, else clear; then | 3
    $flags = [uint32]$dcb.Flags
    switch ($Parsed.FlowControl) {
      'Hardware' { $flags = ($flags -band [uint32]0xFFFFECEF) -bor [uint32]0x202C }
      'XOnXOff'  { $flags = ($flags -band [uint32]0xFFFFCFE3) -bor [uint32]0x320 }
      default    { $flags = $flags -band [uint32]0xFFFFCCC3 }
    }
    $flags = $flags -bor [uint32]3
    $dcb.Flags = $flags
    $cc.dcb = $dcb
    $cc.dwSize = $size
    [Runtime.InteropServices.Marshal]::StructureToPtr($cc, $ptr, $false)

    if (-not [PNC1050Install.Native]::SetDefaultCommConfig($ComPort, $ptr, $size)) {
      throw "SetDefaultCommConfig failed for $ComPort (Win32=$([Runtime.InteropServices.Marshal]::GetLastWin32Error()))"
    }
    Write-Host ("Applied Port={0} → {1} {2} {3}-{4}-{5} Flow={6}" -f `
      $Parsed.Raw, $ComPort, $Parsed.BaudRate, $Parsed.DataBits, $Parsed.Parity, $Parsed.StopBits, $Parsed.FlowControl)
  }
  finally {
    [Runtime.InteropServices.Marshal]::FreeHGlobal($ptr)
  }
}

function Get-EnumeratedPorts {
  $names = New-Object System.Collections.Generic.List[string]
  try {
    foreach ($p in [PNC1050Install.Native]::EnumPortNames()) {
      if (-not $names.Contains($p)) { [void]$names.Add($p) }
    }
  } catch {
    Write-Host "EnumPorts unavailable ($($_.Exception.Message)); using SerialPort.GetPortNames."
  }
  foreach ($p in [System.IO.Ports.SerialPort]::GetPortNames()) {
    if (-not $names.Contains($p)) { [void]$names.Add($p) }
  }
  $names | Where-Object { $_ -like 'COM*' -or $_ -like 'LPT*' -or $_ -like 'USB*' } | Sort-Object -Unique
}

function Resolve-CopySource([string]$Token, [string]$SourceRoot, [string]$PackageRoot) {
  $name = $Token.Trim()
  $preferRoland = $false
  if ($name.StartsWith('@')) { $preferRoland = $true; $name = $name.Substring(1) }
  $candidates = New-Object System.Collections.Generic.List[string]
  if ($preferRoland) {
    [void]$candidates.Add((Join-Path $SourceRoot "assets\roland-rwd-029\$name"))
    [void]$candidates.Add((Join-Path $PackageRoot "..\assets\roland-rwd-029\$name"))
  }
  foreach ($c in @(
      (Join-Path $SourceRoot $name),
      (Join-Path $SourceRoot "assets\$name"),
      (Join-Path $SourceRoot "assets\config\$name"),
      (Join-Path $SourceRoot "assets\pc3\$name"),
      (Join-Path $SourceRoot "assets\ctb\$name"),
      (Join-Path $SourceRoot "assets\roland-rwd-029\$name"),
      (Join-Path $PackageRoot $name),
      (Join-Path $PackageRoot "..\assets\roland-rwd-029\$name"),
      (Join-Path $PackageRoot "..\assets\config\$name"),
      (Join-Path $PackageRoot "..\assets\pc3\$name"),
      (Join-Path $PackageRoot "..\assets\ctb\$name")
    )) { [void]$candidates.Add($c) }
  foreach ($c in $candidates) {
    if (Test-Path -LiteralPath $c) { return (Resolve-Path -LiteralPath $c).Path }
  }
  return $null
}

function Install-AutodeskFile([string]$Source, [string[]]$TargetDirs, [string]$FileName, [string]$ConflictMode) {
  foreach ($dir in $TargetDirs) {
    if (-not (Test-Path $dir)) { continue }
    $dest = Join-Path $dir $FileName
    if ((Test-Path $dest) -and $FileName -like '*.ctb') {
      switch ($ConflictMode) {
        'Replace' { Copy-Item $Source $dest -Force; Write-Host "Replaced $dest" }
        'Keep'    { Write-Host "Keeping existing $dest" }
        'AsCopy'  {
          $copy = Join-Path $dir 'PNC-1050-2.ctb'
          Copy-Item $Source $copy -Force
          Write-Host "Installed $copy"
        }
      }
    } else {
      New-Item -ItemType Directory -Force -Path $dir | Out-Null
      Copy-Item $Source $dest -Force
      Write-Host "Installed $dest"
    }
  }
}

function Write-DeviceProfile([string]$ConfigPath, [string]$ComPort, $Parsed, [int]$TimeOutSec, [string]$DriverFile, [string]$ConfigFile) {
  $timeoutMs = if ($TimeOutSec -ge 1000) { $TimeOutSec } else { [Math]::Max(3000, $TimeOutSec * 1000) }
  $obj = [ordered]@{
    activeDeviceId = 'default'
    devices = @(
      [ordered]@{
        id = 'default'
        displayName = 'PNC-1050'
        model = 'ROLAND PNC-1050'
        maxPlotWidthMm = 335.0
        maxPlotLengthMm = 24998.0
        serial = [ordered]@{
          portName = $ComPort
          baudRate = $Parsed.BaudRate
          dataBits = $Parsed.DataBits
          parity = $Parsed.Parity
          stopBits = $Parsed.StopBits
          flowControl = $Parsed.FlowControl
          readTimeoutMs = $timeoutMs
          writeTimeoutMs = $timeoutMs
          retryCount = 3
          chunkSizeBytes = 256
          interChunkDelayMs = 5
        }
        calibration = [ordered]@{ scaleX = 1.0; scaleY = 1.0; offsetX = 0.0; offsetY = 0.0 }
        curveToleranceMm = 0.01
        defaultToolSpeedCmPerSec = 10
        cammGlMode = 'Mode2'
        enableLogging = $true
        transmissionTimeoutMs = $timeoutMs
        penSortMode = 'ByNumber'
        installer = [ordered]@{
          portString = $Parsed.Raw
          timeOutSec = $TimeOutSec
          driverFile = $DriverFile
          configFile = $ConfigFile
        }
      }
    )
  }
  New-Item -ItemType Directory -Force -Path (Split-Path $ConfigPath -Parent) | Out-Null
  Set-Content -Path $ConfigPath -Value ($obj | ConvertTo-Json -Depth 8) -Encoding UTF8
  Write-Host "Wrote $ConfigPath"
}

# -------------------- Wizard --------------------
Write-Host $ProductTitle
Write-Host ('=' * $ProductTitle.Length)

Write-Step 1 'Welcome'
Write-Host 'Installs the PNC-1050 vector plot path for Civil 3D / AutoCAD 2026.'

Write-Step 2 'License'
if (-not $NonInteractive) {
  $ack = Read-Host 'Type YES to accept the proprietary license and continue'
  if ($ack -ne 'YES') { throw 'Install cancelled.' }
} else {
  Write-Host 'NonInteractive: license accepted via switch.'
}

if (-not (Test-Path -LiteralPath $SetupIni)) { throw "setup.ini not found at $SetupIni" }
$SetupIni = (Resolve-Path -LiteralPath $SetupIni).Path

Write-Step 3 'Resolve model from setup.ini [ROLAND]'
$modelSection = Get-RolandModelSection -Path $SetupIni -ModelName $Model
if (-not $modelSection) { throw "Model '$Model' not found in [ROLAND] of setup.ini" }
Write-Host "Model: $Model → section [$modelSection]"

$portString = Get-IniValue $SetupIni $modelSection 'Port' ',9600,N,8,1,H'
$timeOutRaw = Get-IniValue $SetupIni $modelSection 'TimeOut' '45'
$copyFiles = Get-IniValue $SetupIni $modelSection 'CopyFiles'
$dataSection = Get-IniValue $SetupIni $modelSection 'DataSection'
$timeOutSec = 45
[void][int]::TryParse($timeOutRaw, [ref]$timeOutSec)

$driverFile = ''; $configFile = ''
if ($dataSection) {
  $driverFile = Get-IniValue $SetupIni $dataSection 'DriverFile'
  $configFile = Get-IniValue $SetupIni $dataSection 'ConfigFile'
}

$parsedPort = Parse-RolandPortString -PortString $portString
Write-Host "Port string: $($parsedPort.Raw)"
Write-Host "TimeOut: $timeOutSec"
Write-Host "CopyFiles: $copyFiles"
Write-Host "DriverFile: $driverFile  ConfigFile: $configFile"

Write-Step 4 'Install driver components (CopyFiles + publish tree)'
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
New-Item -ItemType Directory -Force -Path "$env:ProgramData\PNC1050\spool","$env:ProgramData\PNC1050\logs","$InstallDir\device" | Out-Null

if (Test-Path $SourceDir) {
  Copy-Item -Path (Join-Path $SourceDir '*') -Destination $InstallDir -Recurse -Force
  Write-Host "Copied publish tree → $InstallDir"
} else {
  Write-Warning "Publish directory missing ($SourceDir). Run Publish-Release.ps1 first for binaries."
}
Copy-Item -LiteralPath $SetupIni -Destination (Join-Path $InstallDir 'setup.ini') -Force

foreach ($token in ($copyFiles -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })) {
  $src = Resolve-CopySource -Token $token -SourceRoot $SourceDir -PackageRoot $PSScriptRoot
  if (-not $src) { Write-Warning "CopyFiles entry not found: $token"; continue }
  $dest = Join-Path "$InstallDir\device" (Split-Path $src -Leaf)
  Copy-Item -LiteralPath $src -Destination $dest -Force
  Write-Host "CopyFiles: $token → $dest"
}

Write-Step 5 'Install PNC-1050 device configuration (PC3 / plotter XML)'
$plotters = @(
  "$env:APPDATA\Autodesk\C3D 2026\enu\Plotters",
  "$env:APPDATA\Autodesk\AutoCAD 2026\R25.0\enu\Plotters",
  "$env:APPDATA\Autodesk\AutoCAD 2026\enu\Plotters"
)
$plotStyles = @(
  "$env:APPDATA\Autodesk\C3D 2026\enu\Plotters\Plot Styles",
  "$env:APPDATA\Autodesk\AutoCAD 2026\R25.0\enu\Plotters\Plot Styles",
  "$env:APPDATA\Autodesk\AutoCAD 2026\enu\Plotters\Plot Styles"
)
foreach ($name in @('PNC-1050.pc3', 'PNC-1050.plotter.xml')) {
  $src = Resolve-CopySource -Token $name -SourceRoot $SourceDir -PackageRoot $PSScriptRoot
  if ($src) { Install-AutodeskFile $src $plotters $name 'Replace' }
}

Write-Step 6 'Install PNC-1050.ctb'
$ctb = Resolve-CopySource -Token 'PNC-1050.ctb' -SourceRoot $SourceDir -PackageRoot $PSScriptRoot
if (-not $ctb) { $ctb = Resolve-CopySource -Token 'PNC-1050.ctb.placeholder' -SourceRoot $SourceDir -PackageRoot $PSScriptRoot }
if ($ctb) {
  $mode = $CtbConflict
  if (-not $NonInteractive) {
    $existing = $false
    foreach ($d in $plotStyles) { if (Test-Path (Join-Path $d 'PNC-1050.ctb')) { $existing = $true; break } }
    if ($existing) {
      $ans = Read-Host "PNC-1050.ctb exists. Replace / Keep / AsCopy? [$CtbConflict]"
      if ($ans -in @('Replace', 'Keep', 'AsCopy')) { $mode = $ans }
    }
  }
  Install-AutodeskFile $ctb $plotStyles 'PNC-1050.ctb' $mode
} else {
  Write-Host 'No binary .ctb yet — map/readme installed via CopyFiles.'
}

Write-Step 7 'Install configuration / calibration / diagnostics utilities'
Write-Host "Utilities under $InstallDir (ControlPanel, ConfigUtility, Calibration, Diagnostics, Spooler)."

Write-Step 8 'Detect COM / LPT / USB ports'
$ports = @(Get-EnumeratedPorts)
if ($ports.Count -eq 0) { Write-Warning 'No COM/LPT/USB ports enumerated.' }
else { $ports | ForEach-Object { Write-Host "  $_" } }

$selected = $PortName
if (-not $selected -and $parsedPort.PreferredPort) { $selected = $parsedPort.PreferredPort }
if (-not $selected) {
  $comPorts = @($ports | Where-Object { $_ -like 'COM*' })
  if ($NonInteractive) {
    $selected = $(if ($comPorts.Count) { $comPorts[0] } else { '' })
  } elseif ($comPorts.Count -eq 1) {
    $selected = $comPorts[0]
    Write-Host "Auto-selected $selected"
  } elseif ($comPorts.Count -gt 1) {
    Write-Host "Available COM ports: $($comPorts -join ', ')"
    $selected = Read-Host 'Enter COM port for PNC-1050'
  }
}
if (-not $selected) {
  Write-Warning 'No COM port selected — devices.json will leave portName empty.'
  $selected = ''
}

Write-Step 9 'Configure PNC-1050 serial (Port string → SetDefaultCommConfig)'
if ($selected -and -not $SkipCommConfig) {
  Set-DefaultCommFromPortString -ComPort $selected -Parsed $parsedPort
} elseif ($SkipCommConfig) {
  Write-Host 'SkipCommConfig set — not calling SetDefaultCommConfig.'
}

$configPath = "$env:ProgramData\PNC1050\devices.json"
Write-DeviceProfile $configPath $selected $parsedPort $timeOutSec $driverFile $configFile
Copy-Item $configPath (Join-Path $InstallDir 'devices.json') -Force -ErrorAction SilentlyContinue

Write-Step 10 'Test communication / finish'
if ($TestConnection -and $selected) {
  $cfgExe = Join-Path $InstallDir 'PNC1050.ConfigUtility.exe'
  if (Test-Path $cfgExe) {
    Write-Host "Launching ConfigUtility for connection test on $selected..."
    Start-Process -FilePath $cfgExe -Wait -ErrorAction SilentlyContinue
  } else {
    Write-Host 'ConfigUtility not published yet; use Control Panel → Communication → Test after publish.'
  }
}

$sm = Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs\PNC-1050'
New-Item -ItemType Directory -Force -Path $sm | Out-Null
$panel = Join-Path $InstallDir 'PNC1050.ControlPanel.exe'
if (Test-Path $panel) {
  $ws = New-Object -ComObject WScript.Shell
  $sc = $ws.CreateShortcut((Join-Path $sm 'PNC-1050 Control Panel.lnk'))
  $sc.TargetPath = $panel
  $sc.WorkingDirectory = $InstallDir
  $sc.Save()
}

if ($StartSpoolerAtLogon) {
  $spooler = Join-Path $InstallDir 'PNC1050.Spooler.exe'
  if (Test-Path $spooler) {
    Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'PNC1050Spooler' -Value "`"$spooler`" --watch"
    Write-Host 'Registered spooler --watch at logon.'
  }
}

Write-Host ""
Write-Host 'Done.' -ForegroundColor Green
Write-Host "Next: $InstallDir\PNC1050.Spooler.exe --watch  then plot from Civil 3D → PNC-1050."
