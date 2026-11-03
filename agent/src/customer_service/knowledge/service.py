from __future__ import annotations

import hashlib
from pathlib import Path
from typing import Any
from customer_service.knowledge.memory_backend import InMemoryKnowledgeBackend
from customer_service.knowledge.pipeline import RagIngestionPipeline


class LocalEmbedding:
    def embed(self, texts: list[str]) -> list[list[float]]:
        return [[byte / 255 for byte in hashlib.sha256(text.encode("utf-8")).digest()[:32]] for text in texts]


class KnowledgeService:
    def __init__(self, backend: Any, embedder: Any) -> None:
        self.backend, self.embedder = backend, embedder
        self.pipeline = RagIngestionPipeline(backend, embedder)

    def ingest(self, document_id: str, title: str, content: str, metadata: dict[str, Any] | None = None) -> Any:
        return self.pipeline.ingest(document_id, title, content, metadata)

    def search(self, query: str, top_k: int = 5) -> list[dict[str, Any]]:
        return self.backend.search(query, self.embedder.embed([query])[0], top_k)

    def deactivate(self, document_id: str, version: int | None = None) -> int:
        return self.pipeline.retire(document_id, version)


def build_local_knowledge_service() -> KnowledgeService:
    service = KnowledgeService(InMemoryKnowledgeBackend(), LocalEmbedding())
    knowledge_dir = Path(__file__).resolve().parents[3] / "knowledge_base"
    for path in sorted(knowledge_dir.glob("*.md")):
        content = path.read_text(encoding="utf-8")
        title = content.split("\n", 1)[0].lstrip("# ").strip() or path.stem
        service.ingest(path.stem, title, content, {"source": str(path), "format": "markdown", "reference_only": path.stem == "customer_reply_dataset"})
    return service
