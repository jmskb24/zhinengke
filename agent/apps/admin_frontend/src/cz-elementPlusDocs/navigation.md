# Element Plus 导航组件 (Navigation) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElMenu 菜单

为网站提供导航功能的菜单。

### 1.1 Props

```TypeScript
interface MenuProps {
    // 模式
    mode?: 'horizontal' | 'vertical' // 默认: 'vertical'
    // 是否水平折叠收起菜单(仅 mode=vertical 时有效)
    collapse?: boolean // 默认: false
    // 是否省略多余的子项(仅 mode=horizontal 时生效)
    ellipsis?: boolean // 默认: true
    // 折叠图标
    ellipsisIcon?: string | Component // 默认: MoreFilled
    // 弹出层偏移距离
    popperOffset?: number // 默认: 6
    // 菜单的背景颜色(十六进制,已废弃,使用 --bg-color)
    backgroundColor?: string // 默认: '#ffffff'
    // 文字颜色(十六进制,已废弃,使用 --text-color)
    textColor?: string // 默认: '#303133'
    // 活跃文字颜色(十六进制,已废弃,使用 --active-color)
    activeTextColor?: string // 默认: '#409eff'
    // 页面加载时默认激活菜单的 index
    defaultActive?: string
    // 默认打开的 sub-menu 的 index 数组
    defaultOpeneds?: string[]
    // 是否只保持一个子菜单的展开
    uniqueOpened?: boolean // 默认: false
    // 子菜单打开的触发方式(仅 mode=horizontal 时有效)
    menuTrigger?: 'hover' | 'click' // 默认: 'hover'
    // 是否使用 vue-router 模式(启用后以 index 作为 path 进行路由跳转)
    router?: boolean // 默认: false
    // 是否开启折叠动画
    collapseTransition?: boolean // 默认: true
    // Tooltip 主题
    popperEffect?: 'dark' | 'light' // 默认: 'dark'
    // 是否在点击菜单外部时收起菜单
    closeOnClickOutside?: boolean // 默认: false
    // 弹出层的自定义类名
    popperClass?: string
    // 菜单出现的延迟
    showTimeout?: number // 默认: 300
    // 菜单消失的延迟
    hideTimeout?: number // 默认: 300
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-menu default-active="1" mode="vertical">
    <!-- 默认插槽: 子标签 ElSubMenu / ElMenuItem / ElMenuItemGroup -->
    <el-menu-item index="1">首页</el-menu-item>
    <el-sub-menu index="2">
      <template #title>工作台</template>
      <el-menu-item index="2-1">选项1</el-menu-item>
      <el-menu-item index="2-2">选项2</el-menu-item>
    </el-sub-menu>
  </el-menu>
</template>
```

### 1.3 Events

```TypeScript
interface MenuEvents {
    // 菜单项被选中时触发
    select: (index: string, indexPath: string[], item: MenuItemRegistered, routeResult?: Promise<void>) => void
    // sub-menu 展开时触发
    open: (index: string, indexPath: string[]) => void
    // sub-menu 收起时触发
    close: (index: string, indexPath: string[]) => void
}
```

### 1.4 Exposes

```TypeScript
/**
 * ElMenu 对外暴露的属性/方法类型定义
 */
interface MenuExpose {
    /** 展开指定 sub-menu */
    open: (index: string) => void
    /** 收起指定 sub-menu */
    close: (index: string) => void
}
```

---

## 2. ElSubMenu 子菜单

### 2.1 Props

```TypeScript
interface SubMenuProps {
    // 唯一标志
    index?: string
    // 弹出菜单的自定义类名
    popperClass?: string
    // 菜单出现的延迟(毫秒)
    showTimeout?: number // 默认: 300
    // 菜单消失的延迟(毫秒)
    hideTimeout?: number // 默认: 300
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否将弹出菜单插入至 body(已废弃,使用 teleported)
    popperAppendToBody?: boolean
    // 弹出菜单是否 teleport 到 body
    teleported?: boolean
    // 弹出层偏移量
    popperOffset?: number // 默认: 6
    // 打开状态下的图标
    expandCloseIcon?: string | Component
    // 关闭状态下的图标
    expandOpenIcon?: string | Component
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-sub-menu index="1">
    <template #title>导航菜单</template>
    <!-- 默认插槽: 自定义默认内容 -->
    <el-menu-item index="1-1">选项1</el-menu-item>
    <el-menu-item index="1-2">选项2</el-menu-item>
  </el-sub-menu>
</template>
```

