[CmdletBinding()]
param(
    [ValidateSet("Build", "Rebuild", "Clean")]
    [string]$Target = "Build",

    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ProjectPath = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $ProjectPath "SimpleFastGarage.csproj"
$OutputDll = Join-Path $ProjectPath "bin\$Configuration\SimpleFastGarage.dll"

function Find-MSBuild {
    $VsWhere = Join-Path `
        ([Environment]::GetFolderPath("ProgramFilesX86")) `
        "Microsoft Visual Studio\Installer\vswhere.exe"

    if (Test-Path $VsWhere) {
        $Candidates = @(
            & $VsWhere `
                -latest `
                -products * `
                -requires Microsoft.Component.MSBuild `
                -find "MSBuild\**\Bin\MSBuild.exe"
        )

        if ($Candidates.Count -gt 0) {
            return $Candidates[0]
        }
    }

    $Command = Get-Command "MSBuild.exe" `
        -ErrorAction SilentlyContinue

    if ($null -ne $Command) {
        return $Command.Source
    }

    throw "MSBuild.exe was not found."
}

if (-not (Test-Path $ProjectFile -PathType Leaf)) {
    throw "SimpleFastGarage.csproj was not found."
}

if ($Target -ne "Clean") {
    [xml]$ProjectXml = Get-Content $ProjectFile -Raw

    $References = $ProjectXml.SelectNodes(
        "//*[local-name()='Reference']/*[local-name()='HintPath']"
    )

    $Missing = @(
        foreach ($Reference in $References) {
            $Path = Join-Path $ProjectPath $Reference.InnerText

            if (-not (Test-Path $Path -PathType Leaf)) {
                $Reference.InnerText
            }
        }
    )

    if ($Missing.Count -gt 0) {
        Write-Host "`n=== MISSING LIBRARIES ===" -ForegroundColor Red

        $Missing | ForEach-Object {
            Write-Host " - $_" -ForegroundColor Red
        }

        throw "Required libraries are missing."
    }
}

$MSBuild = Find-MSBuild

Write-Host "`n=== SIMPLE FAST GARAGE ===" -ForegroundColor Cyan
Write-Host "Project:       $ProjectFile"
Write-Host "MSBuild:       $MSBuild"
Write-Host "Target:        $Target"
Write-Host "Configuration: $Configuration"
Write-Host ""

$Arguments = @(
    $ProjectFile
    "/p:Configuration=$Configuration"
    "/p:Platform=AnyCPU"
    "/t:$Target"
    "/m"
    "/nologo"
)

& $MSBuild @Arguments

if ($LASTEXITCODE -ne 0) {
    throw "MSBuild failed with exit code $LASTEXITCODE."
}

if ($Target -eq "Clean") {
    Write-Host "`n=== CLEAN COMPLETED ===" -ForegroundColor Green
    return
}

if (-not (Test-Path $OutputDll -PathType Leaf)) {
    throw "Compiled DLL was not found: $OutputDll"
}

Write-Host "`n=== BUILD COMPLETED ===" -ForegroundColor Green

Get-Item $OutputDll |
    Select-Object Name, Length, FullName