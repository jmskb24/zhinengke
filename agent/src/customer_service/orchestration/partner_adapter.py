from __future__ import annotations

"""Adapter for the partner's Atguigu/LangGraph agent.

The partner project stays isolated under ``llm_customer_service``.  This
module is the only integration point and deliberately does not import it at
module import time, so the core runtime remains usable without optional
LangGraph/LangChain dependencies.
"""

import asyncio
import sys
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any


@dataclass
class PartnerResponse:
    content: str
    metadata: dict[str, Any] = field(default_factory=dict)


class PartnerAgentAdapter:
    """Lazy loader and boundary adapter for the partner agent."""

    def __init__(self, project_dir: str | Path, mode: str = "off") -> None:
        self.project_dir = Path(project_dir).resolve()
        self.mode = mode.lower().strip()
        self._agent: Any | None = None
        self._load_error: str | None = None

    @property
    def enabled(self) -> bool:
        return self.mode in {"partner", "hybrid"}

    def should_handle(self, intent: str) -> bool:
        if not self.enabled:
            return False
        if self.mode == "partner":
            return True
        return intent in {"general", "faq"}

    def status(self) -> dict[str, Any]:
        return {
            "mode": self.mode,
            "project_dir": str(self.project_dir),
            "available": self.project_dir.exists(),
            "loaded": self._agent is not None,
            "load_error": self._load_error,
        }

    def _load(self) -> Any:
        if self._agent is not None:
            return self._agent
        if not self.project_dir.exists():
            raise FileNotFoundError(f"partner project not found: {self.project_dir}")
        project_str = str(self.project_dir)
        if project_str not in sys.path:
            sys.path.insert(0, project_str)
        try:
            from atguigu_ai.agent.agent import Agent

            self._agent = Agent.load(str(self.project_dir / "ecs_demo"))
            return self._agent
        except Exception as exc:  # keep the main runtime available on optional dependency/config errors
            self._load_error = f"{type(exc).__name__}: {exc}"
            raise

    async def handle(
        self,
        text: str,
        conversation_id: str,
        customer_id: str,
        metadata: dict[str, object] | None = None,
    ) -> PartnerResponse:
        agent = self._load()
        response = await agent.handle_message(
            message=text,
            sender_id=conversation_id,
            metadata={"customer_id": customer_id, **(metadata or {})},
        )
        messages = getattr(response, "messages", response if isinstance(response, list) else [])
        content_parts: list[str] = []
        for item in messages:
            value = item.get("text", "") if isinstance(item, dict) else str(item)
            if value:
                content_parts.append(value)
        return PartnerResponse(
            content="\n".join(content_parts).strip() or "我暂时没有生成回复，请换一种方式描述。",
            metadata=getattr(response, "metadata", {}) or {},
        )

    def handle_sync(self, *args: Any, **kwargs: Any) -> PartnerResponse:
        return asyncio.run(self.handle(*args, **kwargs))


__all__ = ["PartnerAgentAdapter", "PartnerResponse"]
