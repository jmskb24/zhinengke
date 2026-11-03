from __future__ import annotations

import os
import secrets
import base64
from datetime import UTC, datetime
from functools import lru_cache
from pathlib import Path
from typing import Annotated, Any
from uuid import uuid4

from fastapi import Depends, FastAPI, Header, HTTPException, status
from fastapi.responses import StreamingResponse
import json
import re
import time

from customer_service.context.assembler import ContextAssembler
from customer_service.domain.events import AgentRunResult, InboundEvent
from customer_service.guardrails.input_safety import InputSafetyGuardrail
from customer_service.models.gateway import StarterModelGateway
from customer_service.models.providers import OpenAICompatibleGateway
from customer_service.orchestration.runtime import AgentRuntime
from customer_service.orchestration.runtime import build_default_tool_registry
from customer_service.orchestration.partner_adapter import PartnerAgentAdapter
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.integrations.storage import PostgresEventStore
from customer_service.integrations.locks import RedisConversationLock
from customer_service.integrations.business import ErpHttpClient
from customer_service.integrations.extraction import recognize_evidence
from customer_service.tools.business_handlers import build_business_handlers
from customer_service.knowledge.service import KnowledgeService
from customer_service.knowledge.config import build_knowledge_service, knowledge_status
from customer_service.demo.data import DemoBusinessData, FIXED_HUMAN_AGENT_NAME
from customer_service.demo.accounts import DemoAccounts
from customer_service.tools.demo_handlers import build_demo_handlers
from customer_service.tools.executor import ToolExecutor
from customer_service.cil.demo import build_demo_event
from customer_service.cil.contracts import OutboundDelivery
from customer_service.domain.events import HandoffRequest
from customer_service.workflows.catalog import list_partner_workflows

app = FastAPI(title="智服云 Python Agent Runtime", version="0.1.0")
demo_accounts = DemoAccounts()

SERVICE_MODES: dict[str, dict[str, str]] = {
    "full_auto": {
        "name": "全自动闭环",
        "description": "低风险售前、订单和标准售后由机器人独立完成；高风险场景仍会转人工。",
    },
    "semi_auto_ticket": {
        "name": "半自动建单",
        "description": "机器人先完成核验和信息收集，复杂售后自动建单并进入人工队列。",
    },
    "human_handoff": {
        "name": "人工接管",
        "description": "机器人停止自动发送，当前会话交由人工客服完整处理。",
    },
}
_service_mode_path = Path(os.getenv("AGENT_SERVICE_MODE_PATH", "var/service-mode.json"))


def _load_service_mode() -> str:
    configured = os.getenv("SERVICE_MODE", "").strip()
    if configured in SERVICE_MODES:
        return configured
    try:
        saved = json.loads(_service_mode_path.read_text(encoding="utf-8"))
        if str(saved.get("id")) in SERVICE_MODES:
            return str(saved["id"])
    except (OSError, ValueError, AttributeError):
        pass
    return "semi_auto_ticket"


_service_mode = _load_service_mode()


@lru_cache
def get_knowledge_service() -> KnowledgeService:
    return build_knowledge_service()


def verify_service_token(
    authorization: Annotated[str | None, Header()] = None,
) -> None:
    """Require a shared service token when the deployment config provides one."""
    expected = os.getenv("AGENT_SERVICE_TOKEN", "")
    if not expected:
        return
    supplied = authorization.removeprefix("Bearer ").strip() if authorization else ""
    if not secrets.compare_digest(supplied, expected):
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="invalid service token")


