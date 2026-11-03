# Element Plus 反馈组件 (Feedback) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElAlert 提示

用于页面中展示重要的提示信息。

### 1.1 Props

```TypeScript
interface AlertProps {
    // Alert 标题
    title?: string
    // Alert 类型
    type?: 'success' | 'warning' | 'info' | 'error' // 默认: 'info'
    // 描述性文本
    description?: string
    // 是否可关闭
    closable?: boolean // 默认: true
    // 文字是否居中
    center?: boolean // 默认: false
    // 自定义关闭按钮文本
    closeText?: string
    // 是否显示类型图标
    showIcon?: boolean // 默认: false
    // 主题样式
    effect?: 'light' | 'dark' // 默认: 'light'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-alert title="成功提示" type="success" show-icon>
    <!-- 默认插槽: Alert 描述内容 -->
    <p>这是一段描述信息</p>
    <template #title>
      <!-- title 插槽: Alert 标题内容 -->
      自定义标题
    </template>
  </el-alert>
</template>
```

### 1.3 Events

```TypeScript
interface AlertEvents {
    // 关闭 Alert 时触发
    close: () => void
}
```

---

## 2. ElDialog 对话框

在保留当前页面状态的情况下,告知用户并承载相关操作。

### 2.1 Props

```TypeScript
interface DialogProps {
    // 是否显示 Dialog(支持 v-model)
    modelValue?: boolean
    // 标题(也可通过 #header 插槽传入)
    title?: string
    // 宽度
    width?: string | number // 默认: '50%'
    // 是否为全屏 Dialog
    fullscreen?: boolean // 默认: false
    // Dialog CSS 中的 margin-top 值
    top?: string // 默认: '15vh'
    // 是否需要遮罩层
    modal?: boolean // 默认: true
    // 遮罩的自定义类名
    modalClass?: string
    // Dialog 是否插入至 body 元素(嵌套 Dialog 时必须为 true)
    appendToBody?: boolean // 默认: false
    // Dialog 挂载的目标
    appendTo?: string // 默认: 'body'
    // 是否在 Dialog 出现时将 body 滚动锁定
    lockScroll?: boolean // 默认: true
    // Dialog 的自定义类名(已废弃,使用 class)
    customClass?: string
    // Dialog 打开的延迟时间(毫秒)
    openDelay?: number // 默认: 0
    // Dialog 关闭的延迟时间(毫秒)
    closeDelay?: number // 默认: 0
    // 是否可以通过点击 modal 关闭 Dialog
    closeOnClickModal?: boolean // 默认: true
    // 是否可以通过按 ESC 关闭 Dialog
    closeOnPressEscape?: boolean // 默认: true
    // 是否显示关闭按钮
    showClose?: boolean // 默认: true
    // 关闭前的回调(会暂停 Dialog 的关闭)
    beforeClose?: (done: () => void) => void
    // 是否可以拖拽
    draggable?: boolean // 默认: false
    // 是否可拖拽溢出视口
    overflow?: boolean // 默认: false
    // 是否让 Header 和 Footer 内容居中
    center?: boolean // 默认: false
    // 是否水平垂直对齐对话框
    alignCenter?: boolean // 默认: false
    // 关闭时销毁 Dialog 中的元素
    destroyOnClose?: boolean // 默认: false
    // 自定义关闭图标
    closeIcon?: string | Component // 默认: Close
    // 和原生的 CSS 的 z-index 相同
    zIndex?: number
    // header 的 aria-level 属性
    headerAriaLevel?: string // 默认: '2'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-dialog v-model="dialogVisible" title="提示" width="500">
    <!-- 默认插槽: Dialog 的内容 -->
    <span>这是一段信息</span>
    <template #header="{ close, titleId, titleClass }">
      <!-- header 插槽: Dialog 标题区的内容 -->
      <h4 :id="titleId" :class="titleClass">自定义标题</h4>
    </template>
    <template #footer>
      <!-- footer 插槽: Dialog 按钮操作区的内容 -->
      <el-button @click="dialogVisible = false">取 消</el-button>
      <el-button type="primary" @click="dialogVisible = false">确 定</el-button>
    </template>
  </el-dialog>
</template>
```

### 2.3 Events

