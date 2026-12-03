[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Project,
    [string]$Filter
)

$ErrorActionPreference = "Stop"
$results = Join-Path ([IO.Path]::GetTempPath()) ("saas-trx-" + [Guid]::NewGuid().ToString("N"))
[IO.Directory]::CreateDirectory($results) | Out-Null
try {
    $testArgs = @("test", $Project, "--no-build", "--results-directory", $results, "--logger", "trx;LogFileName=suite.trx")
    if ($Filter) { $testArgs += @("--filter", $Filter) }
    & dotnet @testArgs
    if ($LASTEXITCODE -ne 0) { throw "Tests failed in $Project." }

    # VSTest can exit successfully when a filter matches nothing or every test is skipped.
    $path = Join-Path $results "suite.trx"
    if (!(Test-Path -LiteralPath $path)) { throw "No test results for $Project." }
    [xml]$trx = Get-Content -LiteralPath $path -Raw
    if ([int]$trx.TestRun.ResultSummary.Counters.executed -lt 1) {
        throw "Zero tests executed in $Project (filter '$Filter')."
    }
} finally {
    Remove-Item -LiteralPath $results -Recurse -Force
}
