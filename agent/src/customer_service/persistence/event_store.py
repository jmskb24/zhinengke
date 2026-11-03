from __future__ import annotations

import json
import sqlite3
from pathlib import Path
from typing import Any


class SqliteEventStore:
    """Append-only local event store used by the first Agent Runtime milestone."""

    def __init__(self, database_path: Path) -> None:
        self.database_path = database_path
        self.database_path.parent.mkdir(parents=True, exist_ok=True)
        self._initialize()

    def _connection(self) -> sqlite3.Connection:
        connection = sqlite3.connect(self.database_path)
        connection.row_factory = sqlite3.Row
        return connection

    def _initialize(self) -> None:
        with self._connection() as connection:
            connection.execute(
                """
                CREATE TABLE IF NOT EXISTS event_log (
                    event_id TEXT PRIMARY KEY,
                    stream_id TEXT NOT NULL,
                    event_type TEXT NOT NULL,
                    payload TEXT NOT NULL,
                    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                )
                """
            )
            connection.execute(
                "CREATE INDEX IF NOT EXISTS idx_event_log_stream ON event_log(stream_id, created_at)"
            )

    def contains(self, event_id: str) -> bool:
        with self._connection() as connection:
            row = connection.execute(
                "SELECT 1 FROM event_log WHERE event_id = ?", (event_id,)
            ).fetchone()
        return row is not None

    def append(self, event_id: str, stream_id: str, event_type: str, payload: dict[str, Any]) -> None:
        with self._connection() as connection:
            connection.execute(
                "INSERT INTO event_log(event_id, stream_id, event_type, payload) VALUES (?, ?, ?, ?)",
                (event_id, stream_id, event_type, json.dumps(payload, ensure_ascii=False)),
            )

    def load_stream(self, stream_id: str, limit: int = 12) -> list[dict[str, Any]]:
        with self._connection() as connection:
            rows = connection.execute(
                """
                SELECT event_type, payload FROM event_log
                WHERE stream_id = ? ORDER BY created_at DESC, rowid DESC LIMIT ?
                """,
                (stream_id, limit),
            ).fetchall()
        return [
            {"event_type": row["event_type"], "payload": json.loads(row["payload"])}
            for row in reversed(rows)
        ]
