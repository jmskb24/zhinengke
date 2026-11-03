from __future__ import annotations

import argparse
from pathlib import Path

from customer_service.knowledge.config import build_knowledge_service, knowledge_status


def main() -> int:
    parser = argparse.ArgumentParser(description="Ingest Markdown knowledge documents into the configured RAG backend")
    parser.add_argument("directory", nargs="?", default="knowledge_base")
    parser.add_argument("--include-reference", action="store_true", help="Include unreviewed customer reply examples")
    args = parser.parse_args()
    service = build_knowledge_service()
    if knowledge_status(service)["backend"] == "local":
        parser.error("set RAG_BACKEND=sqlite-vector or pgvector before ingestion")
    for path in sorted(Path(args.directory).glob("*.md")):
        if path.stem == "customer_reply_dataset" and not args.include_reference:
            print(f"skipped {path.name}: unreviewed reference corpus")
            continue
        content = path.read_text(encoding="utf-8")
        title = content.split("\n", 1)[0].lstrip("# ").strip() or path.stem
        document = service.ingest(path.stem, title, content, {"source": str(path), "format": "markdown", "reference_only": path.stem == "customer_reply_dataset"})
        print(f"{document.document_id}:v{document.version} chunks={document.chunk_count}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
