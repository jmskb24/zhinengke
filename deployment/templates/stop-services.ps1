$ErrorActionPreference = 'Stop'
$ports = @{
    48081 = 'server.mjs'
    8003 = 'apps.agent_api.main:app'
}

foreach ($port in $ports.Keys) {
    $listeners = @(Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue)
    foreach ($listener in $listeners) {
        $processId = [int]$listener.OwningProcess
        $processInfo = Get-CimInstance Win32_Process -Filter "ProcessId = $processId" -ErrorAction SilentlyContinue
        if ($processInfo -and $processInfo.CommandLine -like "*$($ports[$port])*" ) {
            Stop-Process -Id $processId -Force
            Write-Host "Stopped packaged service on port $port (PID $processId)."
        } else {
            Write-Warning "Port $port is owned by another process; left it running."
        }
    }
}
