from __future__ import annotations

from datetime import UTC, datetime
from uuid import uuid4

from customer_service.domain.events import InboundEvent, MessagePayload


def build_demo_event(channel: str, conversation_id: str, customer_id: str, text: str) -> InboundEvent:
    event_id = f"{channel}-{uuid4().hex}"
    return InboundEvent(
        event_id=event_id,
        tenant_id="demo-tenant",
        conversation_id=conversation_id,
        customer_id=customer_id,
        channel=channel,
        message_id=f"msg-{uuid4().hex}",
        message=MessagePayload(text=text),
        occurred_at=datetime.now(UTC),
    )
