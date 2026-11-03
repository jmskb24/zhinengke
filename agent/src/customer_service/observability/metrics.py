from __future__ import annotations

from collections import Counter


class RuntimeMetrics:
    def __init__(self) -> None:
        self._counts: Counter[str] = Counter()

    def record(self, name: str, value: int = 1) -> None:
        self._counts[name] += value

    def snapshot(self) -> dict[str, int]:
        return dict(self._counts)
