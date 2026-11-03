from __future__ import annotations

import json
from typing import Any


class PostgresEventStore:
    """Append-only PostgreSQL store; psycopg is imported only when instantiated."""

    def __init__(self, dsn: str) -> None:
        try:
            import psycopg
        except ImportError as exc:
            raise RuntimeError("install psycopg[binary] to use PostgresEventStore") from exc
        self._conn = psycopg.connect(dsn, autocommit=True)
        with self._conn.cursor() as cur:
            cur.execute("CREATE TABLE IF NOT EXISTS agent_event_log (event_id text PRIMARY KEY, stream_id text NOT NULL, event_type text NOT NULL, payload jsonb NOT NULL, created_at timestamptz NOT NULL DEFAULT now())")
            cur.execute("CREATE INDEX IF NOT EXISTS idx_agent_event_stream ON agent_event_log(stream_id, created_at)")

    def contains(self, event_id: str) -> bool:
        with self._conn.cursor() as cur:
            cur.execute("SELECT 1 FROM agent_event_log WHERE event_id=%s", (event_id,))
            return cur.fetchone() is not None

    def append(self, event_id: str, stream_id: str, event_type: str, payload: dict[str, Any]) -> None:
        with self._conn.cursor() as cur:
            cur.execute("INSERT INTO agent_event_log(event_id,stream_id,event_type,payload) VALUES (%s,%s,%s,%s) ON CONFLICT (event_id) DO NOTHING", (event_id, stream_id, event_type, json.dumps(payload, ensure_ascii=False)))

    def load_stream(self, stream_id: str, limit: int = 12) -> list[dict[str, Any]]:
        with self._conn.cursor() as cur:
            cur.execute("SELECT event_type,payload FROM agent_event_log WHERE stream_id=%s ORDER BY created_at DESC LIMIT %s", (stream_id, limit))
            rows = list(cur.fetchall())[::-1]
        return [{"event_type": row[0], "payload": row[1]} for row in rows]
