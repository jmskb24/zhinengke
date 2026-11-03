# 终端客服 Agent 演示

## 1. 配置模型 Key

在 CMD 中设置当前窗口的 Key：

```cmd
set SILICONFLOW_API_KEY=替换成你自己的Key
```

## 2. 启动 Agent API

```cmd
cd /d D:\作业\大三\客服智能体
set PYTHONPATH=src
python -m uvicorn apps.agent_api.main:app --host 127.0.0.1 --port 8000
```

## 3. 启动终端聊天

打开第二个 CMD：

```cmd
cd /d D:\作业\大三\客服智能体
python scripts\chat_cli.py
```

输入 `/help` 查看终端命令；输入 `/trace` 查看最近一次 Agent 运行链路；输入 `/exit` 结束。

演示问题：

```text
我的订单物流到哪里了？
什么时候能送到？
如果收到后不满意，可以退款吗？
我要投诉，请转人工
```

## 4. 网页聊天（可选）

旧版 `智能体前端` 已从交付包移除。当前网页端请按统一项目的
`启动说明.md` 启动管理端和小程序 H5；Agent API 仍按本文前面的步骤运行。
