Set-StrictMode -Version Latest

function Get-RepoRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

function Test-CommandAvailable {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name
    )

    return $null -ne (Get-Command $Name -ErrorAction SilentlyContinue)
}

function Get-PrimaryTargetFramework {
    param(
        [string]$ProjectPath = (Join-Path (Get-RepoRoot) "src/SaaS/SaaS.csproj")
    )

    if (-not (Test-Path $ProjectPath)) {
        return $null
    }

    [xml]$projectXml = Get-Content $ProjectPath -Raw
    foreach ($group in @($projectXml.Project.PropertyGroup)) {
        if ($group.TargetFramework) {
            return [string]$group.TargetFramework
        }

        if ($group.TargetFrameworks) {
            return ([string]$group.TargetFrameworks).Split(";")[0]
        }
    }

    return $null
}

function Get-RequiredDotnetMajor {
    $targetFramework = Get-PrimaryTargetFramework
    if (-not $targetFramework) {
        return $null
    }

    if ($targetFramework -match "^net(\d+)\.") {
        return [int]$Matches[1]
    }

    return $null
}

function Get-InstalledDotnetSdks {
    if (-not (Test-CommandAvailable "dotnet")) {
        return @()
    }

    return @(dotnet --list-sdks 2>$null)
}

function Test-DotnetMajorInstalled {
    param(
        [Parameter(Mandatory = $true)]
        [int]$Major
    )

    foreach ($sdk in Get-InstalledDotnetSdks) {
        if ($sdk -match "^(\d+)\.") {
            if ([int]$Matches[1] -eq $Major) {
                return $true
            }
        }
    }

    return $false
}

function New-CheckResult {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,
        [Parameter(Mandatory = $true)]
        [ValidateSet("PASS", "WARN", "FAIL")]
        [string]$Status,
        [Parameter(Mandatory = $true)]
        [bool]$Required,
        [Parameter(Mandatory = $true)]
        [string]$Details
    )

    return [pscustomobject]@{
        Name     = $Name
        Status   = $Status
        Required = if ($Required) { "yes" } else { "no" }
        Details  = $Details
    }
}

function Write-CheckResults {
    param(
        [Parameter(Mandatory = $true)]
        [array]$Results
    )

    $table = $Results | Format-Table -AutoSize | Out-String
    Write-Host $table.TrimEnd()
}

function Ensure-ArtifactsDirectory {
    $artifactsRoot = Join-Path (Get-RepoRoot) ".artifacts"
    $harnessRoot = Join-Path $artifactsRoot "harness"

    New-Item -ItemType Directory -Force -Path $harnessRoot | Out-Null
    return $harnessRoot
}

function Get-ComposePath {
    $composePath = Join-Path (Get-RepoRoot) "compose.yaml"
    if (-not (Test-Path $composePath)) {
        throw "compose.yaml not found at $composePath"
    }

    return $composePath
}

function Get-WebAppRoot {
    return [System.IO.Path]::Combine((Get-RepoRoot), "apps", "web")
}

function Wait-ForContainerHealthy {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ContainerName,
        [int]$TimeoutSeconds = 60
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Seconds 2
        $status = docker inspect --format "{{.State.Health.Status}}" $ContainerName 2>$null
        if ($status -eq "healthy") {
            return $true
        }
    } while ((Get-Date) -lt $deadline)

    return $false
}
