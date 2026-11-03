# Hooks 说明文档

本项目自定义 Hooks 基于 Vue 3 Composition API，按功能分为 **事件类** 和 **Web 通用类** 两大分类。

---

## 目录结构

```
src/hooks/
├── event/
│   └── useScrollTo.ts          # 平滑滚动
└── web/
    ├── useCache.ts             # 缓存管理
    ├── useConfigGlobal.ts      # 全局配置注入
    ├── useCrudSchemas.ts       # CRUD Schema 生成
    ├── useDesign.ts            # 样式命名空间
    ├── useEmitt.ts             # 事件总线
    ├── useForm.ts              # 表单实例管理
    ├── useGuide.ts             # 新手引导
    ├── useI18n.ts              # 国际化
    ├── useIcon.ts              # 图标渲染
    ├── useLocale.ts            # 语言切换
    ├── useMessage.ts           # 消息/通知/确认框
    ├── useNetwork.ts           # 网络状态
    ├── useNow.ts               # 实时时钟
    ├── useNProgress.ts         # 进度条
    ├── usePageLoading.ts       # 页面加载状态
    ├── useTable.ts             # 表格状态管理
    ├── useTagsView.ts          # 标签页管理
    ├── useTimeAgo.ts           # 相对时间显示
    ├── useTitle.ts             # 页面标题
    ├── useValidator.ts         # 表单验证规则
    └── useWatermark.ts         # 水印
```

---

## 一、事件类 Hooks

### 1. useScrollTo

**文件**: `event/useScrollTo.ts`

平滑滚动到指定位置，内置 easeInOutQuad 缓动函数。

**导出**:

```ts
function useScrollTo(params: {
  el: HTMLElement // 滚动容器元素
  to: number // 目标滚动位置（像素）
  duration?: number // 动画时长，默认 500ms
  callback?: () => void // 滚动完成回调
}): { start: () => void; stop: () => void }
```

**返回值**:

| 属性    | 类型         | 说明         |
| ------- | ------------ | ------------ |
| `start` | `() => void` | 开始滚动动画 |
| `stop`  | `() => void` | 停止滚动动画 |

**使用示例**:

```ts
const { start, stop } = useScrollTo({
  el: document.querySelector('.scroll-container'),
  to: 0,
  duration: 300,
  callback: () => console.log('滚动完成')
})
start()
```

---

## 二、Web 通用类 Hooks

### 1. useCache

**文件**: `web/useCache.ts`

基于 `web-storage-cache` 的缓存管理，支持 `sessionStorage` 和 `localStorage`。

**常量 CACHE_KEY**:

| 键名           | 说明         |
| -------------- | ------------ |
| `ROLE_ROUTERS` | 角色路由缓存 |
| `USER`         | 用户信息     |
| `LANG`         | 语言设置     |
| `THEME`        | 主题设置     |
| `LAYOUT`       | 布局设置     |
| `DICT_CACHE`   | 字典缓存     |
| `IS_DARK`      | 暗色模式标志 |
| `LoginForm`    | 登录表单记忆 |
| `TenantId`     | 租户 ID      |
| `TenantName`   | 租户名称     |

**导出**:

```ts
function useCache(type?: 'sessionStorage' | 'localStorage'): {
  wsCache: WebStorageCache
}

function deleteUserCache(): void // 清除用户相关缓存
```

---

### 2. useConfigGlobal

**文件**: `web/useConfigGlobal.ts`

通过 `inject('configGlobal')` 获取全局配置（如 `size` 等）。

```ts
function useConfigGlobal(): { configGlobal: Ref<ConfigGlobal> }
```

---

### 3. useCrudSchemas（核心 Hook）

**文件**: `web/useCrudSchemas.ts`

将统一的 `CrudSchema[]` 数组自动转换为搜索表单、表格列、新增/编辑表单、详情展示四套 Schema，减少重复定义。

**核心类型**:

```ts
interface CrudSchema extends Omit<TableColumn, 'children'> {
  isSearch?: boolean // 是否作为搜索字段
  search?: CrudSearchParams
  isTable?: boolean // 是否显示在表格中
  table?: CrudTableParams
  isForm?: boolean // 是否显示在表单中
  form?: CrudFormParams
  isDetail?: boolean // 是否显示在详情中
  detail?: CrudDetailParams
  children?: CrudSchema[]
  dictType?: string // 字典类型，自动生成 formatter 和 options
  api?: () => Promise<any> // API 动态选项数据源
}
```

**导出**:

