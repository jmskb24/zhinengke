from __future__ import annotations

from dataclasses import dataclass

from customer_service.persistence.event_store import SqliteEventStore


@dataclass(frozen=True)
class ConversationContext:
    recent_messages: list[str]
    summary: str = ""


class ContextAssembler:
    def __init__(self, event_store: SqliteEventStore, max_chars: int = 6000) -> None:
        self.event_store = event_store
        self.max_chars = max_chars

    def assemble(self, conversation_id: str) -> ConversationContext:
        entries = self.event_store.load_stream(conversation_id)
        recent_messages = [
            entry["payload"]["message"]["text"]
            for entry in entries
            if entry["event_type"] == "InboundMessageReceived"
        ]
        summary = ""
        for entry in reversed(entries):
            if entry["event_type"] == "ConversationSummaryUpdated":
                summary = str(entry["payload"].get("summary", ""))
                break
        selected: list[str] = []
        remaining = self.max_chars
        for message in reversed(recent_messages[-6:]):
            if remaining <= 0:
                break
            selected.append(message[:remaining])
            remaining -= len(selected[-1])
        return ConversationContext(recent_messages=list(reversed(selected)), summary=summary[:2000])
