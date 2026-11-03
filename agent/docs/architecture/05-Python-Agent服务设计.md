# Python Agent 服务设计

RuoYi 作为主应用基座，负责 Spring Boot 业务后端、权限、租户、会话、工单、Vue 工作台和对外 API；模型推理、上下文组装、工具策略和 Agent 运行时由 Python 服务独立承载。两者通过内部 HTTP 接口交互，避免模型供应商 SDK 和提示词逻辑进入 RuoYi 后端。

## 当前闭环

```text
渠道或 RuoYi 后端
  -> POST /internal/v1/agent-runs
  -> Python Agent Runtime
  -> 事件日志 + 上下文组装 + 模型网关
  -> AI 回复或转人工请求
  -> RuoYi 负责消息投递、工作台更新和工单落库
```

## 服务模式与业务闭环

演示 API 提供三种可切换服务模式：

- `full_auto`：低风险售前、订单和标准售后自动回复；完成后创建满意度评价。
- `semi_auto_ticket`：复杂售后自动生成工单，带入订单、会话、凭证要求和 SLA，进入售后队列。
- `human_handoff`：停止 AI 出站，自动创建人工接管工单并分配空闲客服。

工单处理支持详情、分配、状态更新和解决后满意度评价；云呼叫支持开始、结束、转写与评价；客户时间线聚合订单、工单、电话、问卷和审计事件；报表接口聚合工单、CSAT、自动处理率和 Agent 健康分。

关键演示接口：

```text
GET/POST /demo/v1/service-mode
GET/POST /demo/v1/tickets
GET /demo/v1/tickets/{ticket_id}
POST /demo/v1/tickets/{ticket_id}/assign
POST /demo/v1/tickets/{ticket_id}/status
POST /demo/v1/calls/start
POST /demo/v1/calls/{call_id}/end
POST /demo/v1/surveys
POST /demo/v1/surveys/{survey_id}/answer
GET /demo/v1/customers/{customer_id}/timeline
GET /demo/v1/reports/summary
```

## 已实现边界

- 统一 `InboundEvent`，携带租户、会话、客户、渠道和追踪信息。
- SQLite append-only 事件日志，支持入站去重与后续恢复。
- 受限运行时：每轮只产生回复或转人工请求，不直接修改订单、退款或调用渠道协议。
- `ModelGateway` 作为模型提供商边界；当前使用确定性开发回复，后续可替换为 OpenAI、火山或通义实现。
- RuoYi 通过内部接口调用 Python；对外的工作台 API、登录和权限仍由 RuoYi 管理。
- 部署环境配置 `AGENT_SERVICE_TOKEN` 后，内部接口要求 `Authorization: Bearer <service-token>`；本地留空可直接联调。

## 启动

```powershell
$env:PYTHONPATH = "src"
uvicorn apps.agent_api.main:app --reload --port 8000
```

健康检查：`GET http://localhost:8000/health`