@lru_cache
def get_runtime() -> AgentRuntime:
    storage_mode = os.getenv("AGENT_STORAGE", "sqlite").lower()
    if storage_mode == "postgres":
        event_store = PostgresEventStore(os.environ["POSTGRES_DSN"])
    else:
        database_path = Path(os.getenv("AGENT_DATABASE_PATH", "var/agent-runtime.sqlite3"))
        event_store = SqliteEventStore(database_path)
    tool_registry = build_default_tool_registry()
    api_key = os.getenv("MODEL_API_KEY") or os.getenv("SILICONFLOW_API_KEY") or os.getenv("OPENAI_API_KEY") or os.getenv("API_KEY")
    base_url = os.getenv("MODEL_BASE_URL", "https://api.siliconflow.cn/v1")
    model_name = os.getenv("MODEL_NAME", "Qwen/Qwen2.5-72B-Instruct")
    gateway = (
        OpenAICompatibleGateway(base_url, api_key, model_name, tool_registry=tool_registry)
        if api_key
        else StarterModelGateway()
    )
    if os.getenv("BUSINESS_API_BASE_URL"):
        handlers = build_business_handlers(ErpHttpClient(os.environ["BUSINESS_API_BASE_URL"], os.getenv("BUSINESS_API_TOKEN", "")))
    else:
        demo_data = DemoBusinessData.create()
        handlers = build_demo_handlers(demo_data)
    handlers["knowledge.search"] = lambda args: {"hits": get_knowledge_service().search(str(args["query"]))}
    lock_manager = RedisConversationLock(os.environ["REDIS_URL"]) if os.getenv("REDIS_URL") else None
    partner_adapter = PartnerAgentAdapter(
        os.getenv("PARTNER_AGENT_DIR", str(Path(__file__).resolve().parents[2] / "llm_customer_service")),
        os.getenv("PARTNER_AGENT_MODE", "off"),
    )
    return AgentRuntime(
        event_store,
        ContextAssembler(event_store),
        gateway,
        InputSafetyGuardrail(),
        tool_registry=tool_registry,
        tool_executor=ToolExecutor(tool_registry, handlers),
        lock_manager=lock_manager,
        partner_adapter=partner_adapter,
    )


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok", "service": "python-agent-runtime"}


@app.get("/")
def root() -> dict[str, object]:
    """Give a useful response when the service URL is opened in a browser."""
    return {
        "service": "python-agent-runtime",
        "status": "ok",
        "health": "/health",
        "docs": "/docs",
        "message": "这是 API 服务，请使用 /docs 查看接口或由共享后端调用。",
    }


@app.post("/demo/v1/login")
def demo_login(payload: dict[str, str]) -> dict[str, str]:
    token = demo_accounts.login(payload.get("username", ""), payload.get("password", ""))
    if token is None:
        raise HTTPException(status_code=401, detail="invalid demo credentials")
    return {"access_token": token, "token_type": "bearer", "customer_id": payload["username"]}


@app.get("/demo/v1/me")
def demo_me(authorization: Annotated[str | None, Header()] = None) -> dict[str, object]:
    customer_id = demo_accounts.resolve(authorization)
    if customer_id is None:
        raise HTTPException(status_code=401, detail="customer login required")
    return DemoBusinessData.create().customer_profile({"customer_id": customer_id})


def demo_identity(authorization: str | None, payload: dict[str, str]) -> tuple[str, str]:
    customer_id = demo_accounts.resolve(authorization)
    if authorization and customer_id is None:
        expected_service_token = os.getenv("AGENT_SERVICE_TOKEN", "").strip()
        supplied_service_token = authorization.removeprefix("Bearer ").strip()
        if expected_service_token and secrets.compare_digest(supplied_service_token, expected_service_token):
            customer_id = payload.get("customer_id", "").strip()
            if not customer_id:
                raise HTTPException(status_code=422, detail="customer_id is required for trusted channel requests")
            return customer_id, payload.get("conversation_id", "demo-conversation")
        raise HTTPException(status_code=401, detail="invalid demo or service token")
    if customer_id is None:
        if payload.get("customer_id", "customer_demo") != "customer_demo":
            raise HTTPException(status_code=401, detail="customer login required")
        customer_id = "customer_demo"
    requested_conversation = payload.get("conversation_id", "demo-conversation")
    # The WPF desktop sends the same raw conversation id to the ticket, call,
    # survey and audit endpoints. Keep that id stable across the whole desktop
    # workflow; web/channel demos retain customer scoping for isolation.
    if payload.get("channel") == "desktop":
        return customer_id, requested_conversation
    return customer_id, f"{customer_id}:{requested_conversation}"


def _handler_owner(tool_name: str) -> Any | None:
    handler = get_runtime().tool_executor.handlers.get(tool_name)
    return getattr(handler, "__self__", None)


def _explicit_handoff_requested(text: str) -> bool:
    normalized = str(text or '').strip().lower()
    return any(keyword in normalized for keyword in (
        "\u8f6c\u4eba\u5de5",
        "\u4eba\u5de5\u5ba2\u670d",
        "\u627e\u771f\u4eba",
        "\u771f\u4eba\u5ba2\u670d",
        "\u6295\u8bc9",
        "\u7533\u8bc9",
        "\u5e73\u53f0\u4ecb\u5165",
    ))


def _current_service_mode() -> str:
    return _service_mode


