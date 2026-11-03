from __future__ import annotations

import argparse
import json
import re
import zipfile
from collections import Counter
from pathlib import Path
from xml.etree import ElementTree as ET


NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def shared_strings(archive: zipfile.ZipFile) -> list[str]:
    root = ET.fromstring(archive.read("xl/sharedStrings.xml"))
    values: list[str] = []
    for item in root.findall(f"{NS}si"):
        values.append("".join(node.text or "" for node in item.iter(f"{NS}t")))
    return values


def rows(path: Path) -> list[tuple[str, str]]:
    with zipfile.ZipFile(path) as archive:
        strings = shared_strings(archive)
        root = ET.fromstring(archive.read("xl/worksheets/sheet1.xml"))
        result: list[tuple[str, str]] = []
        for row in root.findall(f".//{NS}row"):
            cells = row.findall(f"{NS}c")
            values: list[str] = []
            for cell in cells[:2]:
                value = cell.find(f"{NS}v")
                raw = value.text if value is not None else ""
                values.append(strings[int(raw)] if cell.get("t") == "s" and raw else raw)
            if len(values) == 2 and values[0].strip() not in {"问题", ""} and values[1].strip():
                result.append((re.sub(r"\s+", " ", values[0].strip()), re.sub(r"\s+", " ", values[1].strip())))
        return result


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("input", type=Path)
    parser.add_argument("--output-dir", type=Path, default=Path("data/processed/customer_reply"))
    parser.add_argument("--knowledge-dir", type=Path, default=Path("knowledge_base"))
    args = parser.parse_args()
    pairs = list(dict.fromkeys(rows(args.input)))
    args.output_dir.mkdir(parents=True, exist_ok=True)
    with (args.output_dir / "customer_reply_pairs.jsonl").open("w", encoding="utf-8", newline="\n") as handle:
        for index, (question, answer) in enumerate(pairs, 1):
            handle.write(json.dumps({"id": f"customer-reply-{index:05d}", "question": question, "answer": answer, "source": args.input.name}, ensure_ascii=False) + "\n")
    counts = Counter()
    for question, _ in pairs:
        if any(word in question for word in ("发货", "快递", "物流", "到货")): counts["物流发货"] += 1
        elif any(word in question for word in ("退款", "退货", "换货", "售后")): counts["退款售后"] += 1
        elif any(word in question for word in ("发票", "保价", "价保")): counts["订单服务"] += 1
        elif any(word in question for word in ("参数", "尺寸", "颜色", "库存", "规格")): counts["商品咨询"] += 1
        else: counts["售前咨询"] += 1
    args.knowledge_dir.mkdir(parents=True, exist_ok=True)
    knowledge = ["# 网店客服回复知识库", "", f"来源：{args.input}", f"去重问答：{len(pairs)} 条", "", "## 编排规则", "1. 先识别意图和关键信息。", "2. 物流、订单、库存等实时问题优先调用业务工具。", "3. 政策和商品说明使用知识检索并回显来源。", "4. 退款、价保、开票等写操作先收集字段，再二次确认。", "5. 投诉、越权、工具失败或置信度不足时转人工并生成交接摘要。", "", "## 数据分类统计"]
    knowledge.extend(f"- {category}：{count} 条" for category, count in counts.items())
    knowledge.extend(["", "## 高频问答样例"])
    for question, answer in pairs:
        knowledge.extend([f"问题：{question}", f"建议回复：{answer}", ""])
    (args.knowledge_dir / "customer_reply_dataset.md").write_text("\n".join(knowledge), encoding="utf-8")
    print(json.dumps({"rows": len(pairs), "categories": counts, "jsonl": str(args.output_dir / 'customer_reply_pairs.jsonl'), "knowledge": str(args.knowledge_dir / 'customer_reply_dataset.md')}, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
