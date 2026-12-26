param(
    [Parameter(Position = 0)]
    [ValidateSet("build", "install", "uninstall", "init", "deploy", "list", "help")]
    [string]$Command = "help",
    [Parameter(Position = 1)]
    [string]$Target,
    [string]$Name,
    [string]$Author = "Ahmet",
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\Half Grip Demo",
    [string]$Configuration = "Release",
    [switch]$RemoveMods
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
$ModsDir = Join-Path $GameDir "Mods"

switch ($Command) {
    "build" {
        dotnet build (Join-Path $Root "HalfGripModKit.sln") -c $Configuration -m:1 --nologo
    }
    "install" {
        & (Join-Path $Root "install.ps1") -GameDir $GameDir -Configuration $Configuration
    }
    "uninstall" {
        & (Join-Path $Root "uninstall.ps1") -GameDir $GameDir -RemoveMods:$RemoveMods
    }
    "init" {
        if ([string]::IsNullOrWhiteSpace($Target)) {
            throw "Usage: .\modkit.ps1 init <mod.id> [-Name `"My Mod`"] [-Author `"Ahmet`"]"
        }
        $safe = ($Target -replace '[^a-zA-Z0-9_]', '_')
        $ns = ($Target -split '\.' | ForEach-Object { if ($_.Length -gt 0) { $_.Substring(0,1).ToUpper() + $_.Substring(1) } else { "" } }) -join ''
        if ([string]::IsNullOrWhiteSpace($ns)) { $ns = "CustomMod" }
        $cls = $ns + "Entry"
        $modName = if ([string]::IsNullOrWhiteSpace($Name)) { $Target } else { $Name }
        $dest = Join-Path $Root "mods\$Target"
        if (Test-Path $dest) { throw "Mod directory already exists: $dest" }

        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        $tpl = Join-Path $Root "templates\basic-mod"

        foreach ($f in @("mod.json", "Mod.csproj", "ModEntry.cs")) {
            $outName = if ($f -eq "Mod.csproj") { "$Target.csproj" } elseif ($f -eq "ModEntry.cs") { "$cls.cs" } else { $f }
            $content = Get-Content (Join-Path $tpl $f) -Raw
            $content = $content.Replace("__MOD_ID__", $Target).Replace("__MOD_NAME__", $modName).Replace("__MOD_AUTHOR__", $Author).Replace("__ASSEMBLY_NAME__", $Target).Replace("__NAMESPACE__", $ns).Replace("__CLASS_NAME__", $cls)
            [System.IO.File]::WriteAllText((Join-Path $dest $outName), $content, (New-Object System.Text.UTF8Encoding($false)))
        }
        Write-Host "Created mod template at: $dest" -ForegroundColor Green
    }
    "deploy" {
        if ([string]::IsNullOrWhiteSpace($Target)) {
            throw "Usage: .\modkit.ps1 deploy <path\to\modFolder>"
        }
        $proj = Get-ChildItem -Path $Target -Filter "*.csproj" | Select-Object -First 1
        if ($null -eq $proj) { throw "No .csproj found in $Target" }
        dotnet build $proj.FullName -c $Configuration -m:1 --nologo
        if ($LASTEXITCODE -ne 0) { throw "Build failed." }

        $manifestPath = Join-Path $Target "mod.json"
        if (-not (Test-Path $manifestPath)) { throw "mod.json missing in $Target" }
        $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
        $outDir = Join-Path $Target "bin\$Configuration"
        $dest = Join-Path $ModsDir $manifest.id
        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        Copy-Item (Join-Path $outDir $manifest.entryAssembly) (Join-Path $dest $manifest.entryAssembly) -Force
        Copy-Item $manifestPath (Join-Path $dest "mod.json") -Force
        Write-Host "Deployed $($manifest.id) to $dest" -ForegroundColor Green
    }
    "list" {
        if (-not (Test-Path $ModsDir)) {
            Write-Host "Mods directory not found: $ModsDir"
            exit 0
        }
        Get-ChildItem -Path $ModsDir -Directory | ForEach-Object {
            $m = Join-Path $_.FullName "mod.json"
            if (Test-Path $m) {
                $j = Get-Content $m -Raw | ConvertFrom-Json
                Write-Host "- $($j.name) ($($j.id) v$($j.version)) by $($j.author)"
            }
        }
    }
    default {
        Write-Host "HalfGripModKit CLI" -ForegroundColor Cyan
        Write-Host "  .\modkit.ps1 build"
        Write-Host "  .\modkit.ps1 install"
        Write-Host "  .\modkit.ps1 uninstall [-RemoveMods]"
        Write-Host "  .\modkit.ps1 init com.ornek.modum -Name `"Ornek Mod`" -Author `"Ahmet`""
        Write-Host "  .\modkit.ps1 deploy .\mods\com.ornek.modum"
        Write-Host "  .\modkit.ps1 list"
    }
}
