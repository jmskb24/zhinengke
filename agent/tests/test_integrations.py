from customer_service.integrations.extraction import extract_fields, parse_product_cards
from customer_service.integrations.messaging import EventEnvelope


def test_extraction_and_product_cards() -> None:
    assert extract_fields("订单号：ORD20260813001，金额 ¥399") == {"order_id": "ORD20260813001", "amount": "399"}
    cards = parse_product_cards('<article class="product-card"><span data-field="name">耳机</span><span data-field="price">399</span></article>')
    assert cards == [{"name": "耳机", "price": "399"}]


def test_event_envelope_has_retry_metadata() -> None:
    value = EventEnvelope("agent.run", {"conversation_id": "c1"}, "trace-1", attempt=2).as_dict()
    assert value["trace_id"] == "trace-1"
    assert value["attempt"] == 2
    assert value["event_id"]