```TypeScript
interface DialogEvents {
    // Dialog 打开的回调
    open: () => void
    // Dialog 打开动画结束时的回调
    opened: () => void
    // Dialog 关闭的回调
    close: () => void
    // Dialog 关闭动画结束时的回调
    closed: () => void
    // Dialog 打开后自动聚焦时触发
    openAutoFocus: () => void
    // Dialog 关闭后自动聚焦时触发
    closeAutoFocus: () => void
}
```

---

## 3. ElDrawer 抽屉

从屏幕边缘滑出的浮层面板。

### 3.1 Props

```TypeScript
interface DrawerProps {
    // 是否显示 Drawer(支持 v-model)
    modelValue?: boolean // 默认: false
    // 是否插入至 body 元素
    appendToBody?: boolean // 默认: false
    // Drawer 挂载的目标
    appendTo?: string // 默认: 'body'
    // 是否在出现时将 body 滚动锁定
    lockScroll?: boolean // 默认: true
    // 关闭前的回调
    beforeClose?: (done: () => void) => void
    // 是否可以通过点击 modal 关闭
    closeOnClickModal?: boolean // 默认: true
    // 是否可以通过按 ESC 关闭
    closeOnPressEscape?: boolean // 默认: true
    // 打开的延时(毫秒)
    openDelay?: number // 默认: 0
    // 关闭的延时(毫秒)
    closeDelay?: number // 默认: 0
    // Drawer 的自定义类名(已废弃,使用 class)
    customClass?: string
    // 是否在关闭之后将子元素全部销毁
    destroyOnClose?: boolean // 默认: false
    // 是否需要遮罩层
    modal?: boolean // 默认: true
    // 遮罩层的自定义类名
    modalClass?: string
    // 打开方向
    direction?: 'rtl' | 'ltr' | 'ttb' | 'btt' // 默认: 'rtl'
    // 是否显示关闭按钮
    showClose?: boolean // 默认: true
    // 窗体的大小
    size?: number | string // 默认: '30%'
    // 标题(也可通过 #header 插槽设置)
    title?: string
    // 是否显示标题栏
    withHeader?: boolean // 默认: true
    // z-index
    zIndex?: number
    // header 的 aria-level 属性
    headerAriaLevel?: string // 默认: '2'
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-drawer v-model="drawerVisible" title="标题" direction="rtl" size="30%">
    <!-- 默认插槽: Drawer 内容 -->
    <span>内容区域</span>
    <template #header="{ close, titleId, titleClass }">
      <!-- header 插槽: Drawer 标题区 -->
      <h4 :id="titleId" :class="titleClass">自定义标题</h4>
    </template>
    <template #footer>
      <!-- footer 插槽: Drawer 页脚区域 -->
      <el-button @click="drawerVisible = false">取消</el-button>
      <el-button type="primary">确定</el-button>
    </template>
  </el-drawer>
</template>
```

### 3.3 Events

```TypeScript
interface DrawerEvents {
    // 打开的回调
    open: () => void
    // 打开动画结束时的回调
    opened: () => void
    // 关闭的回调
    close: () => void
    // 关闭动画结束时的回调
    closed: () => void
    // 打开后自动聚焦时触发
    openAutoFocus: () => void
    // 关闭后自动聚焦时触发
    closeAutoFocus: () => void
}
```

### 3.4 Exposes

```TypeScript
/**
 * ElDrawer 对外暴露的属性/方法类型定义
 */
interface DrawerExpose {
    /** 关闭 Drawer */
    handleClose: () => void
}
```

---

## 4. ElTooltip 文字提示

常用于展示鼠标 hover 时的提示信息。

### 4.1 Props

