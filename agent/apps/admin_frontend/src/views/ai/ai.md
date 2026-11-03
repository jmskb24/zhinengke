# AI 人工智能模块

AI 模块集成多种 AI 能力，包括对话聊天、图片生成、知识库、思维导图、音乐生成、AI 写作和工作流编排。

---

## 目录结构

```
views/ai/
├── chat/                       # AI 对话
│   ├── index/                  # 用户聊天界面
│   │   ├── index.vue           # 主页面（左侧会话列表 + 右侧对话）
│   │   └── components/
│   │       ├── ConversationList.vue    # 会话列表
│   │       ├── MessageList.vue         # 消息显示
│   │       ├── MessageInput.vue        # 输入框
│   │       └── ...
│   └── manager/                # 对话管理（管理员）
│       └── index.vue
├── image/                      # AI 绘画
│   ├── index/                  # 绘画界面
│   │   └── index.vue           # 支持 DALL-E 3/Midjourney/Stable Diffusion
│   ├── manager/                # 绘画管理
│   │   └── index.vue
│   └── square/                 # 绘画广场
│       └── index.vue
├── knowledge/                  # 知识库（RAG）
│   ├── knowledge/              # 知识库管理
│   │   ├── index.vue
│   │   └── KnowledgeForm.vue
│   ├── document/               # 文档管理
│   │   ├── index.vue
│   │   └── components/         # 上传→切片→处理步骤组件
│   └── segment/                # 文档分段
│       └── index.vue
├── mindmap/                    # AI 思维导图
│   ├── index/
│   │   └── index.vue           # 思维导图编辑器
│   └── manager/
│       └── index.vue
├── music/                      # AI 音乐
│   ├── index/
│   │   └── index.vue           # 音乐生成与播放
│   └── manager/
│       └── index.vue
├── write/                      # AI 写作
│   └── index/
│       └── index.vue           # AI 辅助写作界面
├── model/                      # 模型管理
│   ├── apiKey/                 # API 密钥
│   │   ├── index.vue
│   │   └── ApiKeyForm.vue
│   ├── chatRole/               # 角色预设
│   │   ├── index.vue
│   │   └── ChatRoleForm.vue
│   ├── model/                  # 模型配置
│   │   ├── index.vue
│   │   └── ModelForm.vue
│   └── tool/                   # 工具函数
│       ├── index.vue
│       └── ToolForm.vue
├── workflow/                   # AI 工作流
│   └── form/
│       └── index.vue           # 可视化工作流编辑器
└── utils/                      # AI 工具函数
    ├── constants.ts
    └── utils.ts
```

---

## 页面功能说明

### 1. AI 对话 (`chat/`)

- **路由**: `/ai/chat` | `/ai/chat/manager`
- **功能**: 多模型 AI 对话（类 ChatGPT），支持上下文会话、流式输出
- **管理**: 管理员可查看所有用户对话记录

### 2. AI 绘画 (`image/`)

- **路由**: `/ai/image` | `/ai/image/manager` | `/ai/image/square`
- **功能**: 支持 DALL-E 3、Midjourney、Stable Diffusion 等模型
- **绘画广场**: 社区分享的 AI 画作展示

### 3. 知识库 (`knowledge/`)

- **路由**: `/ai/knowledge` → `/ai/knowledge/document` → `/ai/knowledge/segment`
- **功能**: RAG 知识库管理，文档上传 → 自动切片 → 向量化存储 → 检索增强生成
- **流程**: 创建知识库 → 上传文档 → 自动分段 → 绑定到 AI 对话

### 4. 思维导图 (`mindmap/`)

- **路由**: `/ai/mindmap`
- **功能**: AI 辅助生成思维导图

### 5. AI 音乐 (`music/`)

- **路由**: `/ai/music`
- **功能**: AI 音乐生成，支持播放控制

### 6. AI 写作 (`write/`)

- **路由**: `/ai/write`
- **功能**: AI 辅助内容创作（文案、文章、总结等）

### 7. 模型管理 (`model/`)

- **路由**: `/ai/model/api-key` / `chat-role` / `model` / `tool`
- **功能**:
  - **API 密钥**: 各 AI 服务商的 API Key 管理
  - **角色预设**: AI 对话的角色/人设配置
  - **模型配置**: AI 模型选择和参数配置
  - **工具函数**: Function Calling 工具定义

### 8. AI 工作流 (`workflow/`)

- **路由**: `/ai/workflow`
- **功能**: 可视化 AI 工作流编排（类似 Dify/Coze 的节点式编辑）
