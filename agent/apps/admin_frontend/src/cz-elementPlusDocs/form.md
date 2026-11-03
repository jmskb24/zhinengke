# Element Plus 表单组件 (Form) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElForm 表单

表单包含输入框、单选框、下拉选择、多选框等用户输入组件。通过表单可收集、验证和提交数据。

### 1.1 Props

```TypeScript
interface FormProps {
    // 表单数据对象
    model?: Record<string, any>
    // 表单验证规则
    rules?: FormRules
    // 行内表单模式
    inline?: boolean // 默认: false
    // 标签的位置
    labelPosition?: 'left' | 'right' | 'top' // 默认: 'right'
    // 标签宽度(支持 auto)
    labelWidth?: string | number
    // 标签后缀
    labelSuffix?: string
    // 是否隐藏必填字段前面的红色星号
    hideRequiredAsterisk?: boolean // 默认: false
    // 星号位置
    requireAsteriskPosition?: 'left' | 'right' // 默认: 'left'
    // 是否显示校验错误信息
    showMessage?: boolean // 默认: true
    // 是否以行内形式展示校验信息
    inlineMessage?: boolean // 默认: false
    // 是否在输入框中显示校验结果反馈图标
    statusIcon?: boolean // 默认: false
    // 规则改变时是否立即触发一次验证
    validateOnRuleChange?: boolean // 默认: true
    // 控制组件尺寸
    size?: 'large' | 'default' | 'small'
    // 是否禁用所有组件
    disabled?: boolean // 默认: false
    // 校验失败时是否滚动到第一个错误表单项
    scrollToError?: boolean // 默认: false
    // 滚动到错误表单项的配置
    scrollIntoViewOptions?: object | boolean
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-form :model="form" :rules="rules" label-width="120px">
    <!-- 默认插槽: 子标签 ElFormItem -->
    <el-form-item label="活动名称" prop="name">
      <el-input v-model="form.name" />
    </el-form-item>
    <el-form-item>
      <el-button type="primary" @click="onSubmit">提交</el-button>
    </el-form-item>
  </el-form>
</template>
```

### 1.3 Events

```TypeScript
interface FormEvents {
    // 任一表单项校验后触发
    validate: (prop: FormItemProp, isValid: boolean, message: string) => void
}
```

### 1.4 Exposes

```TypeScript
/**
 * ElForm 对外暴露的属性/方法类型定义
 */
interface FormExpose {
    /** 对整个表单进行校验 */
    validate: (callback?: FormValidateCallback) => Promise<boolean>
    /** 验证指定表单项 */
    validateField: (props?: Arrayable<FormItemProp>, callback?: FormValidateCallback) => Promise<boolean>
    /** 重置该表单项为初始值并移除校验结果 */
    resetFields: (props?: Arrayable<FormItemProp>) => void
    /** 滚动到指定的表单字段 */
    scrollToField: (prop: FormItemProp) => void
    /** 清理某个字段的校验信息 */
    clearValidate: (props?: Arrayable<FormItemProp>) => void
    /** 所有表单项上下文 */
    fields: FormItemContext[]
}
```

---

## 2. ElFormItem 表单项

### 2.1 Props

```TypeScript
interface FormItemProps {
    // model 的键名(在 validate、resetFields 中使用)
    prop?: string | string[]
    // 标签文本
    label?: string
    // 标签宽度
    labelWidth?: string | number
    // 是否为必填项(不设则根据 rules 自动判断)
    required?: boolean // 默认: false
    // 校验规则
    rules?: FormItemRule | FormItemRule[]
    // 表单域校验错误信息(设置后校验状态变为 error)
    error?: string
    // 是否显示校验错误信息
    showMessage?: boolean // 默认: true
    // 校验信息是否以行内形式显示
    inlineMessage?: boolean // 默认: false
    // 控制组件尺寸
    size?: 'large' | 'default' | 'small'
    // 与原生 label 的 for 属性相同
    for?: string
    // formItem 校验状态
    validateStatus?: 'error' | 'validating' | 'success'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-form-item label="用户名" prop="username">
    <template #label="{ label }">
      <!-- label 插槽: 标签位置内容 -->
      <span>{{ label }}</span>
    </template>
    <!-- 默认插槽: 表单组件内容 -->
    <el-input v-model="form.username" />
    <template #error="{ error }">
      <!-- error 插槽: 校验错误信息内容 -->
      <span class="custom-error">{{ error }}</span>
    </template>
  </el-form-item>
</template>
```

### 2.3 Exposes

```TypeScript
/**
 * ElFormItem 对外暴露的属性/方法类型定义
 */
interface FormItemExpose {
    /** 表单项大小 */
    size: ComputedRef<string>
    /** 校验消息 */
    validateMessage: Ref<string>
    /** 校验状态 */
    validateState: Ref<string>
    /** 验证表单项 */
    validate: (trigger: string, callback?: FormValidateCallback) => FormValidationResult
    /** 对该表单项进行重置 */
    resetField: () => void
    /** 移除该表单项的校验结果 */
    clearValidate: () => void
}
```

---

## 3. ElInput 输入框

通过鼠标或键盘输入字符。

### 3.1 Props

