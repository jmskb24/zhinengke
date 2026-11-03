# Mall 商城模块

电商平台管理模块，涵盖商品管理、订单交易、营销促销、物流配送、数据统计等完整电商后台功能。

---

## 目录结构

```
views/mall/
├── home/                       # 商城首页/数据看板
│   └── index.vue
├── product/                    # 商品中心
│   ├── spu/                    # 商品 SPU 管理
│   │   ├── index.vue           # 商品列表（多 Tab: 出售中/仓库中/回收站）
│   │   ├── SpuAddForm.vue      # 商品发布/编辑（多步骤表单）
│   │   └── components/
│   │       ├── SpuBaseInfoForm.vue   # 基本信息
│   │       ├── SpuSkuForm.vue        # SKU 规格配置
│   │       ├── SpuDescriptionForm.vue # 商品详情富文本
│   │       ├── SpuDeliveryForm.vue    # 配送设置
│   │       └── SpuOtherSettingsForm.vue # 其他设置
│   ├── brand/                  # 品牌管理
│   │   ├── index.vue
│   │   └── BrandForm.vue
│   ├── category/               # 商品分类
│   │   ├── index.vue           # 分类树形列表
│   │   └── CategoryForm.vue
│   ├── property/               # 商品属性
│   │   ├── index.vue           # 属性列表
│   │   └── PropertyForm.vue
│   └── comment/                # 商品评价
│       ├── index.vue           # 评价列表
│       └── CommentForm.vue
├── trade/                      # 交易中心
│   ├── order/                  # 订单管理
│   │   ├── index.vue           # 订单列表（多 Tab: 全部/待付款/待发货等）
│   │   ├── detail/
│   │   │   └── index.vue       # 订单详情
│   │   └── components/
│   │       ├── OrderDeliveryForm.vue    # 发货表单
│   │       ├── OrderUpdateAddressForm.vue # 修改收货地址
│   │       ├── OrderUpdatePriceForm.vue  # 修改价格
│   │       └── OrderUpdateRemarkForm.vue # 备注修改
│   ├── afterSale/              # 售后管理
│   │   ├── index.vue           # 售后列表
│   │   └── detail/
│   │       └── index.vue       # 售后详情
│   ├── delivery/               # 配送管理
│   │   ├── express/            # 快递公司
│   │   │   ├── index.vue
│   │   │   └── ExpressForm.vue
│   │   ├── expressTemplate/    # 运费模板
│   │   │   ├── index.vue
│   │   │   └── ExpressTemplateForm.vue
│   │   ├── pickUpOrder/        # 自提订单
│   │   │   └── index.vue
│   │   └── pickUpStore/        # 自提门店
│   │       ├── index.vue
│   │       └── PickUpStoreForm.vue
│   ├── brokerage/              # 分销管理
│   │   ├── user/
│   │   │   └── index.vue       # 分销员管理
│   │   ├── record/
│   │   │   └── index.vue       # 佣金记录
│   │   └── withdraw/
│   │       └── index.vue       # 提现管理
│   └── config/                 # 交易配置
│       └── index.vue           # 交易全局设置
├── promotion/                  # 营销中心
│   ├── banner/                 # Banner 管理
│   │   ├── index.vue
│   │   └── BannerForm.vue
│   ├── article/                # 文章管理
│   │   ├── index.vue
│   │   ├── ArticleForm.vue
│   │   └── category/           # 文章分类
│   │       ├── index.vue
│   │       └── ArticleCategoryForm.vue
│   ├── coupon/                 # 优惠券
│   │   ├── index.vue           # 优惠券列表
│   │   └── template/
│   │       ├── index.vue       # 优惠券模板
│   │       └── CouponTemplateForm.vue
│   ├── seckill/                # 秒杀活动
│   │   ├── config/
│   │   │   └── index.vue       # 秒杀时段配置
│   │   └── activity/
│   │       ├── index.vue       # 秒杀活动列表
│   │       └── SeckillActivityForm.vue
│   ├── bargain/                # 砍价活动
│   │   ├── activity/
│   │   │   ├── index.vue
│   │   │   └── BargainActivityForm.vue
│   │   └── record/
│   │       └── index.vue       # 砍价记录
│   ├── combination/            # 拼团活动
│   │   ├── activity/
│   │   │   ├── index.vue
│   │   │   └── CombinationActivityForm.vue
│   │   └── record/
│   │       └── index.vue       # 拼团记录
│   ├── point/                  # 积分商城
│   │   ├── activity/
│   │   │   ├── index.vue
│   │   │   └── PointActivityForm.vue
│   │   └── record/
│   │       └── index.vue       # 兑换记录
│   ├── rewardActivity/         # 满减送活动
│   │   ├── index.vue
│   │   └── RewardActivityForm.vue
│   ├── discountActivity/       # 限时折扣
│   │   ├── index.vue
│   │   └── DiscountActivityForm.vue
│   ├── diy/                    # 页面装修
│   │   ├── template/           # 装修模板
│   │   │   ├── index.vue
│   │   │   └── decorate.vue    # 装修编辑器
│   │   └── page/               # 装修页面
│   │       ├── index.vue
│   │       └── decorate.vue
│   └── kefu/                   # 客服系统
│       └── index.vue           # 在线客服聊天
└── statistics/                 # 数据统计
    ├── product/
    │   └── index.vue           # 商品统计
    ├── trade/
    │   └── index.vue           # 交易统计
    └── member/
        └── index.vue           # 会员统计
```

