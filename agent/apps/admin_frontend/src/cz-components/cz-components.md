# cz-components 组件说明文档

## 目录结构

```
cz-components/
├── basic/              # 基础组件
├── business/           # 业务组件
├── data-display/       # 数据展示组件
├── data-table/         # 数据表格组件
├── Editor/             # 编辑器组件
├── feedback/           # 反馈组件
├── form-input/         # 表单输入组件
├── layout/             # 布局组件
└── media/              # 媒体组件
```

---

## 一、basic 基础组件

### 1.1 Icon

**路径**: `basic/Icon/src/Icon.vue`

**功能**: 图标渲染组件，支持 Iconify 在线图标和本地 SVG 图标。

**Props**:

```js
{
  icon: {
    type: String,
    default: ''
    // 图标名称。Iconify 格式如 'ep:edit'，本地 SVG 格式如 'svg-icon:xxx'
  },
  color: {
    type: String,
    default: ''
    // 图标颜色，支持 CSS 颜色值
  },
  size: {
    type: Number,
    default: 16
    // 图标大小，单位 px
  },
  svgClass: {
    type: String,
    default: ''
    // 当使用本地 SVG 图标时附加的 CSS 类名
  }
}
```

---

### 1.2 IconSelect

**路径**: `basic/Icon/src/IconSelect.vue`

**功能**: 图标选择器，提供 Element Plus、Font Awesome 4/5 图标集的搜索与分页选择。

**Props**:

```js
{
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定值，当前选中图标名称
  },
  clearable: {
    type: Boolean,
    default: undefined
    // 是否可清空选中图标
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 选中图标变化时触发
  }
}
```

---

### 1.3 XButton

**路径**: `basic/XButton/src/XButton.vue`

**功能**: 增强型按钮组件，支持前置/后置图标、加载状态和权限控制。

**Props**:

```js
{
  modelValue: {
    type: Boolean,
    default: undefined
    // 可用于 v-model 绑定按钮状态
  },
  loading: {
    type: Boolean,
    default: false
    // 是否为加载中状态
  },
  preIcon: {
    type: String,
    default: ''
    // 前置图标名称
  },
  postIcon: {
    type: String,
    default: ''
    // 后置图标名称
  },
  title: {
    type: String,
    default: ''
    // 按钮文字
  },
  type: {
    type: String,
    default: ''
    // 按钮类型
    // 可选值: '' | 'primary' | 'success' | 'warning' | 'danger' | 'info'
  },
  link: {
    type: Boolean,
    default: false
    // 是否为链接按钮
  },
  circle: {
    type: Boolean,
    default: false
    // 是否为圆形按钮
  },
  round: {
    type: Boolean,
    default: false
    // 是否为圆角按钮
  },
  plain: {
    type: Boolean,
    default: false
    // 是否为朴素按钮
  },
  onClick: {
    type: Function,
    default: undefined
    // 点击回调函数
  }
}
```

---

### 1.4 XTextButton

**路径**: `basic/XButton/src/XTextButton.vue`

**功能**: 文字链接按钮，与 XButton 相同的属性，默认 type 为 `'primary'`，渲染为 `el-button link` 样式。

**Props**: 同 XButton，但 `type` 默认值为 `'primary'`。

---

### 1.5 IFrame

**路径**: `basic/IFrame/src/IFrame.vue`

**功能**: 嵌入式 iframe 容器，支持加载状态提示。

**Props**:

```js
{
  src: {
    type: String,
    default: ''
    // iframe 加载的 URL 地址
  }
}
```

---

### 1.6 MapDialog

**路径**: `basic/Map/src/MapDialog.vue`

**功能**: 百度地图选点弹窗组件，支持搜索地址、点击地图拾取经纬度。

**Emits**:

```js
{
  confirm: {
    params: {
      longitude: Number,  // 经度
      latitude: Number,   // 纬度
      address: String     // 地址文本
    }
    // 点击确认后触发
  }
}
```

**Expose**:

```js
{
  open: {
    params: {
      longitude?: Number,  // 初始经度
      latitude?: Number    // 初始纬度
    }
    // 打开弹窗，可传入初始坐标定位
  }
}
```

---

### 1.7 Draggable

**路径**: `basic/Draggable/index.vue`

**功能**: 拖拽排序列表组件，支持新增、删除项和数量限制。

**Props**:

```js
{
  modelValue: {
    type: Array,
    required: true
    // v-model 绑定的列表数据
  },
  emptyItem: {
    type: Any,
    default: {}
    // 新增空项时的默认值模板
  },
  limit: {
    type: Number,
    default: 0
    // 列表项数量上限，0 表示不限制
  },
  min: {
    type: Number,
    default: 1
    // 列表项最少数量
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: Array }
    // 列表数据变化时触发
  }
}
```

---

### 1.8 RouterSearch

**路径**: `basic/RouterSearch/index.vue`

**功能**: 路由/菜单搜索弹窗组件，支持键盘快捷键 `Ctrl+K` 唤起搜索。

**Props**:

```js
{
  isModal: {
    type: Boolean,
    default: true
    // 是否以弹窗模式显示
  },
  color: {
    type: String,
    default: undefined
    // 搜索图标颜色
  }
}
```

**Expose**:

```js
{
  openSearch: {
    params: {
    }
    // 手动打开搜索弹窗
  }
}
```

---

### 1.9 VerticalButtonGroup

**路径**: `basic/VerticalButtonGroup/index.vue`

**功能**: 垂直排列按钮组容器，通过 CSS 覆写 el-button-group 为纵向布局。

**Props**: 无

---

## 二、form-input 表单输入组件

### 2.1 Form

**路径**: `form-input/Form/src/Form.vue`

**功能**: 动态表单组件，基于 JSON Schema 配置自动渲染表单项，支持栅格布局。

