param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [int]$Port = 5032
)

$ErrorActionPreference = "Stop"

$serverProject = Join-Path $ProjectRoot "ServerFood\ServerFood.csproj"
if (-not (Test-Path $serverProject)) {
    throw "ServerFood.csproj not found: $serverProject"
}

Write-Host "Starting adb reverse for localhost:$Port -> PC localhost:$Port..."
try {
    adb reverse "tcp:$Port" "tcp:$Port"
} catch {
    Write-Warning "adb reverse failed. If you use Android Emulator, the app will use http://10.0.2.2:$Port instead."
}

Write-Host "Starting ServerFood on http://0.0.0.0:$Port ..."
dotnet run --project $serverProject --urls "http://0.0.0.0:$Port"
