import pytest
from fastapi import HTTPException
from fastapi.testclient import TestClient

from apps.agent_api.main import app, demo_identity, get_runtime


def _login(client: TestClient, username: str) -> dict[str, str]:
    response = client.post("/demo/v1/login", json={"username": username, "password": "Demo123!"})
    assert response.status_code == 200
    return {"Authorization": f"Bearer {response.json()['access_token']}"}


def test_two_demo_accounts_have_isolated_orders_and_sessions(tmp_path, monkeypatch) -> None:
    monkeypatch.setenv("AGENT_DATABASE_PATH", str(tmp_path / "accounts.sqlite3"))
    get_runtime.cache_clear()
    client = TestClient(app)
    a = _login(client, "shopper_a")
    b = _login(client, "shopper_b")
    assert client.get("/demo/v1/orders/ORD20260927001", headers=a).json()["found"] is True
    assert client.get("/demo/v1/orders/ORD20260927001", headers=b).json()["found"] is False
    assert client.get("/demo/v1/orders/ORD20260927002", headers=b).json()["found"] is True
    profile_a = client.get("/demo/v1/me", headers=a).json()
    profile_b = client.get("/demo/v1/me", headers=b).json()
    assert (profile_a["vip_level"], profile_a["preferred_category"]) == ("VIP", "耳机")
    assert (profile_b["vip_level"], profile_b["preferred_category"]) == ("普通", "台灯")
    assert "****" in profile_a["phone_masked"]

    payload = {"channel": "web", "conversation_id": "same-id", "customer_id": "shopper_b", "text": "你好"}
    first = client.post("/demo/v1/messages", json=payload, headers=a).json()
    second = client.post("/demo/v1/messages", json=payload, headers=b).json()
    assert first["outbound_message"]["conversation_id"] == "shopper_a:same-id"
    assert second["outbound_message"]["conversation_id"] == "shopper_b:same-id"
    order_question = {"channel": "web", "conversation_id": "order-check", "text": "我的订单物流到哪里了？"}
    answer_a = client.post("/demo/v1/messages", json=order_question, headers=a).json()
    answer_b = client.post("/demo/v1/messages", json=order_question, headers=b).json()
    def latest_order_id(answer: dict) -> str:
        return next(
            item["result"]["current_order"]["order_id"]
            for item in answer["metadata"]["tool_results"]
            if item["tool_name"] == "order.latest" and item["status"] == "succeeded"
        )

    assert latest_order_id(answer_a) == "ORD20260927001"
    assert latest_order_id(answer_b) == "ORD20260927002"
    get_runtime.cache_clear()


def test_demo_identity_rejects_spoofing_and_bad_password() -> None:
    client = TestClient(app)
    assert client.post("/demo/v1/login", json={"username": "shopper_a", "password": "wrong"}).status_code == 401
    assert client.post("/demo/v1/messages", json={"customer_id": "shopper_a", "text": "你好"}).status_code == 401
    assert client.get("/demo/v1/orders/ORD20260927001").json()["found"] is False
    assert client.get("/demo/v1/me").status_code == 401


def test_demo_identity_accepts_trusted_channel_customer_id(monkeypatch) -> None:
    monkeypatch.setenv("AGENT_SERVICE_TOKEN", "channel-secret")
    payload = {"channel": "wechat_miniapp", "conversation_id": "session-u_demo", "customer_id": "u_demo"}
    assert demo_identity("Bearer channel-secret", payload) == ("u_demo", "session-u_demo")
    with pytest.raises(HTTPException) as raised:
        demo_identity("Bearer wrong-secret", payload)
    assert raised.value.status_code == 401
