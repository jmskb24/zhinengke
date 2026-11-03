# Embedding 与向量知识库

## 路径

聊天消息进入 Agent Runtime 后，明确的 FAQ、售后政策和商品参数问题先执行 `knowledge.search`，避免模型跳过检索；模型仍可继续请求工具。知识服务将查询送往 Qwen3-Embedding-8B，按 1024 维向量检索有效文档块，返回正文、分数和 `knowledge:<document>:v<version>:<chunk>` 引用。模型只能以检索结果为事实依据生成回答；没有命中时应说明需要核实。

| 模式 | 场景 | 存储 | 检索 |
| --- | --- | --- | --- |
| `local` | 离线测试 | 进程内 | 关键词；不调用 Embedding API |
| `sqlite-vector` | 单机演示 | `RAG_SQLITE_PATH` | Qwen Embedding + 余弦相似度全量扫描 |
| `pgvector` | 部署 | PostgreSQL | Qwen Embedding + pgvector 余弦检索 |

向量模式必须有 API Key；启动时不会静默退回关键词检索。嵌入模型和维度组成索引身份，换模型或维度后需要重新导入。新版本文档上线时旧版本自动失效，下线操作通过 `/internal/v1/knowledge/documents/{document_id}` 完成。默认只导入退款、发货、售后、商品参数等已审核 Markdown；`customer_reply_dataset.md` 为参考回复语料，默认跳过。

## 本地启动

在 PowerShell 中设置当前终端环境变量，再执行导入：

```powershell
$env:PYTHONPATH='src'
$env:RAG_BACKEND='sqlite-vector'
$env:RAG_SQLITE_PATH='var/knowledge-vectors.sqlite3'
$env:EMBEDDING_MODEL='Qwen/Qwen3-Embedding-8B'
$env:EMBEDDING_DIMENSIONS='1024'
# 沿用当前 MODEL_API_KEY、SILICONFLOW_API_KEY，或设置 EMBEDDING_API_KEY
python scripts/ingest_knowledge.py
python -m uvicorn apps.agent_api.main:app --host 127.0.0.1 --port 8002
```

访问 `/internal/v1/knowledge/status` 确认 `backend=sqlite-vector`、`searchable_chunks>0`；调用 `/internal/v1/knowledge/search?query=降噪耳机续航` 核对分数和引用。聊天结果的 `tool_results` 应出现 `knowledge.search`，`outbound_message.citations` 应包含对应文档版本。

Docker Compose 将 `RAG_BACKEND` 设为 `pgvector`。服务启动后运行 `docker compose -f deploy/docker/docker-compose.yml exec agent-api python scripts/ingest_knowledge.py` 完成首次导入；运行中由内部文档接口上传的内容会直接入库。SQLite 模式适合少量审核文档，不适合将约 6.9 MB 的参考回复语料整体作为在线知识源。大规模知识库使用 pgvector，并按租户、品类和时效补充元数据过滤及向量索引。
