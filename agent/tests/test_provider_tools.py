from customer_service.models.providers import OpenAICompatibleGateway
from customer_service.orchestration.runtime import build_default_tool_registry


def test_openai_tool_schema_contains_registered_business_tools() -> None:
    gateway = OpenAICompatibleGateway("https://example.test/v1", "key", "model", tool_registry=build_default_tool_registry())
    names = {item["function"]["name"] for item in gateway.tool_registry.openai_tools()}
    assert {"knowledge.search", "order.lookup", "order.latest", "ticket.create"}.issubset(names)
    assert "refund.request" not in names
