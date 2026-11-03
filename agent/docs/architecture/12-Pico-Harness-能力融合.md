# Pico Agent Harness 能力融合

本次对照 `D:\作业\大三\pico` 的 `AgentLoop`、`ContextManager`、`TaskState`、`RunStore`、`ToolExecutor` 和 `Checkpoint`，将可迁移的运行机制融入客服 Runtime，而非搬运编码工具。

| Pico 能力 | 客服系统落点 | 状态 |
|---|---|---|
| 运行级任务状态、尝试次数和停机原因 | `orchestration/run_state.py`；`AgentRunStateSaved` 事件 | 已实现 |
| 感知-决策-工具-再决策循环 | `orchestration/tool_loop.py` | 已实现，最多 4 轮 |
| 重复工具调用抑制 | `run_tool_loop` 的调用签名去重 | 已实现 |
| 工具异常作为模型可见结果 | `run_tool_loop` 结构化失败结果 | 已实现 |
| 分阶段 Trace | `AgentRunState.phases` 与现有事件流 | 已实现 |
| 上下文预算和最近消息优先 | `context/assembler.py` | 已实现 |
| 检查点/恢复 | 现有事件存储与 `workflows/dialogue.py` | 已具备业务流程级恢复 |
| RunStore 独立落盘 | 不另建第二份持久化；复用 `SqliteEventStore`/Postgres | 设计取舍 |
| 文件编辑、命令执行、仓库快照 | 客服场景不直接暴露；保留 Tool Registry 的业务工具边界 | 不迁入 |

下阶段可扩展按租户配置的上下文预算、会话恢复版本校验和模型调用成本统计。当前 API 返回 `metadata.run_state`，其中包含 `model_attempts`、`tool_steps`、`stop_reason` 和阶段耗时。
