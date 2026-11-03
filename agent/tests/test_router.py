from customer_service.orchestration.router import AgentIntent, RuleBasedRouter


def test_router_routes_complaint_to_high_priority_handoff() -> None:
    route = RuleBasedRouter().route("\u6211\u8981\u6295\u8bc9\uff0c\u627e\u4eba\u5de5")
    assert route.intent is AgentIntent.HUMAN_HANDOFF
    assert route.priority == "high"


def test_router_routes_return_question_to_after_sales() -> None:
    route = RuleBasedRouter().route("\u6211\u60f3\u9000\u8d27")
    assert route.intent is AgentIntent.AFTER_SALES
    assert route.target_agent == "after_sales"


def test_dissatisfaction_about_refund_stays_after_sales() -> None:
    route = RuleBasedRouter().route("收到后不满意，可以退款吗？")
    assert route.intent is AgentIntent.AFTER_SALES


def test_complex_damage_return_refund_automatically_hands_off() -> None:
    route = RuleBasedRouter().route("商品破损了，需要退货退款")

    assert route.intent is AgentIntent.HUMAN_HANDOFF
    assert route.reason == "ai_unable_complex_after_sales"
    assert route.priority == "high"


def test_unresolved_compensation_question_automatically_hands_off() -> None:
    route = RuleBasedRouter().route("商品有问题，怎么赔偿？")

    assert route.intent is AgentIntent.HUMAN_HANDOFF
    assert route.reason == "ai_unable_complex_after_sales"
