from __future__ import annotations

import os
from pathlib import Path

from customer_service.integrations.rag import PgvectorRetriever, QwenEmbeddingClient
from customer_service.knowledge.service import KnowledgeService, build_local_knowledge_service
from customer_service.knowledge.sqlite_vector import SqliteVectorBackend


def build_knowledge_service() -> KnowledgeService:
    mode = os.getenv("RAG_BACKEND", "local").lower()
    if mode == "local":
        return build_local_knowledge_service()
    if mode not in {"sqlite-vector", "pgvector"}:
        raise ValueError(f"unsupported RAG_BACKEND: {mode}")
    key = os.getenv("EMBEDDING_API_KEY") or os.getenv("MODEL_API_KEY") or os.getenv("SILICONFLOW_API_KEY")
    if not key:
        raise RuntimeError(f"RAG_BACKEND={mode} requires EMBEDDING_API_KEY or MODEL_API_KEY")
    embedder = QwenEmbeddingClient(
        os.getenv("EMBEDDING_BASE_URL", os.getenv("MODEL_BASE_URL", "https://api.siliconflow.cn/v1")),
        key,
        os.getenv("EMBEDDING_MODEL", "Qwen/Qwen3-Embedding-8B"),
        dimensions=int(os.getenv("EMBEDDING_DIMENSIONS", "1024")),
    )
    if mode == "pgvector":
        dsn = os.getenv("RAG_DSN")
        if not dsn:
            raise RuntimeError("RAG_BACKEND=pgvector requires RAG_DSN")
        backend = PgvectorRetriever(dsn, embedder)
    else:
        path = Path(os.getenv("RAG_SQLITE_PATH", "var/knowledge-vectors.sqlite3"))
        path.parent.mkdir(parents=True, exist_ok=True)
        backend = SqliteVectorBackend(path, f"{embedder.model}:{embedder.dimensions}")
    return KnowledgeService(backend, embedder)


def knowledge_status(service: KnowledgeService) -> dict[str, object]:
    backend = service.backend
    return {
        "backend": os.getenv("RAG_BACKEND", "local").lower(),
        "embedding_model": service.embedder.model if isinstance(service.embedder, QwenEmbeddingClient) else None,
        "embedding_dimensions": service.embedder.dimensions if isinstance(service.embedder, QwenEmbeddingClient) else None,
        "stats": backend.stats() if hasattr(backend, "stats") else None,
    }
