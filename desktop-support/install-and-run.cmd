@echo off
setlocal
cd /d "%~dp0"

set "AGENT_ROOT=%~dp0..\agent"
if not exist "%AGENT_ROOT%\apps\agent_api\main.py" (
  echo Cloud Service Agent package was not found:
  echo %AGENT_ROOT%
  pause
  exit /b 1
)

where python >nul 2>nul
if errorlevel 1 (
  echo Python 3.11 or newer is required to start the AI Agent Runtime.
  start "" "https://www.python.org/downloads/"
  pause
  exit /b 1
)

echo Starting Cloud Service Agent Runtime on http://127.0.0.1:8003 ...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-agent-for-desktop.ps1" -AgentRoot "%AGENT_ROOT%" -Port 8003
if errorlevel 1 (
  echo [Warning] Agent Runtime did not become healthy. The desktop app will show the reason and keep local demo data available.
) else (
  echo Agent Runtime is ready. AI buttons will use the connected Python service.
)

echo Starting the integrated local support stack (shared backend, admin, H5)...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-integrated-support.ps1" -RefreshFrontends
if errorlevel 1 (
  echo [Warning] The integrated local support stack did not become healthy.
  echo Check "%~dp0logs" before continuing.
) else (
  echo Integrated local support stack is ready.
)

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK 8 or newer is required. Install it from https://dotnet.microsoft.com/download/dotnet/8.0
  start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
  pause
  exit /b 1
)
for /f "tokens=1 delims=." %%M in ('dotnet --version 2^>nul') do set "DOTNET_MAJOR=%%M"
if not defined DOTNET_MAJOR (
  echo Unable to determine the installed .NET SDK version.
  pause
  exit /b 1
)
if %DOTNET_MAJOR% LSS 8 (
  echo .NET SDK 8 or newer is required. Opening the official installer page...
  start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
  pause
  exit /b 1
)
dotnet run --project "%~dp0YunXiaoZhu.Desktop.csproj"
pause
