# Editor - 编辑器类组件说明文档

本分组包含 5 个编辑器相关组件，用于富文本、JSON、页面设计、表单设计和魔方热区编辑。

---

## 1. Editor 富文本编辑器

基于 WangEditor 封装的富文本编辑器，支持 HTML 输出，集成项目上传方案处理图片和视频。

### 1.1 Props

```TypeScript
interface EditorProps {
    // 编辑器唯一标识
    editorId?: string // 默认: 'wangEditor-1'
    // 编辑器高度
    height?: number | string // 默认: '500px'
    // 编辑器自定义配置（与默认配置合并）
    editorConfig?: Partial<IEditorConfig>
    // 是否只读
    readonly?: boolean // 默认: false
    // HTML 内容（v-model）
    modelValue?: string // 默认: ''
    // 上传文件目录前缀
    directory?: string // 默认: 'editor-default'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <Editor v-model="htmlContent" :height="'400px'" :readonly="false" />
</template>
```

### 1.3 Events

```TypeScript
interface EditorEvents {
    // 内容更新时触发
    'update:modelValue': (html: string) => void
    // 编辑器内容变更时触发，返回编辑器实例
    change: (editor: IDomEditor) => void
}
```

### 1.4 Exposes

```TypeScript
interface EditorExpose {
    /** 获取 WangEditor 编辑器实例 */
    getEditorRef: () => Promise<IDomEditor>
}
```

---

## 2. JsonEditor JSON 编辑器

基于 jsoneditor 库封装，支持 tree/code/form/text/view/preview 多种编辑模式。

### 2.1 Props

```TypeScript
interface JsonEditorProps {
    // JSON 数据（v-model）
    modelValue: any
    // 编辑模式
    mode?: JSONEditorMode // 默认: 'view'
    // 编辑器高度
    height?: string // 默认: '400px'
    // 是否显示模式选择下拉框
    showModeSelection?: boolean // 默认: false
    // 是否显示导航栏
    showNavigationBar?: boolean // 默认: false
    // 是否显示状态栏
    showStatusBar?: boolean // 默认: false
    // 是否显示主菜单栏
    showMainMenuBar?: boolean // 默认: true
    // 自定义 JSONEditor 配置
    options?: Partial<JSONEditorOptions> // 默认: {}
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <JsonEditor v-model="jsonData" mode="code" height="500px" :showMainMenuBar="true" />
</template>
```

### 2.3 Events

```TypeScript
interface JsonEditorEvents {
    // JSON 数据更新时触发
    'update:modelValue': (val: any) => void
    // 内容变更时触发
    change: (data: any) => void
    // 验证错误时触发
    error: (errors: any) => void
}
```

### 2.4 Exposes

```TypeScript
interface JsonEditorExpose {
    /** 获取底层 JSONEditor 实例 */
    getEditor: () => JSONEditor | null
}
```

---

## 3. DiyEditor DIY 页面编辑器

用于设计移动端页面，支持拖拽添加组件、配置页面属性、实时预览，包含组件库、设计区、属性面板三部分。

### 3.1 Props

```TypeScript
interface DiyEditorProps {
    // 页面配置（v-model，JSON 字符串或对象）
    modelValue: string | PageConfig
    // 编辑器标题
    title?: string // 默认: ''
    // 组件库列表
    libs?: DiyComponentLibrary[]
    // 是否显示顶部导航栏
    showNavigationBar?: boolean // 默认: true
    // 是否显示底部导航菜单
    showTabBar?: boolean // 默认: false
    // 是否显示页面配置
    showPageConfig?: boolean // 默认: true
    // 预览地址（提供后启用预览按钮）
    previewUrl?: string // 默认: ''
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <DiyEditor
    v-model="pageConfig"
    title="页面编辑"
    :libs="componentLibs"
    :showTabBar="true"
    @save="handleSave"
    @preview="handlePreview"
  >
    <!-- 工具栏左侧操作区插槽 -->
    <template #toolBarLeft>
      <el-button>自定义按钮</el-button>
    </template>
  </DiyEditor>
</template>
```

### 3.3 Events

```TypeScript
interface DiyEditorEvents {
    // 页面配置更新时触发
    'update:modelValue': (modelValue: string | PageConfig) => void
    // 保存事件
    save: () => void
    // 预览事件
    preview: () => void
    // 重置事件
    reset: () => void
}
```

---

## 4. FormCreate 表单设计器工具

Form Create 设计器集成，提供表单设计和配置相关的 Hooks 和工具函数。

### 4.1 Props

```TypeScript
/**
 * FormCreate 不是传统组件，而是提供 Composable Hooks:
 *
 * useFormCreateDesigner(designer: Ref): Promise<void>
 *   - 增强 form-create 设计器，注入自定义组件和系统字段
 *   - 自定义组件: Editor, UploadFile, UploadImg, UploadImgs, IFrame, AreaSelect
 *   - 系统字段: 用户选择器, 部门选择器, 字典选择器, API 选择器
 *
 * useApiSelect(): Composable
 *   - API 选择 Hook
 */
```

---

## 5. MagicCubeEditor 魔方热区编辑器

网格化界面创建和编辑热区，支持点击方块创建热区、重叠检测、热区删除。

### 5.1 Props

```TypeScript
interface MagicCubeEditorProps {
    // 热区列表（v-model，必填）
    modelValue: Rect[]
    // 行数
    rows?: number // 默认: 4
    // 列数
    cols?: number // 默认: 4
    // 方块大小（px）
    cubeSize?: number // 默认: 75
}

interface Rect {
    left: number    // 左上角 X 坐标
    top: number     // 左上角 Y 坐标
    right: number   // 右下角 X 坐标
    bottom: number  // 右下角 Y 坐标
    width: number   // 矩形宽度
    height: number  // 矩形高度
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <MagicCubeEditor
    v-model="hotAreas"
    :rows="4"
    :cols="4"
    :cubeSize="75"
    @hotAreaSelected="handleHotAreaSelected"
  />
</template>
```

### 5.3 Events

```TypeScript
interface MagicCubeEditorEvents {
    // 热区列表更新时触发
    'update:modelValue': (hotAreas: Rect[]) => void
    // 热区选中时触发
    hotAreaSelected: (hotArea: Rect, index: number) => void
}
```
