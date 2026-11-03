from __future__ import annotations

import random
import time
from typing import Any


class PyAutoGuiSender:
    """Controlled RPA sender. Any automation error is delegated to human fallback."""
    def __init__(self, handoff: Any, min_delay: float = 0.15, max_delay: float = 0.45) -> None:
        self.handoff, self.min_delay, self.max_delay = handoff, min_delay, max_delay

    def send(self, conversation_id: str, text: str) -> str:
        try:
            import pyautogui
            pyautogui.write(text, interval=random.uniform(self.min_delay, self.max_delay) / max(len(text), 1))
            pyautogui.press("enter")
            return "sent"
        except Exception as exc:
            self.handoff.request(conversation_id, reason=f"rpa_failed:{type(exc).__name__}")
            return "handoff_requested"
