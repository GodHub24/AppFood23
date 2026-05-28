$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$projectPath = Join-Path $repoRoot "AppFood\AppFood.csproj"

$env:APPFOOD_OFFLINE_MODE = "1"
dotnet run --project $projectPath -f net10.0-windows10.0.19041.0