**Props**:

```js
{
  schema: {
    type: Array,  // FormSchema[]
    required: true
    // 表单配置数组，每项描述一个表单字段
    // FormSchema 包含: field, label, component, colProps, componentProps 等
  },
  isCol: {
    type: Boolean,
    default: false
    // 是否使用栅格布局
  },
  model: {
    type: Object,  // Recordable
    default: undefined
    // 外部传入的表单数据模型
  },
  autoSetPlaceholder: {
    type: Boolean,
    default: true
    // 是否自动设置 placeholder
  },
  isCustom: {
    type: Boolean,
    default: false
    // 是否使用自定义内容（slot）
  },
  labelWidth: {
    type: [String, Number],
    default: 'auto'
    // 表单标签宽度
  },
  vLoading: {
    type: Boolean,
    default: false
    // 是否显示加载遮罩
  }
}
```

**Expose**:

```js
{
  setValues: {
    params: { data: Object }
    // 批量设置表单字段值
  },
  formModel: {
    type: Object
    // 当前表单数据模型（响应式对象）
  },
  setProps: {
    params: { props: Object }
    // 动态更新表单属性
  },
  delSchema: {
    params: { field: String }
    // 删除指定字段的 schema
  },
  addSchema: {
    params: { formSchema: FormSchema, index?: Number }
    // 新增 schema 到指定位置
  },
  setSchema: {
    params: { schemaProps: FormSetPropsType[] }
    // 批量修改 schema 属性
  },
  getElFormRef: {
    type: ElFormInstance
    // 获取底层 el-form 实例引用
  }
}
```

---

### 2.2 Search

**路径**: `form-input/Search/src/Search.vue`

**功能**: 搜索栏组件，基于 Form 组件封装，提供搜索/重置按钮和可展开收起功能。

**Props**:

```js
{
  schema: {
    type: Array,  // FormSchema[]
    required: true
    // 搜索表单配置
  },
  isCol: {
    type: Boolean,
    default: undefined
    // 是否使用栅格布局
  },
  labelWidth: {
    type: [String, Number],
    default: undefined
    // 标签宽度
  },
  layout: {
    type: String,
    default: 'inline'
    // 布局模式
    // 可选值: 'inline' | 'bottom'
  },
  buttomPosition: {
    type: String,
    default: 'center'
    // 按钮位置
    // 可选值: 'left' | 'center' | 'right'
  },
  showSearch: {
    type: Boolean,
    default: true
    // 是否显示搜索按钮
  },
  showReset: {
    type: Boolean,
    default: true
    // 是否显示重置按钮
  },
  expand: {
    type: Boolean,
    default: false
    // 是否默认展开所有字段
  },
  expandField: {
    type: String,
    default: ''
    // 展开/收起分界字段名
  },
  inline: {
    type: Boolean,
    default: true
    // 是否行内表单
  },
  model: {
    type: Object,  // Recordable
    default: undefined
    // 外部表单数据模型
  }
}
```

**Emits**:

```js
{
  search: {
    params: { data: Object }
    // 点击搜索时触发，返回表单数据
  },
  reset: {
    params: { data: Object }
    // 点击重置时触发，返回重置后的表单数据
  }
}
```

---

### 2.3 InputPassword

**路径**: `form-input/InputPassword/src/InputPassword.vue`

**功能**: 密码输入框组件，支持显示/隐藏密码和强度指示条（使用 zxcvbn 算法）。

**Props**:

```js
{
  strength: {
    type: Boolean,
    default: false
    // 是否显示密码强度指示条
  },
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定的密码值
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 密码值变化时触发
  }
}
```

---

### 2.4 Crontab

**路径**: `form-input/Crontab/src/Crontab.vue`

**功能**: Cron 表达式生成器，支持秒/分/时/日/月/周/年 7 个维度的可视化配置。

**Props**:

```js
{
  modelValue: {
    type: String,
    default: '* * * * * ?'
    // v-model 绑定的 Cron 表达式
  },
  shortcuts: {
    type: Array,  // shortcutsType[]
    default: undefined
    // 快捷 Cron 表达式列表
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // Cron 表达式变化时触发
  }
}
```

---

### 2.5 ColorInput

**路径**: `form-input/ColorInput/index.vue`

**功能**: 颜色选择输入框，整合 el-color-picker 和 el-input，显示和编辑十六进制颜色值。

**Props**:

```js
{
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定的颜色值，十六进制格式如 '#FF0000'
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 颜色值变化时触发
  }
}
```

---

### 2.6 InputWithColor

**路径**: `form-input/InputWithColor/index.vue`

**功能**: 带颜色选择器的文本输入框，文本和颜色分别通过双 v-model 绑定。

**Props**:

```js
{
  modelValue: {
    type: String,
    required: true
    // v-model 绑定的文本值
  },
  color: {
    type: String,
    required: true
    // v-model:color 绑定的颜色值
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 文本变化时触发
  },
  'update:color': {
    params: { value: String }
    // 颜色变化时触发
  }
}
```

---

### 2.7 ShortcutDateRangePicker

**路径**: `form-input/ShortcutDateRangePicker/index.vue`

**功能**: 快捷日期范围选择器，提供 1天/7天/30天 快捷按钮和日期范围选择器。

**Emits**:

```js
{
  change: {
    params: {
      times: [Date, Date]
    }
    // 日期范围变化时触发
  }
}
```

**Expose**:

```js
{
  times: {
    type: Array // [Date, Date]
    // 当前选中的时间范围
  }
}
```

---

## 三、data-table 数据表格组件

### 3.1 Table

**路径**: `data-table/Table/src/Table.vue`

**功能**: 增强型表格组件，基于 el-table 封装，支持 JSON 配置列、分页、选择、排序。

