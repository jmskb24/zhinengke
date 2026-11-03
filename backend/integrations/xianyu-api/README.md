# Xianyu bridge

This bridge uses the WebSocket protocol implementation from [cv-cat/XianYuApis](https://github.com/cv-cat/XianYuApis) and forwards messages through the shared support backend.

1. Add an 闲鱼店铺 in the desktop app. Paste the logged-in browser Cookie when prompted. The desktop app stores it protected by Windows DPAPI for the current Windows user.
2. Install dependencies once with `python -m pip install -r backend/integrations/xianyu-api/requirements.txt`.
3. Start `desktop-support/start-xianyu-bridge.ps1` while the shared backend is running.

The bridge reads all configured Xianyu stores from `%LOCALAPPDATA%\YunXiaoZhu\merchant-stores.json`, receives inbound WebSocket messages, and sends queued AI or operator replies. Keep the bridge running on the same Windows account that created the stores because DPAPI secrets are user-bound.
