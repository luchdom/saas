param(
    [string]$WebAppRoot = (Join-Path (Split-Path -Parent $PSScriptRoot) "apps\web"),
    [switch]$AssistedOnly
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

if (-not (Get-Command npm.cmd -ErrorAction SilentlyContinue)) {
    throw "Development-session hard-off checks require npm."
}

$resolvedWebAppRoot = (Resolve-Path -LiteralPath $WebAppRoot).Path
$nextCli = Join-Path $resolvedWebAppRoot "node_modules\next\dist\bin\next"
if (-not (Test-Path -LiteralPath $nextCli -PathType Leaf)) {
    throw "Development-session hard-off checks require installed web dependencies."
}
$validBody = "userId=dev-user-001&tenantId=4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201&platformRole=User"
$leakPattern = "Development Session Adapter|Simulated development context|SAAS_ENABLE_DEVELOPMENT_SESSION_ADAPTER"

function Get-FreeLoopbackPort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    try {
        $listener.Start()
        return ([Net.IPEndPoint]$listener.LocalEndpoint).Port
    } finally {
        $listener.Stop()
    }
}

function Invoke-NotFoundRequest {
    param(
        [Parameter(Mandatory = $true)][string]$Uri,
        [Parameter(Mandatory = $true)][ValidateSet("Get", "Post", "Delete")][string]$Method,
        [Parameter(Mandatory = $true)][string]$Origin
    )

    $arguments = @{
        Uri = $Uri
        Method = $Method
        Headers = @{ Origin = $Origin }
        SkipHttpErrorCheck = $true
        TimeoutSec = 5
    }
    if ($Method -eq "Post") {
        $arguments.ContentType = "application/x-www-form-urlencoded"
        $arguments.Body = $validBody
    }

    $response = Invoke-WebRequest @arguments
    if ($response.StatusCode -ne 404) {
        throw "$Method $Uri returned $($response.StatusCode); expected 404."
    }
    if ($response.Content -match $leakPattern) {
        throw "$Method $Uri leaked Development Session Adapter details while unavailable."
    }
}

function Test-HardOffVariant {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][ValidateSet("development", "production")][string]$Mode,
        [AllowNull()][string]$AdapterFlag,
        [AllowNull()][string]$DemoMode
    )

    Write-Host "Starting $Name hard-off runtime check."
    $port = Get-FreeLoopbackPort
    $origin = "http://127.0.0.1:$port"
    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = "node.exe"
    $startInfo.WorkingDirectory = $resolvedWebAppRoot
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.ArgumentList.Add($nextCli)
    $startInfo.ArgumentList.Add($(if ($Mode -eq "production") { "start" } else { "dev" }))
    $startInfo.ArgumentList.Add("--hostname")
    $startInfo.ArgumentList.Add("127.0.0.1")
    $startInfo.ArgumentList.Add("--port")
    $startInfo.ArgumentList.Add([string]$port)

    foreach ($key in @("SAAS_ENABLE_DEVELOPMENT_SESSION_ADAPTER", "SAAS_DEMO_MODE")) {
        $startInfo.Environment.Remove($key) | Out-Null
    }
    if ($null -ne $AdapterFlag) {
        $startInfo.Environment["SAAS_ENABLE_DEVELOPMENT_SESSION_ADAPTER"] = $AdapterFlag
    }
    if ($null -ne $DemoMode) {
        $startInfo.Environment["SAAS_DEMO_MODE"] = $DemoMode
    }
    $startInfo.Environment["SAAS_API_BASE_URL"] = $(if ($Mode -eq "production") { "https://api.example.test" } else { "http://127.0.0.1:5078" })
    $startInfo.Environment["SAAS_AUTH_ISSUER"] = $(if ($Mode -eq "production") { "https://auth.example.test/" } else { "http://127.0.0.1:5078/" })
    $startInfo.Environment["SAAS_AUTH_INTERNAL_BASE_URL"] = $startInfo.Environment["SAAS_AUTH_ISSUER"]
    $startInfo.Environment["SAAS_WEB_BASE_URL"] = $(if ($Mode -eq "production") { "https://web.example.test/" } else { "$origin/" })
    $startInfo.Environment["SAAS_SESSION_SECRET"] = "test-only-session-secret-not-for-deployment"

    $process = [Diagnostics.Process]::Start($startInfo)
    try {
        $ready = $false
        for ($attempt = 0; $attempt -lt 60; $attempt++) {
            if ($process.HasExited) {
                break
            }
            try {
                $response = Invoke-WebRequest -Uri "$origin/development/session" -SkipHttpErrorCheck -TimeoutSec 2
                if ($response.StatusCode -eq 404) {
                    $ready = $true
                    break
                }
            } catch {
            }
            Start-Sleep -Milliseconds 250
        }
        if (-not $ready) {
            throw "$Name did not become ready with the tool unavailable."
        }

        Invoke-NotFoundRequest -Uri "$origin/development/session" -Method Get -Origin $origin
        Invoke-NotFoundRequest -Uri "$origin/api/dev/session" -Method Post -Origin $origin
        Invoke-NotFoundRequest -Uri "$origin/api/dev/session" -Method Delete -Origin $origin
        Write-Host "${Name}: page and mutation API returned non-disclosing 404 responses."
    } finally {
        if (-not $process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        }
        $process.Dispose()
    }
}

