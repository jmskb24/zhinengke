@echo off
setlocal
cd /d "%~dp0"

rem Load the local .env file before starting the Agent API.
rem The Python runtime reads os.environ; a .env file is not loaded automatically.
if exist ".env" (
  for /f "usebackq eol=# tokens=1,* delims==" %%A in (".env") do (
    if not "%%A"=="" set "%%A=%%B"
  )
)

if not defined MODEL_API_KEY if not defined SILICONFLOW_API_KEY (
  echo MODEL_API_KEY or SILICONFLOW_API_KEY is not configured in .env.
)
set "PYTHONPATH=src"
start "Cloud Service Agent API" cmd /k "set PYTHONPATH=src&& python -m uvicorn apps.agent_api.main:app --host 127.0.0.1 --port 8003"
timeout /t 2 /nobreak >nul
start "Cloud Service Admin UI" cmd /k "cd /d %~dp0apps\admin_frontend&& pnpm dev --mode env.local -- --host 127.0.0.1 --port 5174"
echo API: http://127.0.0.1:8003/docs
echo Admin UI: http://127.0.0.1:5174/agent-chat-demo
endlocal