**Props**:

```js
{
  pageSize: {
    type: Number,
    default: 10
    // 每页条数
  },
  currentPage: {
    type: Number,
    default: 1
    // 当前页码
  },
  selection: {
    type: Boolean,
    default: undefined
    // 是否显示多选列
  },
  showOverflowTooltip: {
    type: Boolean,
    default: true
    // 内容超出时是否显示 tooltip
  },
  columns: {
    type: Array,  // TableColumn[]
    default: () => []
    // 表格列配置数组
    // TableColumn 包含: field, label, width, formatter, slots 等
  },
  expand: {
    type: Boolean,
    default: undefined
    // 是否显示展开行
  },
  pagination: {
    type: Object,  // Pagination | undefined
    default: undefined
    // 分页配置，传入则显示分页器
  },
  reserveSelection: {
    type: Boolean,
    default: false
    // 翻页时是否保留之前选中的数据
  },
  loading: {
    type: Boolean,
    default: false
    // 是否显示加载状态
  },
  reserveIndex: {
    type: Boolean,
    default: false
    // 序号是否连续（翻页后继续递增）
  },
  align: {
    type: String,
    default: 'center'
    // 单元格对齐方式
    // 可选值: 'left' | 'center' | 'right'
  },
  headerAlign: {
    type: String,
    default: 'center'
    // 表头对齐方式
    // 可选值: 'left' | 'center' | 'right'
  },
  data: {
    type: Array,  // Recordable[]
    default: () => []
    // 表格数据
  }
}
```

**Expose**:

```js
{
  setProps: {
    params: { props: Object }
    // 动态更新表格属性
  },
  setColumn: {
    params: { columnProps: TableSetPropsType[] }
    // 动态修改列配置
  },
  selections: {
    type: Array  // Recordable[]
    // 当前选中行数据
  }
}
```

---

### 3.2 Descriptions

**路径**: `data-table/Descriptions/src/Descriptions.vue`

