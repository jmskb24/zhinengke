from __future__ import annotations

import re
from dataclasses import dataclass, field
from typing import Any

from customer_service.domain.events import InboundEvent
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.tools.executor import ToolExecutor
from customer_service.tools.registry import ToolRegistry


@dataclass
class FlowTurn:
    content: str
    workflow_id: str
    state: str
    tool_results: list[dict[str, Any]] = field(default_factory=list)


class CustomerWorkflowManager:
    """Event-sourced, multi-turn implementation of the absorbed ECS flows."""

    def __init__(self, event_store: SqliteEventStore, registry: ToolRegistry, executor: ToolExecutor) -> None:
        self.event_store = event_store
        self.registry = registry
        self.executor = executor

    def handle(self, event: InboundEvent, run_id: str) -> FlowTurn | None:
        session = self._active_session(event.conversation_id)
        if session:
            return self._advance(event, run_id, session)
        text = event.message.text.strip()
        if any(phrase in text for phrase in ("申请发票", "开发票", "开具发票", "补开发票", "我要发票")):
            data, tool_results = self._bind_latest_order(event)
            if not data.get("order_id"):
                return self._handoff_missing_order(event, run_id, "apply_invoice", data, tool_results)
            order = data["order"]
            return self._save(
                event,
                run_id,
                "apply_invoice",
                "collect_type",
                {"order_id": data["order_id"]},
                f"已自动匹配订单 {data['order_id']}（{order.get('product', '当前订单')}）。请选择发票类型：个人或企业。",
                tool_results,
            )
        if any(phrase in text for phrase in ("申请价保", "价保申请", "退差价", "买贵退差价")):
            data, tool_results = self._bind_latest_order(event)
            if not data.get("order_id"):
                return self._handoff_missing_order(event, run_id, "price_protection", data, tool_results)
            order = data["order"]
            return self._save(
                event,
                run_id,
                "price_protection",
                "collect_price",
                {"order_id": data["order_id"]},
                f"已自动匹配订单 {data['order_id']}（{order.get('product', '当前订单')}）。请提供当前商品售价，我将继续核验价保资格。",
                tool_results,
            )
        return None

    def _advance(self, event: InboundEvent, run_id: str, session: dict[str, Any]) -> FlowTurn:
        workflow_id, state, data = session["workflow_id"], session["state"], dict(session["data"])
        text = event.message.text.strip()
        if workflow_id == "apply_invoice":
            if state == "collect_order":
                order_id = self._order_id(text)
                if not order_id:
                    latest_data, tool_results = self._bind_latest_order(event)
                    order_id = latest_data.get("order_id")
                    if not order_id:
                        return self._handoff_missing_order(event, run_id, workflow_id, data, tool_results)
                    data["order_id"] = order_id
                    return self._save(event, run_id, workflow_id, "collect_type", data, f"已自动匹配订单 {order_id}。请选择发票类型：个人或企业。", tool_results)
                order = self._execute("order.lookup", {"order_id": order_id}, customer_id=event.customer_id)
                if not order["result"].get("found"):
                    return self._save(event, run_id, workflow_id, state, data, "未找到您名下的该订单，请核对订单号。", [order])
                data["order_id"] = order_id
                return self._save(event, run_id, workflow_id, "collect_type", data, "请选择发票类型：个人或企业。")
            if state == "collect_type":
                if "企业" in text:
                    data["invoice_type"] = "企业"
                    return self._save(event, run_id, workflow_id, "collect_tax_no", data, "请提供企业纳税人识别号。")
                if "个人" in text:
                    data["invoice_type"] = "个人"
                    return self._save(event, run_id, workflow_id, "collect_title", data, "请提供发票抬头。")
                return self._save(event, run_id, workflow_id, state, data, "请回复“个人”或“企业”。")
            if state == "collect_tax_no":
                data["tax_no"] = text
                return self._save(event, run_id, workflow_id, "collect_title", data, "请提供发票抬头。")
            if state == "collect_title":
                data["invoice_title"] = text
                return self._save(event, run_id, workflow_id, "confirm", data, "信息已收集。回复“确认开票”提交申请。")
            if state == "confirm":
                if "确认" not in text:
                    return self._save(event, run_id, workflow_id, state, data, "回复“确认开票”提交，或回复“取消”结束流程。")
                result = self._execute("invoice.request", data, confirmed=True, customer_id=event.customer_id)
                return self._save(event, run_id, workflow_id, "completed", data, "发票申请已提交。", [result])

        if workflow_id == "price_protection":
            if state == "collect_order":
                order_id = self._order_id(text)
                if not order_id:
                    latest_data, tool_results = self._bind_latest_order(event)
                    order_id = latest_data.get("order_id")
                    if not order_id:
                        return self._handoff_missing_order(event, run_id, workflow_id, data, tool_results)
                    data["order_id"] = order_id
                    return self._save(event, run_id, workflow_id, "collect_price", data, f"已自动匹配订单 {order_id}。请提供当前商品售价，我将继续核验价保资格。", tool_results)
                order = self._execute("order.lookup", {"order_id": order_id}, customer_id=event.customer_id)
                if not order["result"].get("found"):
                    return self._save(event, run_id, workflow_id, state, data, "未找到您名下的该订单，请核对订单号。", [order])
                data["order_id"] = order_id
                return self._save(event, run_id, workflow_id, "collect_price", data, "请提供商品当前售价，例如 99 元。")
            if state == "collect_price":
                price = self._price(text)
                if price is None:
                    return self._save(event, run_id, workflow_id, state, data, "请提供当前售价，例如 99 元。")
                data["current_price"] = price
                result = self._execute("price_protection.check", data, customer_id=event.customer_id)
                payload = result["result"]
                if not payload.get("eligible"):
                    return self._save(event, run_id, workflow_id, "completed", data, str(payload.get("reason", "暂不符合价保条件。")), [result])
                data["price_difference"] = payload["price_difference"]
                return self._save(event, run_id, workflow_id, "confirm", data, f"符合价保条件，预计差价 {data['price_difference']} 元。回复“确认价保”提交申请。", [result])
            if state == "confirm":
                if "确认" not in text:
                    return self._save(event, run_id, workflow_id, state, data, "回复“确认价保”提交，或回复“取消”结束流程。")
                arguments = {"order_id": data["order_id"], "price_difference": data["price_difference"]}
                result = self._execute("price_protection.request", arguments, confirmed=True, customer_id=event.customer_id)
                return self._save(event, run_id, workflow_id, "completed", data, "价保申请已提交。", [result])
        return None  # type: ignore[return-value]

    def _bind_latest_order(self, event: InboundEvent) -> tuple[dict[str, Any], list[dict[str, Any]]]:
        """Bind the authenticated customer's current order without asking for an order number."""
        result = self._execute("order.latest", {}, customer_id=event.customer_id)
        payload = result.get("result", {})
        order = payload.get("current_order") if isinstance(payload, dict) else None
        if not isinstance(order, dict):
            return {"order_id": "", "order": {}}, [result]
        order_id = str(order.get("order_id", "")).strip()
        return {"order_id": order_id, "order": order}, [result]

    def _handoff_missing_order(
        self,
        event: InboundEvent,
        run_id: str,
        workflow_id: str,
        data: dict[str, Any],
        tool_results: list[dict[str, Any]],
    ) -> FlowTurn:
        description = f"{workflow_id} 流程无法自动关联当前客户订单；请人工核验订单后继续处理。"
        ticket = self._execute(
            "ticket.create",
            {
                "conversation_id": event.conversation_id,
                "title": "订单自动关联失败，需人工核验",
                "description": description,
                "priority": "high",
                "handoff": True,
                "queue": "人工客服",
                "service_mode": "human_handoff",
            },
            customer_id=event.customer_id,
        )
        ticket_id = str(ticket.get("result", {}).get("ticket_id", "人工客服队列"))
        assignee = str(ticket.get("result", {}).get("assignee") or "待管理员分配")
        return self._save(
            event,
            run_id,
            workflow_id,
            "completed",
            data,
            f"系统暂时无法自动关联到您的订单，已建立工单 {ticket_id}，当前等待管理员分配客服处理。",
            [*tool_results, ticket],
        )

    def _active_session(self, conversation_id: str) -> dict[str, Any] | None:
        for item in reversed(self.event_store.load_stream(conversation_id, limit=100)):
            if item["event_type"] == "WorkflowStateUpdated":
                payload = item["payload"]
                return payload if payload.get("state") != "completed" else None
        return None

    def _save(self, event: InboundEvent, run_id: str, workflow_id: str, state: str, data: dict[str, Any], content: str, tool_results: list[dict[str, Any]] | None = None) -> FlowTurn:
        self.event_store.append(f"{run_id}:workflow", event.conversation_id, "WorkflowStateUpdated", {"workflow_id": workflow_id, "state": state, "data": data})
        return FlowTurn(content, workflow_id, state, tool_results or [])

    def _execute(self, tool_name: str, arguments: dict[str, Any], confirmed: bool = False, customer_id: str | None = None) -> dict[str, Any]:
        result = self.executor.execute(tool_name, arguments, ToolZoneSnapshot.from_registry(self.registry, confirmed=confirmed, customer_id=customer_id), confirmed=confirmed)
        return {"tool_call_id": result.tool_call_id, "tool_name": result.tool_name, "status": result.status, "result": result.result}

    @staticmethod
    def _order_id(text: str) -> str | None:
        match = re.search(r"ORD\d{11}", text.upper())
        return match.group(0) if match else None

    @staticmethod
    def _price(text: str) -> float | None:
        match = re.search(r"(?:售价|价格|当前)?\s*(\d+(?:\.\d+)?)\s*(?:元|块)?", text)
        return float(match.group(1)) if match else None
