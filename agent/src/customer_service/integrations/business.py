from __future__ import annotations

import json
from urllib.parse import urlencode
from urllib.request import Request, urlopen
from typing import Any


class ErpHttpClient:
    def __init__(self, base_url: str, token: str, timeout: float = 10) -> None:
        self.base_url, self.token, self.timeout = base_url.rstrip("/"), token, timeout

    def request(self, method: str, path: str, payload: dict[str, Any] | None = None) -> dict[str, Any]:
        payload = payload or {}
        url = f"{self.base_url}/{path.lstrip('/')}"
        body = None
        if method.upper() == "GET":
            query = urlencode({key: value for key, value in payload.items() if value is not None})
            if query:
                url = f"{url}?{query}"
        else:
            body = json.dumps(payload, ensure_ascii=False).encode()
        req = Request(url, data=body, headers={"Authorization": f"Bearer {self.token}", "Content-Type": "application/json"}, method=method)
        with urlopen(req, timeout=self.timeout) as response:
            return json.loads(response.read())


class HumanFallbackSender:
    def __init__(self, sender: Any, handoff: Any) -> None:
        self.sender, self.handoff = sender, handoff

    def send(self, conversation_id: str, text: str) -> str:
        try:
            return self.sender.send(conversation_id, text)
        except Exception as exc:
            self.handoff.request(conversation_id, reason=f"rpa_failed:{type(exc).__name__}")
            return "handoff_requested"
