# Member 会员模块

会员管理模块，覆盖会员用户、等级体系、标签分组、积分系统、签到活动等会员运营功能。

---

## 目录结构

```
views/member/
├── user/                       # 会员用户
│   ├── index.vue               # 会员列表
│   ├── UserForm.vue            # 编辑会员信息
│   └── detail/                 # 会员详情
│       ├── index.vue           # 详情主页面（多 Tab）
│       ├── UserAccountInfo.vue       # 账户信息
│       ├── UserBasicInfo.vue         # 基本信息
│       ├── UserOrderInfo.vue         # 订单信息
│       ├── UserCouponInfo.vue        # 优惠券
│       ├── UserPointInfo.vue         # 积分记录
│       ├── UserBalanceInfo.vue       # 余额记录
│       ├── UserAddressInfo.vue       # 收货地址
│       ├── UserBrokerageInfo.vue     # 分销信息
│       ├── UserUpdateLevelForm.vue   # 调整等级
│       ├── UserUpdateBalanceForm.vue # 调整余额
│       └── UserUpdatePointForm.vue   # 调整积分
├── level/                      # 会员等级
│   ├── index.vue               # 等级列表
│   └── LevelForm.vue
├── group/                      # 会员分组
│   ├── index.vue               # 分组列表
│   └── GroupForm.vue
├── tag/                        # 会员标签
│   ├── index.vue               # 标签列表
│   └── TagForm.vue
├── point/                      # 积分管理
│   └── record/
│       └── index.vue           # 积分变动记录
├── signin/                     # 签到系统
│   ├── config/
│   │   ├── index.vue           # 签到规则配置
│   │   └── SignInConfigForm.vue
│   └── record/
│       └── index.vue           # 签到记录
└── config/                     # 会员配置
    └── index.vue               # 会员体系全局设置
```

---

## 页面功能说明

### 1. 会员用户 (`user/`)

- **路由**: `/member/user` → `/member/user/detail?id=xxx`
- **功能**: 会员用户列表、搜索、编辑
- **详情页 Tab**: 账户信息、订单记录、优惠券、积分记录、余额记录、收货地址、分销信息
- **管理操作**: 调整会员等级、调整余额、调整积分

### 2. 会员等级 (`level/`)

- **路由**: `/member/level`
- **功能**: VIP 等级体系管理（等级名称、图标、折扣、升级条件）

### 3. 会员分组 (`group/`)

- **路由**: `/member/group`
- **功能**: 会员分组管理，用于精细化运营

### 4. 会员标签 (`tag/`)

- **路由**: `/member/tag`
- **功能**: 会员标签管理，支持给会员打标签

### 5. 积分管理 (`point/`)

- **路由**: `/member/point/record`
- **功能**: 积分变动记录查询（获得/消费/过期等）

### 6. 签到系统 (`signin/`)

- **路由**: `/member/signin/config` / `record`
- **功能**: 签到规则配置（连续签到奖励），签到记录查看

### 7. 会员配置 (`config/`)

- **路由**: `/member/config`
- **功能**: 会员体系全局配置（积分规则、等级规则等）