def _runtime_result(tool_name: str, conversation_id: str, payload: dict[str, object], *, customer_id: str, confirmed: bool = False) -> dict[str, object]:
    result = get_runtime().execute_tool(
        f"api_{uuid4().hex}",
        conversation_id,
        tool_name,
        payload,
        customer_id=customer_id,
        confirmed=confirmed,
    )
    # The local shared backend follows the front-end API envelope
    # (`{code, data, msg}`), while the demo handlers return the business
    # object directly. Normalize both forms here so callers consistently see
    # ticket/order/survey fields at the top level.
    value = result.result
    if isinstance(value, dict) and "data" in value and ("code" in value or "msg" in value):
        data = value.get("data")
        if isinstance(data, dict):
            return data
    return value


def _ticket_for_conversation(conversation_id: str, category: str | None = None) -> dict[str, object] | None:
    owner = _handler_owner("ticket.create")
    if owner is not None and hasattr(owner, "find_open_ticket"):
        return owner.find_open_ticket(conversation_id, category)
    return None


def _create_satisfaction_survey(conversation_id: str, customer_id: str, source: str, related_id: str = "") -> dict[str, object]:
    return _runtime_result(
        "survey.create",
        conversation_id,
        {"conversation_id": conversation_id, "customer_id": customer_id, "source": source, "related_id": related_id},
        customer_id=customer_id,
        confirmed=True,
    )


def _create_handoff_ticket(conversation_id: str, customer_id: str, summary: str, priority: str = "high") -> dict[str, object] | None:
    category, _, _ = _after_sales_issue(summary)
    if not category:
        return None
    existing = _ticket_for_conversation(conversation_id, category)
    if existing is not None:
        return existing
    order_match = re.search(r"\bORD[0-9A-Za-z-]+\b", summary, re.IGNORECASE)
    order_id = order_match.group(0) if order_match else ""
    return _runtime_result(
        "ticket.create",
        conversation_id,
        {
            "conversation_id": conversation_id,
            "customer_id": customer_id,
            "description": summary,
            "order_id": order_id,
            "title": f"售后{category}处理 · {order_id or '待补充订单'}",
            "category": category,
            "priority": priority,
            "queue": "人工客服",
            "status": "待分配",
            "status_code": "PENDING_ASSIGNMENT",
            "service_mode": "human_handoff",
            "handoff": True,
        },
        customer_id=customer_id,
        confirmed=True,
    )


def _after_sales_issue(text: str) -> tuple[str, bool, bool]:
    """Return issue category, evidence requirement and complexity flag."""
    has_return = any(word in text for word in ("退货", "退回", "寄回", "退掉"))
    has_refund = any(word in text for word in ("退款", "退费", "返款"))
    if has_return and has_refund:
        return "退货退款", False, False
    if has_refund:
        return "退款", False, False
    if has_return:
        return "退货", False, False
    if any(word in text for word in ("换货", "换新")):
        return "换货", False, False
    if any(word in text for word in ("破损", "损坏", "裂", "碎", "质量", "坏了", "故障")):
        return "质量问题", True, True
    if any(word in text for word in ("错发", "少件", "漏发", "缺件")):
        return "错发少件", True, True
    if any(word in text for word in ("超时", "物流不动", "一直没更新", "未送达", "配送异常", "快递异常")):
        return "物流异常", False, True
    if any(word in text for word in ("投诉", "申诉", "平台介入")):
        return "投诉申诉", False, True
    if any(word in text for word in ("售后", "商品问题", "商品有问题", "订单问题", "订单有问题", "赔偿", "索赔", "补偿")):
        return "售后人工", False, False
    return "", False, False


def _ensure_after_sales_ticket(conversation_id: str, customer_id: str, order_id: str, text: str) -> dict[str, object] | None:
    category, evidence_required, complex_case = _after_sales_issue(text)
    mode = _current_service_mode()
    high_value = False
    owner = _handler_owner("order.lookup")
    if not order_id and owner is not None and hasattr(owner, "latest_order"):
        latest = owner.latest_order({"customer_id": customer_id})
        current = latest.get("current_order") if isinstance(latest, dict) else None
        if isinstance(current, dict):
            order_id = str(current.get("order_id", ""))
    if owner is not None and hasattr(owner, "lookup_order"):
        order = owner.lookup_order({"order_id": order_id, "customer_id": customer_id})
        high_value = float(order.get("amount", 0) or 0) >= 1000
    requires_handoff = mode == "human_handoff" or high_value or complex_case
    if not requires_handoff:
        return None
    existing = _ticket_for_conversation(conversation_id, category)
    if existing is not None:
        return existing
    return _runtime_result(
        "ticket.create",
        conversation_id,
        {
            "conversation_id": conversation_id,
            "customer_id": customer_id,
            "order_id": order_id,
            "title": f"售后{category}处理 · {order_id or '待补充订单'}",
            "category": category,
            "priority": "high" if requires_handoff else "normal",
            "description": text,
            "queue": "人工客服" if requires_handoff else "售后队列",
            "status": "待分配" if requires_handoff else "待处理",
            "status_code": "PENDING_ASSIGNMENT" if requires_handoff else "PENDING",
            "service_mode": "human_handoff" if requires_handoff else "semi_auto_ticket",
            "handoff": requires_handoff,
            "evidence_required": evidence_required,
            "next_action": "请上传破损/错发凭证" if evidence_required else "售后专员核验订单并更新处理进度",
        },
        customer_id=customer_id,
        confirmed=True,
    )


