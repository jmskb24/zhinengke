from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Callable

from customer_service.persistence.recovery import RecoveryStore, WorkflowCheckpoint


@dataclass
class CheckpointedWorkflow:
    workflow_id: str
    workflow_type: str
    recovery: RecoveryStore
    state: str = "created"
    data: dict[str, Any] | None = None

    def transition(self, state: str, data: dict[str, Any] | None = None) -> WorkflowCheckpoint:
        self.state, self.data = state, data or self.data or {}
        checkpoint = WorkflowCheckpoint(self.workflow_id, self.workflow_type, self.state, self.data)
        self.recovery.save(checkpoint)
        return checkpoint

    def restore(self) -> WorkflowCheckpoint | None:
        checkpoint = self.recovery.load(self.workflow_id)
        if checkpoint:
            self.state, self.data = checkpoint.state, checkpoint.data
        return checkpoint
