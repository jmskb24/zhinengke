from __future__ import annotations

from dataclasses import dataclass
import re


@dataclass(frozen=True)
class KnowledgeDocument:
    document_id: str
    title: str
    content: str
    metadata: dict[str, str]


@dataclass(frozen=True)
class KnowledgeHit:
    document_id: str
    title: str
    content: str
    score: float
    citation: str


class InMemoryKnowledgeRetriever:
    def __init__(self, documents: list[KnowledgeDocument] | None = None) -> None:
        self.documents = documents or []

    def add(self, document: KnowledgeDocument) -> None:
        self.documents.append(document)

    def search(self, query: str, top_k: int = 5) -> list[KnowledgeHit]:
        terms = set(re.findall(r"[\w\u4e00-\u9fff]+", query.casefold()))
        scored: list[KnowledgeHit] = []
        for doc in self.documents:
            haystack = f"{doc.title} {doc.content}".casefold()
            score = sum(1 for term in terms if term in haystack)
            if score:
                scored.append(KnowledgeHit(doc.document_id, doc.title, doc.content, score / max(len(terms), 1), f"knowledge:{doc.document_id}"))
        if not scored and any("\u4e00" <= char <= "\u9fff" for char in query):
            compact = "".join(char for char in query if "\u4e00" <= char <= "\u9fff")
            terms = {compact[i : i + 2] for i in range(max(0, len(compact) - 1))}
            for doc in self.documents:
                haystack = f"{doc.title} {doc.content}".casefold()
                score = sum(1 for term in terms if term in haystack)
                if score:
                    scored.append(KnowledgeHit(doc.document_id, doc.title, doc.content, score / max(len(terms), 1), f"knowledge:{doc.document_id}"))
        return sorted(scored, key=lambda hit: hit.score, reverse=True)[:top_k]
