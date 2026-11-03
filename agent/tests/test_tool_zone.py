from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.registry import RiskLevel, ToolDefinition, ToolRegistry


def test_tool_zone_exposes_confirmation_boundary() -> None:
    registry = ToolRegistry()
    registry.register(ToolDefinition("order.lookup", "Lookup", RiskLevel.L1, False))
    registry.register(ToolDefinition("refund.request", "Refund", RiskLevel.L3, True))
    snapshot = ToolZoneSnapshot.from_registry(registry)
    assert [tool.name for tool in snapshot.allowed_tools] == ["order.lookup"]
    assert snapshot.pending_confirmations == ["refund.request"]
    assert snapshot.risk_level == "medium"
