# 云小服交付包

## 启动

1. 安装 Python 3.11+、Node.js 18+ 和 pnpm。
2. 在项目根目录执行 `pip install -e .`。
3. 在 `apps/admin_frontend` 执行 `pnpm install`。
4. 双击 `启动云小服.cmd`。
5. 打开 `http://127.0.0.1:5174/agent-chat-demo`。

压缩包内 `.env` 已包含本次演示模型配置；更换密钥时修改 `MODEL_API_KEY` 或 `SILICONFLOW_API_KEY`。生产环境请使用环境变量覆盖，不要把演示密钥部署到公开服务器。

## 包含内容

- `apps/agent_api`、`src/customer_service`：Python Agent、工具、工作流、知识检索和 CIL。
- `apps/admin_frontend`：管理端源码与“云小服”页面。
- `knowledge_base`：退款、发货、售后、商品参数知识库。
- `docs`、`scripts`、`tests`、`deploy/docker`：设计、导入、启动、部署和测试资料。

本包不含 `node_modules`、构建产物、运行时数据库和外部参考项目。首次运行会在本机生成运行时文件。
