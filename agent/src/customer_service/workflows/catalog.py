from __future__ import annotations

"""Provider-agnostic business-flow definitions absorbed from the partner ECS demo."""

from dataclasses import dataclass


@dataclass(frozen=True)
class WorkflowDefinition:
    workflow_id: str
    name: str
    description: str
    required_fields: tuple[str, ...]
    safe_check_tool: str | None
    submit_tool: str | None
    handoff_on_submit: bool = False


PARTNER_WORKFLOWS: tuple[WorkflowDefinition, ...] = (
    WorkflowDefinition("apply_invoice", "开具发票", "已完成订单的电子发票申请；企业发票需要税号。", ("order_id", "invoice_type", "invoice_title"), "invoice.policy", "invoice.request"),
    WorkflowDefinition("price_protection", "价保申请", "签收后七天内校验订单实付价与当前售价，符合条件后提交申请。", ("order_id", "current_price"), "price_protection.check", "price_protection.request"),
    WorkflowDefinition("complaint_appeal", "投诉与申诉", "收集投诉内容并生成交接摘要，转由人工专项处理。", ("complaint_content",), None, "ticket.create", True),
)


def list_partner_workflows() -> list[dict[str, object]]:
    return [
        {"workflow_id": flow.workflow_id, "name": flow.name, "description": flow.description,
         "required_fields": list(flow.required_fields), "safe_check_tool": flow.safe_check_tool,
         "submit_tool": flow.submit_tool, "handoff_on_submit": flow.handoff_on_submit}
        for flow in PARTNER_WORKFLOWS
    ]
