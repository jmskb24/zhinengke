# basic - 基础通用类组件说明文档

本分组包含 9 个基础通用组件，用于图标展示、按钮操作、拖拽排序、内嵌页面、地图选点和路由搜索。

---

## 1. Icon 图标

基于 Iconify 的图标渲染组件，支持 SVG 图标和在线图标库，封装为 ElIcon 容器。

### 1.1 Props

```TypeScript
interface IconProps {
    // 图标名称（支持 svg-icon: 前缀使用本地 SVG）
    icon?: string
    // 图标颜色
    color?: string
    // 图标大小（px）
    size?: number // 默认: 16
    // SVG 自定义 class
    svgClass?: string // 默认: ''
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <!-- 使用在线图标 -->
  <Icon icon="ep:edit" :size="18" color="#409eff" />
  <!-- 使用本地 SVG 图标 -->
  <Icon icon="svg-icon:logo" :size="24" />
</template>
```

---

## 2. IconSelect 图标选择器

图标选择弹窗组件，支持搜索和分页浏览，内置 Element Plus、Font Awesome 等图标库。

### 2.1 Props

```TypeScript
interface IconSelectProps {
    // 选中的图标值（v-model）
    modelValue?: string
    // 是否可清除
    clearable?: boolean
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <IconSelect v-model="selectedIcon" clearable />
</template>
```

### 2.3 Events

```TypeScript
interface IconSelectEvents {
    // 图标选择变更时触发
    'update:modelValue': (value: string) => void
}
```

---

## 3. XButton 增强按钮

基于 ElButton 封装，支持前置/后置图标和标题文本。

### 3.1 Props

```TypeScript
interface XButtonProps {
    // 模型值状态
    modelValue?: boolean // 默认: false
    // 加载状态
    loading?: boolean // 默认: false
    // 按钮前置图标
    preIcon?: string // 默认: ''
    // 按钮后置图标
    postIcon?: string // 默认: ''
    // 按钮文本
    title?: string // 默认: ''
    // 按钮类型
    type?: '' | 'primary' | 'success' | 'warning' | 'danger' | 'info' // 默认: ''
    // 是否为链接按钮
    link?: boolean // 默认: false
    // 是否为圆形按钮
    circle?: boolean // 默认: false
    // 是否为圆角按钮
    round?: boolean // 默认: false
    // 是否为朴素按钮
    plain?: boolean // 默认: false
    // 点击处理函数
    onClick?: Function
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <XButton
    type="primary"
    preIcon="ep:plus"
    title="新增"
    @click="handleAdd"
  />
  <XButton
    type="danger"
    preIcon="ep:delete"
    title="删除"
    :loading="delLoading"
  />
</template>
```

---

## 4. XTextButton 文字链接按钮

XButton 的链接变体，默认 link=true，type='primary'。

### 4.1 Props

```TypeScript
interface XTextButtonProps {
    // 模型值状态
    modelValue?: boolean // 默认: false
    // 加载状态
    loading?: boolean // 默认: false
    // 按钮前置图标
    preIcon?: string // 默认: ''
    // 按钮后置图标
    postIcon?: string // 默认: ''
    // 按钮文本
    title?: string // 默认: ''
    // 按钮类型
    type?: '' | 'primary' | 'success' | 'warning' | 'danger' | 'info' // 默认: 'primary'
    // 是否为圆形按钮
    circle?: boolean // 默认: false
    // 是否为圆角按钮
    round?: boolean // 默认: false
    // 是否为朴素按钮
    plain?: boolean // 默认: false
    // 点击处理函数
    onClick?: Function
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <XTextButton preIcon="ep:edit" title="编辑" @click="handleEdit" />
  <XTextButton type="danger" preIcon="ep:delete" title="删除" @click="handleDelete" />
</template>
```

---

## 5. VerticalButtonGroup 垂直按钮组

将 ElButtonGroup 转换为垂直排列布局的包装组件。

### 5.1 Slots与样式展示

```HTML
<template>
  <VerticalButtonGroup>
    <!-- 默认插槽: 放置按钮元素 -->
    <el-button type="primary">操作一</el-button>
    <el-button type="primary">操作二</el-button>
    <el-button type="primary">操作三</el-button>
  </VerticalButtonGroup>
</template>
```

---

## 6. Draggable 拖拽排序列表

基于 VueDraggable 的拖拽排序列表组件，支持添加/删除/排序操作。

### 6.1 Props

```TypeScript
interface DraggableProps {
    // 拖拽项列表（v-model，必填）
    modelValue: any[]
    // 新增时的默认项
    emptyItem?: any // 默认: {}
    // 最大数量限制（0 表示不限）
    limit?: number // 默认: 0
    // 最小数量（低于此值不可删除）
    min?: number // 默认: 1
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <Draggable v-model="list" :limit="5" :min="1">
    <!-- 默认作用域插槽: 每个可拖拽项的内容 -->
    <template #default="{ element, index }">
      <el-input v-model="element.name" placeholder="请输入名称" />
    </template>
  </Draggable>
</template>
```

### 6.3 Events

```TypeScript
interface DraggableEvents {
    // 列表变更时触发（添加/删除/重排序）
    'update:modelValue': (value: any[]) => void
}
```

---

## 7. IFrame 内嵌页面

内嵌 iframe 页面组件，支持加载指示器和自适应高度。

### 7.1 Props

```TypeScript
interface IFrameProps {
    // iframe 源地址
    src?: string // 默认: ''
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <IFrame src="https://example.com" />
</template>
```

---

## 8. MapDialog 地图选点对话框

基于百度地图 GL 的地图选点对话框，支持地址搜索、地图点选和反地理编码。

### 8.1 Slots与样式展示

```HTML
<template>
  <MapDialog ref="mapDialogRef" @confirm="handleConfirm" />
</template>

<script setup lang="ts">
const mapDialogRef = ref()
// 打开地图选点对话框，可传入初始坐标
mapDialogRef.value.open(116.404, 39.915)
</script>
```

### 8.2 Events

```TypeScript
interface MapDialogEvents {
    // 确认选点时触发
    confirm: (data: { longitude: string; latitude: string; address: string }) => void
}
```

### 8.3 Exposes

```TypeScript
interface MapDialogExpose {
    /** 打开地图选点对话框，可传入初始经纬度 */
    open: (longitude?: number, latitude?: number) => void
}
```

---

## 9. RouterSearch 路由搜索

菜单路由搜索组件，支持对话框模式和内嵌模式，内置 Ctrl+K 快捷键。

### 9.1 Props

```TypeScript
interface RouterSearchProps {
    // 是否以对话框形式展示（false 为内嵌搜索）
    isModal?: boolean // 默认: true
    // 非对话框模式下的图标颜色
    color?: string // 默认: ''
}
```

### 9.2 Slots与样式展示

```HTML
<template>
  <!-- 对话框模式 -->
  <RouterSearch ref="searchRef" :isModal="true" />
  <!-- 内嵌模式 -->
  <RouterSearch :isModal="false" color="#fff" />
</template>

<script setup lang="ts">
const searchRef = ref()
// 编程式打开搜索
searchRef.value.openSearch()
</script>
```

### 9.3 Exposes

```TypeScript
interface RouterSearchExpose {
    /** 编程式打开搜索对话框 */
    openSearch: () => void
}
```
