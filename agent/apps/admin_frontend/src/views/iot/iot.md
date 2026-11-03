# IoT 物联网模块

物联网平台管理模块，实现设备管理、产品定义、物模型配置、OTA 升级、告警规则和数据规则引擎。

---

## 目录结构

```
views/iot/
├── home/                       # IoT 数据看板
│   └── index.vue               # 设备在线统计、告警概览
├── product/                    # 产品管理
│   ├── product/                # 产品定义
│   │   ├── index.vue           # 产品列表
│   │   ├── ProductForm.vue
│   │   └── detail/
│   │       └── index.vue       # 产品详情（物模型/Topic 等）
│   └── category/               # 产品分类
│       ├── index.vue
│       └── CategoryForm.vue
├── thingmodel/                 # 物模型
│   ├── index.vue               # 物模型列表（属性/事件/服务）
│   ├── ThingModelForm.vue
│   └── dataSpecs/              # 数据规格组件
│       ├── ThingModelNumberDataSpecs.vue   # 数值型
│       ├── ThingModelEnumDataSpecs.vue     # 枚举型
│       ├── ThingModelBoolDataSpecs.vue     # 布尔型
│       ├── ThingModelStructDataSpecs.vue   # 结构体
│       └── ThingModelArrayDataSpecs.vue    # 数组型
├── device/                     # 设备管理
│   ├── device/                 # 设备列表
│   │   ├── index.vue
│   │   ├── DeviceForm.vue
│   │   └── detail/             # 设备详情
│   │       ├── index.vue       # 详情主页面（多 Tab）
│   │       ├── DeviceDetailsConfig.vue     # 设备配置
│   │       ├── DeviceDetailsMessage.vue    # 消息记录
│   │       ├── DeviceDetailsSimulator.vue  # 设备模拟器
│   │       ├── DeviceDetailsSubDevice.vue  # 子设备
│   │       └── DeviceDetailsThingModel.vue # 物模型数据
│   └── group/                  # 设备分组
│       ├── index.vue
│       └── DeviceGroupForm.vue
├── alert/                      # 告警管理
│   ├── config/                 # 告警配置
│   │   ├── index.vue
│   │   └── AlertConfigForm.vue
│   └── record/                 # 告警记录
│       └── index.vue
├── ota/                        # OTA 升级
│   ├── firmware/               # 固件管理
│   │   ├── index.vue
│   │   └── FirmwareForm.vue
│   └── task/                   # 升级任务
│       └── index.vue
├── rule/                       # 规则引擎
│   ├── data/                   # 数据规则
│   │   ├── index.vue
│   │   └── DataRuleForm.vue
│   ├── sink/                   # 数据转发（Sink）
│   │   ├── index.vue
│   │   └── components/         # 各类 Sink 配置
│   │       ├── SinkHttpForm.vue
│   │       ├── SinkMqttForm.vue
│   │       ├── SinkKafkaForm.vue
│   │       └── ...
│   └── scene/                  # 场景联动
│       ├── index.vue
│       └── SceneForm.vue       # 触发条件 → 执行动作
└── utils/                      # IoT 工具函数
    ├── config.ts
    └── ...
```

---

## 页面功能说明

### 1. 数据看板 (`home/`)

- **路由**: `/iot/home`
- **功能**: 设备总数/在线数/离线数统计、告警趋势、消息量概览

### 2. 产品管理 (`product/`)

- **路由**: `/iot/product` → `/iot/product/detail?id=xxx`
- **功能**: IoT 产品定义（通信协议、数据格式、认证方式），产品详情含物模型、Topic 管理

### 3. 物模型 (`thingmodel/`)

- **路由**: 作为产品详情的子页面
- **功能**: 定义设备能力模型
  - **属性**: 设备可读写的数据点（如温度、湿度）
  - **事件**: 设备主动上报的事件（如告警、故障）
  - **服务**: 可调用的设备服务（如重启、升级）
- **数据规格**: 支持数值、枚举、布尔、结构体、数组等数据类型

### 4. 设备管理 (`device/`)

- **路由**: `/iot/device` → `/iot/device/detail?id=xxx`
- **功能**: 设备注册、认证、状态监控
- **详情页 Tab**: 设备配置、消息记录、设备模拟器、子设备管理、物模型实时数据
- **设备分组**: 按业务场景对设备进行分组管理

### 5. 告警管理 (`alert/`)

- **路由**: `/iot/alert/config` / `record`
- **功能**: 告警规则配置（阈值触发），告警记录查看和处理

### 6. OTA 升级 (`ota/`)

- **路由**: `/iot/ota/firmware` / `task`
- **功能**: 固件版本管理，OTA 升级任务创建和进度跟踪

### 7. 规则引擎 (`rule/`)

- **路由**: `/iot/rule/data` / `sink` / `scene`
- **功能**:
  - **数据规则**: 设备数据的过滤和处理规则
  - **数据转发**: 将设备数据转发至 HTTP/MQTT/Kafka/数据库等
  - **场景联动**: 条件触发器 → 执行动作（设备控制、消息通知等）
