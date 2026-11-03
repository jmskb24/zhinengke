from __future__ import annotations

from dataclasses import dataclass
from typing import Any
from uuid import uuid4

from customer_service.persistence.event_store import SqliteEventStore


@dataclass(frozen=True)
class WorkflowCheckpoint:
    workflow_id: str
    workflow_type: str
    state: str
    data: dict[str, Any]


class RecoveryStore:
    def __init__(self, event_store: SqliteEventStore) -> None:
        self.event_store = event_store

    def save(self, checkpoint: WorkflowCheckpoint) -> None:
        self.event_store.append(f"checkpoint:{checkpoint.workflow_id}:{uuid4().hex}", checkpoint.workflow_id, "WorkflowCheckpointSaved", checkpoint.__dict__)

    def load(self, workflow_id: str) -> WorkflowCheckpoint | None:
        entries = self.event_store.load_stream(workflow_id, limit=1000)
        for entry in reversed(entries):
            if entry["event_type"] == "WorkflowCheckpointSaved":
                payload = entry["payload"]
                return WorkflowCheckpoint(payload["workflow_id"], payload["workflow_type"], payload["state"], payload["data"])
        return None