---

## 3. ElMenuItem 菜单项

### 3.1 Props

```TypeScript
interface MenuItemProps {
    // 唯一标志(必填)
    index?: string | null // 默认: null
    // Vue Router 路径对象
    route?: string | object
    // 是否禁用
    disabled?: boolean // 默认: false
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-menu-item index="1">
    <!-- 默认插槽: 自定义默认内容 -->
    <template #title>菜单项标题</template>
  </el-menu-item>
</template>
```

### 3.3 Events

```TypeScript
interface MenuItemEvents {
    // 菜单项点击时触发
    click: (el: MenuItem) => void
}
```

---

## 4. ElMenuItemGroup 菜单项分组

### 4.1 Props

```TypeScript
interface MenuItemGroupProps {
    // 分组标题
    title?: string
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <el-menu-item-group>
    <template #title>分组标题</template>
    <!-- 默认插槽: 自定义默认内容 -->
    <el-menu-item index="1">选项1</el-menu-item>
  </el-menu-item-group>
</template>
```

---

## 5. ElBreadcrumb 面包屑

显示当前页面的路径,快速返回上一级页面。

### 5.1 Props

```TypeScript
interface BreadcrumbProps {
    // 分隔符
    separator?: string // 默认: '/'
    // 图标分隔符
    separatorIcon?: string | Component
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-breadcrumb separator="/">
    <!-- 默认插槽: 子标签 ElBreadcrumbItem -->
    <el-breadcrumb-item :to="{ path: '/' }">首页</el-breadcrumb-item>
    <el-breadcrumb-item>活动管理</el-breadcrumb-item>
    <el-breadcrumb-item>活动列表</el-breadcrumb-item>
  </el-breadcrumb>
</template>
```

---

## 6. ElBreadcrumbItem 面包屑项

### 6.1 Props

```TypeScript
interface BreadcrumbItemProps {
    // 路由跳转目标(同 vue-router 的 to)
    to?: string | object
    // 是否在当前 history 记录中进行替换
    replace?: boolean // 默认: false
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-breadcrumb-item :to="{ path: '/' }">
    <!-- 默认插槽: 自定义默认内容 -->
    首页
  </el-breadcrumb-item>
</template>
```

---

## 7. ElDropdown 下拉菜单

将动作或菜单折叠到下拉菜单中。

### 7.1 Props

```TypeScript
interface DropdownProps {
    // 菜单按钮类型(同 Button type,需配合 split-button 使用)
    type?: string
    // 菜单尺寸(split-button 模式下生效)
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 菜单最大高度
    maxHeight?: string | number
    // 是否呈现为按钮组
    splitButton?: boolean // 默认: false
    // 是否禁用
    disabled?: boolean // 默认: false
    // 菜单弹出位置
    placement?: 'top' | 'top-start' | 'top-end' | 'bottom' | 'bottom-start' | 'bottom-end' // 默认: 'bottom'
    // 触发下拉方式
    trigger?: 'hover' | 'click' | 'contextmenu' // 默认: 'hover'
    // 是否在点击菜单项后隐藏菜单
    hideOnClick?: boolean // 默认: true
    // 展开下拉菜单的延时(毫秒)
    showTimeout?: number // 默认: 150
    // 收起下拉菜单的延时(毫秒)
    hideTimeout?: number // 默认: 150
    // ARIA 角色
    role?: string // 默认: 'menu'
    // Tab 的 tabindex
    tabindex?: number | string // 默认: 0
    // 自定义浮层类名
    popperClass?: string
    // popper.js 参数
    popperOptions?: object
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <el-dropdown>
    <!-- 默认插槽: 触发下拉菜单的内容(注意: 必须是一个元素或组件来接受 trigger 事件) -->
    <span>下拉菜单<el-icon><arrow-down /></el-icon></span>
    <template #dropdown>
      <!-- dropdown 插槽: 下拉菜单内容(通常为 el-dropdown-menu) -->
      <el-dropdown-menu>
        <el-dropdown-item>黄金糕</el-dropdown-item>
        <el-dropdown-item>狮子头</el-dropdown-item>
      </el-dropdown-menu>
    </template>
  </el-dropdown>
</template>
```

