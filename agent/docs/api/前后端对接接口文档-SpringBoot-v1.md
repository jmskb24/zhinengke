# 智服云客服工作台前后端接口文档

版本：`v1`  
后端：Spring Boot 3.x  
适用页面：Figma「智能客服」Version 21  
本期范围：人工客服工作台，不接入 AI、模型、RAG 和自动回复。

## 1. 联调信息

```text
开发环境：http://localhost:8080
接口前缀：/api/v1
Content-Type：application/json
字符集：UTF-8
```

除登录和健康检查外，接口需要携带：

```http
Authorization: Bearer {accessToken}
```

所有时间字段使用 `yyyy-MM-dd'T'HH:mm:ssXXX`，例如 `2026-08-11T10:10:00+08:00`。

统一成功响应：

```json
{
  "code": 0,
  "message": "success",
  "data": {},
  "requestId": "req_20260811101000001"
}
```

统一失败响应：

```json
{
  "code": 40001,
  "message": "会话不存在",
  "data": null,
  "requestId": "req_20260811101000001"
}
```

## 2. Figma 页面与接口对应关系

| 页面/区域 | 对接接口 |
| --- | --- |
| 左侧导航、管理员信息 | 登录、当前用户 |
| 会话中心列表 | 会话列表、会话状态统计 |
| 搜索会话 | 会话列表 `keyword` 参数 |
| 全部/处理中/待处理/已解决 | 会话列表 `status` 参数 |
| 聊天窗口 | 会话详情、消息列表、发送消息 |
| 标记解决 | 更新会话状态 |
| 客户信息侧栏 | 客户详情、客户标签 |
| 来源平台标签 | `sourcePlatform` 字段 |
| 工单管理 | 工单列表、工单详情、更新工单 |
| 数据分析 | 分析概览 |
| 团队管理 | 团队成员列表 |
| 系统设置 | 工作台设置 |

本期不提供以下接口：AI 意图识别、数字员工路由、模型回复、知识库、工具调用、自动转人工。相关字段仅保留兼容位，允许为空。

## 3. 登录与当前用户

### 3.1 登录

```http
POST /api/v1/auth/login
```

请求：

```json
{
  "username": "admin",
  "password": "123456"
}
```

响应：

```json
{
  "code": 0,
  "message": "success",
  "data": {
    "accessToken": "eyJ...",
    "refreshToken": "eyJ...",
    "expiresIn": 7200,
    "user": {
      "userId": "user_001",
      "name": "管理员",
      "avatarUrl": null,
      "role": "ADMIN"
    }
  },
  "requestId": "req_001"
}
```

### 3.2 当前用户

```http
GET /api/v1/auth/me
```

### 3.3 刷新令牌

```http
POST /api/v1/auth/refresh
```

请求：`{ "refreshToken": "eyJ..." }`

## 4. 会话中心

### 4.1 会话列表

```http
GET /api/v1/conversations?page=1&pageSize=20&status=ALL&keyword=&sourcePlatform=TAOBAO
```

参数：

| 参数 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `page` | int | 否 | 页码，从 1 开始，默认 1 |
| `pageSize` | int | 否 | 每页数量，默认 20，最大 100 |
| `status` | string | 否 | `ALL`、`PROCESSING`、`PENDING`、`RESOLVED` |
| `keyword` | string | 否 | 搜索客户名、消息内容、会话编号 |
| `sourcePlatform` | string | 否 | 来源平台枚举 |

响应：

```json
{
  "code": 0,
  "message": "success",
  "data": {
    "records": [
      {
        "conversationId": "conv_00001",
        "customer": {
          "customerId": "cus_001",
          "name": "陈思雨",
          "avatarUrl": null
        },
        "lastMessage": "我的订单已经2周了还没到，这真的很让人沮丧...",
        "lastMessageAt": "2026-08-11T10:10:00+08:00",
        "unreadCount": 3,
        "status": "PROCESSING",
        "sourcePlatform": "TAOBAO",
        "topic": "物流",
        "assignee": {
          "userId": "user_002",
          "name": "客服小慧"
        },
        "priority": "NORMAL"
      }
    ],
    "total": 6,
    "page": 1,
    "pageSize": 20,
    "pages": 1
  },
  "requestId": "req_002"
}
```

### 4.2 会话详情

```http
GET /api/v1/conversations/{conversationId}
```

响应中的 `messages` 按时间正序返回；首次进入页面直接使用该接口渲染聊天窗口和右侧客户信息。

