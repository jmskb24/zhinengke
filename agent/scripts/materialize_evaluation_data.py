from __future__ import annotations

import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(root), str(root / "src")]
from customer_service.evaluation.datasets import load_banking77, write_jsonl

source = root / "data" / "sources" / "banking77" / "banking_data"
output = root / "data" / "processed" / "evaluation" / "banking77_test.jsonl"
count = write_jsonl(load_banking77(source / "test.csv", "test"), output)
print(f"materialized {count} cases: {output}")
