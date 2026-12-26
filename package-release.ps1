param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
$DistDir = Join-Path $Root "dist"
$StageDir = Join-Path $DistDir "stage"
$ZipPath = Join-Path $DistDir "HalfGripModKit-v$Version.zip"

if (Test-Path $StageDir) { Remove-Item $StageDir -Recurse -Force }
if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
New-Item -ItemType Directory -Force -Path $StageDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $StageDir "Mods\HalfGrip.Sandbox") | Out-Null

$LoaderDll = Join-Path $Root "src\HalfGrip.ModLoader\bin\$Configuration\HalfGrip.ModLoader.dll"
$SandboxDir = Join-Path $Root "src\HalfGrip.Sandbox\bin\$Configuration"

Copy-Item $LoaderDll (Join-Path $StageDir "HalfGrip.ModLoader.dll") -Force
Copy-Item (Join-Path $SandboxDir "HalfGrip.Sandbox.dll") (Join-Path $StageDir "Mods\HalfGrip.Sandbox\HalfGrip.Sandbox.dll") -Force
Copy-Item (Join-Path $SandboxDir "mod.json") (Join-Path $StageDir "Mods\HalfGrip.Sandbox\mod.json") -Force
Copy-Item (Join-Path $Root "install.ps1") (Join-Path $StageDir "install.ps1") -Force
Copy-Item (Join-Path $Root "uninstall.ps1") (Join-Path $StageDir "uninstall.ps1") -Force
Copy-Item (Join-Path $Root "README.md") (Join-Path $StageDir "README.md") -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($StageDir, $ZipPath)
Remove-Item $StageDir -Recurse -Force
Write-Host "Packaged: $ZipPath" -ForegroundColor Green
