param(
    [Parameter(Mandatory = $true)][string]$SiteDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$cli = "src/DocRefract.Cli/bin/Release/net10.0/docrefract.dll"
$before = "examples/shifted-total/before.pdf"
$after = "examples/shifted-total/after.pdf"
$layout = Join-Path $SiteDirectory "layout"

dotnet $cli $before $before --out artifacts/layout-identical --json-only
if ($LASTEXITCODE -ne 0) { throw "Identical documents must pass." }

dotnet $cli $before $after --out artifacts/layout-text --fail-on content --json-only
if ($LASTEXITCODE -ne 0) { throw "The text-only policy must pass." }

dotnet $cli $before $after --out $layout --fail-on layout
if ($LASTEXITCODE -ne 1) { throw "Expected exactly a layout policy failure." }

$report = Get-Content -LiteralPath (Join-Path $layout "diff.json") -Raw -Encoding UTF8 | ConvertFrom-Json
if ($report.summary.total -ne 1 -or $report.summary.layout -ne 1 -or
    $report.changes[0].beforeBox.x -ne 72 -or $report.changes[0].afterBox.x -ne 144 -or
    $report.changes[0].beforeText -cne "USD 1,200.00" -or
    $report.changes[0].afterText -cne $report.changes[0].beforeText) {
    throw "Expected the same amount shifted 72 pt to the right."
}

Write-Host "Verified layout example: no text changes, one shifted total."
exit 0
