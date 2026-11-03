from __future__ import annotations

from uuid import uuid4

from customer_service.context.assembler import ContextAssembler
from customer_service.context.memory import SummaryMemory
from customer_service.agents.registry import AgentRegistry, build_default_agent_registry
from customer_service.domain.events import AgentRunResult, HandoffRequest, InboundEvent, OutboundMessage, ProductRecommendation
from customer_service.guardrails.input_safety import InputSafetyGuardrail
from customer_service.guardrails.output_safety import OutputSafetyGuardrail
from customer_service.models.gateway import ModelGateway
from customer_service.models.gateway import StarterModelGateway
from customer_service.orchestration.router import AgentIntent, RouteDecision, RuleBasedRouter
from customer_service.orchestration.tool_zone import ToolZoneSnapshot
from customer_service.orchestration.concurrency import ConversationLockManager
from customer_service.orchestration.tool_loop import run_tool_loop
from customer_service.orchestration.run_state import AgentRunState
from customer_service.persistence.event_store import SqliteEventStore
from customer_service.tools.registry import RiskLevel, ToolDefinition, ToolRegistry
from customer_service.tools.executor import ToolExecutionResult, ToolExecutor
from customer_service.orchestration.partner_adapter import PartnerAgentAdapter
from customer_service.workflows.dialogue import CustomerWorkflowManager
from customer_service.knowledge.products import ProductCatalog, is_product_query
from customer_service.knowledge.customer_reply_dataset import get_customer_reply_dataset


