# layout - 布局容器类组件说明文档

本分组包含 6 个布局容器组件，用于页面结构和区域布局。

---

## 1. ContentWrap 内容包装容器

基于 ElCard 封装的内容包装容器，提供带标题和提示信息的卡片布局。

### 1.1 Props

```TypeScript
interface ContentWrapProps {
    // 标题
    title?: string // 默认: ''
    // 提示信息（显示在标题旁的 Tooltip）
    message?: string // 默认: ''
    // card body 样式
    bodyStyle?: object // 默认: { padding: '10px' }
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <ContentWrap title="用户管理" message="管理系统用户信息">
    <!-- 默认插槽: 主要内容区域 -->
    <el-table :data="tableData">
      <!-- 表格内容 -->
    </el-table>
    <!-- 标题右侧操作区域 -->
    <template #header>
      <el-button type="primary">新增</el-button>
    </template>
  </ContentWrap>
</template>
```

---

## 2. ContentDetailWrap 详情页包装容器

提供粘性头部、返回按钮、标题展示的详情页布局。

### 2.1 Props

```TypeScript
interface ContentDetailWrapProps {
    // 标题
    title?: string // 默认: ''
    // 提示信息
    message?: string // 默认: ''
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <ContentDetailWrap title="用户详情" @back="handleBack">
    <!-- 默认插槽: 主体内容 -->
    <el-descriptions :column="2">
      <el-descriptions-item label="用户名">admin</el-descriptions-item>
    </el-descriptions>
    <!-- 标题区域插槽 -->
    <template #title>
      <span>自定义标题</span>
    </template>
    <!-- 头部右侧区域 -->
    <template #right>
      <el-button type="primary">编辑</el-button>
    </template>
  </ContentDetailWrap>
</template>
```

### 2.3 Events

```TypeScript
interface ContentDetailWrapEvents {
    // 点击返回按钮时触发
    back: () => void
}
```

---

## 3. CardTitle 卡片标题

带左侧彩色竖线装饰的标题组件，用于卡片或区块的标题展示。

### 3.1 Props

```TypeScript
interface CardTitleProps {
    // 标题文本（必填）
    title: string
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <CardTitle title="基本信息" />
</template>
```

---

## 4. SummaryCard 统计卡片

展示数值统计信息的卡片组件，支持图标、前缀、百分比变化指示，常用于数据仪表板。

### 4.1 Props

```TypeScript
interface SummaryCardProps {
    // 卡片标题
    title?: string // 默认: ''
    // tooltip 内容
    tooltip?: string // 默认: ''
    // 图标标识
    icon?: string // 默认: ''
    // 图标颜色
    iconColor?: string // 默认: ''
    // 图标背景色
    iconBgColor?: string // 默认: ''
    // 数值前缀
    prefix?: string // 默认: ''
    // 数值
    value?: number // 默认: 0
    // 小数位数
    decimals?: number // 默认: 0
    // 百分比变化
    percent?: number | string
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <SummaryCard
    title="总销售额"
    tooltip="统计本月总销售额"
    icon="ep:money"
    iconColor="#409eff"
    iconBgColor="#ecf5ff"
    prefix="¥"
    :value="126560"
    :decimals="2"
    :percent="12.5"
  />
</template>
```

---

## 5. ConfigGlobal 全局配置组件

监听窗口大小变化、管理响应式布局、设置主题 CSS 变量，作为应用的全局配置容器。

### 5.1 Props

```TypeScript
interface ConfigGlobalProps {
    // 全局组件尺寸
    size?: 'default' | 'small' | 'large' // 默认: 'default'
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <ConfigGlobal size="default">
    <!-- 默认插槽: 包裹应用的根内容 -->
    <RouterView />
  </ConfigGlobal>
</template>
```

---

## 6. Sticky 粘性定位组件

元素在滚动时固定在指定位置，支持自定义偏移量和定位方向。

### 6.1 Props

```TypeScript
interface StickyProps {
    // 距离顶部/底部距离（px）
    offset?: number // 默认: 0
    // 堆叠顺序
    zIndex?: number // 默认: 999
    // 自定义 class
    className?: string // 默认: ''
    // 定位方式
    position?: 'top' | 'bottom' // 默认: 'top'
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <Sticky :offset="0" position="top" :zIndex="999">
    <!-- 默认插槽: 需要粘性定位的内容 -->
    <div class="toolbar">
      <el-button type="primary">保存</el-button>
      <el-button>取消</el-button>
    </div>
  </Sticky>
</template>
```
