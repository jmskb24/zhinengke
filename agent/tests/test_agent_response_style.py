from customer_service.models.providers import CUSTOMER_SERVICE_SYSTEM_PROMPT


def test_customer_service_prompt_uses_grounded_natural_style() -> None:
    assert "云小服" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "knowledge.search" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "customer_reply_dataset" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "知识库答案原样回复" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "复杂售后优先交由人工处理" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "不要套用" in CUSTOMER_SERVICE_SYSTEM_PROMPT
    assert "不能编造" in CUSTOMER_SERVICE_SYSTEM_PROMPT