---

## 页面功能说明

### 一、商品中心 (`product/`)

#### 1. 商品管理 (`spu/`)

- **路由**: `/mall/product/spu` → `/mall/product/spu/add` / `edit?id=xxx`
- **功能**: 商品发布、编辑、上下架、回收站，多步骤表单（基本信息 → SKU → 详情 → 配送 → 其他）
- **SKU 管理**: 支持多规格属性组合自动生成 SKU，批量设置价格/库存

#### 2. 品牌管理 (`brand/`)

- **路由**: `/mall/product/brand`
- **功能**: 商品品牌的 CRUD

#### 3. 商品分类 (`category/`)

- **路由**: `/mall/product/category`
- **功能**: 商品分类树形管理

#### 4. 商品属性 (`property/`)

- **路由**: `/mall/product/property`
- **功能**: 商品规格属性管理（如颜色、尺码），支持属性值配置

#### 5. 商品评价 (`comment/`)

- **路由**: `/mall/product/comment`
- **功能**: 评价查看、回复、虚拟评价发布

### 二、交易中心 (`trade/`)

#### 6. 订单管理 (`order/`)

- **路由**: `/mall/trade/order` → `/mall/trade/order/detail?id=xxx`
- **功能**: 订单列表（全部/待付款/待发货/已发货/已完成/已关闭），发货、改价、改地址、备注
- **订单详情**: 商品信息、收货信息、物流跟踪、售后记录、操作日志

#### 7. 售后管理 (`afterSale/`)

- **路由**: `/mall/trade/after-sale` → `detail?id=xxx`
- **功能**: 退款/退货退款审核，同意/拒绝/确认收货/确认退款

#### 8. 配送管理 (`delivery/`)

- **路由**: `/mall/trade/delivery/express` / `express-template` / `pick-up-store`
- **功能**: 快递公司管理、运费模板配置、自提门店管理

#### 9. 分销管理 (`brokerage/`)

- **路由**: `/mall/trade/brokerage/user` / `record` / `withdraw`
- **功能**: 分销员管理、佣金记录查看、提现审核

### 三、营销中心 (`promotion/`)

#### 10. 优惠券 (`coupon/`)

- **路由**: `/mall/promotion/coupon` / `template`
- **功能**: 优惠券模板创建（满减/折扣），领取记录，手动发放

#### 11. 秒杀活动 (`seckill/`)

- **路由**: `/mall/promotion/seckill/config` / `activity`
- **功能**: 秒杀时段配置，秒杀活动创建与管理

#### 12. 砍价活动 (`bargain/`)

- **路由**: `/mall/promotion/bargain/activity` / `record`
- **功能**: 砍价活动管理，砍价记录查看

#### 13. 拼团活动 (`combination/`)

- **路由**: `/mall/promotion/combination/activity` / `record`
- **功能**: 拼团活动管理，拼团记录查看

#### 14. 积分商城 (`point/`)

- **路由**: `/mall/promotion/point/activity` / `record`
- **功能**: 积分兑换活动，兑换记录

#### 15. 页面装修 (`diy/`)

- **路由**: `/mall/promotion/diy/template` → `decorate?id=xxx`
- **功能**: 可视化拖拽式页面装修编辑器

#### 16. 客服系统 (`kefu/`)

- **路由**: `/mall/promotion/kefu`
- **功能**: 在线客服聊天管理界面

### 四、数据统计 (`statistics/`)

#### 17. 统计分析

- **路由**: `/mall/statistics/product` / `trade` / `member`
- **功能**: 商品销售排行、交易趋势、会员增长分析图表
