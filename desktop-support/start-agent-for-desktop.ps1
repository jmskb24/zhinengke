param(
    [Parameter(Mandatory = $true)]
    [string] $AgentRoot,
    [int] $Port = 8003
)

$ErrorActionPreference = 'Stop'
$AgentRoot = [System.IO.Path]::GetFullPath($AgentRoot)
$envFile = Join-Path $AgentRoot '.env'
$logDir = Join-Path $AgentRoot 'var'
$stdoutLog = Join-Path $logDir 'desktop-agent.stdout.log'
$stderrLog = Join-Path $logDir 'desktop-agent.stderr.log'

if (-not (Test-Path -LiteralPath $AgentRoot)) {
    throw "Agent directory not found: $AgentRoot"
}

New-Item -ItemType Directory -Force -Path $logDir | Out-Null

# The Python service intentionally reads process environment variables. Load the
# delivery package's local .env here so the desktop app and the standalone
# startup script use the same model configuration without copying any secrets.
if (Test-Path -LiteralPath $envFile) {
    foreach ($line in Get-Content -LiteralPath $envFile -Encoding UTF8) {
        if ($line -match '^\s*([^#=][^=]*)=(.*)$') {
            $name = $matches[1].Trim()
            $value = $matches[2]
            [Environment]::SetEnvironmentVariable($name, $value)
        }
    }
}

$env:PYTHONPATH = Join-Path $AgentRoot 'src'
$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
if (-not $listener) {
    Start-Process `
        -FilePath 'python' `
        -ArgumentList @('-m', 'uvicorn', 'apps.agent_api.main:app', '--host', '127.0.0.1', '--port', "$Port") `
        -WorkingDirectory $AgentRoot `
        -RedirectStandardOutput $stdoutLog `
        -RedirectStandardError $stderrLog `
        -WindowStyle Hidden | Out-Null
}

for ($attempt = 0; $attempt -lt 24; $attempt++) {
    try {
        $health = Invoke-WebRequest -UseBasicParsing -TimeoutSec 2 "http://127.0.0.1:$Port/health"
        if ($health.StatusCode -eq 200) {
            exit 0
        }
    }
    catch {
        # Uvicorn can need a few seconds to import the runtime and open the port.
    }
    Start-Sleep -Milliseconds 500
}

exit 1
