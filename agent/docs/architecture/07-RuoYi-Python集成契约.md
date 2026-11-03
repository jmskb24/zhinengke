# RuoYi 与 Python Agent 集成契约

## 1. 职责边界

### RuoYi 主应用

- 登录、JWT、RBAC、租户隔离和客服人员管理。
- 会话、客户、工单、渠道账号和工作台配置的 CRUD。
- 外部渠道 Webhook、签名校验、ACK、出站发送和人工消息。
- MySQL 业务事实落库，向 Python 传递可信的 `tenant_id`、`customer_id`、`conversation_id`。
- 接收 Python 的回复、转人工和工具结果，并更新工作台状态。

### Python Agent 服务

- Triage、FAQ/RAG、商品/售后 Agent 和上下文组装。
- Qwen / Qwen Embedding / OCR / LLM 字段抽取。
- 工具 Schema、风险分级、人工确认、输入输出护栏。
- Agent Run、Trace、工具审计和 PostgreSQL/pgvector 数据。
- 不负责登录、租户 CRUD、渠道 Cookie、人工消息直发和订单主数据写入。

## 2. 内部 HTTP 接口

RuoYi 调用 Python：

```http
POST /internal/v1/agent-runs
Authorization: Bearer <service-token>
X-Trace-ID: trace_...
Content-Type: application/json
```

请求至少包含：

```json
{
  "event_id": "evt_...",
  "tenant_id": "tenant_...",
  "conversation_id": "conv_...",
  "customer_id": "cus_...",
  "channel": "web",
  "message_id": "msg_...",
  "message": {"type": "text", "text": "我的订单到哪里了？"},
  "occurred_at": "2026-08-12T10:00:00+08:00"
}
```

Python 返回 `succeeded`、`handoff_requested`、`guardrail_blocked` 或 `duplicate`，并通过结构化字段返回 `outbound_message`、`handoff`、`run_id` 和 `trace_id`。Python 不直接调用 RuoYi 的数据库连接。

## 3. RabbitMQ 事件

RuoYi 发布：`inbound.message.received`、`human.message.sent`、`conversation.locked`。

Python 发布：`agent.run.completed`、`agent.handoff.requested`、`tool.call.requested`、`agent.guardrail.triggered`。

所有消息必须带 `event_id`、`tenant_id`、`conversation_id`、`trace_id`、`occurred_at` 和 `idempotency_key`。消费者必须幂等；失败消息进入重试队列，超过次数进入死信队列。

## 4. Redis 会话锁

锁键：`cs:conversation:{conversation_id}:owner`。

- `owner=human:{user_id}`：人工接管期间，Python 只能生成建议，不自动发送。
- `owner=agent:{run_id}`：Agent 运行期间，RuoYi 暂缓自动回复竞争写入。
- 锁必须设置 TTL，并通过版本号或 compare-and-delete 释放，不能直接删除其他运行持有的锁。

## 5. 安全要求

- Python 内部接口只允许服务间网络访问，并校验 RuoYi 签发的服务令牌。
- `tenant_id`、`customer_id`、`conversation_id` 以 RuoYi 的可信字段为准，不能接受模型覆盖。
- RuoYi 负责最终出站发送；Python 返回的内容仍需经过 RuoYi 的租户、会话状态和人工锁检查。
