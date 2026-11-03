# CRM 客户关系管理模块

CRM 模块覆盖客户全生命周期管理，包含线索、客户、联系人、商机、合同、回款、跟进记录及销售统计分析。

---

## 目录结构

```
views/crm/
├── backlog/                    # 待办事项
│   └── index.vue               # 工作台（多 Tab: 今日联系/分配线索/合同审核等）
├── clue/                       # 线索管理
│   ├── index.vue               # 线索列表
│   ├── ClueForm.vue            # 线索新增/编辑表单
│   └── detail/
│       ├── index.vue           # 线索详情页
│       ├── ClueDetailsHeader.vue
│       ├── ClueDetailsInfo.vue
│       └── ClueFollowList.vue  # 跟进记录
├── customer/                   # 客户管理
│   ├── index.vue               # 客户列表
│   ├── CustomerForm.vue
│   ├── detail/
│   │   ├── index.vue           # 客户详情页（多 Tab）
│   │   ├── CustomerDetailsHeader.vue
│   │   └── CustomerDetailsInfo.vue
│   ├── pool/
│   │   └── index.vue           # 客户公海池
│   ├── poolConfig/
│   │   └── index.vue           # 公海规则配置
│   └── limitConfig/
│       └── index.vue           # 客户数量限制配置
├── contact/                    # 联系人管理
│   ├── index.vue               # 联系人列表
│   ├── ContactForm.vue
│   └── detail/
│       ├── index.vue           # 联系人详情
│       ├── ContactDetailsHeader.vue
│       └── ContactDetailsInfo.vue
├── business/                   # 商机管理
│   ├── index.vue               # 商机列表
│   ├── BusinessForm.vue
│   ├── detail/
│   │   ├── index.vue           # 商机详情
│   │   ├── BusinessDetailsHeader.vue
│   │   └── BusinessDetailsInfo.vue
│   └── status/
│       ├── index.vue           # 商机状态配置
│       └── BusinessStatusForm.vue
├── contract/                   # 合同管理
│   ├── index.vue               # 合同列表
│   ├── ContractForm.vue
│   ├── detail/
│   │   ├── index.vue           # 合同详情
│   │   ├── ContractDetailsHeader.vue
│   │   └── ContractDetailsInfo.vue
│   └── config/
│       └── index.vue           # 合同配置
├── receivable/                 # 回款管理
│   ├── index.vue               # 回款列表
│   ├── ReceivableForm.vue
│   ├── detail/
│   │   ├── index.vue           # 回款详情
│   │   └── ReceivableDetailsInfo.vue
│   └── plan/
│       ├── index.vue           # 回款计划
│       ├── ReceivablePlanForm.vue
│       └── detail/
│           └── index.vue       # 计划详情
├── product/                    # 产品管理
│   ├── index.vue               # 产品列表
│   └── ProductForm.vue
├── followup/                   # 跟进记录
│   └── index.vue               # 跟进记录全局列表
├── permission/                 # 数据权限
│   └── components/
│       └── CrmPermissionList.vue  # 团队成员管理组件
└── statistics/                 # 数据统计
    ├── customer/               # 客户统计
    │   └── index.vue
    ├── funnel/                 # 销售漏斗
    │   └── index.vue
    ├── performance/            # 业绩统计
    │   └── index.vue
    ├── portrait/               # 客户画像
    │   └── index.vue
    └── rank/                   # 排行榜
        └── index.vue
```

---

## 页面功能说明

### 1. 待办事项 (`backlog/`)

- **路由**: `/crm/backlog`
- **功能**: CRM 工作台，聚合展示待处理事项
  - 今日需联系的客户/线索
  - 待审核的合同/回款
  - 待分配的线索
  - 即将到期的客户/合同

### 2. 线索管理 (`clue/`)

- **路由**: `/crm/clue` → `/crm/clue/detail?id=xxx`
- **功能**: 销售线索的录入、跟进、转化为客户
- **详情页**: 线索信息、跟进记录、操作日志

### 3. 客户管理 (`customer/`)

- **路由**: `/crm/customer` → `/crm/customer/detail?id=xxx`
- **功能**: 客户全生命周期管理
- **详情页 Tab**: 基本信息、联系人、商机、合同、回款、跟进记录、团队成员
- **公海池** (`pool/`): 未被领取/被释放的客户资源池
- **公海规则** (`poolConfig/`): 自动释放到公海的规则配置
- **数量限制** (`limitConfig/`): 业务员可拥有/锁定的客户上限配置

### 4. 联系人管理 (`contact/`)

- **路由**: `/crm/contact` → `/crm/contact/detail?id=xxx`
- **功能**: 客户下联系人管理，支持关联客户/商机

### 5. 商机管理 (`business/`)

- **路由**: `/crm/business` → `/crm/business/detail?id=xxx`
- **功能**: 销售商机跟踪，可关联客户、联系人、产品
- **状态管理** (`status/`): 自定义商机推进阶段（如初步接触→需求确认→方案报价→赢单/输单）

### 6. 合同管理 (`contract/`)

- **路由**: `/crm/contract` → `/crm/contract/detail?id=xxx`
- **功能**: 合同的创建、审批流程、关联客户/商机/产品
- **合同配置** (`config/`): 合同审批流程等全局设置

### 7. 回款管理 (`receivable/`)

- **路由**: `/crm/receivable` → `/crm/receivable/detail?id=xxx`
- **功能**: 回款记录管理，关联合同
- **回款计划** (`plan/`): 分期回款计划的创建和跟踪

### 8. 产品管理 (`product/`)

- **路由**: `/crm/product`
- **功能**: CRM 产品库管理（供商机、合同引用）

### 9. 跟进记录 (`followup/`)

- **路由**: `/crm/followup`
- **功能**: 所有业务实体的跟进记录汇总视图

### 10. 数据统计 (`statistics/`)

- **路由**: `/crm/statistics/customer` / `funnel` / `performance` / `portrait` / `rank`
- **功能**:
  - **客户统计**: 新增客户、成交客户趋势
  - **销售漏斗**: 线索→客户→商机→合同转化率
  - **业绩统计**: 业务员业绩完成率
  - **客户画像**: 客户来源、行业、地区分布
  - **排行榜**: 销售额/回款额/跟进数排名
