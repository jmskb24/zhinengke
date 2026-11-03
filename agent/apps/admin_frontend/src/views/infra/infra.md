# Infra 基础设施模块

基础设施管理模块，提供代码生成、文件管理、定时任务、数据源配置、API 日志、监控等开发运维工具。

---

## 目录结构

```
views/infra/
├── codegen/                # 代码生成器
│   ├── index.vue           # 数据库表列表，导入/生成操作
│   ├── EditTable.vue       # 生成配置编辑页（多 Tab）
│   └── components/
│       ├── BasicInfoForm.vue    # 基本信息配置
│       ├── ColInfoForm.vue      # 字段信息配置
│       ├── GenerateInfoForm.vue # 生成信息配置
│       ├── DescriptionForm.vue  # 描述配置
│       └── index.ts
├── config/                 # 参数配置
│   ├── index.vue           # 系统参数列表
│   └── ConfigForm.vue      # 参数新增/编辑表单
├── dataSourceConfig/       # 数据源配置
│   ├── index.vue           # 数据源列表
│   └── DataSourceConfigForm.vue
├── file/                   # 文件管理
│   ├── index.vue           # 文件列表与上传
│   └── FileForm.vue        # 文件上传表单
├── fileConfig/             # 文件存储配置
│   ├── index.vue           # 存储配置列表
│   └── FileConfigForm.vue  # 配置表单（本地/S3/OSS等）
├── job/                    # 定时任务
│   ├── index.vue           # 任务列表
│   ├── JobForm.vue         # 任务新增/编辑表单
│   └── logger/
│       └── index.vue       # 任务执行日志
├── apiAccessLog/           # API 访问日志
│   └── index.vue           # 访问日志列表
├── apiErrorLog/            # API 错误日志
│   └── index.vue           # 错误日志列表
├── build/                  # 构建信息
│   └── index.vue
├── druid/                  # Druid 数据库监控
│   └── index.vue           # 内嵌 Druid 监控页
├── redis/                  # Redis 监控
│   └── index.vue           # Redis 信息和键值查看
├── server/                 # 服务器监控
│   └── index.vue           # 服务器 CPU/内存/磁盘信息
├── swagger/                # API 文档
│   └── index.vue           # 内嵌 Swagger UI
├── skywalking/             # SkyWalking 链路追踪
│   └── index.vue           # 内嵌 SkyWalking UI
├── webSocket/              # WebSocket 测试
│   └── index.vue           # WebSocket 连接测试页面
└── demo/                   # 演示页面
    ├── demo01/             # 简单 CRUD 演示
    │   └── index.vue
    ├── demo02/             # 分类树 CRUD 演示
    │   └── index.vue
    └── demo03/             # 复杂主子表演示
        ├── erp/            # ERP 风格（一对多）
        ├── inner/          # 内嵌表格风格
        └── normal/         # 普通弹窗风格
```

---

## 页面功能说明

### 1. 代码生成器 (`codegen/`)

- **路由**: `/infra/codegen` → `/infra/codegen/edit?tableId=xxx`
- **功能**: 从数据库表导入 → 配置生成选项 → 自动生成前后端 CRUD 代码
- **生成内容**: Controller、Service、DAO、Vue 页面、API 接口、SQL 脚本
- **配置项**: 基本信息、字段映射、关联表、模板类型（单表/树表/主子表）

### 2. 参数配置 (`config/`)

- **路由**: `/infra/config`
- **功能**: 系统全局参数键值对管理（如验证码开关、文件上传大小限制等）

### 3. 数据源配置 (`dataSourceConfig/`)

- **路由**: `/infra/data-source-config`
- **功能**: 多数据源管理，配置数据库连接 URL、用户名、密码

### 4. 文件管理 (`file/`)

- **路由**: `/infra/file`
- **功能**: 上传文件列表查看和管理，支持预览、下载、删除

### 5. 文件存储配置 (`fileConfig/`)

- **路由**: `/infra/file-config`
- **功能**: 配置文件存储方式（本地/阿里云 OSS/腾讯云 COS/S3 等）

### 6. 定时任务 (`job/`)

- **路由**: `/infra/job` → `/infra/job/logger?id=xxx`
- **功能**: 定时任务的 CRUD、暂停/恢复/立即执行，执行日志查看

### 7. API 访问日志 (`apiAccessLog/`)

- **路由**: `/infra/api-access-log`
- **功能**: 所有 API 请求的访问记录，包含耗时、状态码、IP

### 8. API 错误日志 (`apiErrorLog/`)

- **路由**: `/infra/api-error-log`
- **功能**: API 异常记录，包含异常堆栈信息，支持标记处理状态

### 9. Druid 监控 (`druid/`)

- **路由**: `/infra/druid`
- **功能**: 内嵌 Druid 数据库连接池监控页面（iframe）

### 10. Redis 监控 (`redis/`)

- **路由**: `/infra/redis`
- **功能**: Redis 服务器信息查看（版本、内存、连接数等）

### 11. 服务器监控 (`server/`)

- **路由**: `/infra/server`
- **功能**: 服务器运行状态（CPU、内存、磁盘、JVM 信息）

### 12. Swagger API 文档 (`swagger/`)

- **路由**: `/infra/swagger`
- **功能**: 内嵌 Swagger/Knife4j API 文档（iframe）

### 13. SkyWalking (`skywalking/`)

- **路由**: `/infra/skywalking`
- **功能**: 内嵌 SkyWalking 分布式链路追踪 UI（iframe）

### 14. WebSocket (`webSocket/`)

- **路由**: `/infra/webSocket`
- **功能**: WebSocket 连接测试工具，支持发送和接收消息

### 15. 演示页面 (`demo/`)

- **路由**: `/infra/demo/demo01` / `demo02` / `demo03`
- **功能**: 代码生成器产出的三种 CRUD 页面模板示例
  - `demo01`: 单表 CRUD
  - `demo02`: 分类树 + 列表
  - `demo03`: 主子表（ERP 风格 / 内嵌表格 / 弹窗模式）
