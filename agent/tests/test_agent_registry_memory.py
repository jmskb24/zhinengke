from customer_service.agents.registry import build_default_agent_registry
from customer_service.context.memory import SummaryMemory
from customer_service.persistence.event_store import SqliteEventStore


def test_default_agent_registry_contains_specialists() -> None:
    registry = build_default_agent_registry()
    commerce = registry.get("commerce")
    assert "order.lookup" in commerce.tools
    assert "triage" in commerce.handoffs


def test_summary_memory_persists_and_reloads_summary(tmp_path) -> None:
    store = SqliteEventStore(tmp_path / "events.db")
    memory = SummaryMemory(store, max_messages=2)
    updated = memory.update("conversation-1", ["第一条", "第二条", "第三条"])
    assert updated.summary
    reloaded = memory.load("conversation-1")
    assert reloaded.summary == updated.summary
    assert reloaded.recent_messages == ("第二条", "第三条")