**功能**: 详情描述列表组件，支持折叠展开、字典值自动翻译、日期格式化。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 描述列表标题
  },
  message: {
    type: String,
    default: ''
    // 标题旁的提示信息
  },
  collapse: {
    type: Boolean,
    default: true
    // 是否支持折叠
  },
  columns: {
    type: Number,
    default: 1
    // 每行展示的列数
  },
  schema: {
    type: Array,  // DescriptionsSchema[]
    default: () => []
    // 描述项配置数组
    // DescriptionsSchema 包含: field, label, dateFormat, dictType, slots 等
  },
  data: {
    type: Object,
    default: () => ({})
    // 数据源对象
  }
}
```

---

### 3.3 Pagination

**路径**: `data-table/Pagination/index.vue`

**功能**: 分页器组件，封装 el-pagination，提供页码和每页条数的双向绑定。

**Props**:

```js
{
  total: {
    type: Number,
    required: true
    // 总条数
  },
  page: {
    type: Number,
    default: 1
    // v-model:page 当前页码
  },
  limit: {
    type: Number,
    default: 20
    // v-model:limit 每页条数
  },
  pagerCount: {
    type: Number,
    default: undefined
    // 设置最大页码按钮数，超过此值会折叠
  }
}
```

**Emits**:

```js
{
  'update:page': {
    params: { value: Number }
    // 页码变化时触发
  },
  'update:limit': {
    params: { value: Number }
    // 每页条数变化时触发
  },
  pagination: {
    params: {}
    // 页码或每页条数变化时统一触发
  }
}
```

---

### 3.4 TableSelectForm

**路径**: `data-table/Table/src/TableSelectForm.vue`

**功能**: 列表选择通用弹窗组件，提供带分页的多选表格弹窗。

**Props**:

```js
{
  modelValue: {
    type: Array,  // any[]
    default: () => []
    // v-model 绑定的已选数据
  },
  title: {
    type: String,
    default: '选择'
    // 弹窗标题
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: Number[] }
    // 确认选择后触发，返回选中数据
  }
}
```

**Expose**:

```js
{
  open: {
    params: {
      getListFunc: Function
    }
    // 打开弹窗并传入数据获取函数
    // getListFunc 接收 { pageNo, pageSize } 参数，需返回 { list, total }
  }
}
```

---

## 四、data-display 数据展示组件

### 4.1 CountTo

**路径**: `data-display/CountTo/src/CountTo.vue`

**功能**: 数字滚动动画组件，实现从起始值到目标值的数字过渡动画。

**Props**:

```js
{
  startVal: {
    type: Number,
    default: 0
    // 起始值
  },
  endVal: {
    type: Number,
    default: 0
    // 目标值
  },
  duration: {
    type: Number,
    default: 3000
    // 动画持续时间，单位 ms
  },
  autoplay: {
    type: Boolean,
    default: true
    // 是否自动开始动画
  },
  decimals: {
    type: Number,
    default: 0
    // 小数位数
  },
  decimal: {
    type: String,
    default: '.'
    // 小数点符号
  },
  separator: {
    type: String,
    default: ','
    // 千位分隔符
  },
  prefix: {
    type: String,
    default: ''
    // 前缀文本
  },
  suffix: {
    type: String,
    default: ''
    // 后缀文本
  },
  useEasing: {
    type: Boolean,
    default: true
    // 是否使用缓动函数
  },
  easingFn: {
    type: Function,
    default: undefined
    // 自定义缓动函数，签名: (t, b, c, d) => number
  }
}
```

**Expose**:

```js
{
  pauseResume: {
    params: {}
    // 暂停/恢复动画
  },
  reset: {
    params: {}
    // 重置到起始值
  },
  start: {
    params: {}
    // 开始动画
  },
  pause: {
    params: {}
    // 暂停动画
  }
}
```

---

### 4.2 DictTag

**路径**: `data-display/DictTag/src/DictTag.vue`

**功能**: 字典标签组件，根据字典类型和值自动渲染对应颜色的 el-tag。

**Props**:

```js
{
  type: {
    type: String,
    required: true
    // 字典类型，对应 DICT_TYPE 中的枚举值
  },
  value: {
    type: [String, Number, Boolean, Array],
    required: true
    // 字典值，支持多个值（数组或逗号分隔字符串）
  },
  separator: {
    type: String,
    default: ','
    // 多值时的分隔符
  },
  gutter: {
    type: String,
    default: '5px'
    // 多个标签之间的间距
  }
}
```

---

### 4.3 Echart

**路径**: `data-display/Echart/src/Echart.vue`

**功能**: ECharts 图表容器组件，支持自动适应尺寸变化和暗黑模式。

**Props**:

```js
{
  options: {
    type: Object,  // EChartsOption
    required: true
    // ECharts 配置项，参考 ECharts 官方文档
  },
  width: {
    type: [Number, String],
    default: ''
    // 图表宽度，默认 100%
  },
  height: {
    type: [Number, String],
    default: '500px'
    // 图表高度
  }
}
```

---

### 4.4 Highlight

**路径**: `data-display/Highlight/src/Highlight.vue`

**功能**: 文本关键词高亮组件，将匹配的关键词用指定颜色渲染，支持点击。

**Props**:

```js
{
  tag: {
    type: String,
    default: 'span'
    // 容器 HTML 标签名
  },
  keys: {
    type: Array,  // String[]
    default: () => []
    // 需要高亮的关键词列表
  },
  color: {
    type: String,
    default: 'var(--el-color-primary)'
    // 高亮颜色
  }
}
```

**Emits**:

```js
{
  click: {
    params: {
      key: String
    }
    // 点击高亮关键词时触发
  }
}
```

---

### 4.5 MarkdownView

**路径**: `data-display/MarkdownView/index.vue`

**功能**: Markdown 渲染组件，支持代码语法高亮和一键复制代码块。

**Props**:

```js
{
  content: {
    type: String,
    required: true
    // Markdown 文本内容
  }
}
```

---

## 五、feedback 反馈组件

### 5.1 Dialog

**路径**: `feedback/Dialog/src/Dialog.vue`

**功能**: 增强型弹窗组件，基于 el-dialog 封装，支持全屏切换、滚动条和拖拽。

**Props**:

```js
{
  modelValue: {
    type: Boolean,
    default: false
    // v-model 控制弹窗显示/隐藏
  },
  title: {
    type: String,
    default: 'Dialog'
    // 弹窗标题
  },
  fullscreen: {
    type: Boolean,
    default: true
    // 是否显示全屏切换按钮
  },
  width: {
    type: [String, Number],
    default: '40%'
    // 弹窗宽度
  },
  scroll: {
    type: Boolean,
    default: false
    // 是否开启内容区滚动条
  },
  maxHeight: {
    type: [String, Number],
    default: '400px'
    // scroll 为 true 时内容区最大高度
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: Boolean }
    // 弹窗关闭时触发
  }
}
```

**Slots**:

- `default` - 弹窗主体内容
- `title` - 自定义标题
- `footer` - 底部按钮区

---

### 5.2 Backtop

**路径**: `feedback/Backtop/src/Backtop.vue`

**功能**: 回到顶部按钮，自动绑定到布局滚动容器。

**Props**: 无（自动定位到布局滚动区域）

---

### 5.3 Error

**路径**: `feedback/Error/src/Error.vue`

**功能**: 错误页面组件，支持 404/500/403 三种错误类型的展示。

**Props**:

```js
{
  type: {
    type: String,
    default: '404'
    // 错误类型
    // 可选值: '404' | '500' | '403'
  }
}
```

**Emits**:

```js
{
  errorClick: {
    params: {
      type: String
    }
    // 点击返回按钮时触发，传入当前错误类型
  }
}
```

---

### 5.4 Infotip

**路径**: `feedback/Infotip/src/Infotip.vue`

**功能**: 提示信息面板组件，以编号列表展示说明文字，支持关键词高亮和点击。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 提示标题
  },
  schema: {
    type: Array,  // Array<string | TipSchema>
    required: true
    // 提示内容列表
    // TipSchema: { label: String, keys: String[] }
  },
  showIndex: {
    type: Boolean,
    default: true
    // 是否显示编号序号
  },
  highlightColor: {
    type: String,
    default: 'var(--el-color-primary)'
    // 关键词高亮颜色
  }
}
```

**Emits**:

```js
{
  click: {
    params: {
      key: String
    }
    // 点击高亮关键词时触发
  }
}
```

---

### 5.5 Tooltip

**路径**: `feedback/Tooltip/src/Tooltip.vue`

