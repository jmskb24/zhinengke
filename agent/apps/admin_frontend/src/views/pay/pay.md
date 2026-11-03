# Pay 支付模块

支付中心模块，管理支付应用配置、支付渠道（微信/支付宝/钱包）、支付订单、退款单、转账及钱包系统。

---

## 目录结构

```
views/pay/
├── app/                        # 支付应用
│   ├── index.vue               # 应用列表
│   ├── PayAppForm.vue          # 应用新增/编辑
│   └── components/
│       └── channel/            # 渠道配置组件
│           ├── WeixinPayChannelForm.vue   # 微信支付配置
│           ├── AlipayChannelForm.vue      # 支付宝配置
│           ├── WalletChannelForm.vue      # 钱包支付配置
│           └── MockChannelForm.vue        # 模拟支付配置
├── order/                      # 支付订单
│   ├── index.vue               # 订单列表
│   └── PayOrderDetail.vue      # 订单详情
├── refund/                     # 退款管理
│   ├── index.vue               # 退款列表
│   └── PayRefundDetail.vue     # 退款详情
├── transfer/                   # 转账管理
│   └── index.vue               # 转账记录列表
├── notify/                     # 支付回调
│   └── index.vue               # 回调通知日志
├── wallet/                     # 钱包系统
│   ├── balance/
│   │   └── index.vue           # 钱包余额管理
│   ├── rechargePackage/
│   │   ├── index.vue           # 充值套餐
│   │   └── WalletRechargePackageForm.vue
│   └── transaction/
│       └── index.vue           # 钱包流水
├── cashier/                    # 收银台
│   └── index.vue               # 支付收银台页面
└── demo/                       # 支付示例
    ├── order/
    │   └── index.vue           # 模拟下单
    └── withdraw/
        └── index.vue           # 模拟提现
```

---

## 页面功能说明

### 1. 支付应用 (`app/`)

- **路由**: `/pay/app`
- **功能**: 支付应用管理，每个应用可配置多个支付渠道
- **支持渠道**: 微信（公众号/小程序/APP/H5/Native）、支付宝（PC/WAP/APP/条码）、钱包、模拟

### 2. 支付订单 (`order/`)

- **路由**: `/pay/order`
- **功能**: 所有支付订单记录查询，包含渠道、金额、状态、时间

### 3. 退款管理 (`refund/`)

- **路由**: `/pay/refund`
- **功能**: 退款单查看和管理

### 4. 转账管理 (`transfer/`)

- **路由**: `/pay/transfer`
- **功能**: 转账记录管理（如提现到微信/支付宝/银行卡）

### 5. 回调通知 (`notify/`)

- **路由**: `/pay/notify`
- **功能**: 支付/退款回调通知日志，支持查看回调状态和重试

### 6. 钱包系统 (`wallet/`)

- **路由**: `/pay/wallet/balance` / `recharge-package` / `transaction`
- **功能**:
  - **余额管理**: 查看/修改用户钱包余额
  - **充值套餐**: 配置充值金额和赠送规则
  - **流水记录**: 钱包收支明细

### 7. 收银台 (`cashier/`)

- **路由**: `/pay/cashier`
- **功能**: 前端支付收银台页面，选择支付方式并发起支付

### 8. 支付示例 (`demo/`)

- **路由**: `/pay/demo/order` / `withdraw`
- **功能**: 支付流程的演示页面，用于开发测试