```TypeScript
interface InputProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number
    // 类型
    type?: 'text' | 'textarea' | string // 默认: 'text'
    // 最大输入长度
    maxlength?: string | number
    // 最小输入长度
    minlength?: string | number
    // 是否显示统计字数(仅 type 为 text 或 textarea 时有效)
    showWordLimit?: boolean // 默认: false
    // 输入框占位文本
    placeholder?: string
    // 是否可清空
    clearable?: boolean // 默认: false
    // 指定输入值的格式化(配合 parser 使用)
    formatter?: (value: string | number) => string
    // 指定输入值的解析方式(配合 formatter 使用)
    parser?: (value: string) => string
    // 是否显示切换密码图标
    showPassword?: boolean // 默认: false
    // 是否禁用
    disabled?: boolean // 默认: false
    // 输入框尺寸
    size?: 'large' | 'default' | 'small'
    // 前缀图标
    prefixIcon?: string | Component
    // 后缀图标
    suffixIcon?: string | Component
    // textarea 行数
    rows?: number // 默认: 2
    // textarea 高度自适应
    autosize?: boolean | { minRows: number, maxRows: number } // 默认: false
    // 原生 autocomplete 属性
    autocomplete?: string // 默认: 'off'
    // 原生 name 属性
    name?: string
    // 是否只读
    readonly?: boolean // 默认: false
    // 原生 max 属性
    max?: any
    // 原生 min 属性
    min?: any
    // 原生 step 属性
    step?: any
    // 控制是否能被用户缩放
    resize?: 'none' | 'both' | 'horizontal' | 'vertical'
    // 原生 autofocus 属性
    autofocus?: boolean // 默认: false
    // 原生 form 属性
    form?: string
    // 等价于原生 aria-label 属性
    label?: string
    // 输入框的 tabindex
    tabindex?: string | number
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // input 元素或 textarea 元素的 style
    inputStyle?: string | CSSProperties | CSSProperties[]
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-input v-model="input" placeholder="请输入内容">
    <template #prefix>
      <!-- prefix 插槽: 输入框头部内容(仅 type="text" 有效) -->
      <el-icon><Search /></el-icon>
    </template>
    <template #suffix>
      <!-- suffix 插槽: 输入框尾部内容(仅 type="text" 有效) -->
    </template>
    <template #prepend>
      <!-- prepend 插槽: 输入框前置内容(仅 type="text" 有效) -->
      Http://
    </template>
    <template #append>
      <!-- append 插槽: 输入框后置内容(仅 type="text" 有效) -->
      .com
    </template>
  </el-input>
</template>
```

### 3.3 Events

```TypeScript
interface InputEvents {
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
    // 在 Input 值改变时触发
    change: (value: string | number) => void
    // 在 Input 值改变时触发
    input: (value: string | number) => void
    // 点击清空按钮时触发
    clear: () => void
    // 输入法开始输入时触发
    compositionstart: (event: CompositionEvent) => void
    // 输入法输入中触发
    compositionupdate: (event: CompositionEvent) => void
    // 输入法输入完成时触发
    compositionend: (event: CompositionEvent) => void
}
```

### 3.4 Exposes

```TypeScript
/**
 * ElInput 对外暴露的属性/方法类型定义
 */
interface InputExpose {
    /** 使 input 失去焦点 */
    blur: () => void
    /** 清除 input 值 */
    clear: () => void
    /** 使 input 获取焦点 */
    focus: () => void
    /** Input HTML 元素 */
    input: Ref<HTMLInputElement>
    /** HTML 元素(input 或 textarea) */
    ref: Ref<HTMLInputElement | HTMLTextAreaElement>
    /** 改变 textarea 大小 */
    resizeTextarea: () => void
    /** 选中 input 中的文字 */
    select: () => void
    /** Textarea HTML 元素 */
    textarea: Ref<HTMLTextAreaElement>
    /** Textarea 的样式 */
    textareaStyle: Ref<CSSProperties>
}
```

---

## 4. ElInputNumber 数字输入框

仅允许输入标准的数字值，可定义范围。

### 4.1 Props

```TypeScript
interface InputNumberProps {
    // 绑定值(支持 v-model)
    modelValue?: number | undefined
    // 最小值
    min?: number // 默认: -Infinity
    // 最大值
    max?: number // 默认: Infinity
    // 步长
    step?: number // 默认: 1
    // 是否只能输入 step 的倍数
    stepStrictly?: boolean // 默认: false
    // 数值精度
    precision?: number
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 是否只读
    readonly?: boolean // 默认: false
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否使用控制按钮
    controls?: boolean // 默认: true
    // 控制按钮位置
    controlsPosition?: '' | 'right'
    // 原生 name 属性
    name?: string
    // 等价于原生 aria-label 属性
    label?: string
    // 占位文本
    placeholder?: string
    // 等价于原生 input id 属性
    id?: string
    // 清空时的默认值
    valueOnClear?: number | null | 'min' | 'max' // 默认: null
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
}
```

### 4.2 Events

```TypeScript
interface InputNumberEvents {
    // 绑定值被改变时触发
    change: (currentValue: number | undefined, oldValue: number | undefined) => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
}
```

### 4.3 Exposes

```TypeScript
/**
 * ElInputNumber 对外暴露的属性/方法类型定义
 */
interface InputNumberExpose {
    /** 使 input 组件获得焦点 */
    focus: () => void
    /** 使 input 组件失去焦点 */
    blur: () => void
}
```

---

## 5. ElSelect 选择器

当选项过多时，使用下拉菜单展示并选择内容。

### 5.1 Props