```TypeScript
interface TooltipProps {
    // 指定 Tooltip 的 Mount 节点
    appendTo?: CSSSelector | HTMLElement
    // 主题
    effect?: 'dark' | 'light' // 默认: 'dark'
    // 显示的内容(也可通过 #content 插槽传入 DOM)
    content?: string
    // content 中的内容是否作为 HTML 字符串处理
    rawContent?: boolean // 默认: false
    // 出现位置
    placement?: 'top' | 'top-start' | 'top-end' | 'bottom' | 'bottom-start' | 'bottom-end' | 'left' | 'left-start' | 'left-end' | 'right' | 'right-start' | 'right-end' // 默认: 'bottom'
    // Tooltip 是否可见(支持 v-model:visible)
    visible?: boolean
    // 是否禁用
    disabled?: boolean // 默认: false
    // 出现位置的偏移量
    offset?: number // 默认: 12
    // 动画名称
    transition?: string // 默认: 'el-fade-in-linear'
    // popper.js 的参数
    popperOptions?: object
    // 延迟出现(毫秒)
    showAfter?: number // 默认: 0
    // 是否显示箭头
    showArrow?: boolean // 默认: true
    // 延迟消失(毫秒)
    hideAfter?: number // 默认: 200
    // 自动消失的延迟(毫秒,0 为不自动关闭)
    autoClose?: number // 默认: 0
    // 为 Tooltip 的 popper 添加类名
    popperClass?: string
    // 鼠标是否可进入到 tooltip 中
    enterable?: boolean // 默认: true
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 触发方式
    trigger?: 'hover' | 'click' | 'focus' | 'contextmenu' // 默认: 'hover'
    // 是否为虚拟触发
    virtualTriggering?: boolean // 默认: false
    // 虚拟触发的引用元素
    virtualRef?: HTMLElement
    // 定义可以触发 tooltip 的键
    triggerKeys?: string[] // 默认: ['Enter', 'Space']
    // 即使 tooltip 关闭也是否保留内容
    persistent?: boolean
    // 与 aria-label 相同
    ariaLabel?: string
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <el-tooltip content="提示内容" placement="top">
    <!-- 默认插槽: 触发 Tooltip 显示的 HTML 元素 -->
    <el-button>悬停触发</el-button>
    <template #content>
      <!-- content 插槽: 自定义内容 -->
      <span>自定义提示内容</span>
    </template>
  </el-tooltip>
</template>
```

### 4.3 Exposes

```TypeScript
/**
 * ElTooltip 对外暴露的属性/方法类型定义
 */
interface TooltipExpose {
    /** ElPopper 组件引用 */
    popperRef: Ref<PopperInstance | undefined>
    /** ElTooltipContent 引用 */
    contentRef: Ref<TooltipContentInstance | undefined>
    /** 当前焦点是否在 content 内 */
    isFocusInsideContent: () => boolean | undefined
    /** 更新 Tooltip 组件 */
    updatePopper: () => void
    /** 显示 tooltip */
    onOpen: (event?: Event) => void
    /** 隐藏 tooltip */
    onClose: (event?: Event) => void
    /** 隐藏 tooltip */
    hide: (event?: Event) => void
}
```

---

## 5. ElPopover 弹出框

### 5.1 Props

```TypeScript
interface PopoverProps {
    // 触发方式
    trigger?: 'click' | 'focus' | 'hover' | 'contextmenu' // 默认: 'click'
    // 标题
    title?: string
    // 主题
    effect?: 'dark' | 'light' // 默认: 'light'
    // 显示内容(也可通过 #default 插槽传入 DOM)
    content?: string
    // 宽度
    width?: string | number // 默认: 150
    // 出现位置
    placement?: 'top' | 'top-start' | 'top-end' | 'bottom' | 'bottom-start' | 'bottom-end' | 'left' | 'left-start' | 'left-end' | 'right' | 'right-start' | 'right-end' // 默认: 'bottom'
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否可见(支持 v-model:visible)
    visible?: boolean
    // 浮层偏移量
    offset?: number // 默认: 12
    // 过渡动画
    transition?: string // 默认: 'el-fade-in-linear'
    // 是否显示箭头
    showArrow?: boolean // 默认: true
    // popper.js 参数
    popperOptions?: object
    // 弹出框自定义类名
    popperClass?: string
    // 弹出框自定义样式
    popperStyle?: string | CSSProperties
    // 延迟出现(毫秒)
    showAfter?: number // 默认: 0
    // 延迟消失(毫秒)
    hideAfter?: number // 默认: 200
    // 自动消失延迟(毫秒,0 为不自动关闭)
    autoClose?: number // 默认: 0
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 即使弹出框关闭也是否保留内容
    persistent?: boolean // 默认: true
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-popover placement="top-start" title="标题" :width="200" trigger="hover" content="这是一段内容">
    <template #reference>
      <!-- reference 插槽: 触发 Popover 显示的 HTML 元素 -->
      <el-button>悬停触发</el-button>
    </template>
    <!-- 默认插槽: Popover 内嵌 HTML 文本 -->
  </el-popover>
</template>
```

### 5.3 Events