### 7.3 Events

```TypeScript
interface DropdownEvents {
    // split-button 为 true 时,点击左侧按钮触发
    click: () => void
    // 点击菜单项触发(dropdown-item 的 command 值)
    command: (...args: any[]) => void
    // 下拉菜单出现/消失时触发
    visibleChange: (visible: boolean) => void
}
```

### 7.4 Exposes

```TypeScript
/**
 * ElDropdown 对外暴露的属性/方法类型定义
 */
interface DropdownExpose {
    /** 打开下拉菜单 */
    handleOpen: () => void
    /** 关闭下拉菜单 */
    handleClose: () => void
}
```

---

## 8. ElDropdownMenu 下拉菜单容器

### 8.1 Slots与样式展示

```HTML
<template>
  <el-dropdown-menu>
    <!-- 默认插槽: 子标签 ElDropdownItem -->
    <el-dropdown-item>选项1</el-dropdown-item>
    <el-dropdown-item>选项2</el-dropdown-item>
  </el-dropdown-menu>
</template>
```

---

## 9. ElDropdownItem 下拉菜单项

### 9.1 Props

```TypeScript
interface DropdownItemProps {
    // 指令(点击时传给 Dropdown 的 command 回调)
    command?: string | number | object
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否显示分隔符
    divided?: boolean // 默认: false
    // 图标
    icon?: string | Component
}
```

### 9.2 Slots与样式展示

```HTML
<template>
  <el-dropdown-item command="edit" :icon="Edit">
    <!-- 默认插槽: 自定义默认内容 -->
    编辑
  </el-dropdown-item>
</template>
```

---

## 10. ElSteps 步骤条

引导用户按照流程完成任务的分步导航条。

### 10.1 Props

```TypeScript
interface StepsProps {
    // 每个 step 的间距(不填则自适应)
    space?: number | string
    // 显示方向
    direction?: 'vertical' | 'horizontal' // 默认: 'horizontal'
    // 设置当前激活步骤(从 0 开始)
    active?: number // 默认: 0
    // 当前步骤的状态
    processStatus?: 'wait' | 'process' | 'finish' | 'error' | 'success' // 默认: 'process'
    // 结束步骤的状态
    finishStatus?: 'wait' | 'process' | 'finish' | 'error' | 'success' // 默认: 'finish'
    // 进行居中对齐
    alignCenter?: boolean // 默认: false
    // 是否应用简洁风格
    simple?: boolean // 默认: false
}
```

### 10.2 Slots与样式展示

```HTML
<template>
  <el-steps :active="1" finish-status="success">
    <!-- 默认插槽: 子标签 ElStep -->
    <el-step title="步骤 1" />
    <el-step title="步骤 2" />
    <el-step title="步骤 3" />
  </el-steps>
</template>
```

---

## 11. ElStep 步骤

### 11.1 Props

```TypeScript
interface StepProps {
    // 标题
    title?: string
    // 描述文案
    description?: string
    // 自定义图标
    icon?: string | Component
    // 设置当前步骤的状态(不设置则根据 Steps 推断)
    status?: 'wait' | 'process' | 'finish' | 'error' | 'success'
}
```

### 11.2 Slots与样式展示

```HTML
<template>
  <el-step title="步骤 1" description="这是描述">
    <template #icon>
      <!-- icon 插槽: 自定义图标 -->
      <el-icon><Edit /></el-icon>
    </template>
    <template #title>
      <!-- title 插槽: 自定义标题 -->
      自定义标题
    </template>
    <template #description>
      <!-- description 插槽: 自定义描述文案 -->
      自定义描述
    </template>
  </el-step>
</template>
```

---

## 12. ElAffix 固钉

将页面元素固定在特定可视区域。

### 12.1 Props

