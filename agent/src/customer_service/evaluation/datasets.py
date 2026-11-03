from __future__ import annotations

import csv
import json
from dataclasses import asdict, dataclass
from pathlib import Path
from typing import Iterable


@dataclass(frozen=True)
class ExternalEvaluationCase:
    case_id: str
    source: str
    split: str
    text: str
    category: str
    expected_intent: str
    expected_status: str = "succeeded"
    language: str = "en"
    license: str = ""


BANKING_INTENT_MAP = {
    "card_arrival": "commerce", "card_delivery_tracking": "commerce", "cash_withdrawal": "commerce",
    "cash_withdrawal_charge": "commerce", "cash_withdrawal_not_recognised": "human_handoff",
    "cash_withdrawal_amount": "commerce", "cash_withdrawal_wrong_exchange_rate": "human_handoff",
    "cancel_transfer": "after_sales", "pending_cash_withdrawal": "commerce", "pending_transfer": "commerce",
    "pending_card_payment": "commerce", "card_payment_wrong_exchange_rate": "human_handoff",
    "card_payment_not_recognised": "human_handoff", "card_payment_fee_charged": "after_sales",
    "refund_not_showing_up": "after_sales", "declined_cash_withdrawal": "after_sales",
}


def infer_platform_intent(category: str) -> str:
    return BANKING_INTENT_MAP.get(category, "faq")


def load_banking77(csv_path: Path, split: str) -> list[ExternalEvaluationCase]:
    with csv_path.open(encoding="utf-8", newline="") as source:
        rows = list(csv.DictReader(source))
    return [ExternalEvaluationCase(f"banking77-{split}-{index:05d}", "banking77", split, row["text"].strip(), row["category"], infer_platform_intent(row["category"]), license="CC-BY-4.0") for index, row in enumerate(rows, start=1)]


def write_jsonl(cases: Iterable[ExternalEvaluationCase], output_path: Path) -> int:
    output_path.parent.mkdir(parents=True, exist_ok=True)
    count = 0
    with output_path.open("w", encoding="utf-8", newline="\n") as output:
        for case in cases:
            output.write(json.dumps(asdict(case), ensure_ascii=False) + "\n"); count += 1
    return count