```TypeScript
interface SelectProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number | boolean | object | array
    // 是否多选
    multiple?: boolean // 默认: false
    // 是否禁用
    disabled?: boolean // 默认: false
    // 作为 value 唯一标识的键名(绑定值为对象时)
    valueKey?: string // 默认: 'value'
    // 输入框尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 是否可以清空选项
    clearable?: boolean // 默认: false
    // 多选时是否将选中值按文字的形式展示
    collapseTags?: boolean // 默认: false
    // 多选时鼠标悬停折叠文字上时是否以 tooltip 显示全部选中值
    collapseTagsTooltip?: boolean // 默认: false
    // 多选时可被选择的最大数目(0 为不限制)
    multipleLimit?: number // 默认: 0
    // Select input 的 name 属性
    name?: string
    // Tooltip 主题
    effect?: 'dark' | 'light' // 默认: 'light'
    // autocomplete 属性
    autocomplete?: string // 默认: 'off'
    // 占位文本
    placeholder?: string // 默认: 'Select'
    // 是否可搜索
    filterable?: boolean // 默认: false
    // 是否允许创建新条目(仅 filterable 为 true 时有效)
    allowCreate?: boolean // 默认: false
    // 自定义搜索方法
    filterMethod?: (query: string) => void
    // 是否为远程搜索
    remote?: boolean // 默认: false
    // 远程搜索方法
    remoteMethod?: (query: string) => void
    // 远程搜索时是否显示后缀图标
    remoteShowSuffix?: boolean // 默认: false
    // 是否正在从远程获取数据
    loading?: boolean // 默认: false
    // 远程加载时显示的文字
    loadingText?: string // 默认: 'Loading'
    // 搜索无匹配时显示的文字
    noMatchText?: string // 默认: 'No matching data'
    // 选项为空时显示的文字
    noDataText?: string // 默认: 'No data'
    // 下拉菜单自定义类名
    popperClass?: string
    // 多选且可搜索时,是否在选中一个选项后保留当前搜索关键词
    reserveKeyword?: boolean // 默认: true
    // 按下回车时是否选择第一个匹配项
    defaultFirstOption?: boolean // 默认: false
    // 下拉菜单是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 下拉菜单关闭后是否销毁
    persistent?: boolean // 默认: true
    // 对于不可搜索的 Select,是否在输入框获得焦点后自动弹出选项菜单
    automaticDropdown?: boolean // 默认: false
    // 自定义清除图标
    clearIcon?: string | Component // 默认: CircleClose
    // 下拉框宽度是否与输入框保持一致
    fitInputWidth?: boolean // 默认: false
    // 自定义后缀图标
    suffixIcon?: string | Component // 默认: ArrowDown
    // 下拉菜单显示/消失时后缀图标的动画
    suffixTransition?: boolean // 默认: true
    // 多选时标签的类型
    tagType?: 'success' | 'info' | 'warning' | 'danger' // 默认: 'info'
    // 多选时标签的效果
    tagEffect?: 'light' | 'dark' | 'plain' // 默认: 'light'
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 下拉框出现的位置
    placement?: string // 默认: 'bottom-start'
    // 需要显示的 tag 最大数量(collapse-tags 为 true 时生效)
    maxCollapseTags?: number // 默认: 1
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-select v-model="value" placeholder="请选择">
    <!-- 默认插槽: 子标签 ElOption / ElOptionGroup -->
    <el-option
      v-for="item in options"
      :key="item.value"
      :label="item.label"
      :value="item.value"
    />
    <template #header>
      <!-- header 插槽: 下拉菜单顶部内容 -->
    </template>
    <template #footer>
      <!-- footer 插槽: 下拉菜单底部内容 -->
    </template>
    <template #prefix>
      <!-- prefix 插槽: 输入框前缀内容 -->
    </template>
    <template #empty>
      <!-- empty 插槽: 无选项时的列表 -->
    </template>
  </el-select>
</template>
```

### 5.3 Events

```TypeScript
interface SelectEvents {
    // 选中值发生变化时触发
    change: (value: any) => void
    // 下拉框出现/隐藏时触发
    visibleChange: (visible: boolean) => void
    // 多选模式下移除 tag 时触发
    removeTag: (tagValue: any) => void
    // 可清空模式下点击清空时触发
    clear: () => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
}
```

### 5.4 Exposes

```TypeScript
/**
 * ElSelect 对外暴露的属性/方法类型定义
 */
interface SelectExpose {
    /** 使选择器获取焦点 */
    focus: () => void
    /** 使选择器失去焦点并隐藏下拉菜单 */
    blur: () => void
}
```

---

## 6. ElOption 选项

### 6.1 Props

```TypeScript
interface OptionProps {
    // 选项值
    value?: string | number | boolean | object
    // 选项标签(若不设则与 value 相同)
    label?: string | number
    // 是否禁用
    disabled?: boolean // 默认: false
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-option :value="1" label="选项1">
    <!-- 默认插槽: 自定义选项内容 -->
    <span style="float: left">选项1</span>
    <span style="float: right; color: #8492a6">1</span>
  </el-option>
</template>
```

---

## 7. ElOptionGroup 选项分组

### 7.1 Props

```TypeScript
interface OptionGroupProps {
    // 分组的组名
    label?: string
    // 是否将该分组下所有选项置为禁用
    disabled?: boolean // 默认: false
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <el-option-group label="热门城市">
    <!-- 默认插槽: 子标签 ElOption -->
    <el-option label="上海" value="Shanghai" />
    <el-option label="北京" value="Beijing" />
  </el-option-group>
</template>
```

---

## 8. ElRadio 单选框

在一组备选项中进行单选。

### 8.1 Props

```TypeScript
interface RadioProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number | boolean
    // 单选框的值
    value?: string | number | boolean
    // 单选框的标签(若无 value 则该属性同时充当 value)
    label?: string | number | boolean
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否显示边框
    border?: boolean // 默认: false
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 原生 name 属性
    name?: string
}
```

### 8.2 Slots与样式展示

```HTML
<template>
  <el-radio v-model="radio" value="1">
    <!-- 默认插槽: 自定义默认内容 -->
    选项A
  </el-radio>
</template>
```

### 8.3 Events

```TypeScript
interface RadioEvents {
    // 绑定值变化时触发
    change: (value: string | number | boolean) => void
}
```

---

## 9. ElRadioGroup 单选框组

### 9.1 Props

```TypeScript
interface RadioGroupProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number | boolean
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 是否禁用
    disabled?: boolean // 默认: false
    // 按钮形式激活时的文本颜色
    textColor?: string // 默认: '#ffffff'
    // 按钮形式激活时的填充色和边框色
    fill?: string // 默认: '#409eff'
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 等价于 aria-label
    label?: string
    // 原生 name 属性
    name?: string
    // 原生 id 属性
    id?: string
}
```

### 9.2 Slots与样式展示

```HTML
<template>
  <el-radio-group v-model="radio">
    <!-- 默认插槽: 子标签 ElRadio / ElRadioButton -->
    <el-radio value="1">选项A</el-radio>
    <el-radio value="2">选项B</el-radio>
  </el-radio-group>
</template>
```

### 9.3 Events

```TypeScript
interface RadioGroupEvents {
    // 绑定值变化时触发
    change: (value: string | number | boolean) => void
}
```

---

## 10. ElCheckbox 多选框

在一组备选项中进行多选。

### 10.1 Props

```TypeScript
interface CheckboxProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number | boolean
    // 选中时的值
    value?: string | number | boolean | object
    // 标签(若无 value 则同时充当 value)
    label?: string | number | boolean | object
    // 选中时的值
    trueValue?: string | number
    // 未选中时的值
    falseValue?: string | number
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否显示边框
    border?: boolean // 默认: false
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 原生 name 属性
    name?: string
    // 当前是否勾选
    checked?: boolean // 默认: false
    // 设置 indeterminate 状态(仅负责样式)
    indeterminate?: boolean // 默认: false
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 原生 tabindex
    tabindex?: string | number
    // 原生 id 属性
    id?: string
    // 与 aria-controls 一致,仅当 indeterminate 为 true 时生效
    controls?: string
}
```

