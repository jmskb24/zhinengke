# form-input - 表单输入类组件说明文档

本分组包含 7 个表单输入组件，用于动态表单、搜索表单、密码输入、颜色选择、日期范围和 Cron 表达式编辑。

---

## 1. Form 动态表单

基于 Schema 配置动态生成表单字段，支持栅格布局、自动设置 Placeholder 和 Loading 状态。

### 1.1 Props

```TypeScript
interface FormProps {
    // 表单字段配置数组
    schema?: FormSchema[] // 默认: []
    // 是否启用栅格布局
    isCol?: boolean // 默认: false
    // 表单数据对象
    model?: Recordable // 默认: {}
    // 是否自动设置 placeholder
    autoSetPlaceholder?: boolean // 默认: true
    // 是否使用自定义内容
    isCustom?: boolean // 默认: false
    // 表单 label 宽度
    labelWidth?: string | number // 默认: 'auto'
    // 加载状态
    vLoading?: boolean // 默认: false
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <Form :schema="formSchema" :model="formData" :isCol="true" @register="handleRegister">
    <!-- 默认插槽: 自定义表单内容（isCustom=true 时使用） -->
    <!-- 动态字段插槽: 根据字段名生成 -->
    <template #name="{ item }">
      <el-input v-model="formData.name" placeholder="自定义输入" />
    </template>
    <!-- 字段 label 插槽 -->
    <template #name-label>
      <span style="color: red">* 自定义标签</span>
    </template>
  </Form>
</template>
```

### 1.3 Events

```TypeScript
interface FormEvents {
    // 组件挂载时触发，提供表单引用
    register: (parent: any, elFormRef: any) => void
}
```

### 1.4 Exposes

```TypeScript
interface FormExpose {
    /** 批量设置表单值 */
    setValues: (data: Recordable) => void
    /** 表单数据模型 */
    formModel: Ref<Recordable>
    /** 动态更新表单属性 */
    setProps: (props: FormProps) => void
    /** 删除指定字段 */
    delSchema: (field: string) => void
    /** 添加表单字段 */
    addSchema: (formSchema: FormSchema, index?: number) => void
    /** 更新指定字段属性 */
    setSchema: (schemaProps: FormSetPropsType[]) => void
    /** 获取 ElForm 组件引用 */
    getElFormRef: () => ComponentRef<typeof ElForm>
}
```

---

## 2. Search 搜索表单

基于 Form 组件封装的搜索表单，支持 inline/bottom 布局、展开/收起、搜索和重置功能。

### 2.1 Props

```TypeScript
interface SearchProps {
    // 表单字段配置数组
    schema?: FormSchema[] // 默认: []
    // 是否启用栅格布局
    isCol?: boolean // 默认: false
    // 表单 label 宽度
    labelWidth?: string | number // 默认: 'auto'
    // 按钮布局方式
    layout?: 'inline' | 'bottom' // 默认: 'inline'
    // 底部按钮对齐方式
    buttomPosition?: 'left' | 'center' | 'right' // 默认: 'center'
    // 是否显示搜索按钮
    showSearch?: boolean // 默认: true
    // 是否显示重置按钮
    showReset?: boolean // 默认: true
    // 是否显示展开/收起
    expand?: boolean // 默认: false
    // 伸缩的界限字段
    expandField?: string // 默认: ''
    // 是否内联表单
    inline?: boolean // 默认: true
    // 表单数据对象
    model?: Recordable // 默认: {}
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <Search
    :schema="searchSchema"
    :model="queryParams"
    layout="inline"
    :expand="true"
    expandField="createTime"
    @search="handleSearch"
    @reset="handleReset"
  >
    <!-- 操作区插槽（仅 layout='inline' 时有效） -->
    <template #action>
      <el-button type="primary">导出</el-button>
    </template>
    <!-- 搜索按钮后的额外操作插槽 -->
    <template #actionMore>
      <el-button>高级搜索</el-button>
    </template>
  </Search>
</template>
```

