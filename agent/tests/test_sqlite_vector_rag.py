from customer_service.knowledge.pipeline import RagIngestionPipeline
from customer_service.knowledge.sqlite_vector import SqliteVectorBackend
from customer_service.knowledge.config import build_knowledge_service, knowledge_status


class FakeEmbedder:
    model = "test-embedding"

    def embed(self, texts: list[str]) -> list[list[float]]:
        return [[1.0, 0.0] if "退款" in text else [0.0, 1.0] for text in texts]


def test_sqlite_vectors_persist_rank_and_retire(tmp_path) -> None:
    path = tmp_path / "rag.sqlite3"
    backend = SqliteVectorBackend(path, FakeEmbedder.model)
    pipeline = RagIngestionPipeline(backend, FakeEmbedder())
    pipeline.ingest("refund", "退款", "退款政策需核实订单。")
    pipeline.ingest("shipping", "物流", "发货后可查询物流。")
    hits = backend.search("退款怎么办", [1.0, 0.0])
    assert [hit["document_id"] for hit in hits] == ["refund"]
    assert hits[0]["citation"].startswith("knowledge:refund:v1:")
    reopened = SqliteVectorBackend(path, FakeEmbedder.model)
    assert reopened.stats() == {"active_documents": 2, "searchable_chunks": 2}
    assert reopened.deactivate("refund") == 1
    assert reopened.search("退款怎么办", [1.0, 0.0]) == []


def test_vector_mode_requires_key_and_local_mode_reports_no_model(monkeypatch) -> None:
    monkeypatch.setenv("RAG_BACKEND", "local")
    assert knowledge_status(build_knowledge_service())["embedding_model"] is None
    monkeypatch.setenv("RAG_BACKEND", "sqlite-vector")
    for name in ("EMBEDDING_API_KEY", "MODEL_API_KEY", "SILICONFLOW_API_KEY"):
        monkeypatch.delenv(name, raising=False)
    try:
        build_knowledge_service()
    except RuntimeError as exc:
        assert "requires EMBEDDING_API_KEY" in str(exc)
    else:
        raise AssertionError("vector mode must not silently fall back to keyword search")
