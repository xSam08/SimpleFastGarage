
$ErrorActionPreference = "Stop"

$GamePath = "D:\Games\Steam\steamapps\common\Car Mechanic Simulator 2021"
$ProjectPath = Split-Path -Parent $PSScriptRoot
$LibPath = Join-Path $ProjectPath "libs"
$ReportPath = Join-Path $ProjectPath "diagnostico_cecil.txt"

$Cecil = Get-ChildItem "$GamePath\MelonLoader" `
    -Recurse -Filter "Mono.Cecil.dll" |
    Select-Object -First 1

if (-not $Cecil) {
    throw "Mono.Cecil.dll was not found."
}

Write-Host "`n=== LOADING MONO.CECIL ===" -ForegroundColor Cyan

Add-Type -Path $Cecil.FullName

$Targets = @(
    "CarLifter",
    "CarWashLogic",
    "InteriorDetailingToolkitLogic",
    "CarLoader"
)

$Found = @()

$Report = foreach ($File in Get-ChildItem $LibPath -Filter "Assembly-CSharp*.dll") {

    $Assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
        $File.FullName
    )

    try {
        "`n========================================"
        "ASSEMBLY: $($File.Name)"
        "========================================"

        foreach ($Type in $Assembly.MainModule.Types) {

            if ($Type.Name -notin $Targets) {
                continue
            }

            $Found += $Type.Name

            "`n========================================"
            "CLASS: $($Type.FullName)"
            "BASE TYPE: $($Type.BaseType)"
            "========================================"

            "`n--- METHODS ---"

            foreach ($Method in $Type.Methods) {
                $Method.FullName
            }

            "`n--- FIELDS ---"

            foreach ($Field in $Type.Fields) {
                $Field.FullName
            }

            "`n--- PROPERTIES ---"

            foreach ($Property in $Type.Properties) {
                $Property.FullName
            }

            "`n--- NESTED TYPES ---"

            foreach ($Nested in $Type.NestedTypes) {

                "`nNESTED: $($Nested.FullName)"

                foreach ($Field in $Nested.Fields) {
                    "FIELD: $($Field.FullName)"
                }

                foreach ($Method in $Nested.Methods) {
                    "METHOD: $($Method.FullName)"
                }
            }
        }
    } finally {
        $Assembly.Dispose()
    }
}

if ($Found.Count -eq 0) {
    throw "No target classes were found."
}

@(
    "SimpleFastGarage - Mono.Cecil Diagnostic"
    "Generated: $(Get-Date)"
    "Classes found: $($Found -join ', ')"
    ""
    $Report
) | Set-Content $ReportPath -Encoding UTF8

Write-Host "`n=== CLASSES FOUND ===" -ForegroundColor Green

$Found | Sort-Object -Unique

Write-Host "`n=== DIAGNOSTIC COMPLETED ===" -ForegroundColor Green

Get-Item $ReportPath |
    Select-Object Name, Length, FullName

code $ReportPath