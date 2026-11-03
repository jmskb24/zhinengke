from pathlib import Path
import pytest

from customer_service.evaluation.datasets import load_banking77, write_jsonl


ROOT = Path(__file__).resolve().parents[1]


def test_banking77_is_normalized_for_platform_evaluation(tmp_path: Path) -> None:
    source_path = ROOT / "data" / "sources" / "banking77" / "banking_data" / "test.csv"
    if not source_path.exists():
        pytest.skip("optional BANKING77 source data is not included in the share package")
    cases = load_banking77(source_path, "test")
    assert len(cases) == 3080
    assert all(case.case_id.startswith("banking77-test-") for case in cases)
    assert {case.expected_intent for case in cases} >= {"commerce", "after_sales", "human_handoff", "faq"}
    output = tmp_path / "banking77.jsonl"
    assert write_jsonl(cases[:3], output) == 3
    assert len(output.read_text(encoding="utf-8").splitlines()) == 3
