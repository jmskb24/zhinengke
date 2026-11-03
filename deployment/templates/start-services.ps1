$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$backendRoot = Join-Path $packageRoot 'backend'
$agentRoot = Join-Path $packageRoot 'agent'
$logRoot = Join-Path $packageRoot 'logs'
$nodeEnvFile = Join-Path $backendRoot '.env'
$agentEnvFile = Join-Path $agentRoot '.env'
$backendHealth = 'http://127.0.0.1:48081/health'
$agentHealth = 'http://127.0.0.1:8003/health'

New-Item -ItemType Directory -Force -Path $logRoot | Out-Null

function Import-EnvFile([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Missing configuration file: $Path. Copy the matching .env.example to .env and fill it in."
    }
    foreach ($line in Get-Content -LiteralPath $Path -Encoding UTF8) {
        if ($line -match '^\s*([^#=\s][^=]*)=(.*)$') {
            $name = $matches[1].Trim()
            $value = $matches[2].Trim()
            if ($value.Length -ge 2 -and (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
                $value = $value.Substring(1, $value.Length - 2)
            }
            [Environment]::SetEnvironmentVariable($name, $value, [EnvironmentVariableTarget]::Process)
        }
    }
}

function Test-Healthy([string]$Url) {
    try {
        $result = Invoke-RestMethod -Uri $Url -TimeoutSec 3
        return $result.status -eq 'ok' -or $result.data.status -eq 'ok'
    } catch {
        return $false
    }
}

$node = Get-Command node -ErrorAction Stop
$agentPython = Join-Path $agentRoot '.venv\Scripts\python.exe'
if (-not (Test-Path -LiteralPath $agentPython)) {
    throw "Agent Python environment is missing. Run $PSScriptRoot\install-agent-runtime.ps1 first."
}

if (-not (Test-Healthy $agentHealth)) {
    Import-EnvFile $agentEnvFile
    $env:PYTHONPATH = 'src'
    Start-Process -FilePath $agentPython `
        -ArgumentList @('-m', 'uvicorn', 'apps.agent_api.main:app', '--host', '127.0.0.1', '--port', '8003') `
        -WorkingDirectory $agentRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'agent.stdout.log') `
        -RedirectStandardError (Join-Path $logRoot 'agent.stderr.log') | Out-Null
}

if (-not (Test-Healthy $backendHealth)) {
    Import-EnvFile $nodeEnvFile
    $env:HOST = '127.0.0.1'
    $env:PORT = '48081'
    $env:MINI_STATIC_ROOT = Join-Path $backendRoot 'static'
    $env:AGENT_API_BASE_URL = 'http://127.0.0.1:8003'
    Start-Process -FilePath $node.Source -ArgumentList @('server.mjs') `
        -WorkingDirectory $backendRoot -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $logRoot 'backend.stdout.log') `
        -RedirectStandardError (Join-Path $logRoot 'backend.stderr.log') | Out-Null
}

$backendReady = $false
$agentReady = $false
foreach ($attempt in 1..30) {
    $backendReady = Test-Healthy $backendHealth
    $agentReady = Test-Healthy $agentHealth
    if ($backendReady -and $agentReady) { break }
    Start-Sleep -Seconds 1
}

if (-not $backendReady -or -not $agentReady) {
    throw "Service startup failed. Backend=$backendReady, Agent=$agentReady. Check $logRoot."
}

Write-Host 'Shared backend: http://127.0.0.1:48081/health'
Write-Host 'Python Agent:   http://127.0.0.1:8003/health'
Write-Host 'Admin website:  serve admin-web through Nginx.'