### 10.2 Slots与样式展示

```HTML
<template>
  <el-checkbox v-model="checked">
    <!-- 默认插槽: 自定义默认内容 -->
    选项A
  </el-checkbox>
</template>
```

### 10.3 Events

```TypeScript
interface CheckboxEvents {
    // 绑定值变化时触发
    change: (value: boolean) => void
}
```

---

## 11. ElCheckboxGroup 多选框组

### 11.1 Props

```TypeScript
interface CheckboxGroupProps {
    // 绑定值(支持 v-model)
    modelValue?: array // 默认: []
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 是否禁用
    disabled?: boolean // 默认: false
    // 可被勾选的最小数量
    min?: number
    // 可被勾选的最大数量
    max?: number
    // 按钮形式激活时的文本颜色
    textColor?: string // 默认: '#ffffff'
    // 按钮形式激活时的填充色和边框色
    fill?: string // 默认: '#409eff'
    // 自定义元素标签
    tag?: string // 默认: 'div'
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 等价于 aria-label
    label?: string
}
```

### 11.2 Slots与样式展示

```HTML
<template>
  <el-checkbox-group v-model="checkList">
    <!-- 默认插槽: 子标签 ElCheckbox / ElCheckboxButton -->
    <el-checkbox label="选项A" value="A" />
    <el-checkbox label="选项B" value="B" />
  </el-checkbox-group>
</template>
```

### 11.3 Events

```TypeScript
interface CheckboxGroupEvents {
    // 绑定值变化时触发
    change: (value: any[]) => void
}
```

---

## 12. ElSwitch 开关

表示两种相互对立的状态间的切换。

### 12.1 Props

```TypeScript
interface SwitchProps {
    // 绑定值(支持 v-model)
    modelValue?: boolean | string | number
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否显示加载中
    loading?: boolean // 默认: false
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 宽度
    width?: number | string
    // 无论图标或文本是否在点内显示
    inlinePrompt?: boolean // 默认: false
    // 打开时显示的图标
    activeIcon?: string | Component
    // 关闭时显示的图标
    inactiveIcon?: string | Component
    // 打开时的文字描述
    activeText?: string
    // 关闭时的文字描述
    inactiveText?: string
    // 打开时的值
    activeValue?: boolean | string | number // 默认: true
    // 关闭时的值
    inactiveValue?: boolean | string | number // 默认: false
    // 打开时的背景色(已废弃,使用 CSS var --el-switch-on-color)
    activeColor?: string
    // 关闭时的背景色(已废弃,使用 CSS var --el-switch-off-color)
    inactiveColor?: string
    // 边框颜色(已废弃)
    borderColor?: string
    // 原生 name 属性
    name?: string
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // switch 状态改变前的钩子(返回 false 或 Promise.reject 阻止切换)
    beforeChange?: () => Promise<boolean> | boolean
    // 原生 id 属性
    id?: string
    // 原生 tabindex
    tabindex?: string | number
}
```

### 12.2 Events

```TypeScript
interface SwitchEvents {
    // 状态发生变化时触发
    change: (value: boolean | string | number) => void
}
```

### 12.3 Exposes

```TypeScript
/**
 * ElSwitch 对外暴露的属性/方法类型定义
 */
interface SwitchExpose {
    /** 使 switch 获取焦点 */
    focus: () => void
}
```

---

## 13. ElDatePicker 日期选择器

用于选择或输入日期。

### 13.1 Props

```TypeScript
interface DatePickerProps {
    // 绑定值(支持 v-model)
    modelValue?: Date | string | number | Date[]
    // 完全只读
    readonly?: boolean // 默认: false
    // 禁用
    disabled?: boolean // 默认: false
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 文本框可输入
    editable?: boolean // 默认: true
    // 是否显示清除按钮
    clearable?: boolean // 默认: true
    // 非范围选择时的占位内容
    placeholder?: string
    // 范围选择时开始日期的占位内容
    startPlaceholder?: string
    // 范围选择时结束日期的占位内容
    endPlaceholder?: string
    // 显示类型
    type?: 'year' | 'years' | 'month' | 'months' | 'date' | 'dates' | 'datetime' | 'week' | 'datetimerange' | 'daterange' | 'monthrange' | 'yearrange' // 默认: 'date'
    // 显示在输入框中的格式
    format?: string // 默认: 'YYYY-MM-DD'
    // DatePicker 下拉框的类名
    popperClass?: string
    // 范围选择时的分隔符
    rangeSeparator?: string // 默认: '-'
    // 选择器打开时默认显示的时间
    defaultValue?: Date | [Date, Date]
    // 范围选择时选中日期所使用的当日内具体时刻
    defaultTime?: Date | [Date, Date]
    // 绑定值的格式(不指定则为 Date 对象)
    valueFormat?: string
    // 等价于原生 id 属性
    id?: string | [string, string]
    // 等价于原生 name 属性
    name?: string | [string, string]
    // 取消范围选择面板之间的联动
    unlinkPanels?: boolean // 默认: false
    // 自定义前缀图标
    prefixIcon?: string | Component // 默认: Date
    // 自定义清除图标
    clearIcon?: string | Component // 默认: CircleClose
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 判断该日期是否禁用的函数
    disabledDate?: (date: Date) => boolean
    // 快捷选项配置
    shortcuts?: Array<{ text: string, value: Date | Function }>
    // 设置自定义类名
    cellClassName?: (date: Date) => string
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
}
```

### 13.2 Slots与样式展示

```HTML
<template>
  <el-date-picker
    v-model="date"
    type="date"
    placeholder="选择日期"
    format="YYYY/MM/DD"
    value-format="YYYY-MM-DD"
  >
    <template #range-separator>
      <!-- range-separator 插槽: 自定义范围分隔符 -->
    </template>
    <template #prev-month>
      <!-- prev-month 插槽: 自定义"上个月"图标 -->
    </template>
    <template #next-month>
      <!-- next-month 插槽: 自定义"下个月"图标 -->
    </template>
    <template #prev-year>
      <!-- prev-year 插槽: 自定义"上一年"图标 -->
    </template>
    <template #next-year>
      <!-- next-year 插槽: 自定义"下一年"图标 -->
    </template>
  </el-date-picker>
</template>
```

