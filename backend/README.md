# 三端共享后端

这是小程序、管理员前端和 WPF 工作台共用的客服 API。客服消息持久化到 `data/db.json`，文本消息由该服务转发给 Python Agent；生产环境可按 `schema.sql` 迁移到 MySQL，并保留相同路由合同。

## 启动

```bash
cd C:\Users\大鸟\Desktop\智能客服\backend
$env:AGENT_API_BASE_URL = "http://127.0.0.1:8003"
npm start
```

健康检查：`GET http://127.0.0.1:48081/health`

管理端 API 前缀为 `/api`，小程序兼容芋道接口前缀为 `/app-api`。默认管理账号：`admin / admin123`。

## 主要接口

- `GET /api/dashboard/analytics`
- `GET|POST /api/support/tickets`
- `GET|PATCH /api/support/tickets/:id`
- `POST /api/support/tickets/:id/messages`
- `GET|POST /api/team/members`
- `GET|PUT /api/settings`
- `GET|PATCH /api/integrations/:id`
- `POST|GET /app-api/promotion/kefu-message/send|list`
- `POST /app-api/promotion/kefu-session/transfer`
- `POST /app-api/promotion/kefu-session/evaluate`

`/api/support/tickets/:id` 返回关联小程序会话的完整消息；`POST /api/support/tickets/:id/messages` 写入客服回复，并供小程序 HTTP 轮询读取。Agent 地址可通过 `AGENT_API_BASE_URL` 配置，默认值为 `http://127.0.0.1:8003`。本地不设服务令牌时走共享演示客户；部署时在 Node 后端和 Python Agent 同时设置相同的 `AGENT_SERVICE_TOKEN`，共享后端便会把小程序真实客户 ID 传给 Agent。

## 数据边界

客服工单使用 `tickets`，商城订单使用 `orders`，客服消息使用 `messages`，两类业务不会混表。未来接入 MySQL 时对应 `mall_support_ticket`、`mall_order`、`mall_kefu_message` 等统一表。
