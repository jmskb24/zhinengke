from customer_service.cil.demo import build_demo_event
from customer_service.demo.data import DemoBusinessData
from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.tools.demo_handlers import build_demo_handlers
from customer_service.tools.executor import ToolExecutor
from customer_service.workflows.dialogue import CustomerWorkflowManager


def _workflow(tmp_path):
    data = DemoBusinessData.create()
    registry = build_default_tool_registry()
    executor = ToolExecutor(registry, build_demo_handlers(data))
    store = SqliteEventStore(tmp_path / "events.sqlite3")
    return CustomerWorkflowManager(store, registry, executor), data


def test_invoice_flow_automatically_binds_current_customer_order(tmp_path) -> None:
    manager, _ = _workflow(tmp_path)
    event = build_demo_event("web", "invoice-auto-order", "customer_demo", "我要开发票")

    turn = manager.handle(event, "run-invoice")

    assert turn is not None
    assert "ORD20260813001" in turn.content
    assert "请提供" not in turn.content
    assert turn.state == "collect_type"
    assert turn.tool_results[0]["tool_name"] == "order.latest"


def test_invoice_flow_creates_handoff_ticket_when_no_order_can_be_matched(tmp_path) -> None:
    manager, data = _workflow(tmp_path)
    event = build_demo_event("web", "invoice-no-order", "customer_without_orders", "我要开发票")

    turn = manager.handle(event, "run-invoice-no-order")

    assert turn is not None
    assert "请提供" not in turn.content
    assert "工单" in turn.content
    assert len(data.tickets) == 1
    assert data.tickets[0]["queue"] == "人工客服"
    assert any(result["tool_name"] == "ticket.create" for result in turn.tool_results)
