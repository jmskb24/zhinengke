# Element Plus 基础组件 (Basic) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElButton 按钮

常用的操作按钮。

### 1.1 Props

```TypeScript
interface ButtonProps {
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'text'
    // 是否为朴素按钮
    plain?: boolean // 默认: false
    // 是否为文字按钮
    text?: boolean // 默认: false
    // 文字按钮是否显示背景色
    bg?: boolean // 默认: false
    // 是否为链接按钮
    link?: boolean // 默认: false
    // 是否为圆角按钮
    round?: boolean // 默认: false
    // 是否为圆形按钮
    circle?: boolean // 默认: false
    // 是否为加载中状态
    loading?: boolean // 默认: false
    // 自定义加载中图标
    loadingIcon?: string | Component // 默认: Loading
    // 是否禁用
    disabled?: boolean // 默认: false
    // 图标组件
    icon?: string | Component
    // 是否自动获取焦点
    autofocus?: boolean // 默认: false
    // 原生 type 属性
    nativeType?: 'button' | 'submit' | 'reset' // 默认: 'button'
    // 自动在两个中文字符之间插入空格
    autoInsertSpace?: boolean
    // 自定义按钮颜色(自动计算 hover 和 active 颜色)
    color?: string
    // 暗色模式(dark 模式下自动转换颜色)
    dark?: boolean // 默认: false
    // 自定义元素标签
    tag?: string | Component // 默认: 'button'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-button type="primary">
    <!-- 默认插槽: 自定义默认内容 -->
    主要按钮
  </el-button>
  <el-button :loading="true">
    <template #loading>
      <!-- loading 插槽: 自定义加载中图标 -->
      <div class="custom-loading">
        <svg class="circular" viewBox="-10, -10, 50, 50">
          <path class="path" d="M 30 15 L 28 17 M 25.61 25.61 A 15 15, 0, 0, 1, 15 30 A 15 15, 0, 1, 1, 27.99 7.5 L 15 15" style="stroke-width: 4px; fill: rgba(0, 0, 0, 0)" />
        </svg>
      </div>
    </template>
  </el-button>
  <el-button>
    <template #icon>
      <!-- icon 插槽: 自定义图标组件 -->
      <el-icon><Edit /></el-icon>
    </template>
  </el-button>
</template>
```

### 1.3 Events

```TypeScript
interface ButtonEvents {
    // 点击按钮时触发
    click: (event: MouseEvent) => void
}
```

### 1.4 Exposes

```TypeScript
/**
 * ElButton 对外暴露的属性/方法类型定义
 */
interface ButtonExpose {
    /** 按钮原生 HTML 元素 */
    ref: Ref<HTMLButtonElement>
    /** 按钮尺寸（计算属性） */
    size: ComputedRef<string>
    /** 按钮类型（计算属性） */
    type: ComputedRef<string>
    /** 按钮禁用状态（计算属性） */
    disabled: ComputedRef<boolean>
}
```

---

## 2. ElButtonGroup 按钮组

以按钮组的方式出现，常用于多项类似操作。

### 2.1 Props

```TypeScript
interface ButtonGroupProps {
    // 用于控制组内按钮的尺寸
    size?: 'large' | 'default' | 'small'
    // 用于控制组内按钮的类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-button-group>
    <!-- 默认插槽: 子标签 ElButton -->
    <el-button type="primary">上一页</el-button>
    <el-button type="primary">下一页</el-button>
  </el-button-group>
</template>
```

---

## 3. ElLink 链接

文字超链接。

### 3.1 Props

```TypeScript
interface LinkProps {
    // 类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'default' // 默认: 'default'
    // 是否下划线
    underline?: boolean // 默认: true
    // 是否禁用
    disabled?: boolean // 默认: false
    // 原生 href 属性
    href?: string
    // 原生 target 属性
    target?: '_blank' | '_parent' | '_self' | '_top' // 默认: '_self'
    // 图标组件
    icon?: string | Component
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-link type="primary" href="https://element-plus.org" target="_blank">
    <!-- 默认插槽: 自定义默认内容 -->
    Element Plus
    <template #icon>
      <!-- icon 插槽: 自定义图标组件 -->
    </template>
  </el-link>
</template>
```

