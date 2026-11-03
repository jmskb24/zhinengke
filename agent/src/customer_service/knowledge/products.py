from __future__ import annotations

import re
from pathlib import Path
from typing import Iterable

from customer_service.domain.events import ProductRecommendation


PRODUCT_CATALOG_DOCUMENT_ID = "product_catalog"
PRODUCT_CATALOG_CITATION = f"knowledge:{PRODUCT_CATALOG_DOCUMENT_ID}:v1"

PRODUCT_QUERY_KEYWORDS = (
    "\u63a8\u8350",
    "\u6709\u4ec0\u4e48\u5546\u54c1",
    "\u54ea\u4e2a\u597d",
    "\u9002\u5408",
    "\u60f3\u4e70",
    "\u8d2d\u4e70",
    "\u5546\u54c1",
    "\u8033\u673a",
    "\u53f0\u706f",
    "\u7167\u660e",
    "\u964d\u566a",
    "\u84dd\u7259",
    "\u901a\u52e4",
    "\u5b66\u4e60",
    "\u4ef7\u683c",
    "\u591a\u5c11\u94b1",
    "\u552e\u4ef7",
    "\u5212\u7ebf\u4ef7",
    "\u539f\u4ef7",
    "\u4f18\u60e0",
    "\u914d\u7f6e",
    "\u989c\u8272",
    "\u9500\u91cf",
)
_PRODUCT_OPERATION_KEYWORDS = ("\u7269\u6d41", "\u5feb\u9012", "\u53d1\u8d27", "\u8ba2\u5355", "\u914d\u9001", "\u8fdb\u5ea6", "\u5e93\u5b58", "\u9000\u8d27", "\u9000\u6b3e", "\u6362\u8d27", "\u552e\u540e")
_EXPLICIT_PRODUCT_QUERY_KEYWORDS = ("\u63a8\u8350", "\u9002\u5408", "\u60f3\u4e70", "\u8d2d\u4e70", "\u6709\u6ca1\u6709", "\u54ea\u4e2a", "\u54ea\u6b3e", "\u54ea\u4e9b")

_SECTION_RE = re.compile(r"(?m)^##\s+(?P<name>.+?)\s*$")
_FIELD_RE = re.compile(r"^\s*(?:[-*]\s*)?(?P<key>[^:：]+?)\s*[:：]\s*(?P<value>.*?)\s*$")


def is_product_query(text: str) -> bool:
    normalized = text.casefold()
    if any(keyword in normalized for keyword in _PRODUCT_OPERATION_KEYWORDS) and not any(
        keyword in normalized for keyword in _EXPLICIT_PRODUCT_QUERY_KEYWORDS
    ):
        return False
    return any(keyword.casefold() in normalized for keyword in PRODUCT_QUERY_KEYWORDS)


def _normalized_key(value: str) -> str:
    value = value.strip().strip("*`_").casefold()
    return re.sub(r"[\s_\-]+", "", value)


def _first_value(fields: dict[str, str], *names: str) -> str:
    for name in names:
        value = fields.get(_normalized_key(name), "").strip()
        if value:
            return value
    return ""


def _split_keywords(value: str) -> list[str]:
    return [item.strip() for item in re.split(r"[,，、/|]+", value) if item.strip()]


def _parse_price(value: str) -> float | None:
    if not value or any(marker in value for marker in ("\u4ee5\u5546\u54c1\u8be6\u60c5", "\u5f85\u5b9a", "--")):
        return None
    match = re.search(r"\d+(?:\.\d+)?", value.replace(",", ""))
    return float(match.group(0)) if match else None


def _parse_specs(value: str) -> dict[str, list[str]]:
    if not value:
        return {}
    specs: dict[str, list[str]] = {}
    for item in re.split(r"[;；]+", value):
        item = item.strip().strip("。")
        if not item:
            continue
        if "：" in item:
            name, values = item.split("：", 1)
        elif ":" in item:
            name, values = item.split(":", 1)
        else:
            continue
        options = [option.strip() for option in re.split(r"[,，、/|]+", values) if option.strip()]
        if options:
            specs[name.strip()] = options
    return specs


def _parse_sales_number(value: str) -> int | None:
    if not value:
        return None
    match = re.search(r"\d+(?:\.\d+)?", value.replace(",", ""))
    if not match:
        return None
    number = float(match.group(0))
    if re.search(r"k", value, flags=re.IGNORECASE):
        number *= 1000
    return int(number)


