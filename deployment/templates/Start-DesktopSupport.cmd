@echo off
setlocal
rem YunXiaoFu server connection: admin entry point 1.14.139.54:8081
rem Agent is proxied through the same entry point at /agent-api/.
set "CLOUD_SHARED_API_BASE_URL=http://1.14.139.54:8081"
set "CLOUD_AGENT_API_BASE_URL=http://1.14.139.54:8081/agent-api"
rem If the server agent.env sets AGENT_SERVICE_TOKEN, uncomment and fill this:
rem set "CLOUD_AGENT_SERVICE_TOKEN=REPLACE_WITH_THE_SERVER_AGENT_SERVICE_TOKEN"
start "" "%~dp0YunXiaoZhu.Desktop.exe"