def _ticket_items() -> list[dict[str, object]]:
    owner = _handler_owner("ticket.create")
    if owner is not None and hasattr(owner, "list_tickets"):
        return list(owner.list_tickets())
    handler = get_runtime().tool_executor.handlers.get("ticket.list")
    if handler is not None:
        result = handler({})
        if isinstance(result, dict):
            items = result.get("items", result.get("data", result))
            if isinstance(items, list):
                return items
    return []


def _append_risk_event(conversation_id: str, payload: dict[str, object]) -> None:
    get_runtime().event_store.append(
        f"risk:{conversation_id}:{uuid4().hex}",
        conversation_id,
        "RiskMarked",
        payload,
    )


@app.get("/internal/v1/partner/status")
def partner_status() -> dict[str, object]:
    """Expose integration state without loading the optional partner agent."""
    return get_runtime().partner_adapter.status() if get_runtime().partner_adapter else {"mode": "off"}


@app.get("/internal/v1/workflows/catalog")
def workflow_catalog() -> dict[str, object]:
    return {"items": list_partner_workflows()}


@app.post("/internal/v1/knowledge/documents")
def upload_knowledge_document(payload: dict[str, object]) -> dict[str, object]:
    document = get_knowledge_service().ingest(str(payload["document_id"]), str(payload["title"]), str(payload["content"]), payload.get("metadata", {}))
    return document.__dict__


@app.delete("/internal/v1/knowledge/documents/{document_id}")
def deactivate_knowledge_document(document_id: str, version: int | None = None) -> dict[str, object]:
    return {"document_id": document_id, "version": version, "deactivated": get_knowledge_service().deactivate(document_id, version)}


@app.get("/internal/v1/knowledge/search")
def search_knowledge(query: str, top_k: int = 5) -> dict[str, object]:
    return {"query": query, "hits": get_knowledge_service().search(query, top_k)}


@app.get("/internal/v1/knowledge/status")
def get_knowledge_status() -> dict[str, object]:
    return knowledge_status(get_knowledge_service())


@app.post("/demo/v1/messages/stream")
def stream_demo_message(payload: dict[str, str], authorization: Annotated[str | None, Header()] = None) -> StreamingResponse:
    """SSE stream for Claude-style clients; every event carries the run TraceID."""
    customer_id, conversation_id = demo_identity(authorization, payload)
    event = build_demo_event(payload.get("channel", "web"), conversation_id, customer_id, payload["text"])
    result = get_runtime().handle_event(event)
    result.metadata["service_mode"] = {"id": _current_service_mode(), **SERVICE_MODES[_current_service_mode()]}
    if _explicit_handoff_requested(payload.get("text", "")) and result.status not in {"handoff_requested", "guardrail_blocked"}:
        result.handoff = HandoffRequest(
            conversation_id=conversation_id,
            reason="customer_requested_handoff",
            summary=f"???????????{payload['text']}",
            priority="high",
        )
        result.status = "handoff_requested"
        result.outbound_message = None
    if _current_service_mode() == "human_handoff" and result.status == "succeeded":
        result.handoff = HandoffRequest(
            conversation_id=conversation_id,
            reason="service_mode_human_handoff",
            summary=f"当前店铺处于人工接管模式，客户问题待人工处理：{payload['text']}",
            priority="high",
        )
        result.status = "handoff_requested"
        result.outbound_message = None
    if result.status == "handoff_requested" and result.handoff is not None:
        ticket = _create_handoff_ticket(conversation_id, customer_id, result.handoff.summary, result.handoff.priority)
        if ticket is not None:
            result.metadata["ticket"] = ticket
    elif _current_service_mode() == "full_auto" and result.status == "succeeded" and result.outbound_message is not None:
        result.metadata["survey"] = _create_satisfaction_survey(conversation_id, customer_id, "conversation")
    def generate():
        for name in result.events:
            yield f"data: {json.dumps({'type': name, 'trace_id': result.trace_id}, ensure_ascii=False)}\n\n"
        yield f"data: {json.dumps({'type': 'final', 'trace_id': result.trace_id, 'content': result.outbound_message.content if result.outbound_message else None, 'products': [product.model_dump() for product in result.outbound_message.products] if result.outbound_message else [], 'status': result.status}, ensure_ascii=False)}\n\n"
    return StreamingResponse(generate(), media_type="text/event-stream")


