from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.demo.data import DemoBusinessData
from customer_service.workflows.catalog import list_partner_workflows


def test_partner_business_flows_are_available_without_partner_project() -> None:
    workflow_ids = {item["workflow_id"] for item in list_partner_workflows()}
    assert {"apply_invoice", "price_protection", "complaint_appeal"} <= workflow_ids


def test_partner_tools_are_registered_in_the_unified_tool_boundary() -> None:
    tool_names = {tool.name for tool in build_default_tool_registry().list_all()}
    assert {"invoice.policy", "invoice.request", "price_protection.check", "price_protection.request"} <= tool_names


def test_price_protection_check_returns_auditable_difference() -> None:
    result = DemoBusinessData.create().check_price_protection({"order_id": "ORD20260812002", "current_price": 99})
    assert result["eligible"] is True
    assert result["price_difference"] == 30.0