def build_default_tool_registry() -> ToolRegistry:
    registry = ToolRegistry()
    registry.register(ToolDefinition("knowledge.search", "\u67e5\u8be2\u5ba2\u670d\u77e5\u8bc6\u5e93\u548c\u653f\u7b56\u6587\u6863\u3002", RiskLevel.L0, False, {"type": "object", "properties": {"query": {"type": "string"}}, "required": ["query"]}))
    registry.register(ToolDefinition("order.lookup", "\u67e5\u8be2\u8ba2\u5355\u3001\u7269\u6d41\u548c\u552e\u540e\u72b6\u6001\u3002", RiskLevel.L1, False, {"required": ["order_id"]}))
    registry.register(ToolDefinition("order.latest", "\u67e5\u8be2\u5f53\u524d\u5df2\u8ba4\u8bc1\u5ba2\u6237\u7684\u6700\u8fd1\u8ba2\u5355\u548c\u7269\u6d41\u3002\u5ba2\u6237\u672a\u63d0\u4f9b\u8ba2\u5355\u53f7\u65f6\u4f7f\u7528\u3002", RiskLevel.L1, False, {"type": "object", "properties": {}}))
    registry.register(ToolDefinition("customer.profile", "查询当前已认证客户的等级、偏好、服务状态和脱敏联系方式。", RiskLevel.L1, False, {"type": "object", "properties": {}}))
    registry.register(ToolDefinition("customer.timeline", "查询客户的订单、工单、电话和满意度历史。", RiskLevel.L1, False, {"type": "object", "properties": {}}))
    registry.register(ToolDefinition("ticket.create", "\u521b\u5efa\u6216\u5347\u7ea7\u5ba2\u670d\u5de5\u5355\u3002", RiskLevel.L2, False, {"type": "object", "properties": {"conversation_id": {"type": "string"}, "description": {"type": "string"}}, "required": ["conversation_id", "description"]}))
    registry.register(ToolDefinition("ticket.list", "\u67e5\u8be2\u5f53\u524d\u5e97\u94fa\u7684\u5de5\u5355\u961f\u5217\u3002", RiskLevel.L1, False, {"type": "object", "properties": {}}))
    registry.register(ToolDefinition("ticket.assign", "\u5c06\u5de5\u5355\u5206\u914d\u7ed9\u7a7a\u95f2\u4eba\u5de5\u5ba2\u670d\u6216\u6307\u5b9a\u961f\u5217\u3002", RiskLevel.L2, True, {"type": "object", "properties": {"ticket_id": {"type": "string"}, "assignee": {"type": "string"}, "queue": {"type": "string"}}, "required": ["ticket_id"]}))
    registry.register(ToolDefinition("ticket.update", "\u66f4\u65b0\u5de5\u5355\u72b6\u6001\u3001\u5907\u6ce8\u548c\u5b8c\u6210\u65f6\u95f4\u3002", RiskLevel.L2, True, {"type": "object", "properties": {"ticket_id": {"type": "string"}, "status": {"type": "string"}, "note": {"type": "string"}}, "required": ["ticket_id", "status"]}))
    registry.register(ToolDefinition("invoice.policy", "\u67e5\u8be2\u7535\u5b50\u53d1\u7968\u5f00\u5177\u89c4\u5219\u548c\u6240\u9700\u4fe1\u606f\u3002", RiskLevel.L0, False, {"type": "object", "properties": {}}))
    registry.register(ToolDefinition("invoice.request", "\u63d0\u4ea4\u7535\u5b50\u53d1\u7968\u7533\u8bf7\u3002", RiskLevel.L2, True, {"type": "object", "properties": {"order_id": {"type": "string"}, "invoice_type": {"type": "string"}, "invoice_title": {"type": "string"}, "tax_no": {"type": "string"}}, "required": ["order_id", "invoice_type", "invoice_title"]}))
    registry.register(ToolDefinition("price_protection.check", "\u6838\u9a8c\u8ba2\u5355\u662f\u5426\u7b26\u5408\u4e03\u5929\u4ef7\u4fdd\u53ca\u5dee\u4ef7\u91d1\u989d\u3002", RiskLevel.L1, False, {"type": "object", "properties": {"order_id": {"type": "string"}, "current_price": {"type": "number"}}, "required": ["order_id", "current_price"]}))
    registry.register(ToolDefinition("price_protection.request", "\u63d0\u4ea4\u7b26\u5408\u6761\u4ef6\u7684\u4ef7\u4fdd\u7533\u8bf7\u3002", RiskLevel.L2, True, {"type": "object", "properties": {"order_id": {"type": "string"}, "price_difference": {"type": "number"}}, "required": ["order_id", "price_difference"]}))
    registry.register(ToolDefinition("refund.request", "\u53d1\u8d77\u9000\u6b3e\u3001\u9000\u8d27\u6216\u8d54\u4ed8\u7533\u8bf7\u3002", RiskLevel.L3, True))
    registry.register(ToolDefinition("call.start", "\u542f\u52a8\u4e00\u6b21\u4e0e\u5f53\u524d\u5ba2\u6237\u7684\u5916\u547c\u3002", RiskLevel.L2, True, {"type": "object", "properties": {"conversation_id": {"type": "string"}, "phone": {"type": "string"}}, "required": ["conversation_id"]}))
    registry.register(ToolDefinition("call.end", "\u7ed3\u675f\u901a\u8bdd\u5e76\u4fdd\u5b58\u5f55\u97f3\u8f6c\u5199\u3002", RiskLevel.L1, False, {"type": "object", "properties": {"call_id": {"type": "string"}, "transcript": {"type": "string"}}, "required": ["call_id"]}))
    registry.register(ToolDefinition("survey.create", "\u5728\u4f1a\u8bdd\u3001\u901a\u8bdd\u6216\u5de5\u5355\u5b8c\u6210\u540e\u53d1\u9001\u6ee1\u610f\u5ea6\u8bc4\u4ef7\u3002", RiskLevel.L0, False, {"type": "object", "properties": {"conversation_id": {"type": "string"}}}))
    registry.register(ToolDefinition("survey.answer", "\u8bb0\u5f55\u5ba2\u6237\u6ee1\u610f\u5ea6\u8bc4\u5206\u4e0e\u8bc4\u8bed\u3002", RiskLevel.L0, False, {"type": "object", "properties": {"survey_id": {"type": "string"}, "rating": {"type": "integer"}, "comment": {"type": "string"}}, "required": ["survey_id", "rating"]}))
    registry.register(ToolDefinition("report.summary", "\u805a\u5408\u5de5\u5355\u3001\u901a\u8bdd\u3001\u6ee1\u610f\u5ea6\u548c Agent \u5065\u5eb7\u6307\u6807\u3002", RiskLevel.L0, False, {"type": "object", "properties": {}}))
    return registry