### 13.3 Events

```TypeScript
interface DatePickerEvents {
    // 用户确认选定的值时触发
    change: (val: string | Date | number | string[] | Date[] | number[]) => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
    // 日期选择器显示/隐藏
    visibleChange: (visibility: boolean) => void
    // 选中日历日期后触发(仅在 daterange 中有效)
    calendarChange: (val: [Date, Date]) => void
    // 日期面板发生变化时触发
    panelChange: (date: Date | [Date, Date], mode: 'month' | 'year', view?: string) => void
}
```

### 13.4 Exposes

```TypeScript
/**
 * ElDatePicker 对外暴露的属性/方法类型定义
 */
interface DatePickerExpose {
    /** 使选择器获取焦点 */
    focus: () => void
    /** 打开日期选择器弹窗 */
    handleOpen: () => void
    /** 关闭日期选择器弹窗 */
    handleClose: () => void
}
```

---

## 14. ElTimePicker 时间选择器

用于选择或输入时间。

### 14.1 Props

```TypeScript
interface TimePickerProps {
    // 绑定值(支持 v-model)
    modelValue?: Date | string | number
    // 完全只读
    readonly?: boolean // 默认: false
    // 禁用
    disabled?: boolean // 默认: false
    // 文本框可输入
    editable?: boolean // 默认: true
    // 是否显示清除按钮
    clearable?: boolean // 默认: true
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 非范围选择时的占位内容
    placeholder?: string
    // 范围选择时开始时间的占位内容
    startPlaceholder?: string
    // 范围选择时结束时间的占位内容
    endPlaceholder?: string
    // 是否为时间范围选择
    isRange?: boolean // 默认: false
    // 是否使用箭头进行时间选择
    arrowControl?: boolean // 默认: false
    // 下拉框类名
    popperClass?: string
    // 范围选择时的分隔符
    rangeSeparator?: string // 默认: '-'
    // 显示在输入框中的格式
    format?: string // 默认: 'HH:mm:ss'
    // 选择器打开时默认时间
    defaultValue?: Date | [Date, Date]
    // 绑定值的格式
    valueFormat?: string
    // 原生 id 属性
    id?: string | [string, string]
    // 原生 name 属性
    name?: string
    // 前缀图标
    prefixIcon?: string | Component // 默认: Clock
    // 清除图标
    clearIcon?: string | Component // 默认: CircleClose
    // 禁止选择的小时
    disabledHours?: () => number[]
    // 禁止选择的分钟
    disabledMinutes?: (hour: number) => number[]
    // 禁止选择的秒
    disabledSeconds?: (hour: number, minute: number) => number[]
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 原生 tabindex
    tabindex?: string | number // 默认: 0
}
```

### 14.2 Events

```TypeScript
interface TimePickerEvents {
    // 用户确认选定的值时触发
    change: (val: Date | string | number) => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
    // 弹窗显示/隐藏时触发
    visibleChange: (visibility: boolean) => void
}
```

### 14.3 Exposes

```TypeScript
/**
 * ElTimePicker 对外暴露的属性/方法类型定义
 */
interface TimePickerExpose {
    /** 使选择器获取焦点 */
    focus: () => void
    /** 使选择器失去焦点 */
    blur: () => void
    /** 打开弹窗 */
    handleOpen: () => void
    /** 关闭弹窗 */
    handleClose: () => void
}
```

---

## 15. ElCascader 级联选择器

当一个数据集合有清晰的层级结构时，可通过级联选择器逐级查看并选择。

### 15.1 Props

```TypeScript
interface CascaderProps {
    // 绑定值(支持 v-model)
    modelValue?: string | number | array
    // 可选项数据源(键名可通过 Props 属性配置)
    options?: array
    // 配置选项
    props?: CascaderProps
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 占位文本
    placeholder?: string // 默认: 'Select'
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否支持清空
    clearable?: boolean // 默认: false
    // 输入框中是否显示选中值的完整路径
    showAllLevels?: boolean // 默认: true
    // 多选模式是否折叠标签
    collapseTags?: boolean // 默认: false
    // 折叠标签是否在 Tooltip 中展示
    collapseTagsTooltip?: boolean // 默认: false
    // 分隔符
    separator?: string // 默认: ' / '
    // 是否可搜索
    filterable?: boolean
    // 自定义搜索逻辑
    filterMethod?: (node: CascaderNode, keyword: string) => boolean
    // 搜索关键词输入的去抖延迟(毫秒)
    debounce?: number // 默认: 300
    // 筛选之前的钩子
    beforeFilter?: (value: string) => boolean | Promise<any>
    // 下拉框自定义类名
    popperClass?: string
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 标签类型
    tagType?: 'success' | 'info' | 'warning' | 'danger' // 默认: 'info'
    // 标签效果
    tagEffect?: 'light' | 'dark' | 'plain' // 默认: 'light'
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 显示的最大 tag 数量
    maxCollapseTags?: number // 默认: 1
    // 组件的空值配置
    emptyValues?: array
    // 清空后的默认值
    valueOnClear?: string | number | boolean | Function
    // 弹层在关闭后是否销毁
    persistent?: boolean // 默认: true
}
```

### 15.2 Slots与样式展示

```HTML
<template>
  <el-cascader v-model="value" :options="options" :props="cascaderProps">
    <template #default="{ node, data }">
      <!-- default 插槽: 自定义选项节点内容 -->
      <span>{{ data.label }}</span>
    </template>
    <template #empty>
      <!-- empty 插槽: 无匹配选项时的内容 -->
      <span>暂无数据</span>
    </template>
  </el-cascader>
</template>
```

### 15.3 Events

```TypeScript
interface CascaderEvents {
    // 选中节点变化时触发
    change: (value: CascaderValue) => void
    // 展开节点发生变化时触发
    expandChange: (value: CascaderValue) => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
    // 获得焦点时触发
    focus: (event: FocusEvent) => void
    // 下拉框出现/隐藏时触发
    visibleChange: (visible: boolean) => void
    // 多选模式下移除 tag 时触发
    removeTag: (value: CascaderNode['valueByOption']) => void
}
```