@app.post("/internal/v1/agent-runs", response_model=AgentRunResult)
def create_agent_run(
    event: InboundEvent,
    _authorized: Annotated[None, Depends(verify_service_token)],
) -> AgentRunResult:
    """Internal endpoint called by the Spring Boot workbench/backend after CIL normalization."""
    return get_runtime().handle_event(event)


@app.post("/demo/v1/messages", response_model=AgentRunResult)
def demo_message(payload: dict[str, str], authorization: Annotated[str | None, Header()] = None) -> AgentRunResult:
    """Demo CIL endpoint: normalize a channel message and run the local demo business tools."""
    customer_id, conversation_id = demo_identity(authorization, payload)
    event = build_demo_event(
        payload.get("channel", "web"),
        conversation_id,
        customer_id,
        payload["text"],
    )
    result = get_runtime().handle_event(event)
    result.metadata["service_mode"] = {
        "id": _current_service_mode(),
        **SERVICE_MODES[_current_service_mode()],
    }
    route = result.metadata.get("route", {}) if isinstance(result.metadata, dict) else {}
    route_intent = route.get("intent") if isinstance(route, dict) else None
    if _explicit_handoff_requested(payload.get("text", "")) and result.status not in {"handoff_requested", "guardrail_blocked"}:
        handoff = HandoffRequest(
            conversation_id=conversation_id,
            reason="customer_requested_handoff",
            summary=f"???????????{payload['text']}",
            priority="high",
        )
        result.handoff = handoff
        result.status = "handoff_requested"
        result.outbound_message = None
        route_intent = "human_handoff"
    if _current_service_mode() == "human_handoff" and result.status == "succeeded":
        handoff = HandoffRequest(
            conversation_id=conversation_id,
            reason="service_mode_human_handoff",
            summary=f"当前店铺处于人工接管模式，客户问题待人工处理：{payload['text']}",
            priority="high",
        )
        result.handoff = handoff
        result.status = "handoff_requested"
        result.outbound_message = None
        route_intent = "human_handoff"
    if result.status == "handoff_requested" and result.handoff is not None:
        ticket = _create_handoff_ticket(conversation_id, customer_id, result.handoff.summary, result.handoff.priority)
        if ticket is not None:
            result.metadata["ticket"] = ticket
            result.metadata["human_assignment"] = "待管理员分配"
    elif route_intent == "after_sales":
        order_id = str(payload.get("order_id", ""))
        ticket = _ensure_after_sales_ticket(conversation_id, customer_id, order_id, payload["text"])
        if ticket is not None:
            result.metadata["after_sales_ticket"] = ticket
            if ticket.get("service_mode") == "human_handoff":
                result.metadata["ticket"] = ticket
                handoff = HandoffRequest(
                    conversation_id=conversation_id,
                    reason="after_sales_risk_or_complexity",
                    summary=f"复杂售后已建单并转人工：{payload['text']}",
                    priority=str(ticket.get("priority", "high")),
                )
                result.handoff = handoff
                result.status = "handoff_requested"
                result.outbound_message = None
                result.metadata["human_assignment"] = "待管理员分配"
            elif result.outbound_message is not None:
                next_action = str(ticket.get("next_action") or "售后专员会继续跟进")
                result.outbound_message.content = f"{result.outbound_message.content}\n\n已为您创建售后工单 {ticket.get('ticket_id')}，{next_action}。"
    workflow = result.metadata.get("workflow", {}) if isinstance(result.metadata, dict) else {}
    if isinstance(workflow, dict) and workflow.get("state") == "completed":
        result.metadata["survey"] = _create_satisfaction_survey(conversation_id, customer_id, "workflow", str(workflow.get("id", "")))
    if _current_service_mode() == "full_auto" and result.status == "succeeded" and result.outbound_message is not None and "survey" not in result.metadata:
        result.metadata["survey"] = _create_satisfaction_survey(conversation_id, customer_id, "conversation")
    if result.outbound_message:
        try:
            delivery = OutboundDelivery().send(result.outbound_message.conversation_id, result.outbound_message.content)
        except Exception as exc:
            delivery = {"status": "failed", "error_type": type(exc).__name__, "message": "出站通道暂不可用"}
        result.metadata["delivery"] = delivery
    return result