def _parse_section(name: str, content: str) -> ProductRecommendation | None:
    name = re.sub(r"^(?:\u5546\u54c1|product)\s*[:：]\s*", "", name, flags=re.IGNORECASE).strip()
    fields: dict[str, str] = {}
    for line in content.splitlines():
        match = _FIELD_RE.match(line)
        if match:
            fields[_normalized_key(match.group("key"))] = match.group("value").strip()

    spu_id = _first_value(fields, "\u5546\u54c1 ID", "SPU ID", "\u5546\u54c1\u7f16\u53f7", "id")
    if not spu_id:
        slug = re.sub(r"[^a-zA-Z0-9]+", "-", name).strip("-").lower()
        spu_id = f"spu_{slug or 'product'}"
    spu_name = _first_value(fields, "\u5546\u54c1\u540d\u79f0", "name", "title") or name.strip()
    introduction = _first_value(fields, "\u7b80\u4ecb", "introduction", "\u5356\u70b9")
    description = _first_value(fields, "\u8be6\u60c5", "description", "\u89c4\u683c", "\u53c2\u6570") or introduction
    keywords = _split_keywords(_first_value(fields, "\u5173\u952e\u8bcd", "keywords", "tags"))
    price_value = _first_value(fields, "\u4ef7\u683c", "\u5c55\u793a\u4ef7", "price")
    original_price = _parse_price(_first_value(fields, "\u5212\u7ebf\u4ef7", "\u539f\u4ef7", "original price", "original_price"))
    price_note = _first_value(fields, "\u4ef7\u683c\u8bf4\u660e", "price note", "price_note")
    specs = _parse_specs(_first_value(fields, "\u89c4\u683c\u9009\u9879", "\u89c4\u683c", "specs"))
    sales_value = _first_value(fields, "\u9500\u91cf", "\u5df2\u552e", "sales")
    sales_number = _parse_sales_number(sales_value)
    coupon = _first_value(fields, "\u4f18\u60e0\u5238", "coupon") or price_note
    pic_url = _first_value(fields, "\u56fe\u7247", "\u56fe\u7247\u5730\u5740", "pic url", "pic_url", "image")
    image_theme = _first_value(fields, "\u56fe\u7247\u4e3b\u9898", "image theme", "image_theme") or "phone"
    return ProductRecommendation(
        spu_id=spu_id,
        spu_name=spu_name,
        introduction=introduction,
        description=description,
        price=_parse_price(price_value),
        original_price=original_price,
        price_note=price_note,
        specs=specs,
        sales=sales_value,
        sales_number=sales_number,
        coupon=coupon,
        pic_url=pic_url,
        image_theme=image_theme,
        keywords=keywords,
    )


def _parse_catalog(content: str) -> list[ProductRecommendation]:
    sections = list(_SECTION_RE.finditer(content))
    products: list[ProductRecommendation] = []
    for index, section in enumerate(sections):
        end = sections[index + 1].start() if index + 1 < len(sections) else len(content)
        product = _parse_section(section.group("name").strip(), content[section.end() : end])
        if product:
            products.append(product)
    return products


class ProductCatalog:
    """Loads structured product cards from the product knowledge document."""

    def __init__(self, path: Path | None = None) -> None:
        self.path = path or Path(__file__).resolve().parents[3] / "knowledge_base" / "product_catalog.md"
        self._products: list[ProductRecommendation] = []
        self.reload()

    @property
    def products(self) -> tuple[ProductRecommendation, ...]:
        return tuple(self._products)

    def reload(self) -> None:
        try:
            content = self.path.read_text(encoding="utf-8")
        except FileNotFoundError:
            self._products = []
            return
        self._products = _parse_catalog(content)

    def recommend(self, query: str, limit: int = 3) -> list[ProductRecommendation]:
        if not self._products or limit <= 0:
            return []
        normalized = query.casefold()
        scored: list[tuple[int, int, ProductRecommendation]] = []
        for index, product in enumerate(self._products):
            score = 0
            if product.spu_name.casefold() in normalized:
                score += 1000
            for keyword in product.keywords:
                if keyword.casefold() in normalized:
                    score += 100 + len(keyword)
            searchable = " ".join(
                [product.spu_name, product.introduction, product.description, *product.keywords]
            ).casefold()
            for token in re.findall(r"[a-z0-9]{2,}|[\u4e00-\u9fff]{2,}", normalized):
                if token in searchable:
                    score += min(40, len(token) * 4)
            if score:
                scored.append((score, index, product))

        if not scored and is_product_query(query):
            return list(self._products[:limit])
        scored.sort(key=lambda item: (-item[0], item[1]))
        # Keep a strong product match from being diluted by generic tokens
        # such as "Pro" or "5G" that happen to appear in another product.
        # Broad shopping questions still use the deterministic catalog fallback
        # above, while specific queries should return the matching card first.
        if scored and scored[0][0] >= 100:
            minimum_score = max(100, scored[0][0] // 4)
            scored = [item for item in scored if item[0] >= minimum_score]
        return [product for _, _, product in scored[:limit]]

    def citation(self, product: ProductRecommendation | None = None) -> str:
        suffix = f":{product.spu_id}" if product else ""
        return f"{PRODUCT_CATALOG_CITATION}{suffix}"


def product_catalog_citations(products: Iterable[ProductRecommendation]) -> list[str]:
    catalog = ProductCatalog()
    return [catalog.citation(product) for product in products]
