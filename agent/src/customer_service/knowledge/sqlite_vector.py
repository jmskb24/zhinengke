from __future__ import annotations

import json
import math
import sqlite3
from array import array
from pathlib import Path
from typing import Any

from customer_service.knowledge.pipeline import IngestedDocument, KnowledgeChunk


class SqliteVectorBackend:
    """Persistent, small-corpus vector search for the local demo."""

    def __init__(self, path: str | Path, model: str) -> None:
        self.model = model
        self.conn = sqlite3.connect(str(path), check_same_thread=False)
        self.conn.execute("PRAGMA foreign_keys=ON")
        self.conn.executescript("""
            CREATE TABLE IF NOT EXISTS knowledge_documents (
                document_id TEXT NOT NULL, version INTEGER NOT NULL, title TEXT NOT NULL,
                status TEXT NOT NULL, chunk_count INTEGER NOT NULL, created_at TEXT NOT NULL,
                PRIMARY KEY (document_id, version)
            );
            CREATE TABLE IF NOT EXISTS knowledge_chunks (
                chunk_id TEXT PRIMARY KEY, document_id TEXT NOT NULL, version INTEGER NOT NULL,
                title TEXT NOT NULL, content TEXT NOT NULL, metadata TEXT NOT NULL,
                embedding BLOB NOT NULL, embedding_model TEXT NOT NULL,
                FOREIGN KEY (document_id, version) REFERENCES knowledge_documents(document_id, version)
            );
            CREATE INDEX IF NOT EXISTS idx_knowledge_chunks_document
                ON knowledge_chunks(document_id, version);
        """)

    def next_version(self, document_id: str) -> int:
        row = self.conn.execute(
            "SELECT COALESCE(MAX(version), 0) + 1 FROM knowledge_documents WHERE document_id=?",
            (document_id,),
        ).fetchone()
        return int(row[0])

    def save_document(self, document: IngestedDocument, chunks: list[KnowledgeChunk], embeddings: list[list[float]]) -> None:
        if len(chunks) != len(embeddings):
            raise ValueError("every chunk needs an embedding")
        dimensions = {len(vector) for vector in embeddings}
        if len(dimensions) != 1 or not dimensions or 0 in dimensions:
            raise ValueError("embedding dimensions must be consistent and nonzero")
        with self.conn:
            self.conn.execute(
                "UPDATE knowledge_documents SET status='inactive' WHERE document_id=? AND status='active'",
                (document.document_id,),
            )
            self.conn.execute(
                "INSERT INTO knowledge_documents VALUES (?,?,?,?,?,?)",
                (document.document_id, document.version, document.title, document.status, document.chunk_count, document.created_at),
            )
            self.conn.executemany(
                "INSERT INTO knowledge_chunks VALUES (?,?,?,?,?,?,?,?)",
                [
                    (chunk.chunk_id, chunk.document_id, chunk.version, chunk.title, chunk.content,
                     json.dumps(chunk.metadata, ensure_ascii=False), array("f", vector).tobytes(), self.model)
                    for chunk, vector in zip(chunks, embeddings)
                ],
            )

    def deactivate(self, document_id: str, version: int | None = None) -> int:
        with self.conn:
            if version is None:
                cur = self.conn.execute(
                    "UPDATE knowledge_documents SET status='inactive' WHERE document_id=? AND status='active'",
                    (document_id,),
                )
            else:
                cur = self.conn.execute(
                    "UPDATE knowledge_documents SET status='inactive' WHERE document_id=? AND version=? AND status='active'",
                    (document_id, version),
                )
        return cur.rowcount

    def search(self, query: str, embedding: list[float], top_k: int = 5) -> list[dict[str, Any]]:
        query_norm = math.sqrt(sum(value * value for value in embedding))
        if not query_norm:
            return []
        rows = self.conn.execute("""
            SELECT c.chunk_id,c.document_id,c.version,c.title,c.content,c.metadata,c.embedding
            FROM knowledge_chunks c JOIN knowledge_documents d
              ON c.document_id=d.document_id AND c.version=d.version
            WHERE d.status='active' AND c.embedding_model=?
        """, (self.model,)).fetchall()
        hits = []
        for chunk_id, document_id, version, title, content, metadata, blob in rows:
            vector = array("f")
            vector.frombytes(blob)
            if len(vector) != len(embedding):
                continue
            norm = math.sqrt(sum(value * value for value in vector))
            score = sum(a * b for a, b in zip(vector, embedding)) / (norm * query_norm) if norm else 0.0
            if score >= 0.3:
                hits.append({"chunk_id": chunk_id, "document_id": document_id, "version": version,
                             "title": title, "content": content, "metadata": json.loads(metadata),
                             "score": score, "citation": f"knowledge:{document_id}:v{version}:{chunk_id}"})
        hits.sort(key=lambda hit: hit["score"], reverse=True)
        floor = max(0.4, hits[0]["score"] - 0.08) if hits else 1.0
        return [hit for hit in hits if hit["score"] >= floor][:top_k]

    def stats(self) -> dict[str, int]:
        documents = self.conn.execute("SELECT COUNT(*) FROM knowledge_documents WHERE status='active'").fetchone()[0]
        chunks = self.conn.execute("""
            SELECT COUNT(*) FROM knowledge_chunks c JOIN knowledge_documents d
              ON c.document_id=d.document_id AND c.version=d.version
            WHERE d.status='active' AND c.embedding_model=?
        """, (self.model,)).fetchone()[0]
        return {"active_documents": documents, "searchable_chunks": chunks}