@app.get("/demo/v1/knowledge/search")
def demo_knowledge_search(q: str) -> dict[str, object]:
    return {"query": q, "hits": [hit.__dict__ for hit in DemoBusinessData.create().knowledge.search(q)]}


@app.get("/demo/v1/customers/{customer_id}")
def demo_customer(customer_id: str) -> dict[str, object]:
    runtime = get_runtime()
    result = runtime.execute_tool(
        f"api_{uuid4().hex}",
        f"customer:{customer_id}",
        "customer.profile",
        {"customer_id": customer_id},
        customer_id=customer_id,
    )
    return result.result


@app.get("/demo/v1/orders/latest")
def demo_latest_order(customer_id: str = "customer_demo") -> dict[str, object]:
    runtime = get_runtime()
    result = runtime.execute_tool(
        f"api_{uuid4().hex}",
        f"customer:{customer_id}",
        "order.latest",
        {},
        customer_id=customer_id,
    )
    return result.result


@app.get("/demo/v1/orders/{order_id}")
def demo_order(order_id: str, customer_id: str = "customer_demo", authorization: Annotated[str | None, Header()] = None) -> dict[str, object]:
    authenticated_customer_id = demo_accounts.resolve(authorization)
    if authorization and authenticated_customer_id is None:
        raise HTTPException(status_code=401, detail="invalid demo token")
    effective_customer_id = authenticated_customer_id or customer_id or "customer_demo"
    runtime = get_runtime()
    result = runtime.execute_tool(
        f"api_{uuid4().hex}",
        effective_customer_id,
        "order.lookup",
        {"order_id": order_id},
        customer_id=effective_customer_id,
    )
    return result.result


@app.get("/demo/v1/tickets")
def demo_tickets() -> dict[str, object]:
    return {"items": _ticket_items()}


@app.get("/demo/v1/service-mode")
def demo_service_mode() -> dict[str, object]:
    mode = _current_service_mode()
    return {"id": mode, **SERVICE_MODES[mode]}


@app.post("/demo/v1/service-mode")
def update_demo_service_mode(payload: dict[str, object]) -> dict[str, object]:
    global _service_mode
    requested = str(payload.get("mode", "")).strip()
    if requested not in SERVICE_MODES:
        raise HTTPException(status_code=422, detail=f"unsupported service mode: {requested}")
    _service_mode = requested
    try:
        _service_mode_path.parent.mkdir(parents=True, exist_ok=True)
        _service_mode_path.write_text(json.dumps({"id": requested, "updated_at": datetime.now(UTC).isoformat()}, ensure_ascii=False), encoding="utf-8")
    except OSError:
        # The active process still uses the requested mode even if the demo
        # deployment directory is read-only.
        pass
    return {"id": requested, **SERVICE_MODES[requested]}


@app.post("/demo/v1/tickets")
def demo_create_ticket(payload: dict[str, object]) -> dict[str, object]:
    conversation_id = str(payload.get("conversation_id", "demo-conversation"))
    customer_id = str(payload.get("customer_id", "customer_demo"))
    description = str(payload.get("description", "")).strip()
    if not description:
        raise HTTPException(status_code=422, detail="description is required")
    runtime = get_runtime()
    result = runtime.execute_tool(
        f"api_{uuid4().hex}",
        conversation_id,
        "ticket.create",
        {**payload, "conversation_id": conversation_id, "description": description},
        customer_id=customer_id,
        confirmed=True,
    )
    return result.result


@app.get("/demo/v1/tickets/{ticket_id}")
def demo_ticket_detail(ticket_id: str) -> dict[str, object]:
    owner = _handler_owner("ticket.create")
    if owner is not None and hasattr(owner, "get_ticket"):
        ticket = owner.get_ticket(ticket_id)
        if ticket is not None:
            return ticket
    items = _ticket_items()
    for ticket in items:
        if str(ticket.get("ticket_id")) == ticket_id:
            return ticket
    raise HTTPException(status_code=404, detail="ticket not found")