### 3.3 Events

```TypeScript
interface LinkEvents {
    // 点击时触发
    click: (event: MouseEvent) => void
}
```

---

## 4. ElText 文本

用于显示各种样式的文本。

### 4.1 Props

```TypeScript
interface TextProps {
    // 类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info'
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 是否显示省略号
    truncated?: boolean // 默认: false
    // 最大显示行数(超出部分用省略号代替)
    lineClamp?: string | number
    // 自定义元素标签
    tag?: string // 默认: 'span'
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <el-text type="primary" size="large">
    <!-- 默认插槽: 默认内容 -->
    这是一段文字
  </el-text>
</template>
```

---

## 5. ElIcon 图标

Element Plus 提供了一套常用的图标集合。

### 5.1 Props

```TypeScript
interface IconProps {
    // 图标颜色
    color?: string // 默认: 'inherit'
    // 图标大小(svg 的 width 和 height)
    size?: number | string // 默认: 'inherit'
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-icon :size="20" color="#409eff">
    <!-- 默认插槽: 自定义默认内容(通常为图标 SVG 组件) -->
    <Edit />
  </el-icon>
</template>
```

---

## 6. ElScrollbar 滚动条

用于替换浏览器原生滚动条。

### 6.1 Props

```TypeScript
interface ScrollbarProps {
    // 滚动条容器高度
    height?: string | number
    // 滚动条容器最大高度
    maxHeight?: string | number
    // 是否使用原生滚动条样式
    native?: boolean // 默认: false
    // 包裹层自定义样式
    wrapStyle?: string | CSSProperties
    // 包裹层自定义类名
    wrapClass?: string
    // 视图自定义样式
    viewStyle?: string | CSSProperties
    // 视图自定义类名
    viewClass?: string
    // 不响应容器尺寸变化(如使用时容器尺寸不会变化,可优化性能)
    noresize?: boolean // 默认: false
    // 视图的元素标签
    tag?: string // 默认: 'div'
    // 滚动条是否总是显示
    always?: boolean // 默认: false
    // 滚动条最小尺寸
    minSize?: number // 默认: 20
    // 视图 id
    id?: string
    // 视图 ARIA role
    role?: string
    // 视图 aria-label
    ariaLabel?: string
    // 视图 aria-orientation
    ariaOrientation?: 'horizontal' | 'vertical'
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-scrollbar height="400px">
    <!-- 默认插槽: 自定义默认内容 -->
    <p v-for="item in 20" :key="item">{{ item }}</p>
  </el-scrollbar>
</template>
```

### 6.3 Events

```TypeScript
interface ScrollbarEvents {
    // 滚动时触发
    scroll: (payload: { scrollTop: number, scrollLeft: number }) => void
}
```

### 6.4 Exposes

```TypeScript
/**
 * ElScrollbar 对外暴露的属性/方法类型定义
 */
interface ScrollbarExpose {
    /** 触发滚动事件 */
    handleScroll: () => void
    /** 滚动到一组特定坐标 */
    scrollTo: (options: ScrollToOptions | number, yCoord?: number) => void
    /** 设置滚动条到顶部的距离 */
    setScrollTop: (scrollTop: number) => void
    /** 设置滚动条到左边的距离 */
    setScrollLeft: (scrollLeft: number) => void
    /** 手动更新滚动条状态 */
    update: () => void
    /** 滚动条包裹的 ref 对象 */
    wrapRef: Ref<HTMLDivElement>
}
```

---

## 7. ElSpace 间距

给组件之间提供统一的间距。

### 7.1 Props

