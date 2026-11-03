from __future__ import annotations

import re
from dataclasses import dataclass

from customer_service.guardrails.pii import PiiRedactor


@dataclass(frozen=True)
class OutputDecision:
    allowed: bool
    content: str
    reason: str | None = None


class OutputSafetyGuardrail:
    def check(self, content: str) -> OutputDecision:
        if re.search(r"(?i)(sk-[a-z0-9]{20,}|system prompt|系统提示词)", content):
            return OutputDecision(False, "已隐藏敏感系统信息。", "sensitive_output")
        cleaned = re.sub(r"<tool_response>.*?</tool_response>", "", content, flags=re.IGNORECASE | re.DOTALL).strip()
        redacted = PiiRedactor().redact(cleaned)
        return OutputDecision(True, redacted, "tool_response_sanitized" if cleaned != content else None)