@app.post("/demo/v1/tickets/{ticket_id}/assign")
def demo_assign_ticket(ticket_id: str, payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    result = _runtime_result(
        "ticket.assign",
        str(payload.get("conversation_id", ticket_id)),
        {**payload, "ticket_id": ticket_id},
        customer_id=customer_id,
        confirmed=True,
    )
    if not result.get("updated"):
        raise HTTPException(status_code=404, detail=result.get("message", "ticket not found"))
    return result


@app.post("/demo/v1/tickets/{ticket_id}/status")
def demo_update_ticket_status(ticket_id: str, payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    status_value = str(payload.get("status", ""))
    if not status_value:
        raise HTTPException(status_code=422, detail="status is required")
    result = _runtime_result(
        "ticket.update",
        str(payload.get("conversation_id", ticket_id)),
        {**payload, "ticket_id": ticket_id, "status": status_value},
        customer_id=customer_id,
        confirmed=True,
    )
    if not result.get("updated"):
        raise HTTPException(status_code=404, detail=result.get("message", "ticket not found"))
    survey = None
    if status_value in {"resolved", "closed", "已解决", "已关闭"}:
        survey = _create_satisfaction_survey(
            str(result.get("conversation_id", payload.get("conversation_id", ticket_id))),
            customer_id,
            "ticket",
            ticket_id,
        )
    return {**result, "survey": survey}


@app.post("/demo/v1/conversations/{conversation_id}/complete")
def demo_complete_conversation(conversation_id: str, payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    survey = _create_satisfaction_survey(conversation_id, customer_id, "conversation")
    get_runtime().event_store.append(
        f"conversation:{uuid4().hex}:completed",
        conversation_id,
        "ConversationCompleted",
        {"customer_id": customer_id, "source": "desktop", "survey_id": survey.get("survey_id")},
    )
    return {"status": "completed", "conversation_id": conversation_id, "survey": survey}


@app.post("/demo/v1/calls/start")
def demo_start_call(payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    conversation_id = str(payload.get("conversation_id", customer_id))
    return _runtime_result(
        "call.start",
        conversation_id,
        {**payload, "conversation_id": conversation_id},
        customer_id=customer_id,
        confirmed=True,
    )


@app.get("/demo/v1/calls")
def demo_calls(conversation_id: str | None = None) -> dict[str, object]:
    owner = _handler_owner("call.start")
    calls = list(getattr(owner, "calls", [])) if owner is not None else []
    if conversation_id:
        calls = [call for call in calls if call.get("conversation_id") == conversation_id]
    return {"items": calls}


@app.post("/demo/v1/calls/{call_id}/end")
def demo_end_call(call_id: str, payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    conversation_id = str(payload.get("conversation_id", customer_id))
    return _runtime_result(
        "call.end",
        conversation_id,
        {**payload, "call_id": call_id},
        customer_id=customer_id,
        confirmed=True,
    )


@app.post("/demo/v1/surveys")
def demo_create_survey(payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    conversation_id = str(payload.get("conversation_id", customer_id))
    return _create_satisfaction_survey(conversation_id, customer_id, str(payload.get("source", "conversation")), str(payload.get("related_id", "")))


@app.get("/demo/v1/surveys")
def demo_surveys(conversation_id: str | None = None) -> dict[str, object]:
    owner = _handler_owner("survey.create")
    surveys = list(getattr(owner, "surveys", [])) if owner is not None else []
    if conversation_id:
        surveys = [survey for survey in surveys if survey.get("conversation_id") == conversation_id]
    return {"items": surveys}


@app.post("/demo/v1/surveys/{survey_id}/answer")
def demo_answer_survey(survey_id: str, payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    conversation_id = str(payload.get("conversation_id", customer_id))
    return _runtime_result(
        "survey.answer",
        conversation_id,
        {**payload, "survey_id": survey_id},
        customer_id=customer_id,
        confirmed=True,
    )


@app.get("/demo/v1/customers/{customer_id}/timeline")
def demo_customer_timeline(customer_id: str, conversation_id: str | None = None) -> dict[str, object]:
    result = _runtime_result(
        "customer.timeline",
        conversation_id or f"customer:{customer_id}",
        {"customer_id": customer_id, "conversation_id": conversation_id or ""},
        customer_id=customer_id,
    )
    result["audit"] = get_runtime().event_store.load_stream(conversation_id, limit=80) if conversation_id else []
    return result


@app.get("/demo/v1/reports/summary")
def demo_report_summary() -> dict[str, object]:
    result = _runtime_result("report.summary", "report:summary", {}, customer_id="customer_demo", confirmed=True)
    result["service_mode"] = _current_service_mode()
    result["service_mode_name"] = SERVICE_MODES[_current_service_mode()]["name"]
    event_store = get_runtime().event_store
    result["audit_events"] = len(event_store.load_stream("report:summary", limit=500))
    return result


@app.post("/demo/v1/handoff")
def demo_handoff(payload: dict[str, object]) -> dict[str, object]:
    conversation_id = str(payload.get("conversation_id", "demo-conversation"))
    customer_id = str(payload.get("customer_id", "customer_demo"))
    reason = str(payload.get("reason", "operator_requested_handoff"))
    summary = str(payload.get("summary", "客服人员已请求人工接管"))
    priority = str(payload.get("priority", "normal"))
    handoff = HandoffRequest(conversation_id=conversation_id, reason=reason, summary=summary, priority=priority)
    runtime = get_runtime()
    runtime.event_store.append(
        f"api_{uuid4().hex}:handoff",
        conversation_id,
        "HandoffRequested",
        {**handoff.model_dump(), "customer_id": customer_id, "source": "desktop"},
    )
    ticket = _create_handoff_ticket(conversation_id, customer_id, summary, priority)
    return {"status": "handoff_requested", "handoff": handoff.model_dump(), "ticket": ticket, "assignee": None}


@app.post("/demo/v1/price-protection/check")
def demo_price_protection_check(payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    runtime = get_runtime()
    return runtime.execute_tool(
        f"api_{uuid4().hex}",
        str(payload.get("conversation_id", customer_id)),
        "price_protection.check",
        {"order_id": str(payload.get("order_id", "")), "current_price": float(payload.get("current_price", 0))},
        customer_id=customer_id,
    ).result


@app.post("/demo/v1/price-protection/request")
def demo_price_protection_request(payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    runtime = get_runtime()
    return runtime.execute_tool(
        f"api_{uuid4().hex}",
        str(payload.get("conversation_id", customer_id)),
        "price_protection.request",
        {"order_id": str(payload.get("order_id", "")), "price_difference": float(payload.get("price_difference", 0))},
        customer_id=customer_id,
        confirmed=True,
    ).result


@app.post("/demo/v1/refunds")
def demo_refund_request(payload: dict[str, object]) -> dict[str, object]:
    customer_id = str(payload.get("customer_id", "customer_demo"))
    runtime = get_runtime()
    result = runtime.execute_tool(
        f"api_{uuid4().hex}",
        str(payload.get("conversation_id", customer_id)),
        "refund.request",
        dict(payload),
        customer_id=customer_id,
        confirmed=True,
    ).result
    if result.get("status") == "timeout":
        _append_risk_event(str(payload.get("conversation_id", customer_id)), {"level": "high", "reason": "refund_api_timeout", "ticket_id": result.get("ticket_id")})
    return result


@app.post("/demo/v1/risk")
def demo_mark_risk(payload: dict[str, object]) -> dict[str, object]:
    conversation_id = str(payload.get("conversation_id", "demo-conversation"))
    value = {"level": str(payload.get("level", "high")), "reason": str(payload.get("reason", "operator_marked")), "occurred_at": datetime.now(UTC).isoformat()}
    _append_risk_event(conversation_id, value)
    return {"status": "recorded", "conversation_id": conversation_id, **value}


@app.get("/demo/v1/conversations/{conversation_id}/audit")
def demo_conversation_audit(conversation_id: str) -> dict[str, object]:
    return {"conversation_id": conversation_id, "events": get_runtime().event_store.load_stream(conversation_id, limit=200)}


@app.post("/demo/v1/messages/outbound")
def demo_outbound_message(payload: dict[str, object]) -> dict[str, object]:
    conversation_id = str(payload.get("conversation_id", "demo-conversation"))
    text = str(payload.get("text", "")).strip()
    if not text:
        raise HTTPException(status_code=422, detail="text is required")
    runtime = get_runtime()
    runtime.event_store.append(
        f"outbound:{uuid4().hex}",
        conversation_id,
        "HumanOutboundMessageCreated",
        {"conversation_id": conversation_id, "customer_id": payload.get("customer_id", "customer_demo"), "text": text, "channel": payload.get("channel", "desktop")},
    )
    delivery = OutboundDelivery().send(conversation_id, text)
    return {"status": "accepted", "delivery": delivery, "trace_id": f"trace_{uuid4().hex}"}


@app.post("/demo/v1/evidence/ocr")
def demo_evidence_ocr(payload: dict[str, object]) -> dict[str, object]:
    file_name = str(payload.get("file_name", "evidence"))
    content_base64 = str(payload.get("content_base64", ""))
    result = recognize_evidence(file_name, content_base64)
    conversation_id = str(payload.get("conversation_id", "demo-conversation"))
    get_runtime().event_store.append(
        f"evidence:{uuid4().hex}",
        conversation_id,
        "EvidenceOcrCompleted",
        {"file_name": file_name, "status": result.get("status"), "text": result.get("text", "")},
    )
    return result
