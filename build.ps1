$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'ValorantPriorityTray\ValorantPriorityTray.csproj'
$output = Join-Path $PSScriptRoot 'dist'

dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained false `
    --output $output

Write-Host "`nTerminé : $output\ValorantPriorityTray.exe" -ForegroundColor Green
