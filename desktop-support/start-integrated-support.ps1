param(
    [switch]$RefreshFrontends
)

$ErrorActionPreference = 'Stop'
$workspaceRoot = Split-Path -Parent $PSScriptRoot
$agentRoot = Join-Path $workspaceRoot 'agent'
$sharedRoot = Join-Path $workspaceRoot 'backend'
$adminRoot = Join-Path $workspaceRoot 'admin-web'
$miniRoot = Join-Path $workspaceRoot 'miniapp'
$adminUrl = 'http://127.0.0.1:5173/'
$miniUrl = 'http://127.0.0.1:5174/'
$miniChatUrl = 'http://127.0.0.1:5174/#/pages/chat/index'
$xianyuBridgeRoot = Join-Path $workspaceRoot 'backend\integrations\xianyu-api'
$logRoot = Join-Path $PSScriptRoot 'logs'
New-Item -ItemType Directory -Force -Path $logRoot | Out-Null

$python = (Get-Command python -ErrorAction Stop).Source
$node = (Get-Command node -ErrorAction Stop).Source

function Test-Endpoint([string]$Url) {
    try {
        $response = Invoke-RestMethod -Uri $Url -TimeoutSec 2
        return $response.status -eq 'ok' -or $response.data.status -eq 'ok'
    } catch {
        return $false
    }
}

function Test-Frontend([string]$Url) {
    try {
        $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2
        return $response.StatusCode -eq 200
    } catch {
        return $false
    }
}

function Test-MiniH5([string]$Url) {
    try {
        $html = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2
        if ($html.StatusCode -ne 200) { return $false }

        # A stale Vite process can return index.html successfully while the
        # Uni-App entry is still uncompiled, which produces a blank page.
        $entryUrl = $Url.TrimEnd('/') + '/main.js'
        $entry = Invoke-WebRequest -Uri $entryUrl -UseBasicParsing -TimeoutSec 5
        return $entry.StatusCode -eq 200 -and
            $entry.Content.Contains('pages-json-js') -and
            $entry.Content.Contains('.mount')
    } catch {
        return $false
    }
}

function Stop-Listener([int]$Port) {
    $listeners = @(Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue)
    foreach ($listener in $listeners) {
        if ($listener.OwningProcess -and $listener.OwningProcess -ne $PID) {
            Stop-Process -Id $listener.OwningProcess -Force -ErrorAction SilentlyContinue
        }
    }
}

if ($RefreshFrontends) {
    Stop-Listener 5173
    Stop-Listener 5174
}

if (-not (Test-Endpoint 'http://127.0.0.1:48081/health')) {
    $env:AGENT_API_BASE_URL = 'http://127.0.0.1:8003'
    Start-Process -FilePath $node -ArgumentList 'server.mjs' -WorkingDirectory $sharedRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'shared-backend.log') `
        -RedirectStandardError (Join-Path $logRoot 'shared-backend-error.log') | Out-Null
}

if (-not (Test-Endpoint 'http://127.0.0.1:8003/health')) {
    $agentEnvFile = Join-Path $agentRoot '.env'
    if (Test-Path -LiteralPath $agentEnvFile) {
        foreach ($line in Get-Content -LiteralPath $agentEnvFile -Encoding UTF8) {
            if ($line -match '^\s*([^#=][^=]*)=(.*)$') {
                [Environment]::SetEnvironmentVariable($matches[1].Trim(), $matches[2])
            }
        }
    }
    $env:PYTHONPATH = Join-Path $agentRoot 'src'
    Start-Process -FilePath $python -ArgumentList @('-m', 'uvicorn', 'apps.agent_api.main:app', '--host', '0.0.0.0', '--port', '8003') `
        -WorkingDirectory $agentRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'agent-api.log') `
        -RedirectStandardError (Join-Path $logRoot 'agent-api-error.log') | Out-Null
}

foreach ($attempt in 1..30) {
    $sharedReady = Test-Endpoint 'http://127.0.0.1:48081/health'
    $agentReady = Test-Endpoint 'http://127.0.0.1:8003/health'
    if ($sharedReady -and $agentReady) { break }
    Start-Sleep -Seconds 1
}

if (-not $sharedReady -or -not $agentReady) {
    throw "服务未就绪。请检查 $logRoot 中的日志。共享后端=$sharedReady，Agent=$agentReady"
}

# The two browser frontends are part of the integrated demo. Repair a stale
# Vite process that is serving the wrong working directory (typically 404 at /).
if (-not (Test-Frontend $adminUrl)) {
    Stop-Listener 5173
    $adminVite = Join-Path $adminRoot 'node_modules\vite\bin\vite.js'
    Start-Process -FilePath $node -ArgumentList @($adminVite, '--host', '127.0.0.1', '--port', '5173') `
        -WorkingDirectory $adminRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'admin-frontend.log') `
        -RedirectStandardError (Join-Path $logRoot 'admin-frontend-error.log') | Out-Null
}

if (-not (Test-MiniH5 $miniUrl)) {
    Stop-Listener 5174
    $miniVite = Join-Path $miniRoot 'node_modules\vite\bin\vite.js'
    Start-Process -FilePath $node -ArgumentList @($miniVite, '--mode', 'development', '--host', '127.0.0.1', '--port', '5174') `
        -WorkingDirectory $miniRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'mini-frontend.log') `
        -RedirectStandardError (Join-Path $logRoot 'mini-frontend-error.log') | Out-Null
}

$adminReady = $false
$miniReady = $false
foreach ($attempt in 1..30) {
    $adminReady = Test-Frontend $adminUrl
    $miniReady = Test-MiniH5 $miniUrl
    if ($adminReady -and $miniReady) { break }
    Start-Sleep -Seconds 1
}

if (-not $adminReady -or -not $miniReady) {
    throw "前端未就绪。请检查 $logRoot 中的日志。管理端=$adminReady，小程序 H5=$miniReady"
}

# Open both browser pages with a fresh local query value. This prevents an
# already-open tab from keeping an old H5 bundle after source changes.
$launchVersion = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$adminLaunchUrl = "$adminUrl?localVersion=$launchVersion"
$miniLaunchUrl = "$miniUrl?localVersion=$launchVersion"
$browserExe = (Get-Command msedge.exe -ErrorAction SilentlyContinue).Source
if (-not $browserExe) {
    foreach ($candidate in @(
        'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
        'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
    )) {
        if (Test-Path -LiteralPath $candidate) {
            $browserExe = $candidate
            break
        }
    }
}
if ($browserExe) {
    Start-Process -FilePath $browserExe -ArgumentList @($adminLaunchUrl) | Out-Null
    Start-Process -FilePath $browserExe -ArgumentList @($miniLaunchUrl) | Out-Null
} else {
    Write-Warning '未找到 Edge。服务已启动，请手动打开管理端和小程序 H5 地址。'
}

Write-Host '共享客服后端: http://127.0.0.1:48081'
Write-Host 'Python Agent: http://127.0.0.1:8003'
Write-Host '管理端: http://127.0.0.1:5173'
Write-Host '小程序 H5: http://127.0.0.1:5174'
Write-Host "在线客服测试页: $miniChatUrl"
Write-Host "闲鱼桥接: 使用 .\desktop-support\start-xianyu-bridge.ps1 启动（需先在桌面端配置 Cookie）"
Write-Host '已打开管理端和小程序 H5 页面。'