class AgentRuntime:
    def __init__(
        self,
        event_store: SqliteEventStore,
        context_assembler: ContextAssembler,
        model_gateway: ModelGateway,
        input_guardrail: InputSafetyGuardrail | None = None,
        router: RuleBasedRouter | None = None,
        tool_registry: ToolRegistry | None = None,
        tool_executor: ToolExecutor | None = None,
        output_guardrail: OutputSafetyGuardrail | None = None,
        agent_registry: AgentRegistry | None = None,
        memory: SummaryMemory | None = None,
        lock_manager: ConversationLockManager | None = None,
        partner_adapter: PartnerAgentAdapter | None = None,
        workflow_manager: CustomerWorkflowManager | None = None,
        product_catalog: ProductCatalog | None = None,
    ) -> None:
        self.event_store = event_store
        self.context_assembler = context_assembler
        self.model_gateway = model_gateway
        self.input_guardrail = input_guardrail or InputSafetyGuardrail()
        self.router = router or RuleBasedRouter()
        self.tool_registry = tool_registry or build_default_tool_registry()
        self.tool_executor = tool_executor or ToolExecutor(self.tool_registry)
        self.output_guardrail = output_guardrail or OutputSafetyGuardrail()
        self.agent_registry = agent_registry or build_default_agent_registry()
        self.memory = memory or SummaryMemory(event_store)
        self.lock_manager = lock_manager or ConversationLockManager()
        self.partner_adapter = partner_adapter
        self.workflow_manager = workflow_manager or CustomerWorkflowManager(event_store, self.tool_registry, self.tool_executor)
        self.product_catalog = product_catalog or ProductCatalog()

    def execute_tool(
        self,
        run_id: str,
        conversation_id: str,
        tool_name: str,
        arguments: dict[str, object],
        *,
        confirmed: bool = False,
        customer_id: str | None = None,
    ) -> ToolExecutionResult:
        """Execute a tool under the same boundary used by the run and append an audit event."""
        zone = ToolZoneSnapshot.from_registry(self.tool_registry, confirmed=confirmed, customer_id=customer_id)
        result = self.tool_executor.execute(tool_name, arguments, zone, confirmed=confirmed)
        self.event_store.append(
            f"{run_id}:tool:{result.tool_call_id}",
            conversation_id,
            "ToolExecutionCompleted",
            {
                "tool_call_id": result.tool_call_id,
                "tool_name": result.tool_name,
                "status": result.status,
                "result": result.result,
                "audit_ref": result.audit_ref,
            },
        )
        return result

    def handle_event(self, event: InboundEvent) -> AgentRunResult:
        with self.lock_manager.acquire(event.conversation_id):
            return self._handle_event_locked(event)

    def _handle_event_locked(self, event: InboundEvent) -> AgentRunResult:
        trace_id = event.trace_id or f"trace_{uuid4().hex}"
        run_id = f"run_{uuid4().hex}"
        run_state = AgentRunState(run_id)
        if self.event_store.contains(event.event_id):
            return AgentRunResult(run_id=run_id, trace_id=trace_id, status="duplicate")

        emitted = ["InboundMessageReceived", "AgentRunStarted"]
        self.event_store.append(event.event_id, event.conversation_id, "InboundMessageReceived", event.model_dump(mode="json"))
        self.event_store.append(f"{run_id}:started", event.conversation_id, "AgentRunStarted", {"run_id": run_id, "trace_id": trace_id})

        text = event.message.text.strip()
        xianyu_listing_consult = event.channel == "xianyu" and text.startswith("[闲鱼商品咨询]")
        # The wrapper contains listing metadata and must never be routed by
        # words such as "售后" in the instruction itself. Keep the full
        # message for the model, but route this channel explicitly as a
        # commerce/listing question.
        xianyu_question = text.split("。买家问题：", 1)[1].strip() if xianyu_listing_consult and "。买家问题：" in text else text
        safety = self.input_guardrail.check(text)
        if not safety.allowed:
            return self._blocked_result(event, run_id, trace_id, safety.reason, emitted)

        flow_turn = self.workflow_manager.handle(event, run_id)
        if flow_turn:
            for tool_result in flow_turn.tool_results:
                self.event_store.append(f"{run_id}:tool:{tool_result['tool_call_id']}", event.conversation_id, "ToolExecutionCompleted", tool_result)
            outbound = OutboundMessage(conversation_id=event.conversation_id, content=self.output_guardrail.check(flow_turn.content).content)
            self.event_store.append(f"{run_id}:outbound", event.conversation_id, "OutboundMessageCreated", {**outbound.model_dump(), "trace_id": trace_id})
            emitted.extend(["WorkflowStateUpdated", *(["ToolExecutionCompleted"] if flow_turn.tool_results else []), "OutboundMessageCreated", "AgentRunCompleted"])
            return AgentRunResult(run_id=run_id, trace_id=trace_id, status="succeeded", outbound_message=outbound, events=emitted, metadata={"workflow": {"id": flow_turn.workflow_id, "state": flow_turn.state}, "tool_results": flow_turn.tool_results})

        route = RouteDecision(AgentIntent.COMMERCE, "commerce", "xianyu_listing") if xianyu_listing_consult else self.router.route(text)
        if route.intent == AgentIntent.GENERAL:
            prior_messages = self.context_assembler.assemble(event.conversation_id).recent_messages[:-1]
            if prior_messages:
                prior_route = self.router.route("\n".join(prior_messages))
                if prior_route.intent in {AgentIntent.COMMERCE, AgentIntent.AFTER_SALES, AgentIntent.FAQ}:
                    route = type(prior_route)(prior_route.intent, prior_route.target_agent, "conversation_context", prior_route.priority)
        self.event_store.append(f"{run_id}:route", event.conversation_id, "AgentRouted", {
            "trace_id": trace_id, "intent": route.intent, "target_agent": route.target_agent, "reason": route.reason, "priority": route.priority,
        })
        emitted.append("AgentRouted")
        route_metadata = {"intent": route.intent.value, "target_agent": route.target_agent, "reason": route.reason, "priority": route.priority}
        products: list[ProductRecommendation] = []
        if not xianyu_listing_consult and route.intent in {AgentIntent.COMMERCE, AgentIntent.GENERAL, AgentIntent.FAQ} and is_product_query(text):
            products = self.product_catalog.recommend(text)
        product_citations = [self.product_catalog.citation(product) for product in products]
        product_reply = self._format_product_reply(products) if products else ""
        if products:
            route_metadata["product_recommendation_count"] = len(products)

        # Use the packaged customer Q&A verbatim for confident FAQ matches.
        # Personalized order status and write/action requests still go through
        # their existing tools or workflow rather than a static canned answer.
        faq_match = None
        if (
            not products
            and route.intent != AgentIntent.HUMAN_HANDOFF
            and not self._requires_live_business_data(text, route.intent)
        ):
            faq_match = get_customer_reply_dataset().match(text)
        if faq_match:
            output_decision = self.output_guardrail.check(faq_match.answer)
            if not output_decision.allowed:
                self.event_store.append(
                    f"{run_id}:output_guardrail",
                    event.conversation_id,
                    "GuardrailTriggered",
                    {"reason": output_decision.reason},
                )
            citation = f"knowledge:customer_reply_dataset:{faq_match.question_id}"
            outbound = OutboundMessage(
                conversation_id=event.conversation_id,
                content=output_decision.content,
                citations=[citation],
            )
            match_metadata = {
                "document_id": "customer_reply_dataset",
                "question_id": faq_match.question_id,
                "question": faq_match.question,
                "score": faq_match.score,
                "exact": faq_match.exact,
            }
            self.event_store.append(
                f"{run_id}:knowledge_match",
                event.conversation_id,
                "KnowledgeAnswerMatched",
                {"trace_id": trace_id, **match_metadata},
            )
            self.event_store.append(
                f"{run_id}:outbound",
                event.conversation_id,
                "OutboundMessageCreated",
                {**outbound.model_dump(), "trace_id": trace_id},
            )
            emitted.extend(["KnowledgeAnswerMatched", "OutboundMessageCreated", "AgentRunCompleted"])
            return AgentRunResult(
                run_id=run_id,
                trace_id=trace_id,
                status="succeeded",
                outbound_message=outbound,
                events=emitted,
                metadata={
                    "route": route_metadata,
                    "agent": self.agent_registry.get(route.target_agent).__dict__,
                    "knowledge_match": match_metadata,
                    "model_provider": "CustomerReplyDataset",
                },
            )

        # Optional partner graph. It runs only after the same input guardrail and
        # remains inside this runtime's trace/output boundary.
        if (
            self.partner_adapter
            and not xianyu_listing_consult
            and route.intent != AgentIntent.HUMAN_HANDOFF
            and self.partner_adapter.should_handle(route.intent.value)
        ):
            try:
                partner = self.partner_adapter.handle_sync(
                    text,
                    event.conversation_id,
                    event.customer_id,
                    {"trace_id": trace_id, "tenant_id": event.tenant_id},
                )
                partner_content = product_reply or partner.content
                output_decision = self.output_guardrail.check(partner_content)
                outbound = OutboundMessage(
                    conversation_id=event.conversation_id,
                    content=output_decision.content,
                    citations=product_citations,
                    products=products,
                )
                self.event_store.append(f"{run_id}:partner", event.conversation_id, "PartnerAgentResponded", {
                    "trace_id": trace_id, "mode": self.partner_adapter.mode,
                    "metadata": partner.metadata,
                })
                self.event_store.append(f"{run_id}:outbound", event.conversation_id, "OutboundMessageCreated", {**outbound.model_dump(), "trace_id": trace_id})
                emitted.extend(["PartnerAgentResponded", "OutboundMessageCreated", "AgentRunCompleted"])
                return AgentRunResult(run_id=run_id, trace_id=trace_id, status="succeeded", outbound_message=outbound, events=emitted, metadata={"route": route_metadata, "agent": "partner_atguigu", "partner": partner.metadata})
            except Exception as exc:
                route_metadata["partner_fallback"] = f"{type(exc).__name__}: {exc}"

        if route.intent == AgentIntent.HUMAN_HANDOFF:
            handoff = HandoffRequest(
                conversation_id=event.conversation_id,
                reason=route.reason,
                summary=f"\u5ba2\u6237\u8bf7\u6c42\u4eba\u5de5\u5904\u7406\uff1a{text}",
                priority=route.priority,
            )
            self.event_store.append(f"{run_id}:handoff", event.conversation_id, "HandoffRequested", handoff.model_dump())
            emitted.extend(["HandoffRequested", "AgentRunCompleted"])
            return AgentRunResult(run_id=run_id, trace_id=trace_id, status="handoff_requested", handoff=handoff, events=emitted, metadata={"route": route_metadata})

        context = self.context_assembler.assemble(event.conversation_id)
        memory = self.memory.load(event.conversation_id)
        tool_zone = ToolZoneSnapshot.from_registry(self.tool_registry, customer_id=event.customer_id)
        run_state.record("context_built", message_count=len(context.recent_messages), context_chars=sum(map(len, context.recent_messages)))
        self.event_store.append(f"{run_id}:context", event.conversation_id, "ContextAssembled", {
            "trace_id": trace_id, "recent_message_count": len(context.recent_messages), "memory_summary": memory.summary, "tool_zone": tool_zone.model_summary(),
        })
        emitted.append("ContextAssembled")
        tool_results: list[dict[str, object]] = []
        if hasattr(self.model_gateway, "answer_with_tools"):
            if not xianyu_listing_consult and self._needs_knowledge(text, route.intent):
                knowledge = self.tool_executor.execute("knowledge.search", {"query": text}, tool_zone)
                tool_results.append({"tool_call_id": knowledge.tool_call_id, "tool_name": knowledge.tool_name, "status": knowledge.status, "result": knowledge.result})
            if not xianyu_listing_consult and self._needs_current_order(text, route.intent):
                try:
                    prefetched = self.tool_executor.execute("order.latest", {}, tool_zone)
                    tool_results.append({"tool_call_id": prefetched.tool_call_id, "tool_name": prefetched.tool_name, "status": prefetched.status, "result": prefetched.result})
                except Exception:
                    pass
            model_content, tool_results = run_tool_loop(
                self.model_gateway,
                self.tool_executor,
                text,
                context,
                tool_zone,
                initial_results=tool_results,
                on_phase=run_state.record,
            )
            for tool_result in tool_results:
                self.event_store.append(
                    f"{run_id}:tool:{tool_result['tool_call_id']}",
                    event.conversation_id,
                    "ToolExecutionCompleted",
                    tool_result,
                )
            if tool_results:
                emitted.append("ToolLoopCompleted")
        else:
            run_state.record("model_requested")
            model_content = self.model_gateway.answer(text, context)
            if isinstance(self.model_gateway, StarterModelGateway) and not xianyu_listing_consult and self._needs_current_order(text, route.intent):
                order_result = self.tool_executor.execute("order.latest", {}, tool_zone)
                tool_results.append({"tool_call_id": order_result.tool_call_id, "tool_name": order_result.tool_name, "status": order_result.status, "result": order_result.result})
                self.event_store.append(f"{run_id}:tool:{order_result.tool_call_id}", event.conversation_id, "ToolExecutionCompleted", tool_results[-1])
                order = order_result.result.get("current_order")
                if isinstance(order, dict):
                    model_content = f"您的订单 {order['order_id']}（{order['product']}）状态为{order['status']}，物流：{order['logistics']}。"
        if products:
            # Product facts and card fields come from the catalog. This keeps
            # recommendation details deterministic even when a model provider is configured.
            model_content = product_reply

        automatic_handoff_reason = self._automatic_handoff_reason(
            text,
            model_content,
            tool_results,
            run_state,
            route.intent,
        )
        if automatic_handoff_reason:
            handoff = HandoffRequest(
                conversation_id=event.conversation_id,
                reason=automatic_handoff_reason,
                summary=f"AI 无法可靠处理，自动转人工：{text}",
                priority="high" if route.intent == AgentIntent.AFTER_SALES else "normal",
            )
            run_snapshot = run_state.finish("stopped", automatic_handoff_reason)
            self.event_store.append(
                f"{run_id}:state",
                event.conversation_id,
                "AgentRunStateSaved",
                run_snapshot,
            )
            self.event_store.append(
                f"{run_id}:handoff",
                event.conversation_id,
                "HandoffRequested",
                {**handoff.model_dump(), "automatic": True, "reason_code": automatic_handoff_reason},
            )
            emitted.extend(["AgentRunStateSaved", "HandoffRequested", "AgentRunCompleted"])
            return AgentRunResult(
                run_id=run_id,
                trace_id=trace_id,
                status="handoff_requested",
                handoff=handoff,
                events=emitted,
                metadata={
                    "route": route_metadata,
                    "agent": self.agent_registry.get(route.target_agent).__dict__,
                    "automatic_handoff": True,
                    "handoff_reason": automatic_handoff_reason,
                    "tool_results": tool_results,
                    "model_provider": type(self.model_gateway).__name__,
                    "model_name": getattr(self.model_gateway, "model", None),
                    "run_state": run_snapshot,
                },
            )

        output_decision = self.output_guardrail.check(model_content)
        if not output_decision.allowed:
            self.event_store.append(f"{run_id}:output_guardrail", event.conversation_id, "GuardrailTriggered", {"reason": output_decision.reason})
        citations = [str(hit["citation"]) for item in tool_results for hit in (item.get("result", {}).get("hits", []) if isinstance(item.get("result"), dict) else []) if isinstance(hit, dict) and hit.get("citation")]
        citations.extend(product_citations)
        citations = list(dict.fromkeys(citations))
        outbound = OutboundMessage(
            conversation_id=event.conversation_id,
            content=output_decision.content,
            citations=citations,
            products=products,
        )
        step_limited = any(phase["phase"] == "step_limit_reached" for phase in run_state.phases)
        run_snapshot = run_state.finish("stopped" if step_limited else "completed", "step_limit_reached" if step_limited else "final_answer_returned")
        self.event_store.append(f"{run_id}:state", event.conversation_id, "AgentRunStateSaved", run_snapshot)
        self.event_store.append(f"{run_id}:outbound", event.conversation_id, "OutboundMessageCreated", {**outbound.model_dump(), "trace_id": trace_id})
        emitted.extend(["ModelResponded", "AgentRunStateSaved", "OutboundMessageCreated", "AgentRunCompleted"])
        return AgentRunResult(
            run_id=run_id, trace_id=trace_id, status="succeeded", outbound_message=outbound, events=emitted,
            metadata={"route": route_metadata, "agent": self.agent_registry.get(route.target_agent).__dict__, "context_message_count": len(context.recent_messages), "memory_summary": memory.summary, "tool_zone": tool_zone.model_summary(), "tool_results": tool_results, "run_state": run_snapshot, "model_provider": type(self.model_gateway).__name__, "model_name": getattr(self.model_gateway, "model", None)},
        )

    @staticmethod
    def _format_product_reply(products: list[ProductRecommendation]) -> str:
        lines = ["\u6839\u636e\u5546\u54c1\u77e5\u8bc6\u5e93\uff0c\u4e3a\u60a8\u63a8\u8350\u4ee5\u4e0b\u5546\u54c1\uff1a"]
        for product in products:
            details = product.description or product.introduction or "\u8be6\u60c5\u8bf7\u4ee5\u5546\u54c1\u8be6\u60c5\u9875\u4e3a\u51c6"
            lines.append(f"\u2022 {product.spu_name}\uff1a{details}")
            price_note = product.price_note or "\u4ef7\u683c\u4e0e\u5e93\u5b58\u4ee5\u5546\u54c1\u8be6\u60c5\u63a5\u53e3\u8fd4\u56de\u4e3a\u51c6"
            if product.price is not None:
                lines.append(f"  \u53c2\u8003\u4ef7\u683c\uff1a{product.price:.2f}\u5143\uff1b{price_note}")
            else:
                lines.append(f"  {price_note}")
            if product.original_price is not None:
                lines.append(f"  \u5212\u7ebf\u4ef7\uff1a{product.original_price:.2f}\u5143")
            if product.specs:
                spec_text = "\uff1b".join(f"{name}\uff1a{'、'.join(values)}" for name, values in product.specs.items())
                lines.append(f"  \u89c4\u683c\uff1a{spec_text}")
            if product.sales:
                lines.append(f"  \u9500\u91cf\uff1a{product.sales}")
        lines.append("\u5546\u54c1\u8be6\u60c5\u5361\u7247\u5df2\u968f\u6d88\u606f\u53d1\u9001\uff0c\u53ef\u70b9\u51fb\u67e5\u770b\u3002")
        return "\n".join(lines)

    @staticmethod
    def _needs_knowledge(text: str, intent: AgentIntent) -> bool:
        if intent in {AgentIntent.FAQ, AgentIntent.AFTER_SALES}:
            return True
        return intent == AgentIntent.COMMERCE and any(
            word in text for word in ("参数", "规格", "续航", "材质", "功能", "保修", "说明")
        )

    @staticmethod
    def _needs_current_order(text: str, intent: AgentIntent) -> bool:
        if intent not in {AgentIntent.COMMERCE, AgentIntent.AFTER_SALES}:
            return False
        return any(keyword in text for keyword in ("物流", "订单", "快递", "送到", "配送", "发货", "退款", "退货", "售后", "材料", "多久", "什么时候"))

    @staticmethod
    def _requires_live_business_data(text: str, intent: AgentIntent) -> bool:
        if intent not in {AgentIntent.COMMERCE, AgentIntent.AFTER_SALES}:
            return False
        live_status_phrases = (
            "我的订单",
            "我这个订单",
            "这个订单",
            "这笔订单",
            "我的物流",
            "我的快递",
            "订单状态",
            "订单进度",
            "订单物流",
            "物流到哪",
            "快递到哪",
            "包裹到哪",
            "我的包裹",
            "物流进度",
            "快递进度",
            "查物流",
            "查快递",
            "物流单号",
            "运单号",
            "退款进度",
            "退货进度",
            "我的退款",
            "我的退货",
            "还没收到",
            "没收到货",
            "没有收到货",
            "什么时候能送到",
            "什么时候送到",
            "预计送达",
            "预计到达",
            "还没退款",
            "退款到账了吗",
        )
        action_phrases = (
            "我要退款",
            "申请退款",
            "帮我退款",
            "给我退款",
            "帮忙退款",
            "我要退货",
            "申请退货",
            "帮我退货",
            "给我退货",
            "帮忙退货",
            "我要换货",
            "申请换货",
            "帮我换货",
            "给我换货",
            "我想退款",
            "我想退货",
            "我想换货",
            "申请售后",
            "帮我申请售后",
            "帮我处理退款",
            "帮我处理退货",
            "退一下款",
            "退我钱",
            "我要维修",
            "我要取消订单",
            "帮我取消订单",
            "取消订单",
            "申请取消订单",
            "申请价保",
            "我要价保",
        )
        return any(phrase in text for phrase in (*live_status_phrases, *action_phrases))

    @classmethod
    def _automatic_handoff_reason(
        cls,
        text: str,
        model_content: str,
        tool_results: list[dict[str, object]],
        run_state: AgentRunState,
        intent: AgentIntent,
    ) -> str | None:
        if intent == AgentIntent.HUMAN_HANDOFF or cls._is_casual_message(text):
            return None
        if any(phase.get("phase") == "step_limit_reached" for phase in run_state.phases):
            return "tool_step_limit_reached"
        if any(result.get("status") in {"failed", "rejected"} for result in tool_results):
            return "business_tool_failed"
        for result in tool_results:
            payload = result.get("result")
            if not isinstance(payload, dict):
                continue
            if result.get("tool_name") in {"order.latest", "order.lookup"} and payload.get("found") is False:
                return "customer_order_not_found"
            if result.get("tool_name") == "knowledge.search" and intent in {AgentIntent.FAQ, AgentIntent.AFTER_SALES}:
                if not payload.get("hits"):
                    return "knowledge_answer_not_found"
        normalized = (model_content or "").strip()
        if not normalized:
            return "empty_model_response"

        starter_fallback = (
            "已收到您的咨询。我会结合订单、知识库和会话上下文继续处理。"
        )
        if normalized == starter_fallback:
            return "starter_model_no_answer"

        unable_phrases = (
            "无法回答",
            "无法处理",
            "无法确认",
            "无法提供",
            "不清楚",
            "不确定",
            "没有相关信息",
            "暂时无法",
            "需要人工",
            "建议联系人工",
            "请联系客服",
            "转人工",
            "人工客服处理",
        )
        if any(phrase in normalized for phrase in unable_phrases):
            return "model_cannot_answer"
        if intent in {AgentIntent.FAQ, AgentIntent.AFTER_SALES} and not tool_results:
            return "knowledge_or_workflow_unavailable"
        return None

    @staticmethod
    def _is_casual_message(text: str) -> bool:
        normalized = text.strip().casefold().strip(" \t\r\n!?！？。．,，~～")
        return normalized in {
            "你好",
            "您好",
            "嗨",
            "哈喽",
            "在吗",
            "谢谢",
            "感谢",
            "好的",
            "好",
            "收到",
        }

    def _blocked_result(self, event: InboundEvent, run_id: str, trace_id: str, reason: str | None, emitted: list[str]) -> AgentRunResult:
        outbound = OutboundMessage(
            conversation_id=event.conversation_id,
            content="\u4e3a\u4e86\u4fdd\u62a4\u60a8\u7684\u8d26\u53f7\u548c\u8ba2\u5355\u4fe1\u606f\uff0c\u6211\u65e0\u6cd5\u5904\u7406\u8fd9\u7c7b\u8bf7\u6c42\u3002\u8bf7\u76f4\u63a5\u8bf4\u660e\u60a8\u9700\u8981\u7684\u5ba2\u670d\u5e2e\u52a9\u3002",
        )
        self.event_store.append(f"{run_id}:guardrail", event.conversation_id, "GuardrailTriggered", {"trace_id": trace_id, "reason": reason})
        self.event_store.append(f"{run_id}:outbound", event.conversation_id, "OutboundMessageCreated", {**outbound.model_dump(), "trace_id": trace_id})
        emitted.extend(["GuardrailTriggered", "OutboundMessageCreated", "AgentRunCompleted"])
        return AgentRunResult(run_id=run_id, trace_id=trace_id, status="guardrail_blocked", outbound_message=outbound, events=emitted, metadata={"guardrail_reason": reason})
