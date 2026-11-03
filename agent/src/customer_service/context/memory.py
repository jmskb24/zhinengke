from __future__ import annotations

from dataclasses import dataclass
from uuid import uuid4

from customer_service.persistence.event_store import SqliteEventStore


@dataclass(frozen=True)
class ConversationMemory:
    summary: str = ""
    recent_messages: tuple[str, ...] = ()


class SummaryMemory:
    def __init__(self, event_store: SqliteEventStore, max_messages: int = 12) -> None:
        self.event_store = event_store
        self.max_messages = max_messages

    def load(self, conversation_id: str) -> ConversationMemory:
        entries = self.event_store.load_stream(conversation_id, limit=200)
        summary = ""
        messages: list[str] = []
        for entry in entries:
            if entry["event_type"] == "ConversationSummaryUpdated":
                summary = str(entry["payload"].get("summary", ""))
                messages = [str(item) for item in entry["payload"].get("recent_messages", [])]
            if entry["event_type"] == "InboundMessageReceived":
                messages.append(str(entry["payload"]["message"]["text"]))
        return ConversationMemory(summary, tuple(messages[-self.max_messages :]))

    def update(self, conversation_id: str, messages: list[str]) -> ConversationMemory:
        memory = self.load(conversation_id)
        combined = list(memory.recent_messages) + messages
        if len(combined) <= self.max_messages:
            return ConversationMemory(memory.summary, tuple(combined))
        summary = "；".join(combined[:-self.max_messages])[-2000:]
        self.event_store.append(
            f"memory:{conversation_id}:{uuid4().hex}",
            conversation_id,
            "ConversationSummaryUpdated",
            {"summary": summary, "recent_messages": combined[-self.max_messages:]},
        )
        return ConversationMemory(summary, tuple(combined[-self.max_messages :]))
