param([string]$Out = "$PSScriptRoot\..\publish")
dotnet publish "$PSScriptRoot\..\src\PNC1050.Spooler\PNC1050.Spooler.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.ControlPanel\PNC1050.ControlPanel.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.ConfigUtility\PNC1050.ConfigUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.CalibrationUtility\PNC1050.CalibrationUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.DiagnosticsUtility\PNC1050.DiagnosticsUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
Copy-Item -Recurse "$PSScriptRoot\..\assets" (Join-Path $Out 'assets') -Force
Copy-Item "$PSScriptRoot\setup.ini" (Join-Path $Out 'setup.ini') -Force
Copy-Item "$PSScriptRoot\Install-PNC1050.ps1" (Join-Path $Out 'Install-PNC1050.ps1') -Force
Copy-Item "$PSScriptRoot\Uninstall-PNC1050.ps1" (Join-Path $Out 'Uninstall-PNC1050.ps1') -Force
Write-Host "Published to $Out"
Write-Host "Install (admin): .\Install-PNC1050.ps1"
Write-Host "Launch GUI: PNC1050.ControlPanel.exe"

