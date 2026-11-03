import type { App } from 'vue'
import { Icon } from './basic/Icon'

export const setupGlobCom = (app: App<Element>): void => {
  app.component('Icon', Icon)
}

// form-input - 表单输入类 ←Form, Search, InputPassword, ColorInput, InputWithColor, ShortcutDateRangePicker, Crontab
export * from './form-input'
// editor - 编辑器类 ← Editor, JsonEditor, DiyEditor, FormCreate, MagicCubeEditor
export * from './Editor'
// data-table - 数据表格类 ← Table, Pagination, Descriptions
export * from './data-table'
// data-display - 数据展示类 ← CountTo, Echart, DictTag, Highlight, MarkdownView
export * from './data-display'
// layout - 布局容器类 ← ContentWrap, ContentDetailWrap, Card, SummaryCard, ConfigGlobal, Sticky
export * from './layout'
// feedback - 反馈提示类 ← Dialog, Tooltip, Infotip, DocAlert, Error, Backtop
export * from './feedback'
// media - 媒体处理类 ← Cropper, UploadFile, ImageViewer, Qrcode
export * from './media'
// process-designer - 流程设计类 ← bpmnProcessDesigner, SimpleProcessDesignerV2, Tinyflow
export * from './process-designer'
// business - 业务组件类 ← DeptSelectForm, UserSelectForm, AppLinkInput, OperateLogV2, Verifition
export * from './business'
// basic - 基础通用类 ← Icon, XButton, VerticalButtonGroup, Draggable, IFrame, Map, RouterSearch
export * from './basic'
