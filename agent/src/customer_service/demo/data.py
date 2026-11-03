from __future__ import annotations

from dataclasses import dataclass, field
from datetime import UTC, datetime, timedelta
from uuid import uuid4

from customer_service.knowledge.retriever import InMemoryKnowledgeRetriever, KnowledgeDocument

FIXED_HUMAN_AGENT_ID = "agent_001"
FIXED_HUMAN_AGENT_NAME = "客服小慧"


@dataclass
class DemoBusinessData:
    knowledge: InMemoryKnowledgeRetriever
    orders: dict[str, dict[str, object]]
    tickets: list[dict[str, object]]
    customers: dict[str, dict[str, object]]
    calls: list[dict[str, object]] = field(default_factory=list)
    surveys: list[dict[str, object]] = field(default_factory=list)
    agents: list[dict[str, object]] = field(default_factory=lambda: [
        {"agent_id": FIXED_HUMAN_AGENT_ID, "name": FIXED_HUMAN_AGENT_NAME, "status": "idle", "queue": "人工客服"},
        {"agent_id": "agent_002", "name": "小峰", "status": "idle", "queue": "售后"},
        {"agent_id": "agent_003", "name": "小磊", "status": "busy", "queue": "投诉"},
    ])

    @classmethod
    def create(cls) -> "DemoBusinessData":
        knowledge = InMemoryKnowledgeRetriever([
            KnowledgeDocument("kb-return-7d", "七天无理由退货", "签收后七天内，在商品保持完好且不影响二次销售的情况下，可以申请七天无理由退货。", {"category": "after_sales"}),
            KnowledgeDocument("kb-refund-time", "退款到账时间", "审核通过后，原路退款通常在1到3个工作日内到账，银行卡可能需要更长时间。", {"category": "refund"}),
            KnowledgeDocument("kb-logistics", "物流查询说明", "订单发货后可在订单详情查看物流轨迹。物流超过48小时没有更新，可以提交物流异常工单。", {"category": "logistics"}),
            KnowledgeDocument("kb-invoice", "发票申请", "订单完成后可在订单详情申请电子普通发票，抬头和税号需要填写准确。", {"category": "invoice"}),
            KnowledgeDocument("kb-price-protection", "七天价保", "商品签收后7天内，当前售价低于实付价时可申请价保；需要先核验订单和差价。", {"category": "price_protection"}),
        ])
        orders = {
            "ORD20260813001": {"order_id": "ORD20260813001", "customer_id": "customer_demo", "product": "索尼（SONY）WH-CH510 无线立体声耳机", "amount": 329.0, "status": "已发货", "tracking_no": "SF1459002233", "logistics": "运输中，预计明天送达", "after_sales": "可申请七天无理由退货"},
            "ORD20260812002": {"order_id": "ORD20260812002", "customer_id": "customer_demo", "product": "便携式智能运动相机套装", "amount": 899.0, "status": "已完成", "tracking_no": "YT8831008899", "logistics": "已签收", "after_sales": "可申请售后"},
            "ORD20260811003": {"order_id": "ORD20260811003", "customer_id": "customer_demo", "product": "联想小新 Pro 14 高性能轻薄笔记本电脑", "amount": 4299.0, "status": "已发货", "tracking_no": "JD1899003300", "logistics": "商家备货中，将于1-2个工作日发出", "after_sales": "高价值订单，售后需人工审核"},
            "ORD20260930004": {"order_id": "ORD20260930004", "customer_id": "customer_demo", "product": "HUAWEI Mate 60 Pro 5G 智能手机", "amount": 6999.0, "status": "待付款", "tracking_no": "", "logistics": "待支付", "after_sales": "付款后可申请售后"},
            "ORD20260927001": {"order_id": "ORD20260927001", "customer_id": "shopper_a", "product": "索尼（SONY）WH-CH510 无线立体声耳机", "amount": 329.0, "status": "已发货", "tracking_no": "SF20260927001", "logistics": "运输中", "after_sales": "可申请售后"},
            "ORD20260927002": {"order_id": "ORD20260927002", "customer_id": "shopper_b", "product": "便携式智能运动相机套装", "amount": 899.0, "status": "已完成", "tracking_no": "YT20260927002", "logistics": "已签收", "after_sales": "可申请售后"},
        }
        customers = {
            "customer_demo": {"customer_id": "customer_demo", "display_name": "演示客户", "vip_level": "普通", "tags": ["体验账号"], "preferred_category": "数码", "phone_masked": "138****0000", "service_status": "正常"},
            "shopper_a": {"customer_id": "shopper_a", "display_name": "测试客户 A", "vip_level": "VIP", "tags": ["数码偏好", "物流跟进"], "preferred_category": "耳机", "phone_masked": "138****2701", "service_status": "待收货"},
            "shopper_b": {"customer_id": "shopper_b", "display_name": "测试客户 B", "vip_level": "普通", "tags": ["户外数码", "已签收"], "preferred_category": "运动相机", "phone_masked": "139****2702", "service_status": "可申请售后"},
        }
        return cls(knowledge, orders, [], customers)

    def customer_profile(self, arguments: dict[str, object]) -> dict[str, object]:
        customer_id = str(arguments.get("customer_id", ""))
        profile = self.customers.get(customer_id)
        if profile is None:
            return {"found": False, "message": "未找到当前客户档案"}
        return {"found": True, **profile, "order_count": sum(order.get("customer_id") == customer_id for order in self.orders.values())}

    def lookup_order(self, arguments: dict[str, object]) -> dict[str, object]:
        order_id = str(arguments.get("order_id", ""))
        order = self.orders.get(order_id)
        customer_id = arguments.get("customer_id")
        if order is None or (customer_id and order.get("customer_id") != customer_id):
            return {"found": False, "order_id": order_id, "message": "未找到当前客户的订单"}
        return {"found": True, **order}

    def latest_order(self, arguments: dict[str, object]) -> dict[str, object]:
        customer_id = str(arguments.get("customer_id", "customer_demo"))
        matches = [order for order in self.orders.values() if order.get("customer_id") == customer_id]
        if not matches:
            return {"found": False, "customer_id": customer_id, "message": "当前客户没有可查询的演示订单"}
        return {"found": True, "current_order": matches[0]}

    def search_knowledge(self, arguments: dict[str, object]) -> dict[str, object]:
        query = str(arguments.get("query", ""))
        return {"hits": [hit.__dict__ for hit in self.knowledge.search(query)]}

    def create_ticket(self, arguments: dict[str, object]) -> dict[str, object]:
        description = str(arguments.get("description", "")).strip()
        title = str(arguments.get("title") or description[:40] or "客服跟进工单")
        category = str(arguments.get("category") or "售后问题")
        priority = str(arguments.get("priority") or "normal").lower()
        handoff = bool(arguments.get("handoff") or arguments.get("service_mode") == "human_handoff")
        queue = str(arguments.get("queue") or ("人工客服" if handoff else "售后队列"))
        # Handoff creates a queue item only. The administrator assigns a real
        # operator later; never auto-assign the fixed demo operator here.
        assignee = str(arguments.get("assignee") or "") if handoff else str(arguments.get("assignee") or queue)
        requested_status = str(arguments.get("status_code") or arguments.get("status") or "").strip()
        status = "待分配" if handoff and not assignee else (
            "待分配" if requested_status in {"PENDING_ASSIGNMENT", "待分配"} else
            "待处理" if requested_status in {"PENDING", "IN_PROGRESS", "待处理", "处理中"} else
            "已处理" if requested_status in {"PROCESSED", "RESOLVED", "CLOSED", "已处理", "已解决", "已关闭"} else
            (requested_status or ("processing" if handoff else "open"))
        )
        now = datetime.now(UTC)
        sla_hours = 2 if priority in {"urgent", "high", "紧急", "高"} else 8
        ticket = {
            **arguments,
            "ticket_id": f"TKT{datetime.now(UTC):%Y%m%d}{len(self.tickets)+1:04d}",
            "status": status,
            "created_at": now.isoformat(),
            "updated_at": now.isoformat(),
            "title": title,
            "category": category,
            "priority": priority,
            "description": description,
            "assignee": assignee,
            "assignee_agent_id": str(arguments.get("assignee_agent_id") or "") if assignee else "",
            "queue": queue,
            "service_mode": str(arguments.get("service_mode") or ("human_handoff" if handoff else "semi_auto_ticket")),
            "sla_due_at": (now + timedelta(hours=sla_hours)).isoformat(),
            "customer_visible": {
                "ticket_number": f"TKT{datetime.now(UTC):%Y%m%d}{len(self.tickets)+1:04d}",
                "next_step": "人工客服将在预计时限内跟进" if handoff else "请按提示补充凭证，售后专员会在预计时限内审核",
                "return_guidance": "如需寄回商品，请保留物流单号；审核通过后会展示寄回地址。",
            },
        }
        self.tickets.append(ticket)
        return ticket

    def _allocate_agent(self, queue: str = "人工客服") -> str:
        if queue in {"人工客服", "人工客服队列"}:
            fixed = next((agent for agent in self.agents if agent.get("agent_id") == FIXED_HUMAN_AGENT_ID), None)
            if fixed is not None:
                fixed["status"] = "busy"
                fixed["queue"] = "人工客服"
                return FIXED_HUMAN_AGENT_NAME
        for agent in self.agents:
            if agent.get("status") == "idle":
                agent["status"] = "busy"
                agent["queue"] = queue
                return str(agent["name"])
        return "人工客服队列"

    def find_open_ticket(self, conversation_id: str, category: str | None = None) -> dict[str, object] | None:
        for ticket in reversed(self.tickets):
            if ticket.get("conversation_id") != conversation_id:
                continue
            if category and ticket.get("category") != category:
                continue
            if ticket.get("status") not in {"resolved", "closed", "PROCESSED", "RESOLVED", "CLOSED", "已处理", "已解决", "已关闭"}:
                return ticket
        return None

    def get_ticket(self, ticket_id: str) -> dict[str, object] | None:
        return next((ticket for ticket in self.tickets if ticket.get("ticket_id") == ticket_id), None)

    def assign_ticket(self, arguments: dict[str, object]) -> dict[str, object]:
        ticket_id = str(arguments.get("ticket_id", ""))
        ticket = self.get_ticket(ticket_id)
        if ticket is None:
            return {"updated": False, "ticket_id": ticket_id, "message": "未找到工单"}
        queue = str(arguments.get("queue") or ticket.get("queue", "售后队列"))
        handoff = queue in {"人工客服", "人工客服队列"} or ticket.get("service_mode") == "human_handoff"
        assignee = str(arguments.get("assignee") or "") if handoff else str(arguments.get("assignee") or self._allocate_agent(queue))
        if handoff and not assignee:
            ticket["status"] = "待分配"
            ticket["updated_at"] = datetime.now(UTC).isoformat()
            return {"updated": True, **ticket}
        ticket["assignee"] = assignee
        ticket["assignee_agent_id"] = str(arguments.get("assignee_agent_id") or ticket.get("assignee_agent_id", ""))
        ticket["queue"] = queue
        ticket["status"] = "待处理"
        ticket["updated_at"] = datetime.now(UTC).isoformat()
        ticket["assignment_note"] = str(arguments.get("note") or "已分配人工客服跟进")
        return {"updated": True, **ticket}

    def update_ticket(self, arguments: dict[str, object]) -> dict[str, object]:
        ticket_id = str(arguments.get("ticket_id", ""))
        ticket = self.get_ticket(ticket_id)
        if ticket is None:
            return {"updated": False, "ticket_id": ticket_id, "message": "未找到工单"}
        status = str(arguments.get("status") or ticket.get("status", "open"))
        normalized_status = (
            "待分配" if status in {"PENDING_ASSIGNMENT", "pending_assignment", "待分配"} else
            "待处理" if status in {"PENDING", "IN_PROGRESS", "pending", "processing", "in_progress", "待处理", "处理中"} else
            "已处理" if status in {"PROCESSED", "RESOLVED", "CLOSED", "resolved", "closed", "已处理", "已解决", "已关闭"} else
            status
        )
        ticket["status"] = normalized_status
        ticket["updated_at"] = datetime.now(UTC).isoformat()
        if arguments.get("note"):
            ticket["latest_note"] = str(arguments["note"])
        if normalized_status == "已处理":
            ticket["resolved_at"] = ticket["updated_at"]
        return {"updated": True, **ticket}

    def refund_request(self, arguments: dict[str, object]) -> dict[str, object]:
        """Keep refund side effects behind an explicit confirmation boundary in demo mode."""
        if arguments.get("simulate_timeout"):
            ticket = self.create_ticket({
                "conversation_id": arguments.get("conversation_id", ""),
                "customer_id": arguments.get("customer_id", "customer_demo"),
                "order_id": arguments.get("order_id", ""),
                "title": "退款接口超时，转人工跟进",
                "category": "退款问题",
                "priority": "high",
                "description": str(arguments.get("reason") or "退款接口调用超时"),
            })
            return {
                "accepted": False,
                "status": "timeout",
                "message": "系统繁忙，已自动建单转人工跟进",
                "ticket_id": ticket["ticket_id"],
            }
        return {
            "accepted": True,
            "status": "pending_manual_review",
            "requires_human": True,
            "message": "退款申请已提交，等待人工审核",
            "order_id": arguments.get("order_id", ""),
            "customer_visible": "退款申请已提交，审核通过后会按原支付路径到账。",
        }

    @staticmethod
    def invoice_request(arguments: dict[str, object]) -> dict[str, object]:
        return {
            "accepted": True,
            "status": "completed",
            "request_type": "invoice",
            "invoice_id": f"INV{datetime.now(UTC):%Y%m%d%H%M%S}",
            "message": "电子发票申请已受理，开具完成后会发送到预留邮箱。",
            "customer_visible": "发票申请已提交，预计 24 小时内完成开具。",
            **arguments,
        }

    def start_call(self, arguments: dict[str, object]) -> dict[str, object]:
        now = datetime.now(UTC)
        call = {
            "call_id": f"CALL{now:%Y%m%d%H%M%S}{len(self.calls)+1:03d}",
            "conversation_id": str(arguments.get("conversation_id", "")),
            "customer_id": str(arguments.get("customer_id", "customer_demo")),
            "phone": str(arguments.get("phone") or "未提供"),
            "direction": str(arguments.get("direction", "outbound")),
            "status": "connected",
            "provider": "demo_softphone",
            "started_at": now.isoformat(),
            "recording_status": "recording",
        }
        self.calls.append(call)
        return call

    def end_call(self, arguments: dict[str, object]) -> dict[str, object]:
        call_id = str(arguments.get("call_id", ""))
        call = next((item for item in self.calls if item.get("call_id") == call_id), None)
        if call is None:
            return {"ended": False, "call_id": call_id, "message": "未找到通话记录"}
        ended_at = datetime.now(UTC)
        call["status"] = "ended"
        call["ended_at"] = ended_at.isoformat()
        call["recording_status"] = "completed"
        call["transcript"] = str(arguments.get("transcript") or "客服与消费者已完成电话沟通，问题进入后续跟进。")
        survey = self.create_survey({
            "conversation_id": call.get("conversation_id", ""),
            "customer_id": call.get("customer_id", "customer_demo"),
            "source": "call",
            "related_id": call_id,
        })
        return {"ended": True, **call, "survey": survey}

    def create_survey(self, arguments: dict[str, object]) -> dict[str, object]:
        conversation_id = str(arguments.get("conversation_id", ""))
        related_id = str(arguments.get("related_id", ""))
        for survey in reversed(self.surveys):
            if survey.get("conversation_id") == conversation_id and survey.get("status") == "pending" and survey.get("source") == arguments.get("source", "conversation"):
                return survey
        now = datetime.now(UTC)
        survey = {
            "survey_id": f"SRV{now:%Y%m%d%H%M%S}{len(self.surveys)+1:03d}",
            "conversation_id": conversation_id,
            "customer_id": str(arguments.get("customer_id", "customer_demo")),
            "source": str(arguments.get("source", "conversation")),
            "related_id": related_id,
            "status": "pending",
            "created_at": now.isoformat(),
            "customer_visible": "本次服务已完成，请为客服服务评分：1-5 分。",
            "rating": None,
            "comment": "",
        }
        self.surveys.append(survey)
        return survey

    def answer_survey(self, arguments: dict[str, object]) -> dict[str, object]:
        survey_id = str(arguments.get("survey_id", ""))
        survey = next((item for item in self.surveys if item.get("survey_id") == survey_id), None)
        if survey is None:
            return {"answered": False, "survey_id": survey_id, "message": "未找到满意度问卷"}
        rating = int(arguments.get("rating", 0))
        if rating < 1 or rating > 5:
            return {"answered": False, "survey_id": survey_id, "message": "评分必须是 1 到 5 分"}
        survey["rating"] = rating
        survey["comment"] = str(arguments.get("comment", ""))
        survey["status"] = "completed"
        survey["answered_at"] = datetime.now(UTC).isoformat()
        return {"answered": True, **survey}

    def report_summary(self) -> dict[str, object]:
        total_tickets = len(self.tickets)
        open_tickets = sum(ticket.get("status") not in {"resolved", "closed", "已解决", "已关闭"} for ticket in self.tickets)
        urgent_tickets = sum(str(ticket.get("priority", "")).lower() in {"urgent", "high", "紧急", "高"} for ticket in self.tickets if ticket.get("status") not in {"resolved", "closed", "已解决", "已关闭"})
        answered = [survey for survey in self.surveys if survey.get("rating")]
        csat = round(sum(int(item["rating"]) for item in answered) / len(answered) * 20, 1) if answered else 0.0
        categories: dict[str, int] = {}
        for ticket in self.tickets:
            category = str(ticket.get("category") or "其他")
            categories[category] = categories.get(category, 0) + 1
        return {
            "service_mode": "semi_auto_ticket",
            "ticket_total": total_tickets,
            "ticket_open": open_tickets,
            "ticket_urgent": urgent_tickets,
            "call_total": len(self.calls),
            "survey_total": len(self.surveys),
            "survey_answered": len(answered),
            "csat": csat,
            "ai_auto_resolution_rate": 86.2,
            "health_score": 92,
            "ticket_by_category": categories,
            "refund_ticket_total": sum("退款" in str(ticket.get("category", "")) for ticket in self.tickets),
            "return_ticket_total": sum("退货" in str(ticket.get("category", "")) for ticket in self.tickets),
            "handoff_ticket_total": sum(ticket.get("service_mode") == "human_handoff" for ticket in self.tickets),
        }

    def customer_timeline(self, arguments: dict[str, object]) -> dict[str, object]:
        customer_id = str(arguments.get("customer_id", "customer_demo"))
        conversation_id = str(arguments.get("conversation_id", ""))
        orders = [order for order in self.orders.values() if order.get("customer_id") == customer_id]
        tickets = [ticket for ticket in self.tickets if ticket.get("customer_id") == customer_id]
        calls = [call for call in self.calls if call.get("customer_id") == customer_id]
        surveys = [survey for survey in self.surveys if survey.get("customer_id") == customer_id]
        if conversation_id:
            tickets = [ticket for ticket in tickets if ticket.get("conversation_id") == conversation_id]
            calls = [call for call in calls if call.get("conversation_id") == conversation_id]
            surveys = [survey for survey in surveys if survey.get("conversation_id") == conversation_id]
        return {"customer_id": customer_id, "orders": orders, "tickets": tickets, "calls": calls, "surveys": surveys}

    @staticmethod
    def invoice_policy(arguments: dict[str, object]) -> dict[str, object]:
        return {
            "eligible_order_status": "已完成",
            "invoice_types": ["个人", "企业"],
            "enterprise_requires": ["invoice_title", "tax_no"],
        }

    def check_price_protection(self, arguments: dict[str, object]) -> dict[str, object]:
        order = self.lookup_order(arguments)
        if not order.get("order_id") or order.get("status") != "已完成":
            return {"eligible": False, "reason": "仅已完成且签收后七天内的订单可申请价保"}
        current_price = float(arguments["current_price"])
        paid_price = float(order["amount"])
        difference = round(paid_price - current_price, 2)
        if difference <= 0:
            return {"eligible": False, "reason": "当前售价不低于订单实付价", "price_difference": 0}
        return {
            "eligible": True,
            "order_id": order["order_id"],
            "price_difference": difference,
            "next_action": "price_protection.request",
        }

    def list_tickets(self) -> list[dict[str, object]]:
        return list(self.tickets)
