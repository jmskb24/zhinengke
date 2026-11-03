from __future__ import annotations

from dataclasses import dataclass
from typing import Any, Callable
from uuid import uuid4

from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.tools.registry import ToolRegistry


class ToolExecutionError(ValueError):
    """A tool call was rejected before reaching a business handler."""


@dataclass(frozen=True)
class ToolExecutionResult:
    tool_call_id: str
    tool_name: str
    status: str
    result: dict[str, Any]
    audit_ref: str


ToolHandler = Callable[[dict[str, Any]], dict[str, Any]]


class ToolExecutor:
    """Execute only tools exposed by a run's immutable tool-zone snapshot."""

    def __init__(self, registry: ToolRegistry, handlers: dict[str, ToolHandler] | None = None) -> None:
        self.registry = registry
        self.handlers = handlers or {}

    def execute(
        self,
        tool_name: str,
        arguments: dict[str, Any],
        zone: ToolZoneSnapshot,
        *,
        confirmed: bool = False,
        tool_call_id: str | None = None,
    ) -> ToolExecutionResult:
        try:
            definition = self.registry.get(tool_name)
        except KeyError as exc:
            raise ToolExecutionError(f"unknown tool: {tool_name}") from exc

        if tool_name not in {tool.name for tool in zone.allowed_tools}:
            if definition.requires_confirmation and not confirmed:
                raise ToolExecutionError(f"confirmation required: {tool_name}")
            raise ToolExecutionError(f"tool outside current zone: {tool_name}")
        self._validate_required_arguments(definition.input_schema, arguments)
        arguments = dict(arguments)
        if zone.customer_id and tool_name in {"customer.profile", "customer.timeline", "order.lookup", "order.latest", "ticket.create", "ticket.list", "ticket.assign", "ticket.update", "invoice.request", "price_protection.check", "price_protection.request", "refund.request", "call.start", "call.end", "survey.create", "survey.answer", "report.summary"}:
            arguments["customer_id"] = zone.customer_id
        handler = self.handlers.get(tool_name, self._default_handler)
        payload = handler(arguments)
        call_id = tool_call_id or f"toolcall_{uuid4().hex}"
        return ToolExecutionResult(call_id, tool_name, "succeeded", payload, f"audit:{call_id}")

    @staticmethod
    def _validate_required_arguments(schema: dict[str, Any], arguments: dict[str, Any]) -> None:
        for name in schema.get("required", []):
            if name not in arguments:
                raise ToolExecutionError(f"missing required argument: {name}")

    @staticmethod
    def _default_handler(arguments: dict[str, Any]) -> dict[str, Any]:
        return {"accepted": True, "arguments": arguments}
