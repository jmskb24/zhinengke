from __future__ import annotations

import re
from typing import Any
from customer_service.knowledge.pipeline import IngestedDocument, KnowledgeChunk


class InMemoryKnowledgeBackend:
    """Deterministic backend used by tests and offline evaluation."""
    def __init__(self) -> None:
        self.documents: dict[tuple[str, int], IngestedDocument] = {}
        self.chunks: dict[str, tuple[KnowledgeChunk, list[float]]] = {}

    def next_version(self, document_id: str) -> int:
        return max((version for doc, version in self.documents if doc == document_id), default=0) + 1

    def save_document(self, document: IngestedDocument, chunks: list[KnowledgeChunk], embeddings: list[list[float]]) -> None:
        self.documents[(document.document_id, document.version)] = document
        for chunk, embedding in zip(chunks, embeddings): self.chunks[chunk.chunk_id] = (chunk, embedding)

    def deactivate(self, document_id: str, version: int | None = None) -> int:
        changed = 0
        for key, document in list(self.documents.items()):
            if key[0] == document_id and (version is None or key[1] == version):
                self.documents[key] = IngestedDocument(document.document_id, document.version, document.title, "inactive", document.chunk_count, document.created_at); changed += 1
        return changed

    def search(self, query: str, embedding: list[float], top_k: int = 5) -> list[dict[str, Any]]:
        terms = set(re.findall(r"[\w\u4e00-\u9fff]+", query.casefold())); hits = []
        for chunk, _ in self.chunks.values():
            doc = self.documents[(chunk.document_id, chunk.version)]
            if doc.status != "active": continue
            score = sum(term in f"{chunk.title} {chunk.content}".casefold() for term in terms) / max(len(terms), 1)
            if score:
                if chunk.document_id == "customer_reply_dataset": score *= 0.5
                hits.append({"document_id": chunk.document_id, "chunk_id": chunk.chunk_id, "version": chunk.version, "title": chunk.title, "content": chunk.content, "score": score, "citation": f"knowledge:{chunk.document_id}:v{chunk.version}:{chunk.chunk_id}"})
        return sorted(hits, key=lambda item: item["score"], reverse=True)[:top_k]
