from __future__ import annotations

from dataclasses import dataclass, field
from enum import StrEnum
from typing import Any


class RiskLevel(StrEnum):
    L0 = "L0"
    L1 = "L1"
    L2 = "L2"
    L3 = "L3"


@dataclass(frozen=True)
class ToolDefinition:
    name: str
    description: str
    risk_level: RiskLevel
    requires_confirmation: bool
    input_schema: dict[str, Any] = field(default_factory=dict)


class ToolRegistry:
    def __init__(self) -> None:
        self._tools: dict[str, ToolDefinition] = {}

    def register(self, tool: ToolDefinition) -> None:
        if tool.name in self._tools:
            raise ValueError(f"Tool already registered: {tool.name}")
        self._tools[tool.name] = tool

    def get(self, name: str) -> ToolDefinition:
        return self._tools[name]

    def list_all(self) -> list[ToolDefinition]:
        return list(self._tools.values())

    def list_allowed(self, confirmed: bool = False) -> list[ToolDefinition]:
        return [
            tool
            for tool in self._tools.values()
            if confirmed or not tool.requires_confirmation
        ]

    def openai_tools(self, confirmed: bool = False) -> list[dict[str, Any]]:
        """Convert the current tool zone to Chat Completions function tools."""
        return [
            {
                "type": "function",
                "function": {
                    "name": tool.name,
                    "description": tool.description,
                    "parameters": tool.input_schema or {"type": "object", "properties": {}},
                },
            }
            for tool in self.list_allowed(confirmed=confirmed)
        ]
