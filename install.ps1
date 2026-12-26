param(
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\Half Grip Demo",
    [string]$Configuration = "Release",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
$DataDir = Join-Path $GameDir "HalfGrip_Data"
$ManagedDir = Join-Path $DataDir "Managed"
$ModsDir = Join-Path $GameDir "Mods"
$ScriptingPath = Join-Path $DataDir "ScriptingAssemblies.json"
$InitLoadsPath = Join-Path $DataDir "RuntimeInitializeOnLoads.json"

if (-not (Test-Path $ManagedDir)) {
    throw "Half Grip Managed folder not found: $ManagedDir"
}

$PrebuiltLoader = Join-Path $Root "HalfGrip.ModLoader.dll"
$PrebuiltSandbox = Join-Path $Root "Mods\HalfGrip.Sandbox"
$IsReleasePackage = (Test-Path $PrebuiltLoader) -and (Test-Path (Join-Path $PrebuiltSandbox "HalfGrip.Sandbox.dll"))

if ($IsReleasePackage) {
    $LoaderDll = $PrebuiltLoader
    $SandboxOut = $PrebuiltSandbox
    Write-Host "[1/4] Using prebuilt release package files..." -ForegroundColor Cyan
} else {
    if (-not $SkipBuild) {
        Write-Host "[1/4] Building HalfGripModKit ($Configuration)..." -ForegroundColor Cyan
        dotnet build (Join-Path $Root "HalfGripModKit.sln") -c $Configuration -m:1 --nologo
        if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    }
    $LoaderDll = Join-Path $Root "src\HalfGrip.ModLoader\bin\$Configuration\HalfGrip.ModLoader.dll"
    $SandboxOut = Join-Path $Root "src\HalfGrip.Sandbox\bin\$Configuration"
}

if (-not (Test-Path $LoaderDll)) {
    throw "HalfGrip.ModLoader.dll not found at $LoaderDll"
}

Write-Host "[2/4] Installing HalfGrip.ModLoader.dll..." -ForegroundColor Cyan
Copy-Item $LoaderDll (Join-Path $ManagedDir "HalfGrip.ModLoader.dll") -Force

Write-Host "[3/4] Registering bootstrap in Unity JSON manifests (with .bak backup)..." -ForegroundColor Cyan
if (-not (Test-Path "$ScriptingPath.bak")) {
    Copy-Item $ScriptingPath "$ScriptingPath.bak" -Force
}
if (-not (Test-Path "$InitLoadsPath.bak")) {
    Copy-Item $InitLoadsPath "$InitLoadsPath.bak" -Force
}

$scripting = Get-Content $ScriptingPath -Raw | ConvertFrom-Json
if ($scripting.names -notcontains "HalfGrip.ModLoader.dll") {
    $scripting.names = @($scripting.names) + "HalfGrip.ModLoader.dll"
    $scripting.types = @($scripting.types) + 16
    $scriptingJson = $scripting | ConvertTo-Json -Compress -Depth 10
    [System.IO.File]::WriteAllText($ScriptingPath, $scriptingJson, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "  + Added HalfGrip.ModLoader.dll to ScriptingAssemblies.json" -ForegroundColor Green
} else {
    Write-Host "  = HalfGrip.ModLoader.dll already registered in ScriptingAssemblies.json" -ForegroundColor DarkGray
}

$initLoads = Get-Content $InitLoadsPath -Raw | ConvertFrom-Json
$exists = $false
foreach ($e in $initLoads.root) {
    if ($e.assemblyName -eq "HalfGrip.ModLoader" -and $e.className -eq "Bootstrap" -and $e.methodName -eq "Initialize") {
        $exists = $true
        break
    }
}
if (-not $exists) {
    $entry = [PSCustomObject]@{
        assemblyName = "HalfGrip.ModLoader"
        nameSpace    = "HalfGrip.ModLoader"
        className    = "Bootstrap"
        methodName   = "Initialize"
        loadTypes    = 0
        isUnityClass = $false
    }
    $initLoads.root = @($initLoads.root) + $entry
    $initJson = $initLoads | ConvertTo-Json -Compress -Depth 10
    [System.IO.File]::WriteAllText($InitLoadsPath, $initJson, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "  + Added Bootstrap.Initialize to RuntimeInitializeOnLoads.json" -ForegroundColor Green
} else {
    Write-Host "  = Bootstrap.Initialize already registered in RuntimeInitializeOnLoads.json" -ForegroundColor DarkGray
}

Write-Host "[4/4] Deploying HalfGrip.Sandbox mod..." -ForegroundColor Cyan
$SandboxDest = Join-Path $ModsDir "HalfGrip.Sandbox"
New-Item -ItemType Directory -Force -Path $SandboxDest | Out-Null
Copy-Item (Join-Path $SandboxOut "HalfGrip.Sandbox.dll") (Join-Path $SandboxDest "HalfGrip.Sandbox.dll") -Force
Copy-Item (Join-Path $SandboxOut "mod.json") (Join-Path $SandboxDest "mod.json") -Force

Write-Host ""
Write-Host "HalfGrip ModLoader + Sandbox installed!" -ForegroundColor Green
Write-Host "  [F6] Sandbox Panel" -ForegroundColor Yellow
Write-Host "  [F8] ModLoader Manager & Logs" -ForegroundColor Yellow
Write-Host "  Mods folder: $ModsDir" -ForegroundColor Gray
