from evaluation.regression_cases import build_regression_cases
from evaluation.runner import evaluate_runtime


def test_regression_set_has_100_cases() -> None:
    assert len(build_regression_cases()) == 100


def test_offline_regression_evaluation() -> None:
    result = evaluate_runtime()
    assert result["total"] == 100
    assert result["failed"] == 0, result["failures"]
