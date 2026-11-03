# process-designer - 流程设计类组件说明文档

本分组包含 6 个流程设计相关组件，用于工作流的设计、编辑和查看。

---

## 1. MyProcessDesigner BPMN 流程设计器

基于 bpmn-js 的专业工作流设计器，支持 Activiti/Camunda/Flowable 三种流程引擎方言，提供完整的 BPMN 符号支持和拖拽式流程设计。

### 1.1 Props

```TypeScript
interface MyProcessDesignerProps {
    // BPMN 流程图 XML 字符串
    value?: string
    // 流程标识
    processId?: string
    // 流程名称
    processName?: string
    // 流程表单编号
    formId?: number
    // 自定义翻译文件
    translations?: object // 默认: {}
    // 自定义扩展模型
    additionalModel?: object | any[]
    // 自定义 Moddle 扩展
    moddleExtension?: object // 默认: {}
    // 是否仅使用自定义扩展模块
    onlyCustomizeAddi?: boolean // 默认: false
    // 是否仅使用自定义 Moddle 扩展
    onlyCustomizeModdle?: boolean // 默认: false
    // 是否启用流转模拟
    simulation?: boolean // 默认: true
    // 是否启用键盘快捷键
    keyboard?: boolean // 默认: true
    // 流程引擎方言
    prefix?: 'camunda' | 'flowable' | 'activiti' // 默认: 'camunda'
    // 监听的事件数组
    events?: string[] // 默认: ['element.click']
    // 头部按钮尺寸
    headerButtonSize?: 'default' | 'medium' | 'small' | 'mini' // 默认: 'small'
    // 头部按钮类型
    headerButtonType?: 'default' | 'primary' | 'success' | 'warning' | 'danger' | 'info' // 默认: 'primary'
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <MyProcessDesigner
    :value="xmlString"
    processId="process_1"
    processName="审批流程"
    prefix="camunda"
    :simulation="true"
    @init-finished="handleInitFinished"
    @change="handleChange"
    @save="handleSave"
  >
    <!-- 自定义工具栏插槽 -->
    <template #control-header>
      <el-button size="small">自定义操作</el-button>
    </template>
  </MyProcessDesigner>
</template>
```

### 1.3 Events

```TypeScript
interface MyProcessDesignerEvents {
    // 组件销毁时触发
    destroy: (bpmnModeler: any) => void
    // BPMN 建模器初始化完成时触发
    'init-finished': (bpmnModeler: any) => void
    // 保存流程时触发
    save: (xml: string) => void
    // 命令栈变更时触发
    'commandStack-changed': (event: any) => void
    // 输入变化时触发
    input: (xml: string) => void
    // 流程图变更时触发
    change: (xml: string) => void
    // 画布视口变更时触发
    'canvas-viewbox-changed': (data: { viewbox: any }) => void
    // 画布元素点击时触发
    'element-click': (element: any, eventObj: any) => void
}
```

### 1.4 Exposes

```TypeScript
interface MyProcessDesignerExpose {
    /** 下载流程为 XML 文件 */
    downloadProcessAsXml: () => void
    /** 下载流程为 BPMN 文件 */
    downloadProcessAsBpmn: () => void
    /** 下载流程为 SVG 文件 */
    downloadProcessAsSvg: () => void
    /** 切换模拟模式 */
    processSimulation: () => void
    /** 重做 */
    processRedo: () => void
    /** 撤销 */
    processUndo: () => void
    /** 放大（默认步长 0.1） */
    processZoomIn: (zoomStep?: number) => void
    /** 缩小（默认步长 0.1） */
    processZoomOut: (zoomStep?: number) => void
    /** 重置缩放以适应视口 */
    processReZoom: () => void
    /** 清空并重新开始 */
    processRestart: () => void
    /** 对齐选中元素 */
    elementsAlign: (align: string) => void
    /** 预览 XML */
    previewProcessXML: () => void
    /** 预览 JSON */
    previewProcessJson: () => void
}
```

---

## 2. MyProcessViewer BPMN 流程查看器

BPMN 流程只读查看器，支持流程执行状态高亮、任务审批记录查看。

### 2.1 Props

