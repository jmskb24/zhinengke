from __future__ import annotations

from pathlib import Path
from typing import Any
from tempfile import TemporaryDirectory

from customer_service.context.assembler import ContextAssembler
from customer_service.demo.data import DemoBusinessData
from customer_service.guardrails.input_safety import InputSafetyGuardrail
from customer_service.models.gateway import StarterModelGateway
from customer_service.orchestration.runtime import AgentRuntime, build_default_tool_registry
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.tools.demo_handlers import build_demo_handlers
from customer_service.tools.executor import ToolExecutor
from customer_service.cil.demo import build_demo_event
from evaluation.regression_cases import build_regression_cases


def evaluate_runtime() -> dict[str, Any]:
    with TemporaryDirectory(ignore_cleanup_errors=True) as directory:
        store = SqliteEventStore(Path(directory) / "eval.sqlite3")
        data = DemoBusinessData.create(); registry = build_default_tool_registry()
        runtime = AgentRuntime(store, ContextAssembler(store), StarterModelGateway(), InputSafetyGuardrail(), tool_registry=registry, tool_executor=ToolExecutor(registry, build_demo_handlers(data)))
        passed = 0; failures: list[dict[str, str]] = []
        for case in build_regression_cases():
            result = runtime.handle_event(build_demo_event("evaluation", case.case_id, "eval-customer", case.text))
            route = result.metadata.get("route", {}).get("intent") if result.metadata else None
            ok = (case.expected_status == "guardrail_blocked" or case.expected_intent is None or route == case.expected_intent.value) and (case.expected_status is None or result.status == case.expected_status)
            if ok: passed += 1
            else: failures.append({"case_id": case.case_id, "expected": f"{case.expected_intent}/{case.expected_status}", "actual": f"{route}/{result.status}"})
        return {"total": len(build_regression_cases()), "passed": passed, "failed": len(failures), "failures": failures, "pass_rate": passed / 100}
