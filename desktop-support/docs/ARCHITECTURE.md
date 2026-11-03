# 云小助 · AI 客服工作台架构

当前交付包使用 WPF/.NET 8 作为 Windows 桌面壳，`MainWindow.xaml` 提供三栏服务台，`MainWindow.xaml.cs` 负责 Agent Runtime 调用和交互状态。`src/types` 保留跨端 TypeScript 领域模型，后续接入 Electron 或 Web 渲染层时可以复用。

## 目录结构

```text
desktop-support/
├─ App.xaml                         # 全局颜色、字体和 Button 样式
├─ MainWindow.xaml                  # Header + 左侧 Agent 控制区 + 服务台三栏布局
├─ MainWindow.xaml.cs               # 会话切换、建议填充、转人工、Agent API 适配
├─ src/
│  └─ types/
│     ├─ domain.ts                  # Message / Order / Ticket / CallRecord / AgentStatus 等类型
│     └─ index.ts                   # 类型统一导出
├─ docs/
│  └─ ARCHITECTURE.md               # 架构说明
├─ YunXiaoZhu.Desktop.csproj
└─ install-and-run.cmd
```

## 页面分层

| 区域 | 责任 | 关键交互 |
| --- | --- | --- |
| 顶部导航 | 服务台、订单中心、工单中心、智能助手、云呼叫 | `Nav_Click` 切换页面并同步激活态 |
| 左侧 Agent Runtime | 运行模式、工作流入口、生成建议、暂停接待 | `Pause_Click`、`Workflow_Click` |
| 服务台工作区 | 会话列表、实时聊天流、AI Suggestions、客户详情 | `Conversation_Changed`、`Send_Click` |
| 工单中心工作区 | 指标卡、筛选栏、分页工单表格、查看/分配操作 | `ApplyTicketFilter`、`TicketView_Click` |
| 客户与 AI 面板 | 建议文本、客户画像、风险状态、Trace ID | `UseSuggestion_Click`、`MarkRisk_Click` |

## 核心状态流

1. 点击会话卡片后，当前客户、订单、消息和风险摘要由 `Conversation_Changed` 同步到三栏。
2. 点击“一键填充回复”只写入输入框，仍由客服确认后点击“发送”。
3. 点击“转人工”会把当前会话状态保存为 `人工接管`，暂停 AI 自动发送，并在左侧 Agent 状态中显示人工接管。
4. 订单、退款或软电话接口不可用时，界面保留上下文并提示“系统繁忙/待接入”，不会显示虚假的成功结果。
