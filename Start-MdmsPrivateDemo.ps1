param(
    [switch]$Build,
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$backend = Join-Path (Split-Path -Parent $PSScriptRoot) 'MDMS-Backend'
$connector = 'mdms-private-access'
$image = 'tailscale/tailscale:v1.106.4'
$stateVolume = 'mdms-private-access-state'
$bridgePort = 15444

function Invoke-Docker {
    docker @args
    if ($LASTEXITCODE -ne 0) { throw "Docker failed with exit code $LASTEXITCODE." }
}

$buildOption = if ($Build) { '--build' } else { '--no-build' }
Invoke-Docker compose --project-directory $backend up $buildOption -d --wait --wait-timeout 300 mdms-api mdms-worker
Invoke-Docker compose --project-directory $PSScriptRoot up $buildOption -d --wait --wait-timeout 300 mdms-razor
$razorContainer = (Invoke-Docker compose --project-directory $PSScriptRoot ps --quiet mdms-razor).Trim()
$razor = (Invoke-Docker inspect $razorContainer | ConvertFrom-Json)[0]

$existing = docker container ls -a --filter "name=^/${connector}$" --format '{{.ID}}'
if ($LASTEXITCODE -ne 0) { throw 'Cannot locate the private connector.' }
if ($existing) {
    $old = (Invoke-Docker inspect $existing | ConvertFrom-Json)[0]
    if ($old.Config.Image -ne $image -or $stateVolume -notin $old.Mounts.Name) {
        throw "The name $connector is already in use by a different container."
    }

    # Docker stores the Razor container ID in the connector's network mode.
    if ($old.HostConfig.NetworkMode -ne "container:$($razor.Id)") {
        if ($old.State.Running) { Invoke-Docker stop $existing | Out-Null }
        Invoke-Docker rm $existing | Out-Null
        $existing = $null
    } elseif (!$old.State.Running) {
        Invoke-Docker start $existing | Out-Null
    }
}

if (!$existing) {
    Invoke-Docker run -d --name $connector --restart unless-stopped --network "container:$($razor.Id)" `
        --mount "type=volume,source=$stateVolume,target=/var/lib/tailscale" `
        -e TS_HOSTNAME=mdms-razor -e TS_STATE_DIR=/var/lib/tailscale `
        -e TS_USERSPACE=true -e TS_AUTH_ONCE=true -e TS_ACCEPT_DNS=false $image | Out-Null
}

$status = $null
for ($attempt = 0; $attempt -lt 30; $attempt++) {
    $status = docker exec $connector tailscale status --json 2>$null | ConvertFrom-Json
    if ($status.BackendState -eq 'Running' -or $status.AuthURL) { break }
    Start-Sleep -Seconds 1
}
if ($status.BackendState -ne 'Running') {
    if ($status.AuthURL) {
        if (!$NoBrowser) { Start-Process $status.AuthURL }
        Write-Host "Sign in to Tailscale at $($status.AuthURL), then rerun this script."
        exit 1
    }
    throw 'The Tailscale connector did not become ready.'
}

Invoke-Docker exec $connector tailscale serve --bg http://127.0.0.1:8080
$hostName = $status.Self.DNSName.TrimEnd('.')
$address = (Invoke-Docker exec $connector tailscale ip -4).Trim()
$login = "https://$hostName/login"

$bridgePath = Join-Path $PSScriptRoot 'scripts/private-demo-bridge.cjs'
$listener = Get-NetTCPConnection -LocalAddress 127.0.0.1 -LocalPort $bridgePort -State Listen -ErrorAction SilentlyContinue
if ($listener) {
    $process = Get-CimInstance Win32_Process -Filter "ProcessId=$($listener.OwningProcess)"
    if ($process.Name -ne 'node.exe' -or !$process.CommandLine.Contains($bridgePath)) {
        throw "Local port $bridgePort is occupied by another application."
    }
    if (!$process.CommandLine.EndsWith(" $address")) {
        Stop-Process -Id $listener.OwningProcess
        $listener = $null
    }
}
if (!$listener) {
    $node = (Get-Command node.exe -ErrorAction Stop).Source
    Start-Process $node -ArgumentList @('"' + $bridgePath + '"', $bridgePort, $address) -WindowStyle Hidden
}

for ($attempt = 0; $attempt -lt 20; $attempt++) {
    if (Get-NetTCPConnection -LocalAddress 127.0.0.1 -LocalPort $bridgePort -State Listen -ErrorAction SilentlyContinue) { break }
    Start-Sleep -Milliseconds 250
}

$httpStatus = curl.exe --noproxy '*' --connect-to "${hostName}:443:127.0.0.1:$bridgePort" `
    --retry 2 --retry-connrefused --max-time 15 -fsS -o NUL -w '%{http_code}' $login
if ($LASTEXITCODE -ne 0 -or $httpStatus -ne '200') {
    throw 'The private HTTPS login check failed.'
}

Write-Host "Private HTTPS login verified: $login"
if (!$NoBrowser) {
    $chrome = Join-Path $env:ProgramFiles 'Google/Chrome/Application/chrome.exe'
    if (!(Test-Path -LiteralPath $chrome)) { throw 'Google Chrome was not found in Program Files.' }
    $profilePath = Join-Path $env:TEMP 'mdms-private-demo-chrome'
    Start-Process $chrome -ArgumentList @(
        '--user-data-dir="' + $profilePath + '"',
        '--host-resolver-rules="MAP ' + $hostName + " 127.0.0.1:$bridgePort" + '"',
        '--no-proxy-server',
        '--no-first-run',
        '--new-window',
        $login
    )
}
