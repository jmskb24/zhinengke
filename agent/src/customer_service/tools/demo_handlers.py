from __future__ import annotations

from typing import Any, Callable
from customer_service.demo.data import DemoBusinessData


def build_demo_handlers(data: DemoBusinessData) -> dict[str, Callable[[dict[str, Any]], dict[str, Any]]]:
    return {
        "knowledge.search": data.search_knowledge,
        "order.lookup": data.lookup_order,
        "order.latest": data.latest_order,
        "customer.profile": data.customer_profile,
        "customer.timeline": data.customer_timeline,
        "ticket.create": data.create_ticket,
        "ticket.list": lambda arguments: {"items": data.list_tickets()},
        "ticket.assign": data.assign_ticket,
        "ticket.update": data.update_ticket,
        "invoice.policy": data.invoice_policy,
        "invoice.request": data.invoice_request,
        "price_protection.check": data.check_price_protection,
        "price_protection.request": lambda arguments: {"accepted": True, "request_type": "price_protection", **arguments},
        "refund.request": data.refund_request,
        "call.start": data.start_call,
        "call.end": data.end_call,
        "survey.create": data.create_survey,
        "survey.answer": data.answer_survey,
        "report.summary": lambda arguments: data.report_summary(),
    }
