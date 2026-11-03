from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime
import hashlib
import hmac
import json
import os
from urllib.request import Request, urlopen


@dataclass(frozen=True)
class ChannelMessage:
    event_id: str
    channel: str
    external_conversation_id: str
    external_message_id: str
    customer_id: str
    text: str
    occurred_at: datetime


class ChannelAdapter:
    channel: str

    def verify(self, body: bytes, signature: str, secret: str) -> bool:
        expected = hmac.new(secret.encode(), body, hashlib.sha256).hexdigest()
        return hmac.compare_digest(expected, signature)

    def normalize(self, payload: dict[str, object]) -> ChannelMessage:
        return ChannelMessage(str(payload["event_id"]), self.channel, str(payload["conversation_id"]), str(payload["message_id"]), str(payload.get("customer_id", "unknown")), str(payload["text"]), datetime.fromisoformat(str(payload["occurred_at"])))


class GenericChannelAdapter(ChannelAdapter):
    def __init__(self, channel: str) -> None:
        self.channel = channel


class OutboundDelivery:
    """Outbound channel boundary.

    The delivery is recorded as accepted in demo mode. A real channel can be
    enabled by setting ``OUTBOUND_WEBHOOK_URL``; the same payload is then sent
    to that adapter without changing Agent Runtime callers.
    """

    def __init__(self, webhook_url: str | None = None, timeout: float = 10) -> None:
        self.webhook_url = webhook_url or os.getenv("OUTBOUND_WEBHOOK_URL", "").strip()
        self.timeout = timeout

    def send(self, conversation_id: str, text: str) -> dict[str, str]:
        payload = {"conversation_id": conversation_id, "text": text}
        if self.webhook_url:
            request = Request(
                self.webhook_url,
                data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urlopen(request, timeout=self.timeout) as response:
                return {"status": "delivered", "conversation_id": conversation_id, "http_status": str(response.status)}
        return {"status": "accepted", "conversation_id": conversation_id, "text": text}