```TypeScript
interface PopoverEvents {
    // 显示时触发
    show: () => void
    // 显示动画播放前触发
    beforeEnter: () => void
    // 显示动画播放后触发
    afterEnter: () => void
    // 隐藏时触发
    hide: () => void
    // 隐藏动画播放前触发
    beforeLeave: () => void
    // 隐藏动画播放后触发
    afterLeave: () => void
}
```

### 5.4 Exposes

```TypeScript
/**
 * ElPopover 对外暴露的属性/方法类型定义
 */
interface PopoverExpose {
    /** 隐藏 popover */
    hide: () => void
}
```

---

## 6. ElPopconfirm 气泡确认框

点击某个元素弹出一个简单的气泡确认框。

### 6.1 Props

```TypeScript
interface PopconfirmProps {
    // 标题
    title?: string
    // 确认按钮文字
    confirmButtonText?: string
    // 取消按钮文字
    cancelButtonText?: string
    // 确认按钮类型
    confirmButtonType?: 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'text' // 默认: 'primary'
    // 取消按钮类型
    cancelButtonType?: 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'text' // 默认: 'text'
    // 自定义图标
    icon?: string | Component // 默认: QuestionFilled
    // 图标颜色
    iconColor?: string // 默认: '#f90'
    // 是否隐藏图标
    hideIcon?: boolean // 默认: false
    // 关闭延迟(毫秒)
    hideAfter?: number // 默认: 200
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 即使 popconfirm 关闭也是否保留内容
    persistent?: boolean // 默认: false
    // 弹层宽度
    width?: string | number // 默认: 150
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-popconfirm title="确定要删除吗？">
    <template #reference>
      <!-- reference 插槽: 触发 Popconfirm 显示的 HTML 元素 -->
      <el-button type="danger">删除</el-button>
    </template>
    <template #actions>
      <!-- actions 插槽: 自定义操作区(底部按钮区域) -->
    </template>
  </el-popconfirm>
</template>
```

### 6.3 Events

```TypeScript
interface PopconfirmEvents {
    // 点击确认按钮时触发
    confirm: () => void
    // 点击取消按钮时触发
    cancel: () => void
}
```

---

## 7. ElMessage 消息提示

常用于主动操作后的反馈提示。(函数式调用,非组件)

### 7.1 Options

```TypeScript
interface MessageOptions {
    // 消息文字
    message?: string | VNode | (() => VNode)
    // 消息类型
    type?: 'success' | 'warning' | 'info' | 'error' // 默认: 'info'
    // 自定义图标
    icon?: string | Component
    // 是否将 message 属性作为 HTML 片段处理
    dangerouslyUseHTMLString?: boolean // 默认: false
    // 自定义类名
    customClass?: string
    // 显示时间(毫秒,0 为不自动关闭)
    duration?: number // 默认: 3000
    // 是否显示关闭按钮
    showClose?: boolean // 默认: false
    // 文字是否居中
    center?: boolean // 默认: false
    // 关闭时的回调
    onClose?: () => void
    // Message 距离窗口顶部的偏移量
    offset?: number // 默认: 16
    // 设置组件挂载的 HTML 节点
    appendTo?: string | HTMLElement // 默认: document.body
    // 合并内容相同的消息
    grouping?: boolean // 默认: false
    // 相同消息合并后显示的数量标记
    repeatNum?: number // 默认: 1
    // 是否为朴素样式
    plain?: boolean // 默认: false
}
```

### 7.2 调用方式

```TypeScript
import { ElMessage } from 'element-plus'

ElMessage('这是一条消息')
ElMessage.success('成功')
ElMessage.warning('警告')
ElMessage.error('错误')
ElMessage.info('信息')

// 完整参数
ElMessage({
  message: '恭喜你,操作成功',
  type: 'success',
  duration: 3000
})

// 关闭所有
ElMessage.closeAll()
```

---

## 8. ElMessageBox 消息弹框

模拟系统的消息提示框而实现的一套模态对话框。(函数式调用)

### 8.1 Options

