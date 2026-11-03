from __future__ import annotations

import threading
from contextlib import contextmanager
from collections.abc import Iterator


class ConversationLockManager:
    """Process-local lock; production deployment can replace it with a Redis lock."""

    def __init__(self) -> None:
        self._locks: dict[str, threading.RLock] = {}
        self._guard = threading.Lock()

    @contextmanager
    def acquire(self, conversation_id: str) -> Iterator[None]:
        with self._guard:
            lock = self._locks.setdefault(conversation_id, threading.RLock())
        lock.acquire()
        try:
            yield
        finally:
            lock.release()
