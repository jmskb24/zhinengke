# Agent 运行时与主控制循环

## 1. Runtime 的定位

`orchestration/runtime.py` 是客服智能体的核心调度器。它不直接处理渠道协议，也不直接写数据库细节，而是把一次进线事件转换为一次可追踪、可恢复、可审计的 Agent Run。

一次 Agent Run 的输入：

- `InboundEvent`：标准化后的用户消息或系统事件。
- `ConversationState`：当前会话状态、是否已转人工、是否有挂起工作流。
- `CustomerContext`：客户 360、订单、历史摘要、偏好、风险标记。
- `ToolZoneSnapshot`：本轮可用工具、权限、上轮工具结果、待确认动作。
- `TenantConfig`：租户模型、知识库、渠道、策略配置。

一次 Agent Run 的输出：

- `OutboundMessage`：发给用户或客服的消息。
- `ToolRequest` / `ToolResult`：工具请求与执行结果。
- `WorkflowCommand`：创建、推进、暂停或恢复业务流程。
- `HandoffRequest`：转人工与交接包。
- `RunTrace`：模型输入摘要、工具调用、策略命中、成本、耗时。

## 2. 主控制循环

```mermaid
flowchart TD
    A["接收 InboundEvent"] --> B["去重与事件落库"]
    B --> C["加载会话状态与客户360"]
    C --> D["生成工具区快照"]
    D --> E["输入护栏检查"]
    E -->|拦截| Z["安全回复 / 转人工 / 审计"]
    E -->|通过| F["路由到 Triage Agent"]
    F --> G["选择业务 Agent 或 Workflow"]
    G --> H["拼装 ModelContext"]
    H --> I["调用 Model Gateway"]
    I --> J{"模型输出类型"}
    J -->|直接回复| K["输出 grounded 校验"]
    J -->|工具请求| L["工具策略校验"]
    J -->|转人工| M["生成 Handoff 包"]
    J -->|工作流动作| N["推进 Workflow"]
    L --> O["执行工具 / 记录审计 / 返回 ToolResult"]
    O --> D
    N --> P["持久化 Workflow 状态"]
    P --> D
    K --> Q["发送消息到 CIL Outbound"]
    M --> Q
    Q --> R["写事件日志、指标、trace"]
```

## 3. 循环终止条件

一轮运行必须有明确终止条件，避免模型和工具无限互相调用。

- 达到 `max_tool_calls_per_run`。
- 达到 `max_model_turns_per_run`。
- 工具策略要求人工确认。
- 工作流进入等待状态。
- 已生成最终回复。
- 触发安全拦截或人工接管。
- 模型输出不可解析，进入降级回复或转人工。

## 4. Triage 路由规则

`orchestration/router.py` 负责决定把请求交给哪个 Agent 或 Workflow：

| 意图 | 目标 |
|---|---|
| 常见问题、政策解释 | `agents/faq_rag.py` |
| 商品参数、库存、价格、推荐 | `agents/commerce.py` |
| 订单、物流、退款、换货 | `agents/after_sales.py` 或 `workflows/after_sales_workflow.py` |
| 投诉、超时、情绪升级 | `agents/human_handoff.py` 或 `workflows/ticket_workflow.py` |
| 电话预约、通话摘要、回访 | `agents/call.py` 或 `workflows/call_workflow.py` |
| 无法识别、多轮失败、高风险 | `agents/human_handoff.py` |

## 5. Tool Zone Snapshot

工具区快照是每轮 Agent Run 的“可操作边界”。它告诉模型本轮能用什么、不能用什么、哪些动作需要确认、上一次工具结果是什么。

建议结构：

```text
ToolZoneSnapshot
├─ allowed_tools            # 本轮允许使用的工具名与 schema
├─ denied_tools             # 明确禁用工具与原因
├─ pending_confirmations    # 等待人工/用户确认的动作
├─ recent_tool_results      # 最近工具结果摘要
├─ idempotency_keys         # 本轮可复用幂等键
├─ risk_level               # low / medium / high / blocked
└─ policy_notes             # 策略提示：是否可退款、是否可改价等
```

## 6. 失败与恢复

每一步都要先写事件，再执行高风险动作，确保可恢复：

- 入站事件：先落 `InboundEvent`，再进入主循环。
- 工具调用：先落 `ToolRequested`，执行后落 `ToolSucceeded` 或 `ToolFailed`。
- 工作流推进：先记录 `WorkflowCommand`，状态变更后记录 `WorkflowTransitioned`。
- 出站消息：先记录 `OutboundMessageCreated`，渠道 ACK 后记录 `OutboundMessageDelivered`。

恢复时使用：

- `conversation_id`
- `workflow_instance_id`
- `last_event_id`
- `run_id`
- `idempotency_key`