```TypeScript
interface MessageBoxOptions {
    // 标题
    title?: string
    // 消息正文内容
    message?: string | VNode | (() => VNode)
    // 是否将 message 作为 HTML 处理
    dangerouslyUseHTMLString?: boolean // 默认: false
    // 消息类型(用于显示图标)
    type?: 'success' | 'warning' | 'info' | 'error'
    // 自定义图标
    icon?: string | Component
    // 自定义类名
    customClass?: string
    // 自定义行内样式
    customStyle?: CSSProperties
    // MessageBox 关闭时的回调(若不使用 Promise)
    callback?: (action: Action, instance: MessageBoxState) => void
    // 是否显示关闭按钮
    showClose?: boolean // 默认: true
    // 关闭前回调
    beforeClose?: (action: string, instance: any, done: () => void) => void
    // 是否将取消与关闭进行区分
    distinguishCancelAndClose?: boolean // 默认: false
    // 是否在弹框出现时锁定 body 滚动
    lockScroll?: boolean // 默认: true
    // 是否显示取消按钮
    showCancelButton?: boolean // 默认: false(confirm 和 prompt 为 true)
    // 是否显示确定按钮
    showConfirmButton?: boolean // 默认: true
    // 取消按钮的文本内容
    cancelButtonText?: string // 默认: 'Cancel'
    // 确定按钮的文本内容
    confirmButtonText?: string // 默认: 'OK'
    // 取消按钮自定义类名
    cancelButtonClass?: string
    // 确定按钮自定义类名
    confirmButtonClass?: string
    // 是否可通过点击遮罩关闭
    closeOnClickModal?: boolean // 默认: true(alert 为 false)
    // 是否可通过按 ESC 关闭
    closeOnPressEscape?: boolean // 默认: true(alert 为 false)
    // 是否在 hashchange 时关闭
    closeOnHashChange?: boolean // 默认: true
    // 是否显示输入框(仅 prompt 方式)
    showInput?: boolean // 默认: false(prompt 为 true)
    // 输入框占位文本
    inputPlaceholder?: string
    // 输入框类型
    inputType?: string // 默认: 'text'
    // 输入框初始文本
    inputValue?: string
    // 输入框的校验正则表达式
    inputPattern?: RegExp
    // 输入框的校验函数
    inputValidator?: (value: string) => boolean | string
    // 校验不通过时的提示
    inputErrorMessage?: string // 默认: 'Illegal input'
    // 是否居中布局
    center?: boolean // 默认: false
    // 是否可拖拽
    draggable?: boolean // 默认: false
    // 是否可拖拽出可视区域
    overflow?: boolean // 默认: false
    // 是否使用圆角按钮
    roundButton?: boolean // 默认: false
    // 按钮大小
    buttonSize?: 'small' | 'default' | 'large' // 默认: 'default'
    // 挂载节点
    appendTo?: string | HTMLElement // 默认: document.body
    // 打开时是否自动聚焦
    autofocus?: boolean // 默认: true
}
```

### 8.2 调用方式

```TypeScript
import { ElMessageBox } from 'element-plus'

// Alert
ElMessageBox.alert('内容', '标题', { confirmButtonText: '确定' })

// Confirm
ElMessageBox.confirm('确认要删除吗?', '提示', {
  confirmButtonText: '确定',
  cancelButtonText: '取消',
  type: 'warning'
})
  .then(() => {
    // 确认操作
  })
  .catch(() => {
    // 取消操作
  })

// Prompt
ElMessageBox.prompt('请输入邮箱', '提示', {
  confirmButtonText: '确定',
  cancelButtonText: '取消',
  inputPattern:
    /[\w!#$%&'*+/=?^_`{|}~-]+(?:\.[\w!#$%&'*+/=?^_`{|}~-]+)*@(?:[\w](?:[\w-]*[\w])?\.)+[\w](?:[\w-]*[\w])?/,
  inputErrorMessage: '邮箱格式不正确'
})
```

---

## 9. ElNotification 通知

悬浮出现在页面角落,显示全局的通知提醒消息。(函数式调用)

### 9.1 Options

```TypeScript
interface NotificationOptions {
    // 标题
    title?: string
    // 说明文字
    message?: string | VNode | (() => VNode)
    // 是否将 message 属性作为 HTML 片段处理
    dangerouslyUseHTMLString?: boolean // 默认: false
    // 类型
    type?: 'success' | 'warning' | 'info' | 'error'
    // 自定义图标
    icon?: string | Component
    // 自定义类名
    customClass?: string
    // 显示时间(毫秒,0 为不自动关闭)
    duration?: number // 默认: 4500
    // 自定义弹出位置
    position?: 'top-right' | 'top-left' | 'bottom-right' | 'bottom-left' // 默认: 'top-right'
    // 是否显示关闭按钮
    showClose?: boolean // 默认: true
    // 关闭时的回调
    onClose?: () => void
    // 点击 Notification 时的回调
    onClick?: () => void
    // 相对屏幕顶部的偏移量
    offset?: number // 默认: 0
    // 挂载节点
    appendTo?: string | HTMLElement // 默认: document.body
    // 初始 zIndex
    zIndex?: number // 默认: 0
}
```

### 9.2 调用方式

```TypeScript
import { ElNotification } from 'element-plus'

