param(
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\Half Grip Demo",
    [switch]$RemoveMods
)

$ErrorActionPreference = "Stop"
$DataDir = Join-Path $GameDir "HalfGrip_Data"
$ManagedDir = Join-Path $DataDir "Managed"
$ModsDir = Join-Path $GameDir "Mods"
$ScriptingPath = Join-Path $DataDir "ScriptingAssemblies.json"
$InitLoadsPath = Join-Path $DataDir "RuntimeInitializeOnLoads.json"

if (Test-Path "$ScriptingPath.bak") {
    Move-Item "$ScriptingPath.bak" $ScriptingPath -Force
    Write-Host "Restored ScriptingAssemblies.json" -ForegroundColor Green
}
if (Test-Path "$InitLoadsPath.bak") {
    Move-Item "$InitLoadsPath.bak" $InitLoadsPath -Force
    Write-Host "Restored RuntimeInitializeOnLoads.json" -ForegroundColor Green
}

$LoaderDll = Join-Path $ManagedDir "HalfGrip.ModLoader.dll"
if (Test-Path $LoaderDll) {
    Remove-Item $LoaderDll -Force
    Write-Host "Removed HalfGrip.ModLoader.dll" -ForegroundColor Green
}

if ($RemoveMods -and (Test-Path $ModsDir)) {
    Remove-Item $ModsDir -Recurse -Force
    Write-Host "Removed Mods folder" -ForegroundColor Green
}

Write-Host "Uninstall complete." -ForegroundColor Cyan
