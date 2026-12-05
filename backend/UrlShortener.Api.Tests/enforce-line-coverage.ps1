param(
    [Parameter(Mandatory = $true)]
    [string]$ResultsDirectory,
    [double]$Minimum = 0.80
)

$ErrorActionPreference = "Stop"

function Walk-Lines($node, [ref]$covered, [ref]$coverable) {
    if ($null -eq $node) { return }
    if ($node -is [System.Management.Automation.PSCustomObject]) {
        foreach ($property in $node.PSObject.Properties) {
            if ($property.Name -eq "Lines") {
                foreach ($hit in $property.Value.PSObject.Properties) {
                    $coverable.Value++
                    if ([int]$hit.Value -gt 0) { $covered.Value++ }
                }
            }
            else {
                Walk-Lines $property.Value $covered $coverable
            }
        }
    }
}

$root = $ResultsDirectory
if (-not [System.IO.Path]::IsPathRooted($root)) {
    $root = Join-Path (Get-Location) $ResultsDirectory
}

if (-not (Test-Path -LiteralPath $root)) {
    Write-Error "Coverage directory was not created: $root"
    exit 1
}

$report = Get-ChildItem -LiteralPath $root -Filter coverage.json -Recurse -File |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if ($null -eq $report) {
    Write-Error "No coverage.json under $root"
    exit 1
}

$raw = Get-Content -LiteralPath $report.FullName -Raw | ConvertFrom-Json
$covered = 0
$coverable = 0
Walk-Lines $raw ([ref]$covered) ([ref]$coverable)

if ($coverable -eq 0) {
    Write-Error "coverage.json has no coverable lines: $($report.FullName)"
    exit 1
}

$ratio = $covered / $coverable
Write-Host "Line coverage $covered/$coverable = $ratio ($($report.FullName))"

if ($ratio -lt $Minimum) {
    Write-Error "Line coverage $ratio is below $Minimum"
    exit 1
}
