# feedback - 反馈提示类组件说明文档

本分组包含 6 个反馈提示组件，用于对话框、提示、信息提示、文档链接、错误页面和返回顶部。

---

## 1. Dialog 对话框

可全屏展示、支持滚动条的对话框组件，支持自定义宽度和最大高度。

### 1.1 Props

```TypeScript
interface DialogProps {
    // 是否显示（v-model）
    modelValue?: boolean // 默认: false
    // 对话框标题
    title?: string // 默认: 'Dialog'
    // 是否启用全屏切换按钮
    fullscreen?: boolean // 默认: true
    // 对话框宽度
    width?: string | number // 默认: '40%'
    // 是否启用滚动条
    scroll?: boolean // 默认: false
    // 启用滚动时的最大高度
    maxHeight?: string | number // 默认: '400px'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <Dialog v-model="dialogVisible" title="编辑用户" width="50%">
    <!-- 默认插槽: 对话框主要内容 -->
    <el-form :model="formData">
      <el-form-item label="用户名">
        <el-input v-model="formData.name" />
      </el-form-item>
    </el-form>
    <!-- 自定义标题插槽 -->
    <template #title>
      <span style="color: red">自定义标题</span>
    </template>
    <!-- 底部操作栏插槽 -->
    <template #footer>
      <el-button @click="dialogVisible = false">取消</el-button>
      <el-button type="primary" @click="handleSubmit">确认</el-button>
    </template>
  </Dialog>
</template>
```

### 1.3 Events

```TypeScript
interface DialogEvents {
    // 关闭对话框时触发
    'update:modelValue': (val: boolean) => void
}
```

---

## 2. Tooltip 提示框

在标题旁展示提示信息的轻量级组件，包含图标和悬停提示。

### 2.1 Props

```TypeScript
interface TooltipProps {
    // 标题文本
    title?: string // 默认: ''
    // 提示内容
    message?: string // 默认: ''
    // 提示图标
    icon?: string // 默认: 'ep:question-filled'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <Tooltip title="用户状态" message="启用或禁用用户账号" />
</template>
```

---

## 3. Infotip 信息提示框

带标题、列表项、高亮关键字的信息提示框，支持点击事件。

### 3.1 Props

```TypeScript
interface InfotipProps {
    // 标题
    title?: string // 默认: ''
    // 提示项数组（字符串或 TipSchema 对象）
    schema: Array<string | TipSchema> // 默认: []
    // 是否显示索引序号
    showIndex?: boolean // 默认: true
    // 高亮颜色
    highlightColor?: string // 默认: 'var(--el-color-primary)'
}

interface TipSchema {
    // 提示文本
    label: string
    // 需要高亮的关键字数组
    keys?: string[]
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <Infotip
    title="操作提示"
    :schema="[
      '支持批量导入数据',
      { label: '点击 重置 按钮可清空表单', keys: ['重置'] },
      { label: '请先选择 部门 再选择用户', keys: ['部门'] }
    ]"
    :showIndex="true"
    @click="handleKeyClick"
  />
</template>
```

### 3.3 Events

```TypeScript
interface InfotipEvents {
    // 点击高亮关键字时触发
    click: (key: string) => void
}
```

---

## 4. DocAlert 文档链接提示

显示可点击的文档链接提示，支持环境变量控制是否启用。

### 4.1 Props

```TypeScript
interface DocAlertProps {
    // 文档标题
    title?: string
    // 文档链接
    url?: string
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <DocAlert title="查看开发文档" url="https://doc.example.com/guide" />
</template>
```

---

## 5. Error 错误页面

展示 404、500、403 等错误页面，包含对应的 SVG 图标和国际化文案。

### 5.1 Props

```TypeScript
interface ErrorProps {
    // 错误类型
    type?: '404' | '500' | '403' // 默认: '404'
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <Error type="404" @errorClick="handleErrorClick" />
</template>
```

### 5.3 Events

```TypeScript
interface ErrorEvents {
    // 点击错误页面按钮时触发
    errorClick: (type: string) => void
}
```

---

## 6. Backtop 返回顶部

悬浮按钮，点击返回页面顶部，自动定位到指定滚动容器。

### 6.1 Slots与样式展示

```HTML
<template>
  <!-- 自动定位到布局内容区的滚动容器 -->
  <Backtop />
</template>
```
