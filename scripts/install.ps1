[CmdletBinding()]
param(
    [string]$GamePath = "D:\Games\Steam\steamapps\common\Car Mechanic Simulator 2021",

    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ProjectPath = Split-Path -Parent $PSScriptRoot
$ModsPath = Join-Path -Path $GamePath -ChildPath "Mods"

$SourceDll = Join-Path -Path $ProjectPath -ChildPath "bin\$Configuration\SimpleFastGarage.dll"
$DestinationDll = Join-Path -Path $ModsPath -ChildPath "SimpleFastGarage.dll"

if (-not (Test-Path $GamePath -PathType Container)) {
    throw "Game directory was not found."
}

if (-not (Test-Path $ModsPath -PathType Container)) {
    throw "Mods directory was not found."
}

if (-not (Test-Path $SourceDll -PathType Leaf)) {
    throw "Compiled DLL was not found. Build the project first."
}

$GameProcess = Get-Process -Name "Car Mechanic Simulator 2021" -ErrorAction SilentlyContinue

if ($GameProcess) {
    throw "Close Car Mechanic Simulator 2021 before installing."
}

Write-Host "`n=== INSTALLING SIMPLE FAST GARAGE ===" -ForegroundColor Cyan
Write-Host "Source:      $SourceDll"
Write-Host "Destination: $DestinationDll"

Copy-Item -LiteralPath $SourceDll -Destination $DestinationDll -Force

$SourceHash = (Get-FileHash $SourceDll -Algorithm SHA256).Hash
$DestinationHash = (Get-FileHash $DestinationDll -Algorithm SHA256).Hash

if ($SourceHash -ne $DestinationHash) {
    throw "Installed DLL verification failed."
}

Write-Host "`n=== INSTALLATION COMPLETED ===" -ForegroundColor Green
Write-Host "SHA256 verification: OK" -ForegroundColor Green

Get-Item $DestinationDll |
    Select-Object Name, Length, FullName