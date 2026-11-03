from __future__ import annotations

import re
import base64
import os
import tempfile
from html.parser import HTMLParser
from typing import Any


def extract_fields(text: str) -> dict[str, str]:
    patterns = {"order_id": r"(?:订单|单号)\s*[:：]?\s*([A-Z0-9-]{6,})", "phone": r"(?<!\d)(1[3-9]\d{9})(?!\d)", "amount": r"(?:¥|￥|金额)\s*(\d+(?:\.\d{1,2})?)"}
    return {name: match.group(1) for name, pattern in patterns.items() if (match := re.search(pattern, text, re.I))}


class ProductCardParser(HTMLParser):
    def __init__(self) -> None:
        super().__init__(); self.cards: list[dict[str, str]] = []; self._current: dict[str, str] | None = None; self._field = ""
    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        values = dict(attrs)
        if "product-card" in values.get("class", ""):
            self._current = {}
        if self._current is not None and values.get("data-field"):
            self._field = values["data-field"] or ""
    def handle_data(self, data: str) -> None:
        if self._current is not None and self._field:
            self._current[self._field] = (self._current.get(self._field, "") + data).strip()
    def handle_endtag(self, tag: str) -> None:
        if self._current is not None and tag == "article":
            self.cards.append(self._current); self._current = None; self._field = ""


def parse_product_cards(html: str) -> list[dict[str, str]]:
    parser = ProductCardParser(); parser.feed(html); return parser.cards


class PaddleOcrAdapter:
    """Optional local OCR adapter; returns plain text and confidence metadata."""
    def __init__(self, **kwargs: Any) -> None:
        try:
            from paddleocr import PaddleOCR
        except ImportError as exc:
            raise RuntimeError("install paddleocr to use PaddleOcrAdapter") from exc
        self.engine = PaddleOCR(**kwargs)

    def recognize(self, image_path: str) -> list[dict[str, Any]]:
        result = self.engine.predict(image_path)
        items: list[dict[str, Any]] = []
        for page in result:
            for text, score in zip(page.get("rec_texts", []), page.get("rec_scores", [])):
                items.append({"text": str(text), "confidence": float(score), "source": image_path})
        return items


class CloudOcrAdapter:
    def __init__(self, endpoint: str, token: str, timeout: float = 20) -> None:
        self.endpoint, self.token, self.timeout = endpoint, token, timeout

    def recognize(self, image_bytes: bytes) -> list[dict[str, Any]]:
        import json
        from urllib.request import Request, urlopen
        request = Request(self.endpoint, data=image_bytes, headers={"Authorization": f"Bearer {self.token}", "Content-Type": "application/octet-stream"}, method="POST")
        with urlopen(request, timeout=self.timeout) as response:
            payload = json.loads(response.read())
        return [{"text": str(item["text"]), "confidence": float(item.get("confidence", 0)), "source": "cloud_ocr"} for item in payload.get("items", payload.get("results", []))]


def recognize_evidence(file_name: str, content_base64: str) -> dict[str, Any]:
    """Run configured OCR and return a safe, UI-ready evidence result.

    Cloud OCR is preferred when ``OCR_API_URL`` is configured. PaddleOCR is an
    optional local fallback; when neither is available the response explicitly
    reports that OCR is not configured instead of pretending the evidence was
    read successfully.
    """
    try:
        content = base64.b64decode(content_base64, validate=True)
    except (ValueError, TypeError):
        return {"status": "invalid", "file_name": file_name, "text": "", "items": [], "message": "凭证内容不是有效的 Base64"}
    if not content:
        return {"status": "invalid", "file_name": file_name, "text": "", "items": [], "message": "凭证内容为空"}
    if len(content) > 8 * 1024 * 1024:
        return {"status": "rejected", "file_name": file_name, "text": "", "items": [], "message": "凭证大小不能超过 8 MB"}

    endpoint = os.getenv("OCR_API_URL", "").strip()
    try:
        if endpoint:
            items = CloudOcrAdapter(endpoint, os.getenv("OCR_API_TOKEN", "")).recognize(content)
        else:
            suffix = os.path.splitext(file_name)[1] or ".bin"
            with tempfile.NamedTemporaryFile(suffix=suffix, delete=False) as handle:
                handle.write(content)
                temp_path = handle.name
            try:
                items = PaddleOcrAdapter(lang=os.getenv("OCR_LANG", "ch")).recognize(temp_path)
            finally:
                try:
                    os.unlink(temp_path)
                except OSError:
                    pass
    except Exception as exc:
        return {
            "status": "unavailable",
            "file_name": file_name,
            "text": "",
            "items": [],
            "message": "OCR 服务未配置或暂不可用",
            "error_type": type(exc).__name__,
        }

    text = "\n".join(str(item.get("text", "")).strip() for item in items if item.get("text"))
    return {
        "status": "completed" if text else "completed_empty",
        "file_name": file_name,
        "text": text,
        "items": items,
        "message": "已完成凭证文字识别" if text else "已读取凭证，但未识别到文字",
    }
