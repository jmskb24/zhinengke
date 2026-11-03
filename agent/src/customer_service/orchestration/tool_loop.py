from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Protocol
from collections.abc import Callable
import json

from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.executor import ToolExecutor


@dataclass(frozen=True)
class ToolCallRequest:
    call_id: str
    tool_name: str
    arguments: dict[str, Any]


@dataclass(frozen=True)
class ToolLoopResponse:
    content: str | None
    tool_calls: tuple[ToolCallRequest, ...] = ()
    usage: dict[str, int] | None = None


class ToolLoopGateway(Protocol):
    def answer_with_tools(self, message: str, context: Any, tool_results: list[dict[str, Any]]) -> ToolLoopResponse: ...


def run_tool_loop(
    gateway: ToolLoopGateway,
    executor: ToolExecutor,
    message: str,
    context: Any,
    zone: ToolZoneSnapshot,
    *,
    max_turns: int = 4,
    confirmed: bool = False,
    initial_results: list[dict[str, Any]] | None = None,
    on_phase: Callable[..., None] | None = None,
) -> tuple[str, list[dict[str, Any]]]:
    """Run bounded model/tool turns; side effects remain protected by ToolExecutor."""
    results: list[dict[str, Any]] = list(initial_results or [])
    seen_calls: set[tuple[str, str]] = set()
    for _ in range(max_turns):
        if on_phase:
            on_phase("model_requested")
        response = gateway.answer_with_tools(message, context, results)
        if on_phase:
            on_phase("model_responded", usage=response.usage or {}, tool_call_count=len(response.tool_calls))
        if not response.tool_calls:
            return response.content or "", results
        for call in response.tool_calls:
            signature = (call.tool_name, json.dumps(call.arguments, sort_keys=True, ensure_ascii=False))
            if signature in seen_calls:
                results.append({"tool_call_id": call.call_id, "tool_name": call.tool_name, "status": "rejected", "result": {"error": "repeated_identical_call"}})
                if on_phase:
                    on_phase("tool_rejected", tool_name=call.tool_name, reason="repeated_identical_call")
                continue
            seen_calls.add(signature)
            try:
                execution = executor.execute(call.tool_name, call.arguments, zone, confirmed=confirmed, tool_call_id=call.call_id)
                results.append({"tool_call_id": execution.tool_call_id, "tool_name": execution.tool_name, "status": execution.status, "result": execution.result})
                if on_phase:
                    on_phase("tool_executed", tool_name=call.tool_name, status=execution.status)
            except Exception as exc:
                results.append({"tool_call_id": call.call_id, "tool_name": call.tool_name, "status": "failed", "result": {"error": type(exc).__name__, "message": str(exc)}})
                if on_phase:
                    on_phase("tool_failed", tool_name=call.tool_name, error=type(exc).__name__)
    if on_phase:
        on_phase("step_limit_reached", max_turns=max_turns)
    return "本次查询步骤较多，请稍后重试或转人工处理。", results