```TypeScript
interface AffixProps {
    // 偏移距离
    offset?: number // 默认: 0
    // 固钉位置
    position?: 'top' | 'bottom' // 默认: 'top'
    // 指定容器(CSS 选择器)
    target?: string
    // 固钉的 z-index
    zIndex?: number // 默认: 100
}
```

### 12.2 Slots与样式展示

```HTML
<template>
  <el-affix :offset="120">
    <!-- 默认插槽: 自定义默认内容 -->
    <el-button type="primary">固定在距离顶部 120px 的位置</el-button>
  </el-affix>
</template>
```

### 12.3 Events

```TypeScript
interface AffixEvents {
    // 固钉状态改变时触发
    change: (fixed: boolean) => void
    // 滚动时触发
    scroll: (payload: { scrollTop: number, fixed: boolean }) => void
}
```

### 12.4 Exposes

```TypeScript
/**
 * ElAffix 对外暴露的属性/方法类型定义
 */
interface AffixExpose {
    /** 手动更新固钉状态 */
    update: () => void
    /** 手动更新根元素状态 */
    updateRoot: () => void
}
```

---

## 13. ElBacktop 回到顶部

返回页面顶部的操作按钮。

### 13.1 Props

```TypeScript
interface BacktopProps {
    // 触发滚动的对象(CSS 选择器)
    target?: string
    // 滚动高度达到此值时显示按钮
    visibilityHeight?: number | string // 默认: 200
    // 距离页面右边距
    right?: number | string // 默认: 40
    // 距离页面底部距离
    bottom?: number | string // 默认: 40
}
```

### 13.2 Slots与样式展示

```HTML
<template>
  <el-backtop :right="100" :bottom="100">
    <!-- 默认插槽: 自定义默认内容 -->
    <span>UP</span>
  </el-backtop>
</template>
```

### 13.3 Events

```TypeScript
interface BacktopEvents {
    // 点击按钮触发
    click: (event: MouseEvent) => void
}
```

---

## 14. ElAnchor 锚点

通过锚点可以快速访问当前页面的信息。

### 14.1 Props

```TypeScript
interface AnchorProps {
    // 滚动容器
    container?: string | HTMLElement | Window
    // 设置锚点滚动偏移量
    offset?: number // 默认: 0
    // 触发范围
    bound?: number // 默认: 15
    // 设置容器滚动持续时间(毫秒)
    duration?: number // 默认: 300
    // 是否显示标记
    marker?: boolean // 默认: true
    // 设置锚点类型
    type?: 'default' | 'underline' // 默认: 'default'
    // 设置锚点方向
    direction?: 'vertical' | 'horizontal' // 默认: 'vertical'
}
```

### 14.2 Slots与样式展示

```HTML
<template>
  <el-anchor :offset="80">
    <!-- 默认插槽: 子标签 ElAnchorLink -->
    <el-anchor-link href="#section1" title="第一节" />
    <el-anchor-link href="#section2" title="第二节" />
    <el-anchor-link href="#section3" title="第三节" />
  </el-anchor>
</template>
```

### 14.3 Events

```TypeScript
interface AnchorEvents {
    // 锚点发生变化时触发
    change: (href: string) => void
    // 用户点击链接时触发
    click: (event: MouseEvent, href?: string) => void
}
```

### 14.4 Exposes

```TypeScript
/**
 * ElAnchor 对外暴露的属性/方法类型定义
 */
interface AnchorExpose {
    /** 手动滚动到指定位置 */
    scrollTo: (href: string) => void
}
```

---

## 15. ElAnchorLink 锚点链接

### 15.1 Props

```TypeScript
interface AnchorLinkProps {
    // 链接文本
    title?: string
    // 链接地址
    href?: string
}
```

### 15.2 Slots与样式展示

```HTML
<template>
  <el-anchor-link href="#section1" title="第一节">
    <!-- 默认插槽: 自定义默认内容(子链接) -->
    <el-anchor-link href="#section1-1" title="第1.1节" />
    <template #title>
      <!-- title 插槽: 自定义链接文本 -->
      自定义标题
    </template>
  </el-anchor-link>
</template>
```
