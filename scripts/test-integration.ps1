[CmdletBinding()]
param(
    [switch]$CatalogOnly,
    [switch]$KeepResources,
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root "tests/SaaS.Integration.Tests/SaaS.Integration.Tests.csproj"
if (!$NoBuild) {
    dotnet build $project -p:UseSharedCompilation=false -nodeReuse:false
    if ($LASTEXITCODE -ne 0) { throw "Integration build failed." }
}

$runId = [Guid]::NewGuid().ToString("N")
$role = "saas_$runId"
$password = [Guid]::NewGuid().ToString("N")
$containerName = "saas-integration-$runId"
$containerId = $null
$environmentNames = @(
    "ASPNETCORE_ENVIRONMENT", "DOTNET_ENVIRONMENT", "ConnectionStrings__DefaultConnection",
    "Application__ApplyMigrationsOnStartup", "Application__SeedReferenceData", "SAAS_DEMO_MODE", "SAAS_DEMO_PASSWORD",
    "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD", "SAAS_TEST_POSTGRES_RUN",
    "SAAS_TEST_POSTGRES_PORT", "SAAS_TEST_POSTGRES_PASSWORD"
)
$previous = @{}
foreach ($name in $environmentNames) {
    if (Test-Path "Env:$name") { $previous[$name] = (Get-Item "Env:$name").Value }
}

function Invoke-FixtureSql([string]$Database, [string]$Sql) {
    $output = @(& docker exec $containerId psql --no-psqlrc -U $role -d $Database -v ON_ERROR_STOP=1 -Atc $Sql)
    if ($LASTEXITCODE -ne 0) { throw "Fixture SQL failed in $Database." }
    return $output
}

try {
    foreach ($name in $environmentNames) { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }
    $id = & docker run --detach --rm --name $containerName --label "saas.test.run=$runId" `
        --env "POSTGRES_DB=postgres" --env "POSTGRES_USER=$role" --env "POSTGRES_PASSWORD=$password" `
        --publish "127.0.0.1::5432" postgres:16
    if ($LASTEXITCODE -ne 0 -or $id -notmatch '^[0-9a-f]{64}$') { throw "Could not start the PostgreSQL 16 fixture." }
    $containerId = $id.Trim()
    $json = & docker inspect $containerId
    if ($LASTEXITCODE -ne 0) { throw "Could not inspect the owned PostgreSQL container." }
    $container = @($json | ConvertFrom-Json)[0]
    $binding = @($container.NetworkSettings.Ports.'5432/tcp')
    if ($container.Id -ne $containerId -or $container.Config.Labels.'saas.test.run' -ne $runId -or
        $binding.Count -ne 1 -or $binding[0].HostIp -ne "127.0.0.1") {
        throw "The published PostgreSQL endpoint does not belong to this run."
    }
    $port = [int]$binding[0].HostPort
    if ($port -lt 1 -or $port -gt 65535) { throw "Invalid PostgreSQL port." }
    $ready = $false
    foreach ($attempt in 1..45) {
        & docker exec $containerId pg_isready -h 127.0.0.1 -U $role -d postgres *> $null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Seconds 1
    }
    if (!$ready) { throw "PostgreSQL did not become ready within 45 seconds." }

    $env:SAAS_TEST_POSTGRES_RUN = $runId
    $env:SAAS_TEST_POSTGRES_PORT = "$port"
    $env:SAAS_TEST_POSTGRES_PASSWORD = $password
    $fixtures = if ($CatalogOnly) { @("catalog") } else { @("catalog", "tasks") }
    foreach ($fixture in $fixtures) {
        $db = "saas_${fixture}_$runId"
        Invoke-FixtureSql postgres "CREATE DATABASE $db" | Out-Null
        Invoke-FixtureSql postgres "COMMENT ON DATABASE $db IS 'saas-integration:$runId'" | Out-Null
    }

    if ($CatalogOnly) {
        & "$PSScriptRoot/test-project.ps1" -Project $project -Filter "FullyQualifiedName~CatalogPostgresProofTests"
    } else {
        & "$PSScriptRoot/test-project.ps1" -Project $project
    }

    $catalog = "saas_catalog_$runId"
    $indexes = @(Invoke-FixtureSql $catalog "SELECT extname FROM pg_extension WHERE extname = 'pg_trgm'; SELECT indexname FROM pg_indexes WHERE schemaname = 'public' AND tablename = 'catalog_items' AND indexname IN ('ix_catalog_items_search_document_gin', 'ix_catalog_items_search_text_trgm', 'ix_catalog_items_search_name_trgm') ORDER BY indexname;")
    $expected = @("pg_trgm", "ix_catalog_items_search_document_gin", "ix_catalog_items_search_text_trgm", "ix_catalog_items_search_name_trgm")
    if (Compare-Object $expected $indexes) { throw "Catalog extension or search index missing." }
    # Temporarily hide both tenant-prefixed btrees to verify the trigram index path.
    $plan = Invoke-FixtureSql $catalog 'BEGIN; DROP INDEX public."IX_catalog_items_tenant_id_is_active_type_id", public."IX_catalog_items_tenant_id_tax_rate_id"; SET LOCAL enable_seqscan = off; SET LOCAL pg_trgm.similarity_threshold = 0.2; EXPLAIN (COSTS OFF) SELECT id FROM public.catalog_items WHERE tenant_id = ''4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201'' AND is_active = TRUE AND search_name % ''cafe moido aurorra''; ROLLBACK;'
    if (!($plan -match "ix_catalog_items_search_name_trgm")) { throw "Catalog trigram index path missing." }
    Write-Host "PostgreSQL 16 Catalog extension, index and query-plan checks passed."
} finally {
    foreach ($name in $environmentNames) {
        if ($previous.ContainsKey($name)) { Set-Item "Env:$name" $previous[$name] }
        else { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }
    }
    if ($containerId -and !$KeepResources) {
        & docker rm --force --volumes $containerId | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not remove owned fixture $containerName." }
        Write-Host "Removed $containerName."
    } elseif ($containerId) {
        Write-Host "Retained $containerName by request."
    }
}