```TypeScript
interface MyProcessViewerProps {
    // BPMN 流程图 XML 字符串（必填）
    xml: string
    // 流程实例和任务数据（必填）
    view: {
        // 流程实例信息
        processInstance?: {
            id: string
            startUser?: { nickname: string; deptName: string }
            startTime: string
            endTime: string
            status: number
            durationInMillis: number
        }
        // 任务列表
        tasks?: Array<{
            taskDefinitionKey: string
            assigneeUser?: { nickname: string; deptName: string }
            createTime: string
            endTime: string
            status: number
            reason?: string
            durationInMillis: number
        }>
        // 未完成的任务活动 ID
        unfinishedTaskActivityIds?: string[]
        // 已完成的任务活动 ID
        finishedTaskActivityIds?: string[]
        // 已完成的连线活动 ID
        finishedSequenceFlowActivityIds?: string[]
        // 被驳回的任务活动 ID
        rejectedTaskActivityIds?: string[]
    }
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <MyProcessViewer :xml="processXml" :view="viewData" />
</template>
```

---

## 3. MyProcessPenal BPMN 属性面板

BPMN 元素属性编辑面板，配合 MyProcessDesigner 使用，支持配置基本信息、流转条件、表单、监听器等。

### 3.1 Props

```TypeScript
interface MyProcessPenalProps {
    // BPMN 建模器实例
    bpmnModeler?: object // 默认: {}
    // 流程引擎方言
    prefix?: 'camunda' | 'flowable' | 'activiti' // 默认: 'camunda'
    // 面板宽度（px）
    width?: number // 默认: 480
    // 是否禁用元素 ID 编辑
    idEditDisabled?: boolean // 默认: false
    // 流程模型数据
    model?: object
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <div style="display: flex">
    <MyProcessDesigner ref="designerRef" :value="xml" @init-finished="handleInit" />
    <MyProcessPenal :bpmnModeler="bpmnModeler" prefix="camunda" :width="480" />
  </div>
</template>
```

---

## 4. SimpleProcessDesigner 简化流程设计器

轻量级流程设计器，提供简化版的节点编辑和条件配置，适合简单审批流场景。

### 4.1 Props

```TypeScript
interface SimpleProcessDesignerProps {
    // 流程模型名称
    modelName?: string
    // 流程表单 ID
    modelFormId?: number
    // 表单类型
    modelFormType?: number // 默认: BpmModelFormType.NORMAL
    // 允许发起的用户 ID 列表
    startUserIds?: any[]
    // 允许发起的部门 ID 列表
    startDeptIds?: any[]
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <SimpleProcessDesigner
    :modelFormId="formId"
    :modelFormType="2"
    modelName="请假审批"
    @success="handleSuccess"
  />
</template>
```

### 4.3 Events

```TypeScript
interface SimpleProcessDesignerEvents {
    // 保存成功时触发
    success: (simpleModelNode: SimpleFlowNode) => void
}
```

---

## 5. SimpleProcessViewer 简化流程查看器

简化版流程查看器，以树形结构展示流程节点和审批状态。

### 5.1 Props

```TypeScript
interface SimpleProcessViewerProps {
    // 流程节点树（必填）
    flowNode: SimpleFlowNode
    // 任务列表
    tasks?: any[] // 默认: []
    // 流程实例数据
    processInstance?: object
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <SimpleProcessViewer
    :flowNode="processNode"
    :tasks="taskList"
    :processInstance="instance"
  />
</template>
```

---

## 6. Tinyflow 轻量流程编排

基于 Tinyflow 库的流程编排工具，支持 LLM、知识库等数据提供者集成。

### 6.1 Props

```TypeScript
interface TinyflowProps {
    // CSS 类名
    className?: string
    // 内联样式
    style?: Record<string, string>
    // 初始流程数据
    data?: Record<string, any>
    // 数据提供者配置
    provider?: {
        // LLM 数据提供者
        llm?: () => Item[] | Promise<Item[]>
        // 知识库数据提供者
        knowledge?: () => Item[] | Promise<Item[]>
        // 内部数据提供者
        internal?: () => Item[] | Promise<Item[]>
    }
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <Tinyflow
    ref="tinyflowRef"
    :data="flowData"
    :provider="dataProvider"
  />
</template>

<script setup lang="ts">
const tinyflowRef = ref()
// 获取当前流程数据
const data = tinyflowRef.value.getData()
</script>
```

### 6.3 Exposes

```TypeScript
interface TinyflowExpose {
    /** 获取当前流程数据 */
    getData: () => Record<string, any> | null
}
```
