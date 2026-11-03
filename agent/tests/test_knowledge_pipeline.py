from customer_service.knowledge.memory_backend import InMemoryKnowledgeBackend
from customer_service.knowledge.pipeline import RagIngestionPipeline, split_document
from customer_service.knowledge.service import LocalEmbedding, build_local_knowledge_service
from fastapi.testclient import TestClient
from apps.agent_api.main import app, get_knowledge_service


def test_split_and_version_retirement() -> None:
    assert len(split_document("# 退款\n\n退款规则内容。" * 80, max_chars=100, overlap=20)) > 1
    backend = InMemoryKnowledgeBackend(); pipeline = RagIngestionPipeline(backend, LocalEmbedding(), max_chars=100, overlap=20)
    first = pipeline.ingest("refund", "退款政策", "退款在审核通过后原路退回。", {"category": "refund"})
    second = pipeline.ingest("refund", "退款政策", "新版退款政策：审核通过后快速退回。", {"category": "refund"})
    assert (first.version, second.version) == (1, 2)
    assert pipeline.retire("refund", 1) == 1
    hits = backend.search("退款政策", LocalEmbedding().embed(["退款政策"])[0])
    assert all(hit["version"] == 2 for hit in hits)


def test_knowledge_http_lifecycle() -> None:
    get_knowledge_service.cache_clear()
    client = TestClient(app)
    response = client.post("/internal/v1/knowledge/documents", json={"document_id": "shipping-test", "title": "发货政策", "content": "发货后可以查询物流进度。", "metadata": {"category": "logistics"}})
    assert response.status_code == 200
    assert response.json()["version"] == 1
    search = client.get("/internal/v1/knowledge/search", params={"query": "物流进度"})
    assert any(hit["citation"].startswith("knowledge:shipping-test:v1:") for hit in search.json()["hits"])
    retired = client.delete("/internal/v1/knowledge/documents/shipping-test")
    assert retired.json()["deactivated"] == 1


def test_local_knowledge_service_loads_product_documents() -> None:
    hits = build_local_knowledge_service().search("续航")
    assert any(hit["document_id"] == "product_parameters" for hit in hits)
