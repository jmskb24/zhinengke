$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$agentRoot = Join-Path $packageRoot 'agent'
$venvPython = Join-Path $agentRoot '.venv\Scripts\python.exe'

if (Test-Path -LiteralPath $venvPython) {
    Write-Host "Python environment already exists: $venvPython"
    exit 0
}

$pyLauncher = Get-Command py -ErrorAction SilentlyContinue
if ($pyLauncher) {
    & $pyLauncher.Source -3.11 -m venv (Join-Path $agentRoot '.venv')
} else {
    $python = Get-Command python -ErrorAction Stop
    $version = & $python.Source -c 'import sys; print(f"{sys.version_info.major}.{sys.version_info.minor}")'
    if ([version]$version -lt [version]'3.11') {
        throw "Python 3.11 or newer is required; found $version. Install Python 3.11+ or the Windows py launcher."
    }
    & $python.Source -m venv (Join-Path $agentRoot '.venv')
}

if (-not (Test-Path -LiteralPath $venvPython)) {
    throw 'Virtual environment creation failed.'
}

& $venvPython -m pip install --upgrade pip
& $venvPython -m pip install -e $agentRoot
Write-Host 'Python Agent dependencies installed.'
