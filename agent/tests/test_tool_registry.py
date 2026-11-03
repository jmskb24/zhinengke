from customer_service.tools.registry import RiskLevel, ToolDefinition, ToolRegistry


def test_high_risk_tool_is_hidden_until_confirmation() -> None:
    registry = ToolRegistry()
    registry.register(
        ToolDefinition("order.lookup", "查询订单", RiskLevel.L1, requires_confirmation=False)
    )
    registry.register(
        ToolDefinition("refund.request", "发起退款", RiskLevel.L3, requires_confirmation=True)
    )

    assert [tool.name for tool in registry.list_allowed()] == ["order.lookup"]
    assert [tool.name for tool in registry.list_allowed(confirmed=True)] == [
        "order.lookup",
        "refund.request",
    ]
