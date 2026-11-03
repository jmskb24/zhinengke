from __future__ import annotations

import time
from contextlib import contextmanager
from collections.abc import Iterator
from uuid import uuid4


class RedisConversationLock:
    def __init__(self, url: str, ttl_seconds: int = 30) -> None:
        try:
            import redis
        except ImportError as exc:
            raise RuntimeError("install redis to use RedisConversationLock") from exc
        self.client, self.ttl = redis.Redis.from_url(url), ttl_seconds

    @contextmanager
    def acquire(self, conversation_id: str) -> Iterator[None]:
        key, token = f"agent:conversation:{conversation_id}", uuid4().hex
        deadline = time.monotonic() + self.ttl
        while not self.client.set(key, token, nx=True, ex=self.ttl):
            if time.monotonic() >= deadline:
                raise TimeoutError(f"conversation lock timeout: {conversation_id}")
            time.sleep(0.05)
        try:
            yield
        finally:
            self.client.eval("if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end", 1, key, token)