```json
{
  "code": 0,
  "message": "success",
  "data": {
    "conversationId": "conv_00001",
    "status": "PROCESSING",
    "sourcePlatform": "TAOBAO",
    "topic": "物流",
    "ticketNo": "TK-00001",
    "customer": {
      "customerId": "cus_001",
      "name": "陈思雨",
      "avatarUrl": null,
      "level": "高级会员",
      "joinedAt": "2021-05-01",
      "contacts": {
        "email": "s.chen@email.com",
        "phone": "138-0013-8000",
        "timezone": "CST (UTC+8)"
      },
      "tags": ["VIP客户", "物流问题", "高优先级"]
    },
    "messages": [
      {
        "messageId": "msg_001",
        "senderType": "CUSTOMER",
        "senderName": "陈思雨",
        "contentType": "TEXT",
        "content": "你好，我的订单 #ORD-28491 已经2周了还没到货。",
        "createdAt": "2026-08-11T10:02:00+08:00"
      },
      {
        "messageId": "msg_002",
        "senderType": "HUMAN",
        "senderName": "客服小慧",
        "contentType": "TEXT",
        "content": "您好，我来帮您查询订单状态。",
        "createdAt": "2026-08-11T10:08:00+08:00"
      }
    ],
    "recentOrders": [
      {
        "orderNo": "ORD-28491",
        "title": "无线耳机",
        "quantity": 2,
        "amount": "1798.00",
        "currency": "CNY",
        "status": "DELAYED",
        "orderedAt": "2026-07-09T10:00:00+08:00"
      }
    ],
    "statistics": {
      "orderCount": 14,
      "totalAmount": "20480.00",
      "ticketCount": 3,
      "satisfactionScore": 4.9
    }
  },
  "requestId": "req_003"
}
```

### 4.3 消息分页

```http
GET /api/v1/conversations/{conversationId}/messages?before=msg_001&limit=50
```

### 4.4 发送人工消息

```http
POST /api/v1/conversations/{conversationId}/messages
Idempotency-Key: client-msg-202608111010
```

请求：

```json
{
  "contentType": "TEXT",
  "content": "您好，我来继续帮您处理。",
  "clientMessageId": "client-msg-001"
}
```

响应 `202`：

```json
{
  "code": 0,
  "message": "accepted",
  "data": {
    "messageId": "msg_003",
    "status": "SENDING",
    "createdAt": "2026-08-11T10:10:00+08:00"
  },
  "requestId": "req_004"
}
```

### 4.5 更新会话状态

```http
PATCH /api/v1/conversations/{conversationId}
```

请求：

```json
{
  "status": "RESOLVED",
  "priority": "NORMAL",
  "tags": ["物流问题"]
}
```

允许状态：`PROCESSING -> PENDING -> RESOLVED -> CLOSED`，以及 `PENDING -> PROCESSING`。非法转换返回 `42201`。

## 5. 客户信息

### 5.1 客户详情

```http
GET /api/v1/customers/{customerId}
```

返回客户联系方式、来源平台、标签、最近订单、历史工单和消费统计，字段与会话详情中的 `customer` 保持一致。

### 5.2 更新客户标签/备注

```http
PATCH /api/v1/customers/{customerId}
```

请求：

```json
{
  "tags": ["VIP客户", "高优先级"],
  "note": "客户周五有活动，物流问题优先处理"
}
```

## 6. 工单管理

### 6.1 工单列表

```http
GET /api/v1/tickets?page=1&pageSize=20&status=PROCESSING&keyword=&sourcePlatform=TAOBAO
```

响应字段：`ticketId`、`ticketNo`、`conversationId`、`customer`、`category`、`description`、`status`、`priority`、`assignee`、`sourcePlatform`、`createdAt`、`updatedAt`、`slaDeadline`。

### 6.2 工单详情

```http
GET /api/v1/tickets/{ticketId}
```

### 6.3 创建工单

```http
POST /api/v1/tickets
Idempotency-Key: create-ticket-001
```

请求：

```json
{
  "conversationId": "conv_00001",
  "category": "LOGISTICS",
  "description": "订单延误，需要人工跟进",
  "priority": "HIGH",
  "assigneeId": "user_002"
}
```

### 6.4 更新工单

```http
PATCH /api/v1/tickets/{ticketId}
```

请求：

```json
{
  "status": "RESOLVED",
  "priority": "NORMAL",
  "assigneeId": "user_002",
  "note": "已联系物流并完成补发"
}
```

工单状态：`OPEN`、`PROCESSING`、`RESOLVED`、`CLOSED`。

## 7. 数据分析

### 7.1 概览

```http
GET /api/v1/analytics/overview?range=7D&sourcePlatform=ALL
```

响应：