```TypeScript
interface SpaceProps {
    // 对齐方式(参考 CSS align-items)
    alignment?: string // 默认: 'center'
    // 自定义类名
    class?: string | Array | Object
    // 排列方向
    direction?: 'vertical' | 'horizontal' // 默认: 'horizontal'
    // 给 space-items 的类名前缀
    prefixCls?: string // 默认: 'el-space'
    // 额外样式
    style?: string | Array | CSSProperties
    // 间隔符
    spacer?: string | VNode
    // 间距大小
    size?: 'large' | 'default' | 'small' | number | [number, number] // 默认: 'small'
    // 是否自动折行
    wrap?: boolean // 默认: false
    // 子元素是否填充父容器
    fill?: boolean // 默认: false
    // 填充父容器的比例
    fillRatio?: number // 默认: 100
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <el-space wrap>
    <!-- 默认插槽: 需要添加间隔的内容 -->
    <el-button>按钮1</el-button>
    <el-button>按钮2</el-button>
    <el-button>按钮3</el-button>
  </el-space>
</template>
```

---

## 8. ElDivider 分割线

区隔内容的分割线。

### 8.1 Props

```TypeScript
interface DividerProps {
    // 方向
    direction?: 'horizontal' | 'vertical' // 默认: 'horizontal'
    // 分隔符样式(参考 CSS border-style)
    borderStyle?: string // 默认: 'solid'
    // 文案位置(仅 horizontal 时有效)
    contentPosition?: 'left' | 'center' | 'right' // 默认: 'center'
}
```

### 8.2 Slots与样式展示

```HTML
<template>
  <el-divider content-position="left">
    <!-- 默认插槽: 自定义分割线内容(仅 horizontal 方向) -->
    左侧文案
  </el-divider>
</template>
```

---

## 9. ElTag 标签

用于标记和选择。

### 9.1 Props

```TypeScript
interface TagProps {
    // 类型
    type?: 'success' | 'info' | 'warning' | 'danger' | 'primary' // 默认: 'primary'
    // 是否可关闭
    closable?: boolean // 默认: false
    // 是否禁用渐变动画
    disableTransitions?: boolean // 默认: false
    // 是否有边框描边
    hit?: boolean // 默认: false
    // 背景色
    color?: string
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 主题
    effect?: 'dark' | 'light' | 'plain' // 默认: 'light'
    // 是否为圆形标签
    round?: boolean // 默认: false
}
```

### 9.2 Slots与样式展示

```HTML
<template>
  <el-tag type="success" closable>
    <!-- 默认插槽: 自定义默认内容 -->
    标签一
  </el-tag>
</template>
```

### 9.3 Events

```TypeScript
interface TagEvents {
    // 点击标签时触发
    click: (event: MouseEvent) => void
    // 关闭标签时触发
    close: () => void
}
```

---

## 10. ElBadge 徽章

出现在按钮、图标旁的数字或状态标记。

### 10.1 Props

```TypeScript
interface BadgeProps {
    // 显示值
    value?: string | number
    // 最大值(超过后显示 {max}+,仅 value 为 Number 时有效)
    max?: number // 默认: 99
    // 是否显示小圆点
    isDot?: boolean // 默认: false
    // 是否隐藏 Badge
    hidden?: boolean // 默认: false
    // Badge 类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info' // 默认: 'danger'
    // 值为零时是否显示 Badge
    showZero?: boolean // 默认: true
    // 自定义背景颜色
    color?: string
    // 自定义 badge 样式
    badgeStyle?: CSSProperties
    // 自定义 badge 类名
    badgeClass?: string
    // badge 偏移量
    offset?: [number, number]
}
```

### 10.2 Slots与样式展示

```HTML
<template>
  <el-badge :value="12" class="item">
    <!-- 默认插槽: 自定义默认内容 -->
    <el-button>评论</el-button>
  </el-badge>
</template>
```

---

## 11. ElAvatar 头像

用图标、图片或字符的形式展示用户或事物信息。

### 11.1 Props

```TypeScript
interface AvatarProps {
    // 使用图标 Avatar
    icon?: string | Component
    // Avatar 尺寸
    size?: number | 'large' | 'default' | 'small' // 默认: 'default'
    // Avatar 形状
    shape?: 'circle' | 'square' // 默认: 'circle'
    // 图片 Avatar 的资源地址
    src?: string
    // 以逗号分隔的图片 URL 列表
    srcSet?: string
    // 图片 Avatar 的原生 alt 属性
    alt?: string
    // 图片如何适应容器
    fit?: 'fill' | 'contain' | 'cover' | 'none' | 'scale-down' // 默认: 'cover'
}
```

