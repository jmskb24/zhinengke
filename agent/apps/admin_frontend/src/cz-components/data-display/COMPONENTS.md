# data-display - 数据展示类组件说明文档

本分组包含 5 个数据展示组件，用于数字动画、字典标签、图表、关键字高亮和 Markdown 渲染。

---

## 1. CountTo 数字动画

数字滚动动画组件，支持自定义缓动函数、分隔符和前后缀。

### 1.1 Props

```TypeScript
interface CountToProps {
    // 起始值
    startVal?: number // 默认: 0
    // 目标值
    endVal?: number // 默认: 2021
    // 动画时长（毫秒）
    duration?: number // 默认: 3000
    // 是否自动播放
    autoplay?: boolean // 默认: true
    // 小数位数（必须 >= 0）
    decimals?: number // 默认: 0
    // 小数分隔符
    decimal?: string // 默认: '.'
    // 千位分隔符
    separator?: string // 默认: ','
    // 数字前缀
    prefix?: string // 默认: ''
    // 数字后缀
    suffix?: string // 默认: ''
    // 是否使用缓动动画
    useEasing?: boolean // 默认: true
    // 自定义缓动函数
    easingFn?: (t: number, b: number, c: number, d: number) => number
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <CountTo :startVal="0" :endVal="99999" :duration="3000" separator="," prefix="¥" />
</template>
```

### 1.3 Events

```TypeScript
interface CountToEvents {
    // 组件挂载时触发
    mounted: () => void
    // 动画完成时触发
    callback: () => void
}
```

### 1.4 Exposes

```TypeScript
interface CountToExpose {
    /** 暂停/恢复动画 */
    pauseResume: () => void
    /** 重置动画到起始值 */
    reset: () => void
    /** 开始/重新开始动画 */
    start: () => void
    /** 暂停动画 */
    pause: () => void
}
```

---

## 2. DictTag 字典标签

根据字典类型将值渲染为 Element Plus Tag 标签，支持多值和自定义颜色。

### 2.1 Props

```TypeScript
interface DictTagProps {
    // 字典类型（必填）
    type: string
    // 要展示的值（必填），支持多种类型
    value: string | number | boolean | any[]
    // 字符串值的分隔符
    separator?: string // 默认: ','
    // 标签之间的间距
    gutter?: string // 默认: '5px'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <!-- 单个值 -->
  <DictTag type="system_user_sex" :value="1" />
  <!-- 多个值（逗号分隔） -->
  <DictTag type="system_role_type" value="1,2,3" separator="," />
  <!-- 数组值 -->
  <DictTag type="system_role_type" :value="[1, 2]" />
</template>
```

---

## 3. Echart 图表

基于 ECharts 的图表组件，支持所有图表类型、暗色主题自动切换和响应式调整。

### 3.1 Props

```TypeScript
interface EchartProps {
    // ECharts 配置对象（必填）
    options: EChartsOption
    // 图表宽度（数字为 px，字符串含单位）
    width?: number | string // 默认: ''
    // 图表高度
    height?: number | string // 默认: '500px'
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <Echart :options="chartOptions" height="400px" />
</template>

<script setup lang="ts">
const chartOptions = reactive({
  xAxis: { type: 'category', data: ['Mon', 'Tue', 'Wed'] },
  yAxis: { type: 'value' },
  series: [{ data: [120, 200, 150], type: 'bar' }]
})
</script>
```

---

## 4. Highlight 关键字高亮

在文本内容中高亮显示指定关键字，支持点击事件。

### 4.1 Props

```TypeScript
interface HighlightProps {
    // 包裹元素的 HTML 标签
    tag?: string // 默认: 'span'
    // 需要高亮的关键字数组
    keys?: string[] // 默认: []
    // 高亮颜色
    color?: string // 默认: 'var(--el-color-primary)'
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <Highlight
    :keys="['重要', '关键']"
    color="#f56c6c"
    @click="handleKeyClick"
  >
    <!-- 默认插槽: 需要高亮处理的文本内容 -->
    这是一段包含重要信息和关键内容的文本。
  </Highlight>
</template>
```

### 4.3 Events

```TypeScript
interface HighlightEvents {
    // 点击高亮关键字时触发
    click: (key: string) => void
}
```

---

## 5. MarkdownView Markdown 渲染

基于 markdown-it 的 Markdown 内容渲染组件，集成代码语法高亮和复制功能。

### 5.1 Props

```TypeScript
interface MarkdownViewProps {
    // Markdown 内容（必填）
    content: string
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <MarkdownView :content="markdownText" />
</template>
```
