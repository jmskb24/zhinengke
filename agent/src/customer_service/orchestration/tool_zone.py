from __future__ import annotations

from dataclasses import dataclass, field

from customer_service.tools.registry import ToolDefinition, ToolRegistry


@dataclass(frozen=True)
class ToolZoneSnapshot:
    """The tool boundary visible to one Agent run."""

    allowed_tools: list[ToolDefinition]
    denied_tools: list[ToolDefinition] = field(default_factory=list)
    pending_confirmations: list[str] = field(default_factory=list)
    recent_tool_results: list[str] = field(default_factory=list)
    risk_level: str = "low"
    customer_id: str | None = None

    @classmethod
    def from_registry(cls, registry: ToolRegistry, confirmed: bool = False, customer_id: str | None = None) -> "ToolZoneSnapshot":
        allowed = registry.list_allowed(confirmed=confirmed)
        denied = [
            tool
            for tool in registry.list_all()
            if tool.name not in {allowed_tool.name for allowed_tool in allowed}
        ]
        pending = [tool.name for tool in denied if tool.requires_confirmation]
        risk_level = "medium" if pending else "low"
        return cls(
            allowed_tools=allowed,
            denied_tools=denied,
            pending_confirmations=pending,
            risk_level=risk_level,
            customer_id=customer_id,
        )

    def model_summary(self) -> dict[str, object]:
        return {
            "allowed_tools": [tool.name for tool in self.allowed_tools],
            "pending_confirmations": self.pending_confirmations,
            "risk_level": self.risk_level,
        }