```ts
function useCrudSchemas(crudSchemas: CrudSchema[]): {
  allSchemas: {
    searchSchema: FormSchema[] // 搜索表单 Schema
    tableColumns: TableColumn[] // 表格列定义
    formSchema: FormSchema[] // 新增/编辑表单 Schema
    detailSchema: DescriptionsSchema[] // 详情展示 Schema
  }
}

function sortTableColumns(tableColumns: TableColumn[]): TableColumn[]
```

**使用示例**:

```ts
const crudSchemas = reactive<CrudSchema[]>([
  { label: '名称', field: 'name', isSearch: true },
  { label: '状态', field: 'status', dictType: DICT_TYPE.COMMON_STATUS },
  { label: '创建时间', field: 'createTime', isForm: false }
])

const { allSchemas } = useCrudSchemas(crudSchemas)
// allSchemas.searchSchema  → 搜索表单
// allSchemas.tableColumns  → 表格列
// allSchemas.formSchema    → 新增/编辑表单
// allSchemas.detailSchema  → 详情展示
```

---

### 4. useDesign

**文件**: `web/useDesign.ts`

返回项目 SCSS 变量和带命名空间前缀的 CSS 类名生成函数。

```ts
function useDesign(): {
  variables: Record<string, string> // SCSS 变量对象
  getPrefixCls: (scope: string) => string // 生成前缀类名
}
```

**示例**: `getPrefixCls('form')` → `'v-form'`（基于全局命名空间前缀）

---

### 5. useEmitt

**文件**: `web/useEmitt.ts`

基于 `mitt` 的事件总线，自动在组件 `onBeforeUnmount` 时清除监听。

```ts
function useEmitt(params?: { name?: string; callback?: (...args: any[]) => void }): {
  emitter: Emitter<MittType>
}
```

---

### 6. useForm

**文件**: `web/useForm.ts`

表单实例管理 Hook，与自定义 `Form` 组件配合使用。

```ts
function useForm(): {
  formRegister: (ref: FormExpose, elRef: ComponentRef<FormExpose>) => void
  formMethods: {
    setProps: (props: Recordable) => Promise<void>
    setValues: (data: Recordable) => Promise<void>
    getFormData: <T = Recordable>() => Promise<T>
    setSchema: (schemaProps: FormSetPropsType[]) => Promise<void>
    addSchema: (formSchema: FormSchema, index?: number) => Promise<void>
    delSchema: (field: string) => Promise<void>
    getElFormRef: () => Promise<ComponentRef<typeof ElForm>>
    getFormStickyRef: () => Promise<ComponentRef>
    getFormItemFields: () => Promise<string[]>
  }
}
```

---

### 7. useGuide

**文件**: `web/useGuide.ts`

集成 `driver.js` 的新手引导功能。

```ts
function useGuide(): void // 直接在 setup 中调用，自动启动引导
```

---

### 8. useI18n

**文件**: `web/useI18n.ts`

`vue-i18n` 的 `t()` 函数包装，支持命名空间前缀自动拼接。

```ts
function useI18n(namespace?: string): {
  t: (key: string, ...args: any[]) => string
}
```

**示例**:

```ts
const { t } = useI18n('common')
t('ok') // 等价于 i18n.t('common.ok')
```

---

### 9. useIcon

**文件**: `web/useIcon.ts`

基于 `h()` 函数创建 Icon 组件的 VNode。

```ts
function useIcon(props: IconTypes): VNode
```

---

### 10. useLocale

**文件**: `web/useLocale.ts`

语言动态切换，支持运行时加载语言包模块。

```ts
function useLocale(): {
  currentLocale: Ref<LocaleDropdownType>
  changeLocale: (locale: LocaleType) => void
}
```

---

### 11. useMessage（高频使用）

**文件**: `web/useMessage.ts`

统一的消息/通知/确认框 API，内置 i18n 支持。

```ts
function useMessage(): {
  // 消息提示
  createMessage: {
    info: (msg: string) => void
    error: (msg: string) => void
    success: (msg: string) => void
    warning: (msg: string) => void
  }
  // 弹窗确认
  createAlert: {
    info: (msg: string) => Promise<MessageBoxData>
    error: (msg: string) => Promise<MessageBoxData>
    success: (msg: string) => Promise<MessageBoxData>
    warning: (msg: string) => Promise<MessageBoxData>
  }
  // 通知
  createNotify: {
    info: (msg: string) => void
    error: (msg: string) => void
    success: (msg: string) => void
    warning: (msg: string) => void
  }
  // 确认对话框
  createConfirm: (msg: string, options?: ElMessageBoxOptions) => Promise<MessageBoxData>
  createDelConfirm: (msg?: string) => Promise<MessageBoxData> // 删除确认
  createExportConfirm: (msg?: string) => Promise<MessageBoxData> // 导出确认
  createPrompt: (msg: string, options?: ElMessageBoxOptions) => Promise<MessageBoxData>
}
```

