from customer_service.demo.data import DemoBusinessData
from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.demo_handlers import build_demo_handlers
from customer_service.tools.executor import ToolExecutor


def test_profile_tool_ignores_spoofed_customer_id() -> None:
    registry = build_default_tool_registry()
    executor = ToolExecutor(registry, build_demo_handlers(DemoBusinessData.create()))
    zone = ToolZoneSnapshot.from_registry(registry, customer_id="shopper_a")
    result = executor.execute("customer.profile", {"customer_id": "shopper_b"}, zone)
    assert result.result["customer_id"] == "shopper_a"
    assert result.result["order_count"] == 1


def test_order_lookup_is_bound_to_current_customer() -> None:
    registry = build_default_tool_registry()
    executor = ToolExecutor(registry, build_demo_handlers(DemoBusinessData.create()))
    zone = ToolZoneSnapshot.from_registry(registry, customer_id="shopper_b")
    result = executor.execute("order.lookup", {"order_id": "ORD20260927001", "customer_id": "shopper_a"}, zone)
    assert result.result["found"] is False
