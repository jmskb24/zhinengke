import pytest

from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.executor import ToolExecutionError, ToolExecutor


def test_executor_runs_allowed_tool_and_returns_audit_reference() -> None:
    registry = build_default_tool_registry()
    result = ToolExecutor(registry).execute(
        "order.lookup", {"order_id": "o-1"}, ToolZoneSnapshot.from_registry(registry)
    )
    assert result.status == "succeeded"
    assert result.tool_name == "order.lookup"
    assert result.audit_ref.startswith("audit:")


def test_executor_rejects_high_risk_tool_without_confirmation() -> None:
    registry = build_default_tool_registry()
    with pytest.raises(ToolExecutionError, match="confirmation required"):
        ToolExecutor(registry).execute(
            "refund.request", {"order_id": "o-1"}, ToolZoneSnapshot.from_registry(registry)
        )


def test_executor_validates_required_arguments() -> None:
    registry = build_default_tool_registry()
    registry.get("order.lookup").input_schema["required"] = ["order_id"]
    with pytest.raises(ToolExecutionError, match="missing required argument"):
        ToolExecutor(registry).execute("order.lookup", {}, ToolZoneSnapshot.from_registry(registry))
