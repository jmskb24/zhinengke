from __future__ import annotations

from dataclasses import dataclass
from enum import StrEnum


class AgentIntent(StrEnum):
    GENERAL = "general"
    FAQ = "faq"
    COMMERCE = "commerce"
    AFTER_SALES = "after_sales"
    HUMAN_HANDOFF = "human_handoff"


@dataclass(frozen=True)
class RouteDecision:
    intent: AgentIntent
    target_agent: str
    reason: str
    priority: str = "normal"


class RuleBasedRouter:
    """Deterministic triage with safety-first escalation for complex after-sales cases."""

    _handoff_keywords = ("\u8f6c\u4eba\u5de5", "\u627e\u4eba\u5de5", "\u4eba\u5de5\u5ba2\u670d", "\u6295\u8bc9", "\u771f\u4eba", "\u5ba2\u670d\u7ecf\u7406")
    _after_sales_keywords = ("\u9000\u6b3e", "\u9000\u8d27", "\u6362\u8d27", "\u552e\u540e", "\u7ef4\u4fee", "\u574f\u4e86")
    _automatic_handoff_keywords = (
        "\u7834\u635f",
        "\u635f\u574f",
        "\u7834\u4e86",
        "\u88c2\u5c4f",
        "\u788e\u5c4f",
        "\u88c2\u4e86",
        "\u788e\u4e86",
        "\u7455\u75b5",
        "\u8d28\u91cf\u95ee\u9898",
        "\u8d28\u91cf\u6545\u969c",
        "\u5546\u54c1\u6709\u95ee\u9898",
        "\u5546\u54c1\u5f02\u5e38",
        "\u8ba2\u5355\u6709\u95ee\u9898",
        "\u8ba2\u5355\u5f02\u5e38",
        "\u65e0\u6cd5\u4f7f\u7528",
        "\u4e0d\u80fd\u4f7f\u7528",
        "\u5f00\u4e0d\u4e86\u673a",
        "\u65e0\u6cd5\u5f00\u673a",
        "\u6545\u969c",
        "\u9519\u53d1",
        "\u5c11\u4ef6",
        "\u6f0f\u53d1",
        "\u7f3a\u4ef6",
        "\u914d\u4ef6\u7f3a\u5931",
        "\u8d27\u4e0d\u5bf9\u677f",
        "\u6536\u5230\u574f",
        "\u9000\u6b3e\u5931\u8d25",
        "\u9000\u8d27\u5931\u8d25",
        "\u5546\u5bb6\u62d2\u7edd",
        "\u5e73\u53f0\u4ecb\u5165",
        "\u7533\u8bc9",
        "\u8d54\u507f",
        "\u7d22\u8d54",
        "\u8865\u507f",
        "\u65e0\u6cd5\u89e3\u51b3",
        "\u89e3\u51b3\u4e0d\u4e86",
        "\u4e0d\u77e5\u9053\u600e\u4e48\u529e",
    )
    _commerce_keywords = (
        "\u7269\u6d41",
        "\u5feb\u9012",
        "\u53d1\u8d27",
        "\u8ba2\u5355",
        "\u5e93\u5b58",
        "\u4ef7\u683c",
        "\u5546\u54c1",
        "\u914d\u9001",
        "\u8fdb\u5ea6",
        "\u63a8\u8350",
        "\u9002\u5408",
        "\u60f3\u4e70",
        "\u8d2d\u4e70",
        "\u8033\u673a",
        "\u53f0\u706f",
        "\u7167\u660e",
        "\u964d\u566a",
        "\u84dd\u7259",
        "\u901a\u52e4",
        "\u5b66\u4e60",
    )
    _faq_keywords = ("\u600e\u4e48", "\u5982\u4f55", "\u653f\u7b56", "\u89c4\u5219", "\u591a\u4e45", "\u80fd\u4e0d\u80fd")

    def route(self, text: str) -> RouteDecision:
        if any(keyword in text for keyword in self._handoff_keywords):
            priority = "high" if "\u6295\u8bc9" in text else "normal"
            return RouteDecision(AgentIntent.HUMAN_HANDOFF, "human_handoff", "customer_requested_human", priority)
        if self._needs_automatic_handoff(text):
            return RouteDecision(AgentIntent.HUMAN_HANDOFF, "human_handoff", "ai_unable_complex_after_sales", "high")
        if any(keyword in text for keyword in self._after_sales_keywords):
            return RouteDecision(AgentIntent.AFTER_SALES, "after_sales", "after_sales_keywords")
        if any(keyword in text for keyword in self._commerce_keywords):
            return RouteDecision(AgentIntent.COMMERCE, "commerce", "commerce_keywords")
        if any(keyword in text for keyword in self._faq_keywords):
            return RouteDecision(AgentIntent.FAQ, "faq_rag", "faq_keywords")
        return RouteDecision(AgentIntent.GENERAL, "triage", "fallback")

    @classmethod
    def _needs_automatic_handoff(cls, text: str) -> bool:
        return any(keyword in text for keyword in cls._automatic_handoff_keywords)
