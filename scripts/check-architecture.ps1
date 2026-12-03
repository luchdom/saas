. (Join-Path $PSScriptRoot "common.ps1")

$repoRoot = Get-RepoRoot
$srcRoot = Join-Path $repoRoot "src/SaaS"
$errors = New-Object System.Collections.Generic.List[string]

$controllerFiles = @(Get-ChildItem $srcRoot -Recurse -File -Filter "*Controller.cs" -ErrorAction SilentlyContinue)
foreach ($file in $controllerFiles) {
    $errors.Add("Controllers are forbidden: $($file.FullName)")
}

$controllerDirs = @(Get-ChildItem $srcRoot -Recurse -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq "Controllers" })
foreach ($dir in $controllerDirs) {
    $errors.Add("Controllers folders are forbidden: $($dir.FullName)")
}

foreach ($name in @("Requests", "Handlers", "Repositories")) {
    $globalPath = Join-Path $srcRoot $name
    if (Test-Path $globalPath) {
        $errors.Add("Global '$name' folders are forbidden: $globalPath")
    }
}

$modulesRoot = Join-Path $srcRoot "Modules"
if (Test-Path $modulesRoot) {
    foreach ($module in Get-ChildItem $modulesRoot -Directory) {
        foreach ($name in @("Requests", "Handlers", "Repositories")) {
            $path = Join-Path $module.FullName $name
            if (Test-Path $path) {
                $errors.Add("Module-level '$name' folder is forbidden: $path")
            }
        }
    }
}

$infrastructureRepositories = @(Get-ChildItem (Join-Path $srcRoot "Infrastructure") -Recurse -File -Filter "*Repository.cs" -ErrorAction SilentlyContinue)
foreach ($file in $infrastructureRepositories) {
    $errors.Add("Repository implementation found under Infrastructure: $($file.FullName)")
}

if ($errors.Count -eq 0) {
    Write-Host "Architecture checks passed."
    exit 0
}

Write-Host "Architecture checks failed:"
foreach ($error in $errors) {
    Write-Host "- $error"
}

exit 1
