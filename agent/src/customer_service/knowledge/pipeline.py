from __future__ import annotations

import re
from dataclasses import dataclass, field
from datetime import UTC, datetime
from typing import Any, Protocol
from uuid import uuid4


@dataclass(frozen=True)
class KnowledgeChunk:
    chunk_id: str
    document_id: str
    version: int
    title: str
    content: str
    metadata: dict[str, Any] = field(default_factory=dict)


@dataclass(frozen=True)
class IngestedDocument:
    document_id: str
    version: int
    title: str
    status: str
    chunk_count: int
    created_at: str


class KnowledgeBackend(Protocol):
    def next_version(self, document_id: str) -> int: ...
    def save_document(self, document: IngestedDocument, chunks: list[KnowledgeChunk], embeddings: list[list[float]]) -> None: ...
    def deactivate(self, document_id: str, version: int | None = None) -> int: ...
    def search(self, query: str, embedding: list[float], top_k: int = 5) -> list[dict[str, Any]]: ...


def split_document(content: str, max_chars: int = 800, overlap: int = 120) -> list[str]:
    """Split by headings/paragraphs first, then apply bounded overlap for retrieval context."""
    if max_chars <= overlap:
        raise ValueError("max_chars must be greater than overlap")
    paragraphs = [part.strip() for part in re.split(r"\n\s*\n|(?=^#{1,6}\s)", content, flags=re.M) if part.strip()]
    chunks: list[str] = []
    current = ""
    for paragraph in paragraphs:
        if len(paragraph) > max_chars:
            if current:
                chunks.append(current); current = ""
            start = 0
            while start < len(paragraph):
                end = min(start + max_chars, len(paragraph)); chunks.append(paragraph[start:end].strip())
                if end == len(paragraph): break
                start = end - overlap
            continue
        candidate = f"{current}\n{paragraph}".strip() if current else paragraph
        if len(candidate) > max_chars and current:
            chunks.append(current)
            tail = current[-overlap:]
            current = f"{tail}\n{paragraph}".strip()
        else:
            current = candidate
    if current:
        chunks.append(current)
    return chunks


class RagIngestionPipeline:
    def __init__(self, backend: KnowledgeBackend, embedder: Any, *, max_chars: int = 800, overlap: int = 120) -> None:
        self.backend, self.embedder = backend, embedder
        self.max_chars, self.overlap = max_chars, overlap

    def ingest(self, document_id: str, title: str, content: str, metadata: dict[str, Any] | None = None) -> IngestedDocument:
        version = self.backend.next_version(document_id)
        parts = split_document(content, self.max_chars, self.overlap)
        chunks = [KnowledgeChunk(f"{document_id}:v{version}:{index}", document_id, version, title, part, metadata or {}) for index, part in enumerate(parts)]
        embeddings = self.embedder.embed([chunk.content for chunk in chunks])
        document = IngestedDocument(document_id, version, title, "active", len(chunks), datetime.now(UTC).isoformat())
        self.backend.save_document(document, chunks, embeddings)
        return document

    def retire(self, document_id: str, version: int | None = None) -> int:
        return self.backend.deactivate(document_id, version)
