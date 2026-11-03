from __future__ import annotations

import unicodedata
import math
from collections import defaultdict
from dataclasses import dataclass
from difflib import SequenceMatcher
from functools import lru_cache
from pathlib import Path


@dataclass(frozen=True)
class CustomerReplyMatch:
    question_id: str
    question: str
    answer: str
    score: float
    exact: bool


@dataclass(frozen=True)
class _QuestionAnswer:
    question_id: str
    question: str
    answer: str
    normalized_question: str
    bigrams: frozenset[str]


def normalize_question(value: str) -> str:
    """Normalize punctuation and spacing while preserving Chinese/Latin words."""
    normalized = unicodedata.normalize("NFKC", value).casefold()
    return "".join(char for char in normalized if unicodedata.category(char)[0] in {"L", "N"})


def _bigrams(value: str) -> frozenset[str]:
    if len(value) < 2:
        return frozenset()
    return frozenset(value[index : index + 2] for index in range(len(value) - 1))


class CustomerReplyDataset:
    """Exact and conservative near-match lookup over the packaged FAQ markdown."""

    def __init__(self, pairs: list[tuple[str, str]]) -> None:
        self._entries: list[_QuestionAnswer] = []
        self._exact: dict[str, _QuestionAnswer] = {}
        self._postings: dict[str, list[int]] = defaultdict(list)
        self._gram_weights: dict[str, float] = {}
        self._entry_weight_totals: list[float] = []

        for question, answer in pairs:
            normalized = normalize_question(question)
            answer = answer.strip()
            if not normalized or not answer:
                continue
            index = len(self._entries)
            grams = _bigrams(normalized)
            entry = _QuestionAnswer(
                question_id=f"customer-reply-{index + 1:05d}",
                question=question.strip(),
                answer=answer,
                normalized_question=normalized,
                bigrams=grams,
            )
            self._entries.append(entry)
            # Keep the first source answer for duplicate normalized questions.
            self._exact.setdefault(normalized, entry)
            for gram in grams:
                self._postings[gram].append(index)

        document_count = max(len(self._entries), 1)
        self._gram_weights = {
            gram: math.log((document_count + 1) / (len(postings) + 1)) + 1
            for gram, postings in self._postings.items()
        }
        self._unseen_gram_weight = math.log(document_count + 1) + 1
        self._entry_weight_totals = [
            sum(self._gram_weights[gram] for gram in entry.bigrams)
            for entry in self._entries
        ]

    @classmethod
    def from_markdown(cls, path: Path) -> CustomerReplyDataset:
        pairs: list[tuple[str, str]] = []
        question: str | None = None
        for line in path.read_text(encoding="utf-8").splitlines():
            if line.startswith("问题："):
                question = line.removeprefix("问题：").strip()
            elif question is not None and line.startswith("建议回复："):
                answer = line.removeprefix("建议回复：").strip()
                if question and answer:
                    pairs.append((question, answer))
                question = None
        return cls(pairs)

    def match(self, query: str) -> CustomerReplyMatch | None:
        normalized = normalize_question(query)
        if not normalized:
            return None

        exact = self._exact.get(normalized)
        if exact:
            return self._as_match(exact, 1.0, exact=True)

        query_grams = _bigrams(normalized)
        if not query_grams:
            return None

        query_weights = {
            gram: self._gram_weights.get(gram, self._unseen_gram_weight)
            for gram in query_grams
        }
        candidate_scores: dict[int, float] = defaultdict(float)
        for gram, weight in query_weights.items():
            for index in self._postings.get(gram, ()):
                candidate_scores[index] += weight

        # The postings index keeps a large FAQ set fast while retaining the
        # strongest overlap candidates for a short Chinese customer query.
        candidate_indexes = sorted(
            candidate_scores,
            key=lambda index: (-candidate_scores[index], index),
        )[:256]
        scored: list[tuple[float, int]] = []
        query_weight_total = sum(query_weights.values())
        for index in candidate_indexes:
            entry = self._entries[index]
            candidate = entry.normalized_question
            shared_weight = sum(query_weights[gram] for gram in query_grams & entry.bigrams)
            coverage = shared_weight / max(
                query_weight_total,
                self._entry_weight_totals[index],
                1.0,
            )
            ratio = SequenceMatcher(None, normalized, candidate, autojunk=False).ratio()
            shorter_length = min(len(normalized), len(candidate))
            longer_length = max(len(normalized), len(candidate))
            contains = shorter_length >= 2 and (
                normalized in candidate or candidate in normalized
            )
            containment_score = (
                0.80 + 0.19 * shorter_length / longer_length
                if contains and shorter_length / longer_length >= 0.25
                else 0.0
            )
            score = max(coverage, ratio, containment_score)
            if score >= 0.78:
                scored.append((score, index))

        if not scored:
            return None

        scored.sort(key=lambda item: (-item[0], item[1]))
        best_score = scored[0][0]
        close_matches = [
            self._entries[index]
            for score, index in scored
            if best_score - score <= 0.02
        ]
        # If a short/ambiguous query is equally close to different replies,
        # leave it to the normal RAG/model path instead of guessing.
        if (
            len({entry.normalized_question for entry in close_matches}) > 1
            and len({entry.answer for entry in close_matches}) > 1
        ):
            return None

        best = self._entries[scored[0][1]]
        return self._as_match(best, best_score, exact=False)

    @staticmethod
    def _as_match(entry: _QuestionAnswer, score: float, *, exact: bool) -> CustomerReplyMatch:
        return CustomerReplyMatch(entry.question_id, entry.question, entry.answer, score, exact)


@lru_cache(maxsize=1)
def get_customer_reply_dataset() -> CustomerReplyDataset:
    dataset_path = Path(__file__).resolve().parents[3] / "knowledge_base" / "customer_reply_dataset.md"
    if not dataset_path.is_file():
        return CustomerReplyDataset([])
    return CustomerReplyDataset.from_markdown(dataset_path)