### 15.4 Exposes

```TypeScript
/**
 * ElCascader 对外暴露的属性/方法类型定义
 */
interface CascaderExpose {
    /** 获取选中的节点 */
    getCheckedNodes: (leafOnly: boolean) => CascaderNode[]
    /** cascader 面板的 ref */
    cascaderPanelRef: ComputedRef<any>
    /** 切换弹窗可见状态 */
    togglePopperVisible: (visible?: boolean) => void
    /** cascader 内容 ref */
    contentRef: ComputedRef<any>
}
```

---

## 16. ElSlider 滑块

通过拖动滑块在一个固定区间内进行选择。

### 16.1 Props

```TypeScript
interface SliderProps {
    // 绑定值(支持 v-model)
    modelValue?: number | number[] // 默认: 0
    // 最小值
    min?: number // 默认: 0
    // 最大值
    max?: number // 默认: 100
    // 是否禁用
    disabled?: boolean // 默认: false
    // 步长
    step?: number // 默认: 1
    // 是否显示输入框(仅非范围选择时有效)
    showInput?: boolean // 默认: false
    // 在显示输入框的情况下是否显示控制按钮
    showInputControls?: boolean // 默认: true
    // slider 包装器尺寸(vertical 时为高度)
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 输入框尺寸
    inputSize?: 'large' | 'default' | 'small' // 默认: 'small'
    // 是否显示间断点
    showStops?: boolean // 默认: false
    // 是否显示 tooltip
    showTooltip?: boolean // 默认: true
    // 格式化 tooltip 信息
    formatTooltip?: (value: number) => string
    // 是否为范围选择
    range?: boolean // 默认: false
    // 是否竖向模式
    vertical?: boolean // 默认: false
    // Slider 高度(竖向模式时必填)
    height?: string
    // aria-label
    label?: string
    // 当 range 为 true 时起始位置的 aria-label
    rangeStartLabel?: string
    // 当 range 为 true 时终止位置的 aria-label
    rangeEndLabel?: string
    // 格式化显示 aria-valuenow
    formatValueText?: (value: number) => string
    // 输入时的去抖延迟(毫秒)
    debounce?: number // 默认: 300
    // tooltip 的自定义类名
    tooltipClass?: string
    // tooltip 出现的位置
    placement?: string // 默认: 'top'
    // 标记(key 为数值,值为标记内容)
    marks?: object
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
}
```

### 16.2 Events

```TypeScript
interface SliderEvents {
    // 值改变时触发(松开鼠标后触发)
    change: (value: number | number[]) => void
    // 数据改变时触发(拖动时实时触发)
    input: (value: number | number[]) => void
}
```

---

## 17. ElRate 评分

用于评分。

### 17.1 Props

```TypeScript
interface RateProps {
    // 绑定值(支持 v-model)
    modelValue?: number // 默认: 0
    // 最大分值
    max?: number // 默认: 5
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 是否禁用
    disabled?: boolean // 默认: false
    // 是否允许半选
    allowHalf?: boolean // 默认: false
    // 低分和中等分数的界限值(值本身被划分在低分中)
    lowThreshold?: number // 默认: 2
    // 高分和中等分数的界限值(值本身被划分在高分中)
    highThreshold?: number // 默认: 4
    // 图标颜色(支持分段数组或对象配置)
    colors?: array | object // 默认: ['#F7BA2A', '#F7BA2A', '#F7BA2A']
    // 未选中图标的颜色
    voidColor?: string // 默认: '#C6D1DE'
    // 只读时未选中图标的颜色
    disabledVoidColor?: string // 默认: '#EFF2F7'
    // 图标组件(支持分段配置)
    icons?: array | object // 默认: [StarFilled, StarFilled, StarFilled]
    // 未选中的图标组件
    voidIcon?: string | Component // 默认: Star
    // 只读时未选中的图标组件
    disabledVoidIcon?: string | Component // 默认: StarFilled
    // 是否显示辅助文字
    showText?: boolean // 默认: false
    // 是否显示当前分数
    showScore?: boolean // 默认: false
    // 辅助文字的颜色
    textColor?: string // 默认: '#1F2D3D'
    // 辅助文字数组
    texts?: string[]
    // 分数显示模板
    scoreTemplate?: string // 默认: '{value}'
    // 是否可以重置值为 0
    clearable?: boolean // 默认: false
    // 原生 id 属性
    id?: string
    // aria-label
    label?: string
}
```

### 17.2 Events

```TypeScript
interface RateEvents {
    // 值改变时触发
    change: (value: number) => void
}
```

### 17.3 Exposes

```TypeScript
/**
 * ElRate 对外暴露的属性/方法类型定义
 */
interface RateExpose {
    /** 设置当前值 */
    setCurrentValue: (value: number) => void
    /** 重置当前值 */
    resetCurrentValue: () => void
}
```

---

## 18. ElColorPicker 颜色选择器

用于颜色选择,支持多种格式。

### 18.1 Props

```TypeScript
interface ColorPickerProps {
    // 绑定值(支持 v-model)
    modelValue?: string
    // 是否禁用
    disabled?: boolean // 默认: false
    // 尺寸
    size?: 'large' | 'default' | 'small'
    // 是否支持透明度选择
    showAlpha?: boolean // 默认: false
    // 颜色格式
    colorFormat?: 'hsl' | 'hsv' | 'hex' | 'rgb'
    // 弹出框自定义类名
    popperClass?: string
    // 预定义颜色
    predefine?: string[]
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
    // 原生 tabindex
    tabindex?: string | number // 默认: 0
    // aria-label
    label?: string
    // 原生 id 属性
    id?: string
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
}
```

### 18.2 Events

```TypeScript
interface ColorPickerEvents {
    // 绑定值变化时触发
    change: (value: string) => void
    // 面板中当前显示的颜色发生改变时触发
    activeChange: (value: string) => void
    // 获取焦点时触发
    focus: (event: FocusEvent) => void
    // 失去焦点时触发
    blur: (event: FocusEvent) => void
}
```

### 18.3 Exposes

