param([string]$Out = "$PSScriptRoot\..\publish")
dotnet publish "$PSScriptRoot\..\src\PNC1050.Spooler\PNC1050.Spooler.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.ControlPanel\PNC1050.ControlPanel.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.ConfigUtility\PNC1050.ConfigUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.CalibrationUtility\PNC1050.CalibrationUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
dotnet publish "$PSScriptRoot\..\src\PNC1050.DiagnosticsUtility\PNC1050.DiagnosticsUtility.csproj" -c Release -r win-x64 --self-contained false -o $Out
Copy-Item -Recurse "$PSScriptRoot\..\assets" (Join-Path $Out 'assets') -Force
Write-Host "Published to $Out"
Write-Host "Launch GUI: PNC1050.ControlPanel.exe"
