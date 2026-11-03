# Element Plus 布局组件 (Layout) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElContainer 布局容器

用于布局的容器组件,方便快速搭建页面的基本结构。

容器组件列表:

- `<el-container>`: 外层容器。当子元素中包含 `<el-header>` 或 `<el-footer>` 时,全部子元素会垂直上下排列,否则会水平左右排列。
- `<el-header>`: 顶栏容器。
- `<el-aside>`: 侧边栏容器。
- `<el-main>`: 主要区域容器。
- `<el-footer>`: 底栏容器。

### 1.1 Props

```TypeScript
interface ContainerProps {
    // 子元素的排列方向(子元素中有 el-header 或 el-footer 时为 vertical, 否则为 horizontal)
    direction?: 'horizontal' | 'vertical'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-container>
    <!-- 默认插槽: 可放置 ElContainer / ElHeader / ElAside / ElMain / ElFooter -->
    <el-header>Header</el-header>
    <el-container>
      <el-aside width="200px">Aside</el-aside>
      <el-main>Main</el-main>
    </el-container>
    <el-footer>Footer</el-footer>
  </el-container>
</template>
```

---

## 2. ElHeader 页头

### 2.1 Props

```TypeScript
interface HeaderProps {
    // 顶栏高度
    height?: string // 默认: '60px'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-header height="64px">
    <!-- 默认插槽: 自定义默认内容 -->
  </el-header>
</template>
```

---

## 3. ElAside 侧边栏

### 3.1 Props

```TypeScript
interface AsideProps {
    // 侧边栏宽度
    width?: string // 默认: '300px'
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-aside width="200px">
    <!-- 默认插槽: 自定义默认内容 -->
  </el-aside>
</template>
```

---

## 4. ElMain 主要区域

### 4.1 Slots与样式展示

```HTML
<template>
  <el-main>
    <!-- 默认插槽: 自定义默认内容 -->
  </el-main>
</template>
```

---

## 5. ElFooter 页脚

### 5.1 Props

```TypeScript
interface FooterProps {
    // 底栏高度
    height?: string // 默认: '60px'
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-footer height="40px">
    <!-- 默认插槽: 自定义默认内容 -->
  </el-footer>
</template>
```

---

## 6. ElRow 行

栅格化系统的行容器。

### 6.1 Props

```TypeScript
interface RowProps {
    // 栅格间隔
    gutter?: number // 默认: 0
    // flex 布局下的水平排列方式
    justify?: 'start' | 'end' | 'center' | 'space-around' | 'space-between' | 'space-evenly' // 默认: 'start'
    // flex 布局下的垂直排列方式
    align?: 'top' | 'middle' | 'bottom'
    // 自定义元素标签
    tag?: string // 默认: 'div'
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-row :gutter="20">
    <!-- 默认插槽: 子标签 ElCol -->
    <el-col :span="12">左侧内容</el-col>
    <el-col :span="12">右侧内容</el-col>
  </el-row>
</template>
```

---

## 7. ElCol 列

栅格化系统的列容器。

### 7.1 Props

```TypeScript
interface ColProps {
    // 栅格占据的列数
    span?: number // 默认: 24
    // 栅格左侧的间隔格数
    offset?: number // 默认: 0
    // 栅格向右移动格数
    push?: number // 默认: 0
    // 栅格向左移动格数
    pull?: number // 默认: 0
    // <768px 响应式栅格数或者包含属性的对象
    xs?: number | { span: number, offset: number }
    // >=768px 响应式栅格数或者包含属性的对象
    sm?: number | { span: number, offset: number }
    // >=992px 响应式栅格数或者包含属性的对象
    md?: number | { span: number, offset: number }
    // >=1200px 响应式栅格数或者包含属性的对象
    lg?: number | { span: number, offset: number }
    // >=1920px 响应式栅格数或者包含属性的对象
    xl?: number | { span: number, offset: number }
    // 自定义元素标签
    tag?: string // 默认: 'div'
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <el-col :span="12" :offset="6">
    <!-- 默认插槽: 自定义默认内容 -->
  </el-col>
</template>
```

---

## 8. ElConfigProvider 全局配置

用于全局配置 Element Plus,如国际化、尺寸等。

### 8.1 Props

```TypeScript
interface ConfigProviderProps {
    // 翻译文本对象
    locale?: Language // 默认: en
    // 全局组件尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 全局初始 zIndex
    zIndex?: number
    // 全局组件类名前缀(需配合 $namespace 一起使用)
    namespace?: string // 默认: 'el'
    // 按钮全局配置
    button?: { autoInsertSpace?: boolean }
    // 消息全局配置
    message?: { max?: number }
    // 实验性功能配置
    experimentalFeatures?: object
}
```

### 8.2 Slots与样式展示

```HTML
<template>
  <el-config-provider :locale="zhCn" size="default">
    <!-- 默认插槽: 自定义默认内容 -->
    <App />
  </el-config-provider>
</template>
```

---

## 使用示例

```vue
<template>
  <el-config-provider :locale="zhCn" size="default">
    <el-container>
      <el-header height="64px">
        <!-- 顶部导航 -->
      </el-header>
      <el-container>
        <el-aside width="200px">
          <!-- 侧边栏 -->
        </el-aside>
        <el-main>
          <el-row :gutter="20">
            <el-col :span="12">
              <!-- 左侧内容 -->
            </el-col>
            <el-col :span="12">
              <!-- 右侧内容 -->
            </el-col>
          </el-row>
        </el-main>
      </el-container>
      <el-footer height="40px">
        <!-- 页脚 -->
      </el-footer>
    </el-container>
  </el-config-provider>
</template>

<script setup lang="ts">
import zhCn from 'element-plus/es/locale/lang/zh-cn'
</script>
```
