from datetime import UTC, datetime

from customer_service.context.assembler import ContextAssembler
from customer_service.domain.events import InboundEvent, MessagePayload
from customer_service.models.gateway import StarterModelGateway
from customer_service.orchestration.run_state import AgentRunState
from customer_service.orchestration.runtime import AgentRuntime, build_default_tool_registry
from customer_service.orchestration.tool_loop import ToolCallRequest, ToolLoopResponse, run_tool_loop
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.tools.executor import ToolExecutor


class RepeatingGateway:
    def answer_with_tools(self, message, context, results):
        return ToolLoopResponse(None, (ToolCallRequest("repeat", "knowledge.search", {"query": message}),))


def test_repeated_tool_call_is_bounded_and_observed() -> None:
    registry = build_default_tool_registry()
    state = AgentRunState("run_test")
    answer, results = run_tool_loop(RepeatingGateway(), ToolExecutor(registry), "退款", object(), ToolZoneSnapshot.from_registry(registry), max_turns=3, on_phase=state.record)
    assert "转人工" in answer
    assert state.tool_steps == 1
    assert state.model_attempts == 3
    assert any(item["result"].get("error") == "repeated_identical_call" for item in results)
    assert state.finish("stopped", "step_limit_reached")["stop_reason"] == "step_limit_reached"


def test_tool_handler_error_becomes_model_visible_result() -> None:
    registry = build_default_tool_registry()
    def fail(_args):
        raise RuntimeError("temporary backend failure")
    executor = ToolExecutor(registry, {"knowledge.search": fail})
    _, results = run_tool_loop(RepeatingGateway(), executor, "退款", object(), ToolZoneSnapshot.from_registry(registry), max_turns=1)
    assert results[0]["status"] == "failed"
    assert results[0]["result"]["error"] == "RuntimeError"


def test_context_budget_preserves_newest_message(tmp_path) -> None:
    store = SqliteEventStore(tmp_path / "events.sqlite3")
    for index, text in enumerate(("旧" * 20, "新" * 20)):
        store.append(f"event-{index}", "conversation", "InboundMessageReceived", {"message": {"text": text}})
    context = ContextAssembler(store, max_chars=10).assemble("conversation")
    assert context.recent_messages == ["新" * 10]


def test_runtime_persists_pico_style_run_state(tmp_path) -> None:
    store = SqliteEventStore(tmp_path / "events.sqlite3")
    runtime = AgentRuntime(store, ContextAssembler(store), StarterModelGateway())
    event = InboundEvent(event_id="pico-harness-1", tenant_id="tenant", conversation_id="conversation", customer_id="customer", channel="web", message_id="message", message=MessagePayload(text="你好"), occurred_at=datetime.now(UTC))
    result = runtime.handle_event(event)
    assert result.metadata["run_state"]["status"] == "completed"
    assert result.metadata["run_state"]["model_attempts"] == 1
    assert any(item["event_type"] == "AgentRunStateSaved" for item in store.load_stream("conversation", limit=20))
