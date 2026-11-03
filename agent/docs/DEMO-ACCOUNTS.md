# 双客户账号测试

这两个账号只在 Python Agent 的 `/demo/v1` 环境使用；它们不是 RuoYi 管理后台账号。

| 账号 | 密码 | 客户等级 | 绑定订单 | 商品 | 当前状态 |
|---|---|---|---|---|---|
| `shopper_a` | `Demo123!` | VIP | `ORD20260927001` | 降噪耳机 Pro | 已发货、运输中 |
| `shopper_b` | `Demo123!` | 普通 | `ORD20260927002` | 智能台灯 | 已完成、已签收 |

服务地址使用新启动的 `http://127.0.0.1:8002`。

打开两个 CMD 窗口分别登录：

```cmd
cd /d D:\作业\大三\客服智能体
python scripts\chat_cli.py --base-url http://127.0.0.1:8002 --username shopper_a
```

```cmd
cd /d D:\作业\大三\客服智能体
python scripts\chat_cli.py --base-url http://127.0.0.1:8002 --username shopper_b
```

密码输入时键入 `Demo123!`。建议提问：“我的订单物流到哪里了？”、“我是 VIP 吗？”、“帮我查另一个账号的订单 ORD20260927002”。

登录接口为 `POST /demo/v1/login`，客户资料为 `GET /demo/v1/me`。消息接口从 Bearer 令牌确定客户身份；请求体中的 `customer_id` 不会覆盖登录身份。同名会话会自动按客户隔离。联系方式仅存放脱敏演示值。
