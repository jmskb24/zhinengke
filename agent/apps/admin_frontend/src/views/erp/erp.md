# ERP 进销存模块

企业资源计划模块，实现产品管理、采购管理、销售管理、库存管理和财务管理的完整进销存流程。

---

## 目录结构

```
views/erp/
├── home/                       # ERP 数据看板
│   └── index.vue               # 采购/销售/库存统计概览
├── product/                    # 产品管理
│   ├── product/                # 产品信息
│   │   ├── index.vue           # 产品列表
│   │   └── ProductForm.vue
│   ├── category/               # 产品分类
│   │   ├── index.vue           # 分类树形列表
│   │   └── CategoryForm.vue
│   └── unit/                   # 计量单位
│       ├── index.vue
│       └── UnitForm.vue
├── purchase/                   # 采购管理
│   ├── supplier/               # 供应商管理
│   │   ├── index.vue
│   │   └── SupplierForm.vue
│   ├── order/                  # 采购订单
│   │   ├── index.vue           # 订单列表
│   │   └── PurchaseOrderForm.vue
│   ├── in/                     # 采购入库
│   │   ├── index.vue
│   │   └── PurchaseInForm.vue
│   └── return/                 # 采购退货
│       ├── index.vue
│       └── PurchaseReturnForm.vue
├── sale/                       # 销售管理
│   ├── customer/               # 客户管理
│   │   ├── index.vue
│   │   └── CustomerForm.vue
│   ├── order/                  # 销售订单
│   │   ├── index.vue
│   │   └── SaleOrderForm.vue
│   ├── out/                    # 销售出库
│   │   ├── index.vue
│   │   └── SaleOutForm.vue
│   └── return/                 # 销售退货
│       ├── index.vue
│       └── SaleReturnForm.vue
├── stock/                      # 库存管理
│   ├── warehouse/              # 仓库管理
│   │   ├── index.vue
│   │   └── WarehouseForm.vue
│   ├── stock/                  # 库存查询
│   │   └── index.vue           # 产品库存列表
│   ├── in/                     # 其他入库
│   │   ├── index.vue
│   │   └── StockInForm.vue
│   ├── out/                    # 其他出库
│   │   ├── index.vue
│   │   └── StockOutForm.vue
│   ├── move/                   # 库存调拨
│   │   ├── index.vue
│   │   └── StockMoveForm.vue
│   ├── check/                  # 库存盘点
│   │   ├── index.vue
│   │   └── StockCheckForm.vue
│   └── record/                 # 出入库流水
│       └── index.vue
└── finance/                    # 财务管理
    ├── account/                # 结算账户
    │   ├── index.vue
    │   └── AccountForm.vue
    ├── payment/                # 付款单
    │   ├── index.vue
    │   └── PaymentForm.vue
    └── receipt/                # 收款单
        ├── index.vue
        └── ReceiptForm.vue
```

---

## 页面功能说明

### 1. 数据看板 (`home/`)

- **路由**: `/erp/home`
- **功能**: ERP 经营数据概览，展示采购额、销售额、库存金额等核心指标

### 二、产品管理 (`product/`)

#### 2. 产品信息 (`product/`)

- **路由**: `/erp/product`
- **功能**: 产品基本信息管理（名称、规格、条码、单位、价格）

#### 3. 产品分类 (`category/`)

- **路由**: `/erp/product/category`
- **功能**: 产品分类树形管理

#### 4. 计量单位 (`unit/`)

- **路由**: `/erp/product/unit`
- **功能**: 计量单位管理（个、件、箱、千克等）

### 三、采购管理 (`purchase/`)

#### 5. 供应商 (`supplier/`)

- **路由**: `/erp/purchase/supplier`
- **功能**: 供应商信息管理

#### 6. 采购订单 (`order/`)

- **路由**: `/erp/purchase/order`
- **功能**: 采购订单的创建、审核，支持多产品明细行
- **单据流程**: 采购订单 → 采购入库 → 付款

#### 7. 采购入库 (`in/`)

- **路由**: `/erp/purchase/in`
- **功能**: 关联采购订单的入库操作，自动更新库存

#### 8. 采购退货 (`return/`)

- **路由**: `/erp/purchase/return`
- **功能**: 采购退货单管理，自动扣减库存

### 四、销售管理 (`sale/`)

#### 9. 客户 (`customer/`)

- **路由**: `/erp/sale/customer`
- **功能**: ERP 客户信息管理

#### 10. 销售订单 (`order/`)

- **路由**: `/erp/sale/order`
- **功能**: 销售订单的创建、审核，支持多产品明细行
- **单据流程**: 销售订单 → 销售出库 → 收款

#### 11. 销售出库 (`out/`)

- **路由**: `/erp/sale/out`
- **功能**: 关联销售订单的出库操作

#### 12. 销售退货 (`return/`)

- **路由**: `/erp/sale/return`
- **功能**: 销售退货单管理

### 五、库存管理 (`stock/`)

#### 13. 仓库 (`warehouse/`)

- **路由**: `/erp/stock/warehouse`
- **功能**: 仓库信息管理

#### 14. 库存查询 (`stock/`)

- **路由**: `/erp/stock`
- **功能**: 按产品/仓库查看实时库存

#### 15. 其他入库/出库 (`in/` / `out/`)

- **路由**: `/erp/stock/in` / `/erp/stock/out`
- **功能**: 非采购/销售的入库出库操作（如报损、赠送等）

#### 16. 库存调拨 (`move/`)

- **路由**: `/erp/stock/move`
- **功能**: 仓库间库存调拨

#### 17. 库存盘点 (`check/`)

- **路由**: `/erp/stock/check`
- **功能**: 库存盘点单，实盘数 vs 系统数对比，自动计算盈亏

#### 18. 出入库流水 (`record/`)

- **路由**: `/erp/stock/record`
- **功能**: 所有出入库的流水记录查询

### 六、财务管理 (`finance/`)

#### 19. 结算账户 (`account/`)

- **路由**: `/erp/finance/account`
- **功能**: 收付款结算账户管理

#### 20. 付款单 / 收款单 (`payment/` / `receipt/`)

- **路由**: `/erp/finance/payment` / `/erp/finance/receipt`
- **功能**: 关联采购/销售单据的收付款操作