```TypeScript
/**
 * ElColorPicker 对外暴露的属性/方法类型定义
 */
interface ColorPickerExpose {
    /** 当前颜色对象 */
    color: Color
    /** 手动显示颜色选择器 */
    show: () => void
    /** 手动隐藏颜色选择器 */
    hide: () => void
    /** 使组件获取焦点 */
    focus: () => void
    /** 使组件失去焦点 */
    blur: () => void
}
```

---

## 19. ElTransfer 穿梭框

### 19.1 Props

```TypeScript
interface TransferProps {
    // 绑定值(右侧列表的 key 集合,支持 v-model)
    modelValue?: array // 默认: []
    // 数据源
    data?: TransferDataItem[] // 默认: []
    // 是否可搜索
    filterable?: boolean // 默认: false
    // 搜索框占位文本
    filterPlaceholder?: string
    // 自定义搜索方法
    filterMethod?: (query: string, item: TransferDataItem) => boolean
    // 右侧列表元素的排列策略
    targetOrder?: 'original' | 'push' | 'unshift' // 默认: 'original'
    // 自定义列表标题
    titles?: [string, string] // 默认: ['List 1', 'List 2']
    // 自定义按钮文案
    buttonTexts?: [string, string] // 默认: []
    // 自定义数据项渲染函数
    renderContent?: (h: any, option: TransferDataItem) => VNode
    // 列表顶部勾选状态文案
    format?: { noChecked?: string, hasChecked?: string }
    // 数据源字段别名配置
    props?: { key: string, label: string, disabled: string }
    // 初始状态下左侧列表的已勾选项 key
    leftDefaultChecked?: array // 默认: []
    // 初始状态下右侧列表的已勾选项 key
    rightDefaultChecked?: array // 默认: []
    // 是否触发表单校验
    validateEvent?: boolean // 默认: true
}
```

### 19.2 Slots与样式展示

```HTML
<template>
  <el-transfer v-model="value" :data="data">
    <template #default="{ option }">
      <!-- default 插槽: 自定义数据项内容 -->
      <span>{{ option.label }} - {{ option.key }}</span>
    </template>
    <template #left-footer>
      <!-- left-footer 插槽: 左侧列表底部内容 -->
      <el-button size="small">操作</el-button>
    </template>
    <template #right-footer>
      <!-- right-footer 插槽: 右侧列表底部内容 -->
      <el-button size="small">操作</el-button>
    </template>
  </el-transfer>
</template>
```

### 19.3 Events

```TypeScript
interface TransferEvents {
    // 右侧列表变化时触发
    change: (value: string[], direction: 'left' | 'right', movedKeys: string[]) => void
    // 左侧列表勾选项变化时触发
    leftCheckChange: (checkedKeys: string[], changeKeys: string[]) => void
    // 右侧列表勾选项变化时触发
    rightCheckChange: (checkedKeys: string[], changeKeys: string[]) => void
}
```

### 19.4 Exposes

```TypeScript
/**
 * ElTransfer 对外暴露的属性/方法类型定义
 */
interface TransferExpose {
    /** 清空某个面板的搜索关键词 */
    clearQuery: (which: 'left' | 'right') => void
    /** 左侧面板引用 */
    leftPanel: Ref<TransferPanelInstance>
    /** 右侧面板引用 */
    rightPanel: Ref<TransferPanelInstance>
}
```

---

## 20. ElUpload 上传

通过点击或者拖拽上传文件。

### 20.1 Props

```TypeScript
interface UploadProps {
    // 请求 URL
    action?: string // 默认: '#'
    // 设置上传的请求头部
    headers?: Headers | Record<string, any>
    // 设置上传请求方法
    method?: string // 默认: 'post'
    // 是否支持多选文件
    multiple?: boolean // 默认: false
    // 上传时附带的额外参数
    data?: Record<string, any> | ((rawFile: UploadRawFile) => Record<string, any>)
    // 上传的文件字段名
    name?: string // 默认: 'file'
    // 是否携带 cookie
    withCredentials?: boolean // 默认: false
    // 是否显示已上传文件列表
    showFileList?: boolean // 默认: true
    // 是否启用拖拽上传
    drag?: boolean // 默认: false
    // 接受的文件类型
    accept?: string
    // 点击文件列表中已上传的文件时的钩子
    onPreview?: (uploadFile: UploadFile) => void
    // 文件列表移除文件时的钩子
    onRemove?: (uploadFile: UploadFile, uploadFiles: UploadFiles) => void
    // 文件上传成功时的钩子
    onSuccess?: (response: any, uploadFile: UploadFile, uploadFiles: UploadFiles) => void
    // 文件上传失败时的钩子
    onError?: (error: Error, uploadFile: UploadFile, uploadFiles: UploadFiles) => void
    // 文件上传时的钩子
    onProgress?: (event: UploadProgressEvent, uploadFile: UploadFile, uploadFiles: UploadFiles) => void
    // 文件状态改变时的钩子(添加、上传成功和上传失败时都会被调用)
    onChange?: (uploadFile: UploadFile, uploadFiles: UploadFiles) => void
    // 文件超出限制时的钩子
    onExceed?: (files: File[], uploadFiles: UploadUserFile[]) => void
    // 上传文件之前的钩子(返回 false 或 Promise.reject 取消上传)
    beforeUpload?: (rawFile: UploadRawFile) => Awaitable<boolean | void | File | Blob | null | undefined>
    // 删除文件前的钩子(返回 false 或 Promise.reject 取消删除)
    beforeRemove?: (uploadFile: UploadFile, uploadFiles: UploadFiles) => Awaitable<boolean>
    // 默认上传文件(支持 v-model:file-list)
    fileList?: UploadUserFile[] // 默认: []
    // 文件列表类型
    listType?: 'text' | 'picture' | 'picture-card' // 默认: 'text'
    // 是否在选取文件后自动上传
    autoUpload?: boolean // 默认: true
    // 覆盖默认的 Xhr 行为(自定义上传)
    httpRequest?: (options: UploadRequestOptions) => XMLHttpRequest | Promise<unknown>
    // 是否禁用上传
    disabled?: boolean // 默认: false
    // 允许上传文件的最大数量
    limit?: number
    // 原生 crossorigin 属性
    crossorigin?: 'anonymous' | 'use-credentials'
}
```

### 20.2 Slots与样式展示