**功能**: 简化的文字提示组件，在标题文字后附带问号图标悬浮提示。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 显示文本
  },
  message: {
    type: String,
    default: ''
    // tooltip 悬浮提示内容
  },
  icon: {
    type: String,
    default: 'ep:question-filled'
    // 提示图标名称
  }
}
```

---

### 5.6 DocAlert

**路径**: `feedback/DocAlert/index.vue`

**功能**: 文档链接提示条，以 el-alert 展示文档链接，点击可跳转。

**Props**:

```js
{
  title: {
    type: String,
    default: undefined
    // 文档标题
  },
  url: {
    type: String,
    default: undefined
    // 文档链接地址
  }
}
```

> 显示受环境变量 `VITE_APP_DOCALERT_ENABLE` 控制，设置为 `'false'` 时隐藏。

---

## 六、layout 布局组件

### 6.1 CardTitle

**路径**: `layout/Card/src/CardTitle.vue`

**功能**: 卡片标题组件，带左侧主题色竖线装饰。

**Props**:

```js
{
  title: {
    type: String,
    required: true
    // 标题文字
  }
}
```

---

### 6.2 ConfigGlobal

**路径**: `layout/ConfigGlobal/src/ConfigGlobal.vue`

**功能**: 全局配置提供器，封装 ElConfigProvider，提供主题、国际化、响应式适配。

**Props**:

```js
{
  size: {
    type: String,
    default: 'default'
    // 组件全局尺寸
    // 可选值: 'default' | 'small' | 'large'
  }
}
```

---

### 6.3 ContentDetailWrap

**路径**: `layout/ContentDetailWrap/src/ContentDetailWrap.vue`

**功能**: 详情页容器组件，提供粘性顶部导航栏（含返回按钮和标题）+ 卡片内容区。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 页面标题
  },
  message: {
    type: String,
    default: ''
    // 附加信息
  }
}
```

**Emits**:

```js
{
  back: {
    params: {
    }
    // 点击返回按钮时触发
  }
}
```

**Slots**:

- `default` - 主体内容
- `title` - 自定义标题
- `right` - 顶部右侧操作区

---

### 6.4 ContentWrap

**路径**: `layout/ContentWrap/src/ContentWrap.vue`

