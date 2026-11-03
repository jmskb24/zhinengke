from __future__ import annotations

from typing import Any, Callable
from customer_service.integrations.business import ErpHttpClient


def build_business_handlers(client: ErpHttpClient) -> dict[str, Callable[[dict[str, Any]], dict[str, Any]]]:
    """Map Agent tools to RuoYi/ERP HTTP APIs; no demo data is used in this mode."""
    return {
        "knowledge.search": lambda args: client.request("GET", "/api/agent/knowledge/search", args),
        "order.lookup": lambda args: client.request("GET", f"/api/agent/orders/{args['order_id']}"),
        "order.latest": lambda args: client.request("GET", "/api/agent/orders/current"),
        "customer.profile": lambda args: client.request("GET", f"/api/agent/customers/{args.get('customer_id', '')}"),
        "customer.timeline": lambda args: client.request("GET", f"/api/agent/customers/{args.get('customer_id', '')}/timeline", args),
        "ticket.create": lambda args: client.request("POST", "/api/agent/tickets", args),
        "ticket.list": lambda args: client.request("GET", "/api/agent/tickets", args),
        "ticket.assign": lambda args: client.request("POST", f"/api/agent/tickets/{args['ticket_id']}/assign", args),
        "ticket.update": lambda args: client.request("POST", f"/api/agent/tickets/{args['ticket_id']}/status", args),
        "invoice.policy": lambda args: client.request("GET", "/api/agent/invoices/policy", args),
        "invoice.request": lambda args: client.request("POST", "/api/agent/invoices", args),
        "price_protection.check": lambda args: client.request("POST", "/api/agent/after-sales/price-protection/check", args),
        "price_protection.request": lambda args: client.request("POST", "/api/agent/after-sales/price-protection", args),
        "refund.request": lambda args: client.request("POST", "/api/agent/after-sales/refunds", args),
        "call.start": lambda args: client.request("POST", "/api/agent/calls/start", args),
        "call.end": lambda args: client.request("POST", f"/api/agent/calls/{args['call_id']}/end", args),
        "survey.create": lambda args: client.request("POST", "/api/agent/surveys", args),
        "survey.answer": lambda args: client.request("POST", f"/api/agent/surveys/{args['survey_id']}/answer", args),
        "report.summary": lambda args: client.request("GET", "/api/agent/reports/summary", args),
    }