### 2.3 Events

```TypeScript
interface SearchEvents {
    // 搜索事件，返回表单数据
    search: (model: Recordable) => void
    // 重置事件，返回重置后数据
    reset: (model: Recordable) => void
}
```

---

## 3. InputPassword 密码输入框

密码输入框，支持密码显示/隐藏切换和密码强度指示器（基于 zxcvbn）。

### 3.1 Props

```TypeScript
interface InputPasswordProps {
    // 是否显示密码强度条
    strength?: boolean // 默认: false
    // 密码值（v-model）
    modelValue?: string // 默认: ''
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <InputPassword v-model="password" :strength="true" />
</template>
```

### 3.3 Events

```TypeScript
interface InputPasswordEvents {
    // 密码值更新时触发
    'update:modelValue': (val: string) => void
}
```

---

## 4. ColorInput 颜色选择输入

在 Input 左侧集成颜色选择器，支持预定义颜色。

### 4.1 Props

```TypeScript
interface ColorInputProps {
    // 颜色值（v-model）
    modelValue?: string // 默认: ''
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <ColorInput v-model="colorValue" />
</template>
```

### 4.3 Events

```TypeScript
interface ColorInputEvents {
    // 颜色值更新时触发
    'update:modelValue': (val: string) => void
}
```

---

## 5. InputWithColor 带颜色选择的输入框

输入框右侧集成颜色选择器，支持独立的文本和颜色值双向绑定。

### 5.1 Props

```TypeScript
interface InputWithColorProps {
    // 输入框文本值（v-model，必填）
    modelValue: string // 默认: ''
    // 颜色值（v-model:color，必填）
    color: string // 默认: ''
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <InputWithColor v-model="textValue" v-model:color="colorValue" />
</template>
```

### 5.3 Events

```TypeScript
interface InputWithColorEvents {
    // 文本值更新时触发
    'update:modelValue': (val: string) => void
    // 颜色值更新时触发
    'update:color': (val: string) => void
}
```

---

## 6. ShortcutDateRangePicker 快捷日期范围选择器

提供快速选择（昨天、最近 7 天、最近 30 天等）的单选按钮和日期范围选择器组合。

### 6.1 Slots与样式展示

```HTML
<template>
  <ShortcutDateRangePicker ref="datePickerRef" @change="handleDateChange">
    <!-- 默认插槽: 在日期选择器后添加额外内容 -->
    <el-button>导出</el-button>
  </ShortcutDateRangePicker>
</template>

<script setup lang="ts">
const datePickerRef = ref()
// 获取当前选中的日期范围
const times = datePickerRef.value.times
</script>
```

### 6.2 Events

```TypeScript
interface ShortcutDateRangePickerEvents {
    // 日期范围变更时触发
    change: (times: [ConfigType, ConfigType]) => void
}
```

### 6.3 Exposes

```TypeScript
interface ShortcutDateRangePickerExpose {
    /** 当前选中的日期范围 */
    times: Ref<[string, string]>
}
```

---

## 7. Crontab Cron 表达式编辑器

可视化编辑 Cron 表达式，包含年、月、日、周、时、分、秒的配置界面。

### 7.1 Props

```TypeScript
interface CrontabProps {
    // Cron 表达式（v-model）
    modelValue?: string // 默认: '* * * * * ?'
    // 快捷表达式列表
    shortcuts?: Array<{ text: string; value: string }> // 默认: []
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <Crontab
    v-model="cronExpression"
    :shortcuts="[
      { text: '每5分钟', value: '0 */5 * * * ?' },
      { text: '每天8点', value: '0 0 8 * * ?' }
    ]"
  />
</template>
```

### 7.3 Events

```TypeScript
interface CrontabEvents {
    // Cron 表达式更新时触发
    'update:modelValue': (value: string) => void
}
```