```HTML
<template>
  <el-upload action="https://example.com/upload" :on-success="handleSuccess">
    <!-- 默认插槽: 自定义默认内容(触发文件选择框) -->
    <el-button type="primary">点击上传</el-button>
    <template #trigger>
      <!-- trigger 插槽: 触发文件选择框的内容 -->
    </template>
    <template #tip>
      <!-- tip 插槽: 提示说明文字 -->
      <div class="el-upload__tip">只能上传 jpg/png 文件，且不超过 500kb</div>
    </template>
    <template #file="{ file }">
      <!-- file 插槽: 自定义文件列表展示 -->
    </template>
  </el-upload>
</template>
```

### 20.3 Exposes

```TypeScript
/**
 * ElUpload 对外暴露的属性/方法类型定义
 */
interface UploadExpose {
    /** 取消上传请求 */
    abort: (file: UploadFile) => void
    /** 手动上传文件列表 */
    submit: () => void
    /** 清空已上传的文件列表(该方法不支持在 before-upload 中调用) */
    clearFiles: (status?: UploadStatus[]) => void
    /** 手动选择文件 */
    handleStart: (rawFile: UploadRawFile) => void
    /** 手动移除文件 */
    handleRemove: (file: UploadFile | UploadRawFile, rawFile?: UploadRawFile) => void
}
```

---

## 21. ElTreeSelect 树形选择

结合 Tree 和 Select 的选择器。

同时支持 `ElTree` 和 `ElSelect` 的所有属性。

### 21.1 Props (额外属性)

```TypeScript
interface TreeSelectExtraProps {
    // 树形数据
    data?: array
    // 缓存 options 中 value 所对应的 label, 适用于异步懒加载
    cacheData?: { value: any, label: string, disabled?: boolean }[]
}
```

### 21.2 Slots与样式展示

```HTML
<template>
  <el-tree-select v-model="value" :data="treeData" :render-after-expand="false">
    <template #default="{ node, data }">
      <!-- default 插槽: 自定义树节点内容 -->
      <span>{{ node.label }}</span>
    </template>
    <template #prefix>
      <!-- prefix 插槽: 输入框前缀 -->
    </template>
    <template #empty>
      <!-- empty 插槽: 内容为空的时候 -->
    </template>
  </el-tree-select>
</template>
```

### 21.3 Events

同时支持 `ElTree` 和 `ElSelect` 的所有事件。

---

## 22. ElAutocomplete 自动补全输入框

根据输入内容提供对应的输入建议。

### 22.1 Props

```TypeScript
interface AutocompleteProps {
    // 绑定值(支持 v-model)
    modelValue?: string
    // 占位文本
    placeholder?: string
    // 是否可清空
    clearable?: boolean // 默认: false
    // 是否禁用
    disabled?: boolean // 默认: false
    // 输入建议对象中用于显示的键名
    valueKey?: string // 默认: 'value'
    // 获取输入建议的去抖延迟(毫秒)
    debounce?: number // 默认: 300
    // 菜单弹出位置
    placement?: 'top' | 'top-start' | 'top-end' | 'bottom' | 'bottom-start' | 'bottom-end' // 默认: 'bottom-start'
    // 获取输入建议的方法
    fetchSuggestions?: (queryString: string, cb: (data: any[]) => void) => void | any[]
    // 是否在输入框获取焦点后就显示建议
    triggerOnFocus?: boolean // 默认: true
    // 在输入没有任何匹配建议时,按下回车是否触发 select 事件
    selectWhenUnmatched?: boolean // 默认: false
    // 原生 name 属性
    name?: string
    // 等价于原生 aria-label 属性
    label?: string
    // 是否隐藏远程加载时的加载图标
    hideLoading?: boolean // 默认: false
    // 下拉框自定义类名
    popperClass?: string
    // 是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 是否默认高亮远程搜索结果的第一项
    highlightFirstItem?: boolean // 默认: false
    // 下拉框是否与输入框同宽
    fitInputWidth?: boolean // 默认: false
    // 前缀图标
    prefixIcon?: string | Component
    // 后缀图标
    suffixIcon?: string | Component
}
```

### 22.2 Slots与样式展示

```HTML
<template>
  <el-autocomplete
    v-model="state"
    :fetch-suggestions="querySearch"
    placeholder="请输入内容"
    @select="handleSelect"
  >
    <template #default="{ item }">
      <!-- default 插槽: 自定义输入建议条目 -->
      <span>{{ item.value }}</span>
    </template>
    <template #prefix>
      <!-- prefix 插槽: 输入框头部 -->
    </template>
    <template #suffix>
      <!-- suffix 插槽: 输入框尾部 -->
    </template>
    <template #prepend>
      <!-- prepend 插槽: 输入框前置内容 -->
    </template>
    <template #append>
      <!-- append 插槽: 输入框后置内容 -->
    </template>
    <template #loading>
      <!-- loading 插槽: 自定义加载区域 -->
    </template>
  </el-autocomplete>
</template>
```

### 22.3 Events

```TypeScript
interface AutocompleteEvents {
    // 点击选中建议项时触发
    select: (item: any) => void
    // 在 Input 值改变时触发
    change: (value: string) => void
}
```

### 22.4 Exposes

```TypeScript
/**
 * ElAutocomplete 对外暴露的属性/方法类型定义
 */
interface AutocompleteExpose {
    /** autocomplete 输入框是否被激活 */
    activated: Ref<boolean>
    /** 使 input 失去焦点 */
    blur: () => void
    /** 折叠建议列表 */
    close: () => void
    /** 使 input 获取焦点 */
    focus: () => void
    /** 手动触发选中建议事件 */
    handleSelect: (item: any) => void
    /** 手动触发键盘回车事件 */
    handleKeyEnter: () => Promise<void>
    /** 当前高亮的建议项索引 */
    highlightedIndex: Ref<number>
    /** 手动高亮某项 */
    highlight: (index: number) => void
    /** ElInput 组件引用 */
    inputRef: Ref<ElInputInstance>
    /** 远程获取建议的加载状态 */
    loading: Ref<boolean>
    /** ElTooltip 组件引用 */
    popperRef: Ref<ElTooltipInstance>
    /** 当前建议列表 */
    suggestions: Ref<any[]>
}
```
