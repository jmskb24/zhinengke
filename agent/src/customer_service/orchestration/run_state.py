from __future__ import annotations

from dataclasses import dataclass, field
from time import monotonic
from typing import Any


@dataclass
class AgentRunState:
    """Small, serializable run ledger inspired by Pico's task state and trace."""

    run_id: str
    status: str = "running"
    stop_reason: str = ""
    model_attempts: int = 0
    tool_steps: int = 0
    last_tool: str = ""
    phases: list[dict[str, Any]] = field(default_factory=list)
    started_at: float = field(default_factory=monotonic, repr=False)

    def record(self, phase: str, **details: Any) -> None:
        self.phases.append({"phase": phase, "elapsed_ms": round((monotonic() - self.started_at) * 1000), **details})
        if phase == "model_requested":
            self.model_attempts += 1
        elif phase == "tool_executed":
            self.tool_steps += 1
            self.last_tool = str(details.get("tool_name", ""))

    def finish(self, status: str, reason: str) -> dict[str, Any]:
        self.status, self.stop_reason = status, reason
        self.record("run_finished", status=status, stop_reason=reason)
        return self.snapshot()

    def snapshot(self) -> dict[str, Any]:
        return {
            "run_id": self.run_id, "status": self.status, "stop_reason": self.stop_reason,
            "model_attempts": self.model_attempts, "tool_steps": self.tool_steps,
            "last_tool": self.last_tool, "duration_ms": round((monotonic() - self.started_at) * 1000),
            "phases": list(self.phases),
        }
