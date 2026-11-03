from customer_service.demo.data import DemoBusinessData
from customer_service.tools.demo_handlers import build_demo_handlers


def test_demo_latest_order_returns_current_customer_order() -> None:
    result = build_demo_handlers(DemoBusinessData.create())["order.latest"]({})
    assert result["found"] is True
    assert result["current_order"]["order_id"] == "ORD20260813001"