function Reset-NextDevelopmentCache {
    $buildOutput = [IO.Path]::GetFullPath((Join-Path $resolvedWebAppRoot ".next"))
    $ownedPrefix = $resolvedWebAppRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $buildOutput.StartsWith($ownedPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to reset an unexpected Next build-output path."
    }
    if (Test-Path -LiteralPath $buildOutput) {
        Remove-Item -LiteralPath $buildOutput -Recurse -Force
    }
}

function Test-AssistedTransportRuntime {
    Write-Host "Starting assisted transport runtime check."
    $apiPort = Get-FreeLoopbackPort; $webPort = Get-FreeLoopbackPort
    $apiOrigin = "http://127.0.0.1:$apiPort"; $webOrigin = "http://127.0.0.1:$webPort"
    $actorId = "support+fixture@local"; $tenantId = "22222222-2222-4222-8222-222222222222"
    $mock = [Diagnostics.ProcessStartInfo]::new(); $mock.FileName = "node.exe"; $mock.UseShellExecute = $false; $mock.CreateNoWindow = $true
    $mock.ArgumentList.Add("--eval")
    $mock.ArgumentList.Add("const http=require('http');let exits=0,status=0;const id='33333333-3333-4333-8333-333333333333',tenant='22222222-2222-4222-8222-222222222222',actor='support+fixture@local',expiry=new Date(Date.now()+600000).toISOString();http.createServer((q,r)=>{let h=q.headers;if(q.url==='/api/assisted-access/sessions'&&q.method==='POST'){if(h.authorization!=='Bearer synthetic-access'||h['x-assisted-access-session'])return r.writeHead(400).end();return r.writeHead(200,{'content-type':'application/json'}).end(JSON.stringify({sessionId:id,expiresAtUtc:expiry,status:'Active'}));}if(q.url==='/api/assisted-access/session'&&q.method==='DELETE'){exits++;if(h.authorization!=='Bearer synthetic-access'||h['x-assisted-access-session']!==id||h['x-tenant-id']!==tenant)return r.writeHead(400).end();return r.writeHead(exits===2?503:200,{'content-type':'application/json'}).end(exits===3?'{}':JSON.stringify({sessionId:id,status:'Ended',endedAtUtc:new Date().toISOString()}));}if(q.url==='/api/me')return r.writeHead(200).end(JSON.stringify({x:'x'.repeat(70000)}));if(q.url==='/api/assisted-access/session'&&q.method==='GET'){if(status++<2)return r.writeHead(200,{'content-type':'application/json'}).end(JSON.stringify({sessionId:id,status:'Active',canExit:true,actor:{userId:actor,displayName:'Support',platformRole:'Support'},effective:{userId:'target-user',displayName:'Target',platformRole:'User',tenantRole:'Member'},tenant:{tenantId:tenant,name:'Tenant',slug:'tenant'},expiresAtUtc:expiry}));return r.writeHead(status===3?503:403).end();}r.writeHead(404).end();}).listen(Number(process.argv[1]),'127.0.0.1');")
    $mock.ArgumentList.Add([string]$apiPort); $mockProcess = [Diagnostics.Process]::Start($mock); $webProcess = $null
    try {
    $mockReady = $false
    for ($i = 0; $i -lt 40; $i++) {
        if ($mockProcess.HasExited) { break }
        try { Invoke-WebRequest -Uri "$apiOrigin/readiness" -SkipHttpErrorCheck -TimeoutSec 1 | Out-Null; $mockReady = $true; break } catch {}
        Start-Sleep -Milliseconds 100
    }
    if (-not $mockReady) { throw "Assisted transport mock API did not become ready." }
    $web = [Diagnostics.ProcessStartInfo]::new(); $web.FileName = "node.exe"; $web.WorkingDirectory = $resolvedWebAppRoot; $web.UseShellExecute = $false; $web.CreateNoWindow = $true
    $web.ArgumentList.Add($nextCli); $web.ArgumentList.Add("dev"); $web.ArgumentList.Add("--hostname"); $web.ArgumentList.Add("127.0.0.1"); $web.ArgumentList.Add("--port"); $web.ArgumentList.Add([string]$webPort)
    $web.Environment["SAAS_API_BASE_URL"]=$apiOrigin; $web.Environment["SAAS_AUTH_ISSUER"]="$apiOrigin/"; $web.Environment["SAAS_AUTH_INTERNAL_BASE_URL"]="$apiOrigin/"; $web.Environment["SAAS_WEB_BASE_URL"]="$webOrigin/"; $web.Environment["SAAS_SESSION_SECRET"]="local-assisted-runtime-fixture-secret-123"; $web.Environment["SAAS_TEST_SESSION_FIXTURES"]="true"
    $webProcess = [Diagnostics.Process]::Start($web)
        for($i=0;$i -lt 80;$i++){ try { if((Invoke-WebRequest -Uri "$webOrigin/auth/unknown" -SkipHttpErrorCheck -TimeoutSec 2).StatusCode -eq 404){break} }catch{}; Start-Sleep -Milliseconds 250 }
        if($webProcess.HasExited){throw "Assisted transport Next runtime did not start."}
        $workspaceSource = Get-Content -Raw "$resolvedWebAppRoot\lib\workspace.ts"; $source = (Get-Content -Raw "$resolvedWebAppRoot\lib\backend.ts")+$workspaceSource; $actionsSource = Get-Content -Raw "$resolvedWebAppRoot\app\workspace-actions.ts"; if($source -notmatch 'accountDisplayName: actorName' -or $source -notmatch 'profile.assisted.sessionId' -or $source -notmatch 'memberships = assisted' -or $source -notmatch 'reader.cancel' -or $actionsSource -notmatch "session.mode !== 'oidc'" -or $workspaceSource.IndexOf('getAssistedAccessStatus(session)') -ge $workspaceSource.IndexOf('getMe(session)')){throw "Assisted source assertions failed."}
        Push-Location $resolvedWebAppRoot
        try { $fixture = & node.exe --no-warnings --experimental-strip-types --input-type=module --eval "import{createSyntheticOidcCookieFixture as f}from'./lib/session.ts';process.env.SAAS_TEST_SESSION_FIXTURES='true';process.env.SAAS_SESSION_SECRET='local-assisted-runtime-fixture-secret-123';console.log(JSON.stringify(f({userId:'$actorId',platformRole:'Support',accessToken:'synthetic-access',binding:'synthetic-binding',expiresAt:Math.floor(Date.now()/1000)+600})))" }
        finally { Pop-Location }
        $cookies = $fixture | ConvertFrom-Json; $session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $session.Cookies.Add([Uri]$webOrigin, [Net.Cookie]::new($cookies.access.name,$cookies.access.value,"/")); $session.Cookies.Add([Uri]$webOrigin, [Net.Cookie]::new($cookies.idToken.name,$cookies.idToken.value,"/"))
        $body="tenantId=$tenantId&targetUserId=synthetic-target&reason=Runtime+assisted+access+test&durationMinutes=10"
        Push-Location $resolvedWebAppRoot; try { $userFixture = & node.exe --no-warnings --experimental-strip-types --input-type=module --eval "import{createSyntheticOidcCookieFixture as f}from'./lib/session.ts';process.env.SAAS_TEST_SESSION_FIXTURES='true';process.env.SAAS_SESSION_SECRET='local-assisted-runtime-fixture-secret-123';console.log(JSON.stringify(f({userId:'user-fixture',platformRole:'User',accessToken:'synthetic-access',binding:'user-binding',expiresAt:Math.floor(Date.now()/1000)+600})))" } finally { Pop-Location }; $user=$userFixture|ConvertFrom-Json; $userSession=[Microsoft.PowerShell.Commands.WebRequestSession]::new(); $userSession.Cookies.Add([Uri]$webOrigin,[Net.Cookie]::new($user.access.name,$user.access.value,"/"));$userSession.Cookies.Add([Uri]$webOrigin,[Net.Cookie]::new($user.idToken.name,$user.idToken.value,"/"))
        $reject=@{Uri="$webOrigin/auth/assisted";Method="Post";Headers=@{Origin=$webOrigin};ContentType="application/x-www-form-urlencoded";Body=$body;WebSession=$userSession;SkipHttpErrorCheck=$true}; if((Invoke-WebRequest @reject).StatusCode -ne 400){throw "User assisted start was not rejected."}
        $post=@{Uri="$webOrigin/auth/assisted";Method="Post";Headers=@{Origin=$webOrigin};ContentType="application/x-www-form-urlencoded";Body=$body;WebSession=$session;SkipHttpErrorCheck=$true}; $startResponse = Invoke-WebRequest @post; if($startResponse.StatusCode -ne 200){throw "Assisted start returned $($startResponse.StatusCode) instead of persisting a cookie."}
        if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Assisted start cookie was not observed."}
        $delete=@{Uri="$webOrigin/auth/assisted";Method="Delete";Headers=@{Origin=$webOrigin};WebSession=$session;SkipHttpErrorCheck=$true}; if((Invoke-WebRequest @delete).StatusCode -ne 200 -or $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Terminal assisted exit did not clear only its cookie."}
        if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-access"] -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-id-token"]){throw "Actor OIDC cookies were not preserved."}
        if((Invoke-WebRequest @post).StatusCode -ne 200 -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Second assisted start failed."}
        try { Invoke-WebRequest -Uri "$webOrigin/auth/callback?error=invalid" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck | Out-Null } catch {}; if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"] -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-access"]){throw "Failed callback cleared an existing assisted actor."}
        $getMe=Invoke-WebRequest -Uri "$webOrigin/dashboard" -WebSession $session -SkipHttpErrorCheck; if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"] -or $getMe.Content -match 'assisted-recover'){throw "Transient bounded get-me failure cleared assisted state."}
        try { Invoke-WebRequest -Uri "$webOrigin/auth/assisted-recover" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck | Out-Null } catch {}; if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Valid recovery orphaned assisted state."}
        if((Invoke-WebRequest @delete).StatusCode -ne 503 -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Transient exit did not retain assisted state."}
        $transientDashboard=Invoke-WebRequest -Uri "$webOrigin/dashboard" -WebSession $session -SkipHttpErrorCheck; if(-not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"] -or $transientDashboard.Content -match 'assisted-recover'){throw "Transient status did not retain assisted state."}
        $dashboard=Invoke-WebRequest -Uri "$webOrigin/dashboard" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck; $location = $dashboard.Headers['Location']; $streamedRecovery = $dashboard.StatusCode -eq 200 -and $dashboard.Content -match '/auth/assisted-recover'; if(($dashboard.StatusCode -ne 307 -or $location -notmatch '/auth/assisted-recover') -and -not $streamedRecovery){$marker=[regex]::Match($dashboard.Content,'.{0,80}assisted-recover.{0,80}').Value;throw "Rejected status returned $($dashboard.StatusCode) with location '$location' and recovery marker '$marker'."}
        try { Invoke-WebRequest -Uri "$webOrigin/auth/assisted-recover" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck | Out-Null } catch {}
        if($session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"] -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-access"]){throw "Assisted recovery did not preserve actor authentication."}
        if((Invoke-WebRequest @post).StatusCode -ne 200 -or (Invoke-WebRequest @delete).StatusCode -ne 503 -or -not $session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"]){throw "Invalid successful exit did not retain assisted state."}; try { Invoke-WebRequest -Uri "$webOrigin/auth/logout" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck | Out-Null } catch {}; if($session.Cookies.GetCookies([Uri]$webOrigin)["saas-assisted"] -or $session.Cookies.GetCookies([Uri]$webOrigin)["saas-access"]){throw "Logout did not terminate and clear assisted authentication."}
        Write-Host "Assisted transport real Next HTTP runtime passed."
    } finally { foreach($process in @($webProcess,$mockProcess)){if($process -and -not $process.HasExited){$process.Kill($true);$process.WaitForExit()};if($process){$process.Dispose()}} }
}

if ($AssistedOnly) {
    Reset-NextDevelopmentCache
    Test-AssistedTransportRuntime
    return
}

Push-Location $resolvedWebAppRoot
try {
    Write-Host "Building the production web bundle for runtime checks."
    npm.cmd run build
    if ($LASTEXITCODE -ne 0) {
        throw "Production web build failed before the hard-off runtime matrix."
    }
    Write-Host "Production web bundle built."
} finally {
    Pop-Location
}

Test-HardOffVariant -Name "production" -Mode production -AdapterFlag "true" -DemoMode "false"
Reset-NextDevelopmentCache
Test-HardOffVariant -Name "missing opt-in" -Mode development -AdapterFlag $null -DemoMode "false"
Test-HardOffVariant -Name "malformed opt-in" -Mode development -AdapterFlag "TRUE" -DemoMode "false"
Test-HardOffVariant -Name "published demo" -Mode development -AdapterFlag "true" -DemoMode "true"
Test-HardOffVariant -Name "malformed demo mode" -Mode development -AdapterFlag "true" -DemoMode "invalid"
Test-AssistedTransportRuntime

Write-Host "Development-session hard-off runtime matrix passed."