ElNotification({
  title: '标题',
  message: '这是一条消息',
  type: 'success'
})

ElNotification.success({ title: '成功', message: '这是成功消息' })
ElNotification.warning({ title: '警告', message: '这是警告消息' })
ElNotification.error({ title: '错误', message: '这是错误消息' })
ElNotification.info({ title: '信息', message: '这是信息消息' })

// 关闭所有
ElNotification.closeAll()
```

---

## 10. ElLoading 加载

加载数据时显示动效。

### 10.1 指令方式 (v-loading)

```HTML
<template>
  <div v-loading="loading" element-loading-text="加载中...">
    <!-- 内容 -->
  </div>
</template>
```

```TypeScript
interface LoadingDirectiveAttributes {
    // 是否显示加载动画
    'v-loading': boolean
    // 自定义加载文案
    'element-loading-text'?: string
    // 自定义加载图标(类名)
    'element-loading-spinner'?: string
    // 自定义加载 SVG 图标
    'element-loading-svg'?: string
    // SVG 图标的 viewBox 属性
    'element-loading-svg-view-box'?: string
    // 遮罩背景色
    'element-loading-background'?: string
    // 自定义类名
    'element-loading-custom-class'?: string
}
```

### 10.2 服务方式

```TypeScript
import { ElLoading } from 'element-plus'

interface LoadingServiceOptions {
    // 锁定屏幕滚动
    lock?: boolean
    // 显示文本
    text?: string
    // 遮罩背景色
    background?: string
    // 遮罩挂载的目标(默认 body)
    target?: string | HTMLElement
    // 是否全屏
    fullscreen?: boolean
    // 修改该值与 fullscreen 等效(已废弃)
    body?: boolean
    // 自定义类名
    customClass?: string
    // 自定义加载图标
    spinner?: string
    // 自定义 SVG 图标
    svg?: string
    // SVG 的 viewBox
    svgViewBox?: string
    // 关闭前的回调
    beforeClose?: () => void
}

const loading = ElLoading.service({
  lock: true,
  text: 'Loading',
  background: 'rgba(0, 0, 0, 0.7)'
})

// 关闭
loading.close()
```

---

## 11. ElWatermark 水印

给页面的某个区域加上水印。

### 11.1 Props

```TypeScript
interface WatermarkProps {
    // 水印的宽度
    width?: number // 默认: 120
    // 水印的高度
    height?: number // 默认: 64
    // 水印绘制时旋转角度(角度)
    rotate?: number // 默认: -22
    // 水印元素的 z-index
    zIndex?: number // 默认: 9
    // 图片源(优先使用图片,无法加载时降级使用文字)
    image?: string
    // 水印文字内容
    content?: string | string[]
    // 文字样式
    font?: WatermarkFontType
    // 字体颜色
    'font.color'?: string // 默认: 'rgba(0, 0, 0, 0.15)'
    // 字体大小
    'font.fontSize'?: number // 默认: 16
    // 字重
    'font.fontWeight'?: string | number // 默认: 'normal'
    // 字体
    'font.fontFamily'?: string
    // 字体样式
    'font.fontStyle'?: 'none' | 'normal' | 'italic' | 'oblique' // 默认: 'normal'
    // 文字对齐方式
    'font.textAlign'?: 'left' | 'right' | 'center' | 'start' | 'end' // 默认: 'center'
    // 水印之间的间距
    gap?: [number, number] // 默认: [100, 100]
    // 水印距离容器左上角的偏移量
    offset?: [number, number]
}
```

### 11.2 Slots与样式展示

```HTML
<template>
  <el-watermark :content="['Element Plus', '版权所有']">
    <!-- 默认插槽: 需要添加水印的容器内容 -->
    <div style="height: 500px">
      <p>页面内容</p>
    </div>
  </el-watermark>
</template>
```