```json
{
  "code": 0,
  "message": "success",
  "data": {
    "range": "7D",
    "totalConversations": 1280,
    "processingConversations": 86,
    "pendingConversations": 32,
    "resolvedConversations": 1162,
    "averageFirstResponseSeconds": 42,
    "averageHandleSeconds": 386,
    "satisfactionScore": 4.8,
    "ticketCount": 74,
    "byPlatform": [
      {"platform": "TAOBAO", "conversationCount": 420},
      {"platform": "JD", "conversationCount": 260},
      {"platform": "WECHAT", "conversationCount": 310}
    ],
    "dailyTrend": [
      {"date": "2026-08-10", "conversationCount": 188, "resolvedCount": 171}
    ]
  },
  "requestId": "req_005"
}
```

## 8. 团队管理

### 8.1 成员列表

```http
GET /api/v1/team/members?page=1&pageSize=20&status=ONLINE&keyword=
```

成员字段：`userId`、`name`、`avatarUrl`、`role`、`status`、`activeConversationCount`、`todayResolvedCount`、`satisfactionScore`。

### 8.2 更新成员状态

```http
PATCH /api/v1/team/members/{userId}
```

请求：`{ "status": "BUSY" }`。状态：`ONLINE`、`BUSY`、`OFFLINE`。

## 9. 系统设置

### 9.1 获取工作台设置

```http
GET /api/v1/settings/workspace
```

### 9.2 更新工作台设置

```http
PATCH /api/v1/settings/workspace
```

请求示例：

```json
{
  "autoCloseResolvedHours": 24,
  "defaultPageSize": 20,
  "platforms": {
    "TAOBAO": {"enabled": true, "color": "#ff6900"},
    "JD": {"enabled": true, "color": "#cc0000"},
    "WECHAT": {"enabled": true, "color": "#07c160"},
    "DOUYIN": {"enabled": true, "color": "#1a1a1a"},
    "WEBSITE": {"enabled": true, "color": "#0ea5e9"},
    "APP": {"enabled": true, "color": "#8b5cf6"}
  }
}
```

## 10. 实时消息

聊天窗口建议使用 WebSocket 接收新消息和状态变化：

```text
ws://localhost:8080/api/v1/ws/conversations/{conversationId}?token={accessToken}
```

事件格式：

```json
{
  "event": "MESSAGE_CREATED",
  "eventId": "evt_001",
  "conversationId": "conv_00001",
  "occurredAt": "2026-08-11T10:10:00+08:00",
  "data": {
    "messageId": "msg_003",
    "senderType": "HUMAN",
    "content": "您好，我来继续帮您处理。"
  }
}
```

本期事件：`MESSAGE_CREATED`、`MESSAGE_STATUS_CHANGED`、`CONVERSATION_UPDATED`、`TICKET_CREATED`、`TICKET_UPDATED`、`ERROR`。客户端应按 `eventId` 去重，断线后重新请求会话详情。

## 11. 枚举约定

来源平台：`TAOBAO`、`JD`、`WECHAT`、`DOUYIN`、`WEBSITE`、`APP`。  
会话状态：`PROCESSING`、`PENDING`、`RESOLVED`、`CLOSED`。  
消息发送方：`CUSTOMER`、`HUMAN`、`SYSTEM`。  
消息类型：`TEXT`、`IMAGE`、`FILE`。  
优先级：`LOW`、`NORMAL`、`HIGH`、`URGENT`。

## 12. 前端联调注意事项

1. 列表统一使用 `records + total + page + pageSize + pages`，不要根据当前数组长度推断总数。
2. 发送消息必须生成唯一 `clientMessageId` 并作为 `Idempotency-Key`，避免网络重试产生重复消息。
3. 发送消息接口返回 `202`，消息最终状态通过 WebSocket 或重新查询确认。
4. 金额字段使用字符串，避免 JavaScript 浮点误差。
5. `avatarUrl`、`note`、`ticketNo`、`slaDeadline` 允许为 `null`，前端需要处理空状态。
6. AI 相关字段本期不参与渲染和请求；后续扩展时保持向后兼容，不修改已有字段含义。

## 13. Spring Boot 实现建议

```text
controller/        AuthController、ConversationController、CustomerController、TicketController
                   AnalyticsController、TeamController、SettingsController
service/           ConversationService、MessageService、TicketService、AnalyticsService
mapper/            MyBatis-Plus Mapper 或 Spring Data Repository
domain/entity/     Conversation、Message、Customer、Ticket、User、WorkspaceSetting
dto/request/       LoginRequest、SendMessageRequest、UpdateConversationRequest...
dto/response/      ApiResponse、PageResponse、ConversationDetailResponse...
websocket/         ConversationWebSocketHandler
exception/         GlobalExceptionHandler、BizException、ErrorCode
```

机器可读版本仍保留在同目录的 `openapi.yaml`，但该文件包含 AI 预留接口；本次前端联调以本文档列出的人工客服接口为准。