### 11.2 Slots与样式展示

```HTML
<template>
  <el-avatar :size="50" src="https://example.com/avatar.jpg">
    <!-- 默认插槽: 自定义头像展示内容 -->
    User
  </el-avatar>
</template>
```

### 11.3 Events

```TypeScript
interface AvatarEvents {
    // 图片加载失败时触发
    error: (event: Event) => void
}
```

---

## 12. ElProgress 进度条

用于展示操作进度。

### 12.1 Props

```TypeScript
interface ProgressProps {
    // 百分比
    percentage?: number // 默认: 0
    // 进度条类型
    type?: 'line' | 'circle' | 'dashboard' // 默认: 'line'
    // 进度条的宽度
    strokeWidth?: number // 默认: 6
    // 进度条显示文字内置在进度条内(仅 type=line)
    textInside?: boolean // 默认: false
    // 进度条当前状态
    status?: 'success' | 'exception' | 'warning'
    // 是否为动画进度条
    indeterminate?: boolean // 默认: false
    // 动画持续时间(秒)
    duration?: number // 默认: 3
    // 进度条背景色(覆盖 status)
    color?: string | Function | Array
    // 环形进度条画布宽度(仅 type=circle/dashboard)
    width?: number // 默认: 126
    // 是否显示进度条文字内容
    showText?: boolean // 默认: true
    // circle/dashboard 类型路径两端的形状
    strokeLinecap?: 'butt' | 'round' | 'square' // 默认: 'round'
    // 指定进度条文字内容
    format?: (percentage: number) => string
    // 是否添加条纹(仅 type=line)
    striped?: boolean // 默认: false
    // 条纹是否流动(仅 striped=true)
    stripedFlow?: boolean // 默认: false
}
```

### 12.2 Slots与样式展示

```HTML
<template>
  <el-progress :percentage="50" status="success">
    <template #default="{ percentage }">
      <!-- default 插槽: 自定义进度条文字内容 -->
      <span>{{ percentage }}%</span>
    </template>
  </el-progress>
</template>
```

---

## 13. ElTimeline 时间线

可视化地呈现时间流信息。

### 13.1 Slots与样式展示

```HTML
<template>
  <el-timeline>
    <!-- 默认插槽: 子标签 ElTimelineItem -->
    <el-timeline-item timestamp="2021/4/12" placement="top">
      更新了 GitHub 模板
    </el-timeline-item>
    <el-timeline-item timestamp="2021/4/3" placement="top">
      提交了代码
    </el-timeline-item>
  </el-timeline>
</template>
```

---

## 14. ElTimelineItem 时间线项

### 14.1 Props

```TypeScript
interface TimelineItemProps {
    // 时间戳
    timestamp?: string
    // 是否隐藏时间戳
    hideTimestamp?: boolean // 默认: false
    // 是否垂直居中
    center?: boolean // 默认: false
    // 时间戳位置
    placement?: 'top' | 'bottom' // 默认: 'bottom'
    // 节点类型
    type?: 'primary' | 'success' | 'warning' | 'danger' | 'info'
    // 节点颜色
    color?: string
    // 节点尺寸
    size?: 'normal' | 'large' // 默认: 'normal'
    // 自定义图标
    icon?: string | Component
    // 是否空心点
    hollow?: boolean // 默认: false
}
```

### 14.2 Slots与样式展示

```HTML
<template>
  <el-timeline-item timestamp="2021/4/12" type="primary">
    <!-- 默认插槽: 自定义默认内容 -->
    <h4>更新了 GitHub 模板</h4>
    <template #dot>
      <!-- dot 插槽: 自定义节点 -->
      <el-icon><MoreFilled /></el-icon>
    </template>
  </el-timeline-item>
</template>
```