---

### 12. useNetwork

**文件**: `web/useNetwork.ts`

响应式网络在线/离线状态监测。

```ts
function useNetwork(): { online: Ref<boolean> }
```

---

### 13. useNow

**文件**: `web/useNow.ts`

实时时钟状态，每秒更新。

```ts
function useNow(): {
  year: Ref<number>
  month: Ref<number>
  week: Ref<string>
  day: Ref<number>
  hour: Ref<string>
  minute: Ref<string>
  second: Ref<number>
  meridiem: Ref<string> // AM/PM
}
```

---

### 14. useNProgress

**文件**: `web/useNProgress.ts`

NProgress 进度条封装，自动读取 CSS 变量设置主题色。

```ts
function useNProgress(): {
  start: () => void
  done: () => void
}
```

---

### 15. usePageLoading

**文件**: `web/usePageLoading.ts`

通过 AppStore 控制全局页面加载状态。

```ts
function usePageLoading(): {
  loadStart: () => void
  loadDone: () => void
}
```

---

### 16. useTable（核心 Hook）

**文件**: `web/useTable.ts`

表格数据管理 Hook，集成分页、搜索、删除、导出等功能。

**参数**:

```ts
interface UseTableConfig<T = any> {
  getListApi: (params: any) => Promise<T> // 列表查询 API
  delListApi?: (ids: string | number) => Promise<T> // 删除 API
  exportListApi?: (params: any) => Promise<T> // 导出 API
  response?: {
    list?: string // 响应中列表字段名，默认 'list'
    total?: string // 响应中总数字段名，默认 'total'
  }
  defaultParams?: Recordable // 默认查询参数
  props?: TableObject // 表格属性
}
```

**返回值**:

```ts
function useTable<T = any>(
  config: UseTableConfig<T>
): {
  tableObject: TableObject<T> // 响应式表格状态对象
  tableMethods: {
    getList: () => Promise<void>
    setSearchParams: (params: Recordable) => void
    delList: (
      ids: string | number | string[] | number[],
      multiple: boolean,
      message?: boolean
    ) => Promise<void>
    exportList: (fileName: string, params?: Recordable) => Promise<void>
  }
  register: (ref: TableExpose, elRef: ComponentRef<typeof ElTable>) => void
}
```

**tableObject 属性**:

| 属性          | 类型         | 说明         |
| ------------- | ------------ | ------------ |
| `pageSize`    | `number`     | 每页条数     |
| `currentPage` | `number`     | 当前页码     |
| `total`       | `number`     | 总记录数     |
| `tableList`   | `T[]`        | 表格数据列表 |
| `params`      | `Recordable` | 查询参数     |
| `loading`     | `boolean`    | 加载状态     |
| `currentRow`  | `T \| null`  | 当前选中行   |

---

### 17. useTagsView

**文件**: `web/useTagsView.ts`

标签页视图管理（多标签页操作）。

```ts
function useTagsView(): {
  closeAll: (callback?: () => void) => void
  closeLeft: (callback?: () => void) => void
  closeRight: (callback?: () => void) => void
  closeOther: (callback?: () => void) => void
  closeCurrent: (currentRoute: RouteLocationNormalizedLoaded, callback?: () => void) => void
  refreshPage: (currentRoute: RouteLocationNormalizedLoaded, callback?: () => void) => void
  setTitle: (title: string) => void
}
```

---

### 18. useTimeAgo

**文件**: `web/useTimeAgo.ts`

相对时间显示（如"3 分钟前"），支持中英文。

```ts
function useTimeAgo(date: MaybeRef<Date | number | string>): UseTimeAgoReturn
```

---

### 19. useTitle

**文件**: `web/useTitle.ts`

动态设置浏览器标题栏文字，自动响应路由变化。

```ts
function useTitle(): void
```

---

### 20. useValidator

**文件**: `web/useValidator.ts`

表单验证规则工厂函数集合。

```ts
function useValidator(): {
  required: (message?: string) => FormItemRule
  lengthRange: (min: number, max: number, message?: string) => FormItemRule
  notSpace: (message?: string) => FormItemRule
  notSpecialCharacters: (message?: string) => FormItemRule
}
```

---

### 21. useWatermark

**文件**: `web/useWatermark.ts`

Canvas 绘制的页面水印，支持暗色模式自动适配和窗口 resize 重绘。

```ts
function useWatermark(appendEl?: HTMLElement): {
  setWatermark: (str: string) => void // 设置/更新水印文字
  clear: () => void // 清除水印
}
```
