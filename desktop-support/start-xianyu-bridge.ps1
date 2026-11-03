$ErrorActionPreference = 'Stop'
$workspaceRoot = Split-Path -Parent $PSScriptRoot
$bridgeRoot = Join-Path $workspaceRoot 'backend\integrations\xianyu-api'
$logRoot = Join-Path $PSScriptRoot 'logs'
New-Item -ItemType Directory -Force -Path $logRoot | Out-Null
$pidFile = Join-Path $logRoot 'xianyu-bridge.pid'
if (Test-Path $pidFile) {
    $existingPid = 0
    if ([int]::TryParse((Get-Content -LiteralPath $pidFile -Raw).Trim(), [ref]$existingPid)) {
        $existing = Get-Process -Id $existingPid -ErrorAction SilentlyContinue
        if ($existing -and -not $existing.HasExited) {
            Write-Host "Xianyu bridge already running (PID $existingPid)."
            exit 0
        }
    }
}
$python = (Get-Command python -ErrorAction Stop).Source
$env:PYTHONPATH = $bridgeRoot
if ([string]::IsNullOrWhiteSpace($env:XIANYU_BACKEND_URL)) { $env:XIANYU_BACKEND_URL = 'http://127.0.0.1:48081' }
$env:XIANYU_STORE_FILE = Join-Path $env:LOCALAPPDATA 'YunXiaoZhu\merchant-stores.json'
$process = Start-Process -FilePath $python -ArgumentList (Join-Path $bridgeRoot 'bridge.py') -WorkingDirectory $bridgeRoot -WindowStyle Hidden `
    -RedirectStandardOutput (Join-Path $logRoot 'xianyu-bridge.log') `
    -RedirectStandardError (Join-Path $logRoot 'xianyu-bridge-error.log') -PassThru
Set-Content -LiteralPath $pidFile -Value $process.Id -Encoding ascii
Write-Host 'Xianyu bridge started. Logs: desktop-support\logs.'