**功能**: 内容卡片包裹组件，提供带标题和提示信息的 el-card 容器。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 卡片标题，不设置则不显示头部
  },
  message: {
    type: String,
    default: ''
    // 标题旁问号提示信息
  },
  bodyStyle: {
    type: Object,
    default: { padding: '10px' }
    // 卡片 body 区域自定义样式
  }
}
```

**Slots**:

- `default` - 卡片主体内容
- `header` - 标题右侧额外内容

---

### 6.5 Sticky

**路径**: `layout/Sticky/src/Sticky.vue`

**功能**: 粘性定位组件，监听滚动事件实现元素吸顶/吸底效果。

**Props**:

```js
{
  offset: {
    type: Number,
    default: 0
    // 距离顶部或底部的偏移量，单位 px
  },
  zIndex: {
    type: Number,
    default: 999
    // 堆叠层级
  },
  className: {
    type: String,
    default: ''
    // 附加 CSS 类名
  },
  position: {
    type: String,
    default: 'top'
    // 吸附方向
    // 可选值: 'top' | 'bottom'
  }
}
```

---

### 6.6 SummaryCard

**路径**: `layout/SummaryCard/index.vue`

**功能**: 统计卡片组件，展示带图标、数值动画和百分比变化的统计指标。

**Props**:

```js
{
  title: {
    type: String,
    default: ''
    // 指标名称
  },
  tooltip: {
    type: String,
    default: ''
    // 悬浮提示文字
  },
  icon: {
    type: String,
    default: ''
    // 图标名称
  },
  iconColor: {
    type: String,
    default: ''
    // 图标颜色 CSS 类名
  },
  iconBgColor: {
    type: String,
    default: ''
    // 图标背景色 CSS 类名
  },
  prefix: {
    type: String,
    default: ''
    // 数值前缀，如 '¥'
  },
  value: {
    type: Number,
    default: 0
    // 指标数值
  },
  decimals: {
    type: Number,
    default: 0
    // 小数位数
  },
  percent: {
    type: [Number, String],
    default: undefined
    // 百分比变化值，正数红色箭头朝上，负数绿色箭头朝下
  }
}
```

---

## 七、media 媒体组件

### 7.1 UploadFile

**路径**: `media/UploadFile/src/UploadFile.vue`

**功能**: 文件上传组件，支持多文件上传、文件类型/大小限制、禁用态展示。

**Props**:

```js
{
  modelValue: {
    type: [String, Array],  // string | string[]
    required: true
    // v-model 绑定值，文件 URL 字符串（逗号分隔）或 URL 数组
  },
  fileType: {
    type: Array,
    default: ['doc', 'xls', 'ppt', 'txt', 'pdf']
    // 允许的文件扩展名列表
  },
  fileSize: {
    type: Number,
    default: 5
    // 单文件大小限制，单位 MB
  },
  limit: {
    type: Number,
    default: 5
    // 最多上传文件数量
  },
  autoUpload: {
    type: Boolean,
    default: true
    // 是否选择后自动上传
  },
  drag: {
    type: Boolean,
    default: false
    // 是否支持拖拽上传
  },
  isShowTip: {
    type: Boolean,
    default: true
    // 是否显示文件限制提示
  },
  disabled: {
    type: Boolean,
    default: false
    // 是否禁用上传
  },
  directory: {
    type: String,
    default: undefined
    // 上传目录路径
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String | String[] }
    // 文件列表变化时触发
  }
}
```

---

### 7.2 UploadImg

**路径**: `media/UploadFile/src/UploadImg.vue`

**功能**: 单图上传组件，支持拖拽上传、图片预览、编辑替换和删除。

**Props**:

```js
{
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定的图片 URL
  },
  drag: {
    type: Boolean,
    default: true
    // 是否支持拖拽上传
  },
  disabled: {
    type: Boolean,
    default: false
    // 是否禁用上传
  },
  fileSize: {
    type: Number,
    default: 5
    // 图片大小限制，单位 MB
  },
  fileType: {
    type: Array,
    default: ['image/jpeg', 'image/png', 'image/gif']
    // 允许的 MIME 类型
  },
  height: {
    type: String,
    default: '150px'
    // 组件高度
  },
  width: {
    type: String,
    default: '150px'
    // 组件宽度
  },
  borderradius: {
    type: String,
    default: '8px'
    // 边框圆角
  },
  showDelete: {
    type: Boolean,
    default: true
    // 是否显示删除按钮
  },
  showBtnText: {
    type: Boolean,
    default: true
    // 是否显示操作按钮文字
  },
  directory: {
    type: String,
    default: undefined
    // 上传目录路径
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 图片 URL 变化时触发
  }
}
```

---

### 7.3 UploadImgs

**路径**: `media/UploadFile/src/UploadImgs.vue`

**功能**: 多图上传组件，支持拖拽上传、图片预览和批量管理。

**Props**:

```js
{
  modelValue: {
    type: [String, Array],  // string | string[]
    required: true
    // v-model 绑定值，图片 URL 数组
  },
  drag: {
    type: Boolean,
    default: true
    // 是否支持拖拽上传
  },
  disabled: {
    type: Boolean,
    default: false
    // 是否禁用上传
  },
  limit: {
    type: Number,
    default: 5
    // 最多上传图片数量
  },
  fileSize: {
    type: Number,
    default: 5
    // 图片大小限制，单位 MB
  },
  fileType: {
    type: Array,
    default: ['image/jpeg', 'image/png', 'image/gif']
    // 允许的 MIME 类型
  },
  height: {
    type: String,
    default: '150px'
    // 图片卡片高度
  },
  width: {
    type: String,
    default: '150px'
    // 图片卡片宽度
  },
  borderradius: {
    type: String,
    default: '8px'
    // 边框圆角
  },
  directory: {
    type: String,
    default: undefined
    // 上传目录路径
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String[] }
    // 图片列表变化时触发
  }
}
```

---

### 7.4 Cropper

**路径**: `media/Cropper/src/Cropper.vue`

**功能**: 图片裁剪组件，基于 cropperjs 封装，支持圆形裁剪和实时预览。

**Props**:

```js
{
  src: {
    type: String,
    default: ''
    // 需要裁剪的图片 URL
  },
  alt: {
    type: String,
    default: ''
    // 图片 alt 属性
  },
  circled: {
    type: Boolean,
    default: false
    // 是否为圆形裁剪
  },
  realTimePreview: {
    type: Boolean,
    default: true
    // 是否实时触发裁剪预览
  },
  height: {
    type: String,
    default: '360px'
    // 裁剪区域高度
  },
  crossorigin: {
    type: String,
    default: undefined
    // 图片跨域属性
    // 可选值: '' | 'anonymous' | 'use-credentials' | undefined
  },
  imageStyle: {
    type: Object,  // CSSProperties
    default: () => ({})
    // 图片自定义样式
  },
  options: {
    type: Object,  // Cropper.Options
    default: () => ({})
    // cropperjs 配置项
  }
}
```

**Emits**:

```js
{
  cropend: {
    params: {
      imgBase64: String,  // 裁剪后图片 Base64
      imgInfo: Object     // 裁剪信息（宽高、坐标等）
    }
    // 裁剪完成时触发
  },
  ready: {
    params: { cropper: Cropper }
    // cropperjs 实例准备就绪时触发
  },
  cropendError: {
    params: {}
    // 裁剪失败时触发
  }
}
```

---

### 7.5 CropperAvatar

**路径**: `media/Cropper/src/CropperAvatar.vue`

**功能**: 头像裁剪上传组件，点击头像弹出裁剪对话框。

**Props**:

```js
{
  width: {
    type: String,
    default: '200px'
    // 头像容器宽度
  },
  value: {
    type: String,
    default: ''
    // v-model:value 绑定的头像 URL
  },
  showBtn: {
    type: Boolean,
    default: true
    // 是否显示选择按钮
  },
  btnText: {
    type: String,
    default: ''
    // 选择按钮文字，为空时使用国际化默认文字
  }
}
```

**Emits**:

```js
{
  'update:value': {
    params: { value: String }
    // 头像 URL 变化时触发
  },
  change: {
    params: {
      source: String,    // 裁剪后的 Base64 图片
      data: Blob,        // 裁剪后的 Blob 数据
      filename: String   // 原始文件名
    }
    // 头像裁剪完成时触发
  }
}
```

**Expose**:

```js
{
  open: {
    params: {}
    // 打开裁剪弹窗
  },
  close: {
    params: {}
    // 关闭裁剪弹窗
  }
}
```

---

### 7.6 CopperModal

**路径**: `media/Cropper/src/CopperModal.vue`

**功能**: 图片裁剪弹窗组件，提供图片选择、裁剪操作工具栏和多尺寸预览。

**Props**:

```js
{
  srcValue: {
    type: String,
    default: ''
    // 初始图片 URL
  },
  circled: {
    type: Boolean,
    default: true
    // 是否为圆形裁剪
  }
}
```

**Emits**:

```js
{
  uploadSuccess: {
    params: {
      source: String,    // 裁剪后的 Base64 图片
      data: Blob,        // 裁剪后的 Blob 数据
      filename: String   // 原始文件名
    }
    // 点击确认后触发
  }
}
```

**Expose**:

```js
{
  openModal: {
    params: {}
    // 打开裁剪弹窗
  },
  closeModal: {
    params: {}
    // 关闭裁剪弹窗
  }
}
```

---

### 7.7 ImageViewer

**路径**: `media/ImageViewer/src/ImageViewer.vue`

**功能**: 图片查看器组件，封装 el-image-viewer 实现全屏图片浏览。

**Props**:

```js
{
  urlList: {
    type: Array,  // String[]
    default: () => []
    // 图片 URL 列表
  },
  zIndex: {
    type: Number,
    default: 200
    // 层叠层级
  },
  initialIndex: {
    type: Number,
    default: 0
    // 初始显示的图片索引
  },
  infinite: {
    type: Boolean,
    default: true
    // 是否循环切换
  },
  hideOnClickModal: {
    type: Boolean,
    default: false
    // 点击遮罩是否关闭
  },
  teleported: {
    type: Boolean,
    default: false
    // 是否将组件挂载到 body
  },
  show: {
    type: Boolean,
    default: false
    // 是否显示查看器
  }
}
```

---

### 7.8 Qrcode

**路径**: `media/Qrcode/src/Qrcode.vue`

**功能**: 二维码生成组件，支持 canvas/img 两种渲染方式、Logo 嵌入和过期状态。

**Props**:

```js
{
  tag: {
    type: String,
    default: 'canvas'
    // 渲染方式
    // 可选值: 'canvas' | 'img'
    // 注意: 'img' 模式不支持 Logo 嵌入
  },
  text: {
    type: [String, Array],  // string | Recordable[]
    default: null
    // 二维码内容
  },
  options: {
    type: Object,  // QRCodeRenderersOptions
    default: () => ({})
    // qrcode.js 配置项
  },
  width: {
    type: Number,
    default: 200
    // 二维码宽度，单位 px
  },
  logo: {
    type: [String, Object],  // string | Partial<QrcodeLogo>
    default: ''
    // Logo 配置。字符串时为 Logo 图片 URL
    // QrcodeLogo: { src, logoSize, bgColor, borderSize, crossOrigin, borderRadius, logoRadius }
  },
  disabled: {
    type: Boolean,
    default: false
    // 是否显示过期遮罩
  },
  disabledText: {
    type: String,
    default: ''
    // 过期提示文字
  }
}
```

**Emits**:

```js
{
  done: {
    params: { url: String }
    // 二维码渲染完成时触发，返回 DataURL
  },
  click: {
    params: {}
    // 点击二维码时触发
  },
  'disabled-click': {
    params: {}
    // 在过期状态下点击时触发
  }
}
```

---

## 八、business 业务组件

### 8.1 AppLinkInput

**路径**: `business/AppLinkInput/index.vue`

**功能**: APP 链接输入框，支持手动输入和弹窗选择 APP 内部链接。

**Props**:

```js
{
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定的链接地址
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { link: String }
    // 链接变化时触发
  }
}
```

---

### 8.2 DeptSelectForm

**路径**: `business/DeptSelectForm/index.vue`

**功能**: 部门选择弹窗组件，以树形结构展示部门列表，支持单选和多选。

**Props**:

```js
{
  checkStrictly: {
    type: Boolean,
    default: false
    // 是否严格遵循父子不互相关联
  },
  multiple: {
    type: Boolean,
    default: true
    // 是否支持多选
  }
}
```

**Emits**:

```js
{
  confirm: {
    params: { deptList: Object[] }
    // 确认选择后触发，返回选中的部门完整数据列表
  }
}
```

**Expose**:

```js
{
  open: {
    params: { selectedList?: DeptVO[] }
    // 打开弹窗，可传入已选部门列表用于回显
  }
}
```

---

### 8.3 UserSelectForm

**路径**: `business/UserSelectForm/index.vue`

**功能**: 人员选择弹窗组件，左侧部门树 + 右侧穿梭框，支持按部门筛选和多选。

**Emits**:

```js
{
  confirm: {
    params: {
      id: Any,            // 活动 ID（open 传入的 id 参数）
      userList: Object[]   // 选中的用户完整数据列表
    }
    // 确认选择后触发
  }
}
```

**Expose**:

```js
{
  open: {
    params: {
      id: Number,              // 业务关联 ID
      selectedList?: Object[]  // 已选用户列表（需含 id 字段）
    }
    // 打开弹窗
  }
}
```

---

### 8.4 OperateLogV2

**路径**: `business/OperateLogV2/src/OperateLogV2.vue`

**功能**: 操作日志时间线组件，以时间线展示操作记录，用于 CRM 等详情页。

**Props**:

```js
{
  logList: {
    type: Array,  // OperateLogVO[]
    default: () => []
    // 操作日志列表
    // OperateLogVO 包含: userName, action, createTime, userType 等字段
  }
}
```

---

### 8.5 Verify (验证码)

**路径**: `business/Verifition/src/Verify.vue`

**功能**: 行为验证码分发组件，根据类型渲染滑块验证、点选文字或图片文字验证码。

**Props**:

```js
{
  captchaType: {
    type: String,
    required: true
    // 验证码类型
    // 可选值: 'blockPuzzle' (滑块拼图) | 'clickWord' (点选文字) | 'pictureWord' (图片文字)
  },
  figure: {
    type: Number,
    default: undefined
    // 数字位数（用于计算型验证码）
  },
  arith: {
    type: Number,
    default: undefined
    // 运算类型
  },
  mode: {
    type: String,
    default: 'pop'
    // 显示模式
    // 可选值: 'pop' (弹窗模式) | 'fixed' (嵌入模式)
  },
  vSpace: {
    type: Number,
    default: undefined
    // 验证码图片与滑块之间的间距
  },
  explain: {
    type: String,
    default: undefined
    // 操作说明文字
  },
  imgSize: {
    type: Object,
    default: { width: '310px', height: '155px' }
    // 验证码图片尺寸
  },
  blockSize: {
    type: Object,
    default: undefined
    // 滑块尺寸
  },
  barSize: {
    type: Object,
    default: undefined
    // 滑动条尺寸
  }
}
```

**Expose** (通过 setup return):

```js
{
  show: {
    params: {}
    // 在 pop 模式下显示验证码弹窗
  },
  refresh: {
    params: {}
    // 刷新验证码
  }
}
```

---

## 九、Editor 编辑器组件

### 9.1 Editor (富文本编辑器)

**路径**: `Editor/Editor/src/Editor.vue`

**功能**: 基于 wangeditor-next 的富文本编辑器，支持图片/视频上传和只读模式。

**Props**:

```js
{
  editorId: {
    type: String,
    default: 'wangEditor-1'
    // 编辑器唯一标识（同页面多个编辑器时需不同）
  },
  height: {
    type: [Number, String],
    default: '500px'
    // 编辑器高度
  },
  editorConfig: {
    type: Object,  // Partial<IEditorConfig>
    default: undefined
    // wangEditor 编辑器配置项，会与默认配置合并
  },
  readonly: {
    type: Boolean,
    default: false
    // 是否只读模式
  },
  modelValue: {
    type: String,
    default: ''
    // v-model 绑定的 HTML 内容
  },
  directory: {
    type: String,
    default: 'editor-default'
    // 上传文件目录（图片上传到 {directory}-image，视频上传到 {directory}-video）
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String }
    // 内容变化时触发
  },
  change: {
    params: { editor: IDomEditor }
    // 编辑器内容变化时触发，传入编辑器实例
  }
}
```

**Expose**:

```js
{
  getEditorRef: {
    returns: Promise<IDomEditor>
    // 获取 wangEditor 编辑器实例
  }
}
```

---

### 9.2 JsonEditor

**路径**: `Editor/JsonEditor/src/JsonEditor.vue`

**功能**: JSON 编辑器组件，基于 jsoneditor 库封装，支持多种编辑模式。

**Props**:

```js
{
  modelValue: {
    type: Any,
    required: true
    // v-model 绑定的 JSON 数据
  },
  mode: {
    type: String,
    default: 'view'
    // 编辑器模式
    // 可选值: 'tree' | 'code' | 'form' | 'text' | 'view' | 'preview'
  },
  height: {
    type: String,
    default: '400px'
    // 编辑器高度
  },
  showModeSelection: {
    type: Boolean,
    default: false
    // 是否显示模式切换选项
  },
  showNavigationBar: {
    type: Boolean,
    default: false
    // 是否显示导航栏
  },
  showStatusBar: {
    type: Boolean,
    default: false
    // 是否显示状态栏
  },
  showMainMenuBar: {
    type: Boolean,
    default: true
    // 是否显示主菜单栏
  },
  options: {
    type: Object,  // JSONEditorOptions
    default: undefined
    // jsoneditor 配置项，与默认配置合并
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: Any }
    // JSON 数据变化时触发
  },
  change: {
    params: { value: Any }
    // 内容变化时触发
  },
  error: {
    params: { errors: Any }
    // 验证错误时触发
  }
}
```

**Expose**:

```js
{
  getEditor: {
    returns: JSONEditor | null
    // 获取 jsoneditor 实例，可调用原生方法
  }
}
```

---

### 9.3 MagicCubeEditor

**路径**: `Editor/MagicCubeEditor/index.vue`

**功能**: 魔方编辑器，用于可视化配置热区布局（如首页轮播图的热区链接配置）。

**Props**:

```js
{
  modelValue: {
    type: Array,  // Rect[]
    required: true
    // v-model 绑定的热区列表
    // Rect: { top, left, width, height }
  },
  rows: {
    type: Number,
    default: 4
    // 矩阵行数
  },
  cols: {
    type: Number,
    default: 4
    // 矩阵列数
  },
  cubeSize: {
    type: Number,
    default: 75
    // 单个方块大小，单位 px
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { hotAreas: Array }
    // 热区列表变化时触发
  },
  hotAreaSelected: {
    params: {
      hotArea: Object,  // Rect 热区数据
      index: Number     // 热区索引
    }
    // 热区被选中时触发
  }
}
```

---

### 9.4 DiyEditor (页面装修编辑器)

**路径**: `Editor/DiyEditor/index.vue`

**功能**: 页面装修可视化编辑器，提供组件库、手机预览和属性配置面板，用于 H5/小程序页面搭建。

**Props**:

```js
{
  modelValue: {
    type: [String, Object],  // string | PageConfig
    required: true
    // v-model 绑定的页面配置，支持 JSON 字符串或 PageConfig 对象
    // PageConfig: { page, navigationBar, tabBar, components }
  },
  title: {
    type: String,
    default: ''
    // 编辑器顶部标题
  },
  libs: {
    type: Array,  // DiyComponentLibrary[]
    default: undefined
    // 组件库配置，定义左侧可拖入的组件分组
  },
  showNavigationBar: {
    type: Boolean,
    default: true
    // 是否显示手机顶部导航栏
  },
  showTabBar: {
    type: Boolean,
    default: false
    // 是否显示手机底部 TabBar
  },
  showPageConfig: {
    type: Boolean,
    default: true
    // 是否显示页面整体配置
  },
  previewUrl: {
    type: String,
    default: ''
    // 预览地址，提供后显示预览按钮
  }
}
```

**Emits**:

```js
{
  'update:modelValue': {
    params: { value: String | PageConfig }
    // 页面配置变化时触发
  },
  save: {
    params: {}
    // 点击保存时触发
  },
  reset: {
    params: {}
    // 点击重置时触发
  },
  preview: {
    params: {}
    // 点击预览时触发
  }
}
```

**Slots**:

- `toolBarLeft` - 工具栏左侧操作区

---

### 9.5 FormCreate

**路径**: `Editor/FormCreate/`

**功能**: 表单设计器扩展模块，为 form-create-designer 提供自定义组件规则（区域选择、部门选择、字典选择、文件上传等）。

**导出**:

```js
{
  useFormCreateDesigner: Function
  // Hook 函数，在 form-create-designer 中注册自定义组件和规则
  // 用法: const designer = useFormCreateDesigner()

  useApiSelect: Function
  // Hook 函数，提供 API 下拉选择组件的规则定义
}
```

> FormCreate 不是独立的 Vue 组件，而是通过 Hook 函数为 form-create-designer 注入扩展能力。
