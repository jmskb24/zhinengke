from fastapi.testclient import TestClient

from apps.agent_api.main import app


def test_demo_knowledge_and_order_endpoints() -> None:
    client = TestClient(app)
    knowledge = client.get("/demo/v1/knowledge/search", params={"q": "\u9000\u8d27\u653f\u7b56"})
    assert knowledge.status_code == 200
    assert knowledge.json()["hits"]
    order = client.get("/demo/v1/orders/ORD20260813001")
    assert order.status_code == 200
    assert order.json()["status"] == "\u5df2\u53d1\u8d27"


def test_demo_cil_normalizes_and_runs_agent() -> None:
    client = TestClient(app)
    response = client.post("/demo/v1/messages", json={"channel": "wechat", "conversation_id": "demo-c1", "text": "\u6211\u7684\u7269\u6d41\u5230\u54ea\u91cc\u4e86\uff1f"})
    assert response.status_code == 200
    body = response.json()
    assert body["status"] == "succeeded"
    assert body["outbound_message"]["content"]
    assert body["metadata"]["route"]["target_agent"] == "commerce"


def test_demo_automatically_hands_off_complex_after_sales() -> None:
    client = TestClient(app)
    response = client.post(
        "/demo/v1/messages",
        json={
            "channel": "wechat",
            "conversation_id": "auto-handoff-damage-test",
            "text": "商品破损了，需要退货退款",
        },
    )

    assert response.status_code == 200
    body = response.json()
    assert body["status"] == "handoff_requested"
    assert body["handoff"]["reason"] == "ai_unable_complex_after_sales"
    assert body["metadata"]["ticket"]["category"] == "退货退款"
    assert body["metadata"]["ticket"]["status"] == "待分配"
