import json
from pathlib import Path


def test_customer_reply_dataset_was_materialized() -> None:
    path = Path("data/processed/customer_reply/customer_reply_pairs.jsonl")
    assert path.exists()
    first = json.loads(path.read_text(encoding="utf-8").splitlines()[0])
    assert first["question"] and first["answer"]
    assert first["source"] == "网店客服回复数据集.xlsx"


def test_customer_reply_knowledge_file_is_loaded_by_local_rag() -> None:
    from customer_service.knowledge.service import build_local_knowledge_service

    hits = build_local_knowledge_service().search("发货")
    assert any(hit["document_id"] == "customer_reply_dataset" for hit in hits)


def test_customer_reply_dataset_matches_and_returns_source_answer() -> None:
    from customer_service.knowledge.customer_reply_dataset import get_customer_reply_dataset

    match = get_customer_reply_dataset().match("是否有货？")

    assert match is not None
    assert match.question == "是否有货?"
    assert match.answer == "能下单就是在售有货的哦亲亲"
    assert match.exact

    near_match = get_customer_reply_dataset().match("请问是否有货呀")
    assert near_match is not None
    assert near_match.question == "是否有货?"
    assert near_match.answer == match.answer
    assert not near_match.exact
