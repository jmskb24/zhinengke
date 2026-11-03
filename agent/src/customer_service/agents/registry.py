from __future__ import annotations

from dataclasses import dataclass, field


@dataclass(frozen=True)
class AgentDefinition:
    name: str
    description: str
    tools: tuple[str, ...] = ()
    handoffs: tuple[str, ...] = ()
    output_policy: str = "customer_service"


class AgentRegistry:
    def __init__(self, agents: list[AgentDefinition] | None = None) -> None:
        self._agents = {agent.name: agent for agent in agents or []}

    def register(self, agent: AgentDefinition) -> None:
        if agent.name in self._agents:
            raise ValueError(f"Agent already registered: {agent.name}")
        self._agents[agent.name] = agent

    def get(self, name: str) -> AgentDefinition:
        return self._agents[name]

    def list_all(self) -> list[AgentDefinition]:
        return list(self._agents.values())


def build_default_agent_registry() -> AgentRegistry:
    return AgentRegistry([
        AgentDefinition("triage", "识别客服意图并分发请求", ("knowledge.search",)),
        AgentDefinition("faq_rag", "回答平台政策与常见问题", ("knowledge.search",), ("triage",)),
        AgentDefinition("commerce", "处理商品、订单和物流咨询", ("knowledge.search", "order.lookup"), ("triage",)),
        AgentDefinition("after_sales", "处理退货、退款和售后问题", ("knowledge.search", "order.lookup", "ticket.create"), ("triage", "human_handoff")),
        AgentDefinition("human_handoff", "转接人工客服", (), ()),
    ])
