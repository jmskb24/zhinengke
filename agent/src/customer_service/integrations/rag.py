from __future__ import annotations

from typing import Any


class QwenEmbeddingClient:
    """OpenAI-compatible embedding client for Qwen Embedding/SiliconFlow."""
    def __init__(self, base_url: str, api_key: str, model: str = "Qwen/Qwen3-Embedding-8B", timeout: float = 30, dimensions: int = 1024) -> None:
        self.base_url, self.api_key, self.model, self.timeout, self.dimensions = base_url.rstrip("/"), api_key, model, timeout, dimensions

    def embed(self, texts: list[str]) -> list[list[float]]:
        import json
        from urllib.request import Request, urlopen
        request = Request(f"{self.base_url}/embeddings", data=json.dumps({"model": self.model, "input": texts, "dimensions": self.dimensions}, ensure_ascii=False).encode(), headers={"Authorization": f"Bearer {self.api_key}", "Content-Type": "application/json"}, method="POST")
        with urlopen(request, timeout=self.timeout) as response:
            payload = json.loads(response.read())
        vectors = [item["embedding"] for item in sorted(payload["data"], key=lambda item: item["index"])]
        if len(vectors) != len(texts) or any(len(vector) != self.dimensions for vector in vectors):
            raise ValueError("embedding API returned unexpected vector dimensions or count")
        return vectors


class PgvectorRetriever:
    def __init__(self, dsn: str, embedder: QwenEmbeddingClient) -> None:
        try:
            import psycopg
        except ImportError as exc:
            raise RuntimeError("install psycopg[binary] to use PgvectorRetriever") from exc
        self.conn, self.embedder = psycopg.connect(dsn, autocommit=True), embedder
        with self.conn.cursor() as cur:
            cur.execute("CREATE EXTENSION IF NOT EXISTS vector")
            cur.execute("CREATE TABLE IF NOT EXISTS knowledge_documents (document_id text NOT NULL, version integer NOT NULL, title text NOT NULL, status text NOT NULL DEFAULT 'active', chunk_count integer NOT NULL, created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(document_id, version))")
            cur.execute("CREATE TABLE IF NOT EXISTS knowledge_chunks (chunk_id text PRIMARY KEY, document_id text NOT NULL, version integer NOT NULL, title text NOT NULL, content text NOT NULL, embedding vector, embedding_model text, metadata jsonb NOT NULL DEFAULT '{}'::jsonb)")
            cur.execute("ALTER TABLE knowledge_chunks ADD COLUMN IF NOT EXISTS embedding_model text")

    def next_version(self, document_id: str) -> int:
        with self.conn.cursor() as cur:
            cur.execute("SELECT COALESCE(MAX(version), 0) + 1 FROM knowledge_documents WHERE document_id=%s", (document_id,))
            return int(cur.fetchone()[0])

    def save_document(self, document: Any, chunks: list[Any], embeddings: list[list[float]]) -> None:
        import json
        if len(chunks) != len(embeddings) or any(len(vector) != self.embedder.dimensions for vector in embeddings):
            raise ValueError("embedding dimensions or count do not match document chunks")
        with self.conn.transaction():
            with self.conn.cursor() as cur:
                cur.execute("UPDATE knowledge_documents SET status='inactive' WHERE document_id=%s AND status='active'", (document.document_id,))
                cur.execute("INSERT INTO knowledge_documents(document_id,version,title,status,chunk_count,created_at) VALUES (%s,%s,%s,%s,%s,%s)", (document.document_id, document.version, document.title, document.status, document.chunk_count, document.created_at))
                for chunk, vector in zip(chunks, embeddings):
                    cur.execute("INSERT INTO knowledge_chunks(chunk_id,document_id,version,title,content,embedding,embedding_model,metadata) VALUES (%s,%s,%s,%s,%s,%s::vector,%s,%s) ON CONFLICT (chunk_id) DO UPDATE SET content=EXCLUDED.content, embedding=EXCLUDED.embedding, embedding_model=EXCLUDED.embedding_model, metadata=EXCLUDED.metadata", (chunk.chunk_id, chunk.document_id, chunk.version, chunk.title, chunk.content, self._vector_literal(vector), self.embedding_identity, json.dumps(chunk.metadata, ensure_ascii=False)))

    def deactivate(self, document_id: str, version: int | None = None) -> int:
        with self.conn.cursor() as cur:
            if version is None:
                cur.execute("UPDATE knowledge_documents SET status='inactive' WHERE document_id=%s AND status='active'", (document_id,))
            else:
                cur.execute("UPDATE knowledge_documents SET status='inactive' WHERE document_id=%s AND version=%s AND status='active'", (document_id, version))
            return cur.rowcount

    def add(self, chunk_id: str, title: str, content: str, metadata: dict[str, Any] | None = None) -> None:
        vector = self.embedder.embed([content])[0]
        with self.conn.cursor() as cur:
            cur.execute("INSERT INTO knowledge_documents(document_id,version,title,status,chunk_count) VALUES (%s,1,%s,'active',1) ON CONFLICT (document_id,version) DO NOTHING", (chunk_id, title))
            cur.execute("INSERT INTO knowledge_chunks(chunk_id,document_id,version,title,content,embedding,embedding_model,metadata) VALUES (%s,%s,1,%s,%s,%s::vector,%s,%s) ON CONFLICT (chunk_id) DO UPDATE SET content=EXCLUDED.content, embedding=EXCLUDED.embedding, embedding_model=EXCLUDED.embedding_model, metadata=EXCLUDED.metadata", (chunk_id, chunk_id, title, content, self._vector_literal(vector), self.embedding_identity, metadata or {}))

    @property
    def embedding_identity(self) -> str:
        return f"{self.embedder.model}:{self.embedder.dimensions}"

    @staticmethod
    def _vector_literal(vector: list[float]) -> str:
        return "[" + ",".join(str(value) for value in vector) + "]"

    def search(self, query: str, embedding: list[float], top_k: int = 5) -> list[dict[str, Any]]:
        vector = self._vector_literal(embedding)
        with self.conn.cursor() as cur:
            cur.execute("SELECT c.chunk_id,c.document_id,c.version,c.title,c.content,c.metadata,1 - (c.embedding <=> %s::vector) AS score FROM knowledge_chunks c JOIN knowledge_documents d USING(document_id,version) WHERE d.status='active' AND c.embedding_model=%s AND 1 - (c.embedding <=> %s::vector) >= 0.3 ORDER BY c.embedding <=> %s::vector LIMIT %s", (vector, self.embedding_identity, vector, vector, top_k))
            hits = [{"chunk_id": row[0], "document_id": row[1], "version": row[2], "title": row[3], "content": row[4], "metadata": row[5], "score": float(row[6]), "citation": f"knowledge:{row[1]}:v{row[2]}:{row[0]}"} for row in cur.fetchall()]
            floor = max(0.4, hits[0]["score"] - 0.08) if hits else 1.0
            return [hit for hit in hits if hit["score"] >= floor]

    def stats(self) -> dict[str, int]:
        with self.conn.cursor() as cur:
            cur.execute("SELECT COUNT(*) FROM knowledge_documents WHERE status='active'")
            documents = int(cur.fetchone()[0])
            cur.execute("SELECT COUNT(*) FROM knowledge_chunks c JOIN knowledge_documents d USING(document_id,version) WHERE d.status='active' AND c.embedding_model=%s", (self.embedding_identity,))
            chunks = int(cur.fetchone()[0])
        return {"active_documents": documents, "searchable_chunks": chunks}
