# BPM 工作流模块

业务流程管理模块，集成 BPMN 2.0 流程引擎，支持流程建模、表单设计、流程发起、任务审批等功能。

---

## 目录结构

```
views/bpm/
├── model/                      # 流程模型
│   ├── index.vue               # 模型列表（含分类筛选）
│   └── form/
│       ├── index.vue           # 模型编辑主页面
│       ├── ProcessDesignForm.vue   # 流程图设计
│       ├── FormDesignForm.vue      # 表单设计
│       └── PrintDesignForm.vue     # 打印模板设计
├── category/                   # 流程分类
│   ├── index.vue               # 分类列表页
│   └── CategoryForm.vue
├── form/                       # 流程表单
│   ├── index.vue               # 表单列表页
│   └── FormEditor.vue          # 表单设计器（基于 form-create-designer）
├── group/                      # 用户分组
│   ├── index.vue               # 分组列表（用于审批人配置）
│   └── GroupForm.vue
├── processExpression/          # 流程表达式
│   ├── index.vue               # 表达式列表
│   └── ProcessExpressionForm.vue
├── processListener/            # 流程监听器
│   ├── index.vue               # 监听器列表
│   └── ProcessListenerForm.vue
├── processInstance/            # 流程实例
│   ├── create/
│   │   └── index.vue           # 发起流程（选择流程 → 填写表单）
│   ├── detail/
│   │   ├── index.vue           # 流程详情主页面
│   │   ├── ProcessInstanceTimeline.vue  # 审批时间线
│   │   └── ProcessInstanceTaskList.vue  # 任务列表
│   ├── manager/
│   │   └── index.vue           # 流程实例管理（管理员）
│   └── report/
│       └── index.vue           # 流程报表统计
├── task/                       # 任务管理
│   ├── todo/
│   │   └── index.vue           # 待办任务列表
│   ├── done/
│   │   └── index.vue           # 已办任务列表
│   ├── copy/
│   │   └── index.vue           # 抄送任务列表
│   └── manager/
│       └── index.vue           # 任务管理（管理员）
├── oa/                         # OA 审批
│   └── leave/
│       ├── index.vue           # 请假列表
│       └── LeaveForm.vue       # 请假申请表单
└── simple/                     # 仿钉钉流程设计器
    └── ...                     # 简易可视化流程编辑组件
```

---

## 页面功能说明

### 1. 流程模型 (`model/`)

- **路由**: `/bpm/model` → `/bpm/model/edit?id=xxx`
- **功能**: 流程模型的创建、编辑、部署、删除
- **设计器**: 支持 BPMN 2.0 标准流程图设计 + 仿钉钉简易设计器
- **表单绑定**: 可绑定流程表单或业务表单
- **打印模板**: 配置流程打印模板

### 2. 流程分类 (`category/`)

- **路由**: `/bpm/category`
- **功能**: 流程分类管理，用于流程模型的归类

### 3. 流程表单 (`form/`)

- **路由**: `/bpm/form` → `/bpm/form/editor?id=xxx`
- **功能**: 基于 form-create-designer 的可视化表单设计器，拖拽生成流程表单

### 4. 用户分组 (`group/`)

- **路由**: `/bpm/group`
- **功能**: 定义审批人分组（如：部门领导组、财务审批组），供流程节点引用

### 5. 流程表达式 (`processExpression/`)

- **路由**: `/bpm/process-expression`
- **功能**: 流程条件表达式管理，供流程网关节点使用

### 6. 流程监听器 (`processListener/`)

- **路由**: `/bpm/process-listener`
- **功能**: 流程事件监听器配置（如任务创建、完成时触发回调）

### 7. 发起流程 (`processInstance/create/`)

- **路由**: `/bpm/process-instance/create`
- **功能**: 选择流程分类 → 选择具体流程 → 填写流程表单 → 提交发起

### 8. 流程详情 (`processInstance/detail/`)

- **路由**: `/bpm/process-instance/detail?id=xxx`
- **功能**: 查看流程当前状态、审批时间线、历史任务记录、表单数据
- **操作**: 审批（通过/拒绝/驳回/转签/委派/加签）

### 9. 流程实例管理 (`processInstance/manager/`)

- **路由**: `/bpm/process-instance/manager`
- **功能**: 管理员查看所有流程实例，支持取消、删除操作

### 10. 任务管理 (`task/`)

- **路由**: `/bpm/task/todo` / `done` / `copy` / `manager`
- **功能**:
  - **待办**: 当前用户需要处理的审批任务
  - **已办**: 已完成的审批任务
  - **抄送**: 抄送给当前用户的流程通知
  - **管理**: 管理员查看所有任务

### 11. OA 请假 (`oa/leave/`)

- **路由**: `/bpm/oa/leave`
- **功能**: 请假申请的发起和管理，作为工作流的业务示例
