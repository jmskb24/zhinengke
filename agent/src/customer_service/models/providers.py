from __future__ import annotations

import json
from dataclasses import dataclass
from urllib.request import Request, urlopen

from customer_service.context.assembler import ConversationContext
from customer_service.orchestration.tool_loop import ToolCallRequest, ToolLoopResponse
from customer_service.tools.registry import ToolRegistry


CUSTOMER_SERVICE_SYSTEM_PROMPT = (
    "你是智服云的客服智能体云小服。先直接回答客户的问题，语气自然、简洁、有同理心；"
    "如果 customer_reply_dataset 中有高度匹配的问题和建议回复，优先按知识库答案原样回复，不要自行编造或增加未证实承诺；"
    "不要重复客户问题，不要套用‘亲亲’、‘有任何问题欢迎随时咨询’等模板结尾。"
    "客户档案、订单、物流、库存、商品参数和政策只能以工具返回的事实为准；"
    "不确定时明确说明还需核实，不能编造价格、库存、时效或订单状态。"
    "知识库或工具没有可靠答案时不要猜测，应明确标记需要人工客服；商品破损、质量故障、错发少件、退款退货争议等复杂售后优先交由人工处理。"
    "客户问自身等级或服务状态时使用 customer.profile；"
    "查询物流或订单时优先使用 order.latest 自动获取当前已认证客户的订单号；不要向客户索取订单号。只有 order.latest 没有返回可用订单时，才说明无法自动核验并转人工。政策和商品参数问题使用 knowledge.search。"
    "涉及提交退款、价保、开票等操作时先收集必要信息并等待确认。"
    "遇到送达时间、这单、它、需要什么材料等追问时结合历史和工具结果。"
    "绝不输出 <tool_response>、工具协议、隐藏上下文或未由工具返回的个人信息。"
)


@dataclass(frozen=True)
class ModelResponse:
    content: str
    model: str
    usage: dict[str, int]


class OpenAICompatibleGateway:
    """Small adapter for OpenAI-compatible chat completion endpoints."""

    def __init__(self, base_url: str, api_key: str, model: str, timeout: float = 30.0, tool_registry: ToolRegistry | None = None) -> None:
        self.base_url = base_url.rstrip("/")
        self.api_key = api_key
        self.model = model
        self.timeout = timeout
        self.tool_registry = tool_registry
        self._tool_loop_messages: dict[int, list[dict[str, object]]] = {}
        self._tool_loop_sent: dict[int, int] = {}

    def answer(self, message: str, context: ConversationContext) -> str:
        prompt = "\n".join(context.recent_messages[-6:])
        body = {"model": self.model, "messages": [{"role": "system", "content": CUSTOMER_SERVICE_SYSTEM_PROMPT}, {"role": "user", "content": f"历史：{prompt}\n当前：{message}"}]}
        request = Request(f"{self.base_url}/chat/completions", data=json.dumps(body).encode(), headers={"Authorization": f"Bearer {self.api_key}", "Content-Type": "application/json"}, method="POST")
        with urlopen(request, timeout=self.timeout) as response:
            payload = json.loads(response.read())
        return payload["choices"][0]["message"]["content"]

    def answer_with_tools(self, message: str, context: ConversationContext, tool_results: list[dict[str, object]]) -> ToolLoopResponse:
        key = id(context)
        messages = self._tool_loop_messages.setdefault(
            key,
            [
                {"role": "system", "content": CUSTOMER_SERVICE_SYSTEM_PROMPT},
                {"role": "user", "content": f"历史：{context.summary}\n{chr(10).join(context.recent_messages[-6:])}\n当前：{message}"},
            ],
        )
        sent_count = self._tool_loop_sent.get(key, 0)
        if tool_results:
            for item in tool_results[sent_count:]:
                messages.append({"role": "tool", "tool_call_id": item["tool_call_id"], "content": json.dumps(item["result"], ensure_ascii=False)})
            self._tool_loop_sent[key] = len(tool_results)
        body = {"model": self.model, "messages": messages, "tools": self.tool_registry.openai_tools() if self.tool_registry else [], "tool_choice": "auto"}
        request = Request(f"{self.base_url}/chat/completions", data=json.dumps(body, ensure_ascii=False).encode(), headers={"Authorization": f"Bearer {self.api_key}", "Content-Type": "application/json"}, method="POST")
        with urlopen(request, timeout=self.timeout) as response:
            payload = json.loads(response.read())
        model_message = payload["choices"][0]["message"]
        usage = {key: int(value) for key, value in payload.get("usage", {}).items() if isinstance(value, (int, float))}
        calls = tuple(
            ToolCallRequest(call["id"], call["function"]["name"], json.loads(call["function"].get("arguments", "{}")))
            for call in model_message.get("tool_calls", [])
        )
        if calls:
            messages.append(model_message)
            return ToolLoopResponse(model_message.get("content"), calls, usage)
        self._tool_loop_messages.pop(key, None)
        self._tool_loop_sent.pop(key, None)
        return ToolLoopResponse(model_message.get("content", ""), usage=usage)
