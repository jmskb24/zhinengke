from __future__ import annotations

from datetime import datetime
from enum import StrEnum
from typing import Any

from pydantic import BaseModel, Field


class MessageType(StrEnum):
    TEXT = "text"


class SenderType(StrEnum):
    CUSTOMER = "customer"
    AI = "ai"
    HUMAN = "human"
    SYSTEM = "system"


class MessagePayload(BaseModel):
    type: MessageType = MessageType.TEXT
    text: str = Field(min_length=1, max_length=4000)


class InboundEvent(BaseModel):
    event_id: str = Field(min_length=1, max_length=128)
    tenant_id: str = Field(min_length=1, max_length=128)
    conversation_id: str = Field(min_length=1, max_length=128)
    customer_id: str = Field(min_length=1, max_length=128)
    channel: str = Field(min_length=1, max_length=64)
    message_id: str = Field(min_length=1, max_length=128)
    message: MessagePayload
    occurred_at: datetime
    trace_id: str | None = None


class ProductRecommendation(BaseModel):
    """Structured product-card data shared with the mini-program client."""

    spu_id: str = Field(min_length=1, max_length=128)
    spu_name: str = Field(min_length=1, max_length=200)
    introduction: str = ""
    description: str = ""
    price: float | int | None = None
    original_price: float | int | None = None
    price_note: str = ""
    specs: dict[str, list[str]] = Field(default_factory=dict)
    sales: str = ""
    sales_number: int | None = None
    coupon: str = ""
    pic_url: str = ""
    image_theme: str = "phone"
    keywords: list[str] = Field(default_factory=list)


class OutboundMessage(BaseModel):
    conversation_id: str
    sender_type: SenderType = SenderType.AI
    content: str
    citations: list[str] = Field(default_factory=list)
    products: list[ProductRecommendation] = Field(default_factory=list)


class HandoffRequest(BaseModel):
    conversation_id: str
    reason: str
    summary: str
    priority: str = "normal"


class AgentRunResult(BaseModel):
    run_id: str
    trace_id: str
    status: str
    outbound_message: OutboundMessage | None = None
    handoff: HandoffRequest | None = None
    events: list[str] = Field(default_factory=list)
    metadata: dict[str, Any] = Field(default_factory=dict)
