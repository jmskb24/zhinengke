# Element Plus 数据展示组件 (Data Display) - 组件说明文档

> 适用版本: Element Plus 2.11.x

---

## 1. ElTable 表格

用于展示多条结构类似的数据,可对数据进行排序、筛选、对比或其他自定义操作。

### 1.1 Props

```TypeScript
interface TableProps {
    // 显示的数据
    data?: array
    // Table 高度(超出后出现滚动条)
    height?: string | number
    // Table 最大高度
    maxHeight?: string | number
    // 是否为斑马纹表格
    stripe?: boolean // 默认: false
    // 是否带有纵向边框
    border?: boolean // 默认: false
    // Table 尺寸
    size?: 'large' | 'default' | 'small'
    // 列宽是否自撑开
    fit?: boolean // 默认: true
    // 是否显示表头
    showHeader?: boolean // 默认: true
    // 是否高亮当前行
    highlightCurrentRow?: boolean // 默认: false
    // 当前行的 key(需设置 row-key)
    currentRowKey?: string | number
    // 行的 className 回调
    rowClassName?: string | (({ row, rowIndex }) => string)
    // 行的 style 回调
    rowStyle?: object | (({ row, rowIndex }) => object)
    // 单元格的 className 回调
    cellClassName?: string | (({ row, column, rowIndex, columnIndex }) => string)
    // 单元格的 style 回调
    cellStyle?: object | (({ row, column, rowIndex, columnIndex }) => object)
    // 表头行的 className 回调
    headerRowClassName?: string | (({ row, rowIndex }) => string)
    // 表头行的 style 回调
    headerRowStyle?: object | (({ row, rowIndex }) => object)
    // 表头单元格的 className 回调
    headerCellClassName?: string | (({ row, column, rowIndex, columnIndex }) => string)
    // 表头单元格的 style 回调
    headerCellStyle?: object | (({ row, column, rowIndex, columnIndex }) => object)
    // 行数据的唯一标识(优化渲染;使用 reserve-selection 时必填)
    rowKey?: string | ((row: any) => string)
    // 空数据时显示的文本(也可通过 #empty 插槽设置)
    emptyText?: string // 默认: 'No Data'
    // 是否默认展开所有行(对于 type="expand" 的列有效)
    defaultExpandAll?: boolean // 默认: false
    // 可以通过该属性设置 Table 目前的展开行(需设置 row-key)
    expandRowKeys?: array
    // 默认排序列和排序方向
    defaultSort?: { prop: string, order: 'ascending' | 'descending' }
    // 溢出 tooltip 的 effect
    tooltipEffect?: 'dark' | 'light' // 默认: 'dark'
    // 溢出 tooltip 的配置
    tooltipOptions?: object
    // 是否在表尾显示合计行
    showSummary?: boolean // 默认: false
    // 合计行第一列的文本
    sumText?: string // 默认: 'Sum'
    // 自定义的合计计算方法
    summaryMethod?: ({ columns, data }) => string[]
    // 合并行或列的计算方法
    spanMethod?: ({ row, column, rowIndex, columnIndex }) => number[] | { rowspan: number, colspan: number }
    // 在多选表格中,当只有部分行被选中时,点击表头的多选框时的行为
    selectOnIndeterminate?: boolean // 默认: true
    // 展示树形数据时,缩进的像素
    indent?: number // 默认: 16
    // 是否懒加载子节点数据
    lazy?: boolean // 默认: false
    // 加载子节点数据的函数
    load?: (row: any, treeNode: any, resolve: Function) => void
    // 渲染嵌套数据的配置
    treeProps?: { hasChildren: string, children: string, checkStrictly: boolean }
    // 表格布局方式
    tableLayout?: 'fixed' | 'auto' // 默认: 'fixed'
    // 总是显示滚动条
    scrollbarAlwaysOn?: boolean // 默认: false
    // 确保主轴的最小尺寸(使 Table 可对应 Flexbox 响应)
    flexible?: boolean // 默认: false
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <el-table :data="tableData" stripe border>
    <!-- 默认插槽: 子标签 ElTableColumn -->
    <el-table-column prop="date" label="日期" width="180" />
    <el-table-column prop="name" label="姓名" width="180" />
    <el-table-column prop="address" label="地址" />
    <template #append>
      <!-- append 插槽: 插入至表格最后一行之后的内容 -->
    </template>
    <template #empty>
      <!-- empty 插槽: 无数据时展示的内容 -->
      <span>暂无数据</span>
    </template>
  </el-table>
</template>
```

### 1.3 Events

```TypeScript
interface TableEvents {
    // 用户手动勾选时触发
    select: (selection: any[], row: any) => void
    // 用户手动勾选全选时触发
    selectAll: (selection: any[]) => void
    // 选择项发生变化时触发
    selectionChange: (selection: any[]) => void
    // 鼠标进入单元格时触发
    cellMouseEnter: (row: any, column: any, cell: HTMLElement, event: Event) => void
    // 鼠标离开单元格时触发
    cellMouseLeave: (row: any, column: any, cell: HTMLElement, event: Event) => void
    // 单元格点击时触发
    cellClick: (row: any, column: any, cell: HTMLElement, event: Event) => void
    // 单元格双击时触发
    cellDblclick: (row: any, column: any, cell: HTMLElement, event: Event) => void
    // 单元格右键时触发
    cellContextmenu: (row: any, column: any, cell: HTMLElement, event: Event) => void
    // 行点击时触发
    rowClick: (row: any, column: any, event: Event) => void
    // 行右键时触发
    rowContextmenu: (row: any, column: any, event: Event) => void
    // 行双击时触发
    rowDblclick: (row: any, column: any, event: Event) => void
    // 表头点击时触发
    headerClick: (column: any, event: Event) => void
    // 表头右键时触发
    headerContextmenu: (column: any, event: Event) => void
    // 排序条件发生变化时触发
    sortChange: (payload: { column: any, prop: string, order: string }) => void
    // 过滤条件变化时触发
    filterChange: (filters: Record<string, any[]>) => void
    // 当前行发生变化时触发
    currentChange: (currentRow: any, oldCurrentRow: any) => void
    // 拖动表头改变大小时触发
    headerDragend: (newWidth: number, oldWidth: number, column: any, event: Event) => void
    // 展开行变化时触发
    expandChange: (row: any, expandedRows: any[] | boolean) => void
    // 可滚动表格滚动时触发
    scroll: (payload: { scrollLeft: number, scrollTop: number }) => void
}
```

### 1.4 Exposes

```TypeScript
/**
 * ElTable 对外暴露的属性/方法类型定义
 */
interface TableExpose {
    /** 清空用户的选择 */
    clearSelection: () => void
    /** 返回当前选中的行 */
    getSelectionRows: () => any[]
    /** 切换某一行的选中状态 */
    toggleRowSelection: (row: any, selected?: boolean) => void
    /** 切换所有行的选中状态 */
    toggleAllSelection: () => void
    /** 切换某一行的展开状态 */
    toggleRowExpansion: (row: any, expanded?: boolean) => void
    /** 设置某一行为高亮行 */
    setCurrentRow: (row: any) => void
    /** 清空排序条件 */
    clearSort: () => void
    /** 清空过滤条件 */
    clearFilter: (columnKeys?: string[]) => void
    /** 对 Table 进行重新布局 */
    doLayout: () => void
    /** 手动对 Table 进行排序 */
    sort: (prop: string, order: string) => void
    /** 滚动到某一位置 */
    scrollTo: (options: ScrollToOptions | number, yCoord?: number) => void
    /** 设置垂直滚动位置 */
    setScrollTop: (top: number) => void
    /** 设置水平滚动位置 */
    setScrollLeft: (left: number) => void
    /** 表格的列 */
    columns: TableColumnCtx[]
}
```

---

## 2. ElTableColumn 表格列

### 2.1 Props

```TypeScript
interface TableColumnProps {
    // 对应列类型
    type?: 'selection' | 'index' | 'expand'
    // 如果设置了 type=index,自定义索引
    index?: number | ((index: number) => number)
    // 显示的标题
    label?: string
    // column 的 key(使用 filter-change 时需要)
    columnKey?: string
    // 字段名称
    prop?: string
    // 列宽度
    width?: string | number
    // 列最小宽度
    minWidth?: string | number
    // 列是否固定
    fixed?: string | boolean // 可选: true / 'left' / 'right'
    // 自定义表头渲染
    renderHeader?: ({ column, $index }) => VNode
    // 是否可排序
    sortable?: boolean | 'custom' // 默认: false
    // 排序方法(仅 sortable 为 true 时有效)
    sortMethod?: (a: any, b: any) => number
    // 指定按什么属性排序
    sortBy?: string | array | function
    // 排序的顺序
    sortOrders?: Array<'ascending' | 'descending' | null>
    // 对应列是否可以通过拖拽改变宽度(border 为 true 时有效)
    resizable?: boolean // 默认: true
    // 格式化内容
    formatter?: (row: any, column: any, cellValue: any, index: number) => VNode | string
    // 内容过长时是否显示 tooltip
    showOverflowTooltip?: boolean | object
    // 对齐方式
    align?: 'left' | 'center' | 'right' // 默认: 'left'
    // 表头对齐方式
    headerAlign?: 'left' | 'center' | 'right'
    // 列的 className
    className?: string
    // 表头 label 的 className
    labelClassName?: string
    // 仅对 type=selection 的列有效,返回 false 可禁用该行选择
    selectable?: (row: any, index: number) => boolean
    // 仅对 type=selection 的列有效,数据刷新后是否保留之前选中
    reserveSelection?: boolean // 默认: false
    // 数据过滤的选项
    filters?: Array<{ text: string, value: string }>
    // 过滤弹出框的定位
    filterPlacement?: string
    // 过滤弹出框的 className
    filterClassName?: string
    // 数据过滤是否多选
    filterMultiple?: boolean // 默认: true
    // 数据过滤方法
    filterMethod?: (value: any, row: any, column: any) => boolean
    // 选中的过滤项
    filteredValue?: array
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <el-table-column prop="name" label="姓名">
    <template #default="{ row, column, $index }">
      <!-- default 插槽: 自定义列内容 -->
      {{ row.name }}
    </template>
    <template #header="{ column, $index }">
      <!-- header 插槽: 自定义表头内容 -->
      <span>{{ column.label }}</span>
    </template>
    <template #filter-icon="{ filterOpened }">
      <!-- filter-icon 插槽: 自定义筛选图标 -->
    </template>
  </el-table-column>
</template>
```

---

## 3. ElPagination 分页

当数据量过多时,使用分页分解数据。

### 3.1 Props

```TypeScript
interface PaginationProps {
    // 每页显示条目个数(支持 v-model:page-size)
    pageSize?: number
    // 每页显示条目个数初始值
    defaultPageSize?: number // 默认: 10
    // 总条目数
    total?: number
    // 总页数(与 total 二选一)
    pageCount?: number
    // 页码按钮的数量(大于等于 5 且小于等于 21 的奇数)
    pagerCount?: number // 默认: 7
    // 当前页数(支持 v-model:current-page)
    currentPage?: number
    // 当前页数初始值
    defaultCurrentPage?: number // 默认: 1
    // 组件布局(子组件名用逗号分隔)
    layout?: string // 默认: 'prev, pager, next, jumper, ->, total'
    // 每页显示个数选择器的选项
    pageSizes?: number[] // 默认: [10, 20, 30, 40, 50, 100]
    // 每页显示条目数选择器弹窗类名
    popperClass?: string
    // 替代上一页图标显示的文本
    prevText?: string
    // 替代上一页图标的图标组件
    prevIcon?: string | Component // 默认: ArrowLeft
    // 替代下一页图标显示的文本
    nextText?: string
    // 替代下一页图标的图标组件
    nextIcon?: string | Component // 默认: ArrowRight
    // 是否使用小型分页样式
    small?: boolean // 默认: false
    // 是否为分页按钮添加背景色
    background?: boolean // 默认: false
    // 是否禁用分页
    disabled?: boolean // 默认: false
    // 下拉菜单是否 teleport 到 body
    teleported?: boolean // 默认: true
    // 只有一页时是否隐藏
    hideOnSinglePage?: boolean // 默认: false
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <el-pagination
    v-model:current-page="currentPage"
    v-model:page-size="pageSize"
    :page-sizes="[10, 20, 50, 100]"
    :total="400"
    layout="total, sizes, prev, pager, next, jumper"
  >
    <template #prev-icon>
      <!-- prev-icon 插槽: 自定义上一页图标 -->
    </template>
    <template #next-icon>
      <!-- next-icon 插槽: 自定义下一页图标 -->
    </template>
  </el-pagination>
</template>
```

### 3.3 Events

```TypeScript
interface PaginationEvents {
    // pageSize 改变时触发
    sizeChange: (val: number) => void
    // currentPage 改变时触发
    currentChange: (val: number) => void
    // currentPage 或 pageSize 改变时触发
    change: (currentPage: number, pageSize: number) => void
    // 用户点击上一页时触发
    prevClick: (val: number) => void
    // 用户点击下一页时触发
    nextClick: (val: number) => void
}
```

---

## 4. ElTree 树形控件

用清晰的层级结构展示信息。

### 4.1 Props

```TypeScript
interface TreeProps {
    // 展示数据
    data?: array
    // 数据为空时显示的文本
    emptyText?: string
    // 每个树节点用来作为唯一标识的属性
    nodeKey?: string
    // 配置选项
    props?: { label: string, children: string, disabled: string, isLeaf: string, class: string }
    // 是否在第一次展开后才渲染子节点
    renderAfterExpand?: boolean // 默认: true
    // 加载子节点数据的方法(仅当 lazy 为 true 时生效)
    load?: (node: any, resolve: Function) => void
    // 自定义节点内容渲染函数
    renderContent?: (h: any, { node, data, store }) => VNode
    // 是否高亮当前选中节点
    highlightCurrent?: boolean // 默认: false
    // 是否默认展开所有节点
    defaultExpandAll?: boolean // 默认: false
    // 是否在点击节点时展开或收缩节点
    expandOnClickNode?: boolean // 默认: true
    // 是否在点击节点时选中节点
    checkOnClickNode?: boolean // 默认: false
    // 展开子节点时是否自动展开父节点
    autoExpandParent?: boolean // 默认: true
    // 默认展开的节点的 key 数组
    defaultExpandedKeys?: array
    // 节点是否可被选择
    showCheckbox?: boolean // 默认: false
    // 在显示复选框的情况下,是否严格遵循父子不互相关联的做法
    checkStrictly?: boolean // 默认: false
    // 默认勾选的节点的 key 数组
    defaultCheckedKeys?: array
    // 当前选中的节点
    currentNodeKey?: string | number
    // 对节点进行筛选操作的方法
    filterNodeMethod?: (value: any, data: any, node: any) => boolean
    // 是否每次只打开一个同级节点
    accordion?: boolean // 默认: false
    // 相邻级节点间的水平缩进(像素)
    indent?: number // 默认: 18
    // 自定义展开折叠图标
    icon?: string | Component
    // 是否懒加载子节点
    lazy?: boolean // 默认: false
    // 是否开启拖拽节点功能
    draggable?: boolean // 默认: false
    // 判断节点是否能被拖拽的函数
    allowDrag?: (node: any) => boolean
    // 拖拽时判断目标节点是否可被放置
    allowDrop?: (draggingNode: any, dropNode: any, type: string) => boolean
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <el-tree :data="treeData" :props="defaultProps" show-checkbox>
    <template #default="{ node, data }">
      <!-- default 插槽: 自定义树节点内容 -->
      <span>{{ node.label }}</span>
    </template>
    <template #empty>
      <!-- empty 插槽: 自定义树的空数据内容 -->
      <span>暂无数据</span>
    </template>
  </el-tree>
</template>
```

### 4.3 Events

```TypeScript
interface TreeEvents {
    // 节点被点击时触发
    nodeClick: (data: any, node: any, treeNode: any, event: Event) => void
    // 节点被右键时触发
    nodeContextmenu: (event: Event, data: any, node: any, treeNode: any) => void
    // 节点选中状态发生变化时触发
    checkChange: (data: any, checked: boolean, indeterminate: boolean) => void
    // 点击节点复选框时触发
    check: (data: any, info: { checkedNodes: any[], checkedKeys: any[], halfCheckedNodes: any[], halfCheckedKeys: any[] }) => void
    // 当前选中节点变化时触发
    currentChange: (data: any, node: any) => void
    // 节点被展开时触发
    nodeExpand: (data: any, node: any, treeNode: any) => void
    // 节点被收缩时触发
    nodeCollapse: (data: any, node: any, treeNode: any) => void
    // 节点开始拖拽时触发
    nodeDragStart: (node: any, event: Event) => void
    // 拖拽进入节点时触发
    nodeDragEnter: (draggingNode: any, dropNode: any, event: Event) => void
    // 拖拽离开节点时触发
    nodeDragLeave: (draggingNode: any, dropNode: any, event: Event) => void
    // 拖拽经过节点时触发
    nodeDragOver: (draggingNode: any, dropNode: any, event: Event) => void
    // 拖拽结束时(可能未成功)触发
    nodeDragEnd: (draggingNode: any, dropNode: any, dropType: string, event: Event) => void
    // 拖拽成功完成时触发
    nodeDrop: (draggingNode: any, dropNode: any, dropType: string, event: Event) => void
}
```

### 4.4 Exposes

```TypeScript
/**
 * ElTree 对外暴露的属性/方法类型定义
 */
interface TreeExpose {
    /** 对树节点进行筛选 */
    filter: (query: string) => void
    /** 通过 key 设置节点的子节点 */
    updateKeyChildren: (key: any, data: any) => void
    /** 获取选中的节点 */
    getCheckedNodes: (leafOnly?: boolean, includeHalfChecked?: boolean) => TreeNodeData[]
    /** 设置选中的节点 */
    setCheckedNodes: (nodes: Node[]) => void
    /** 获取选中的节点的 key */
    getCheckedKeys: (leafOnly?: boolean) => (string | number)[]
    /** 通过 key 设置选中节点 */
    setCheckedKeys: (keys: (string | number)[], leafOnly?: boolean) => void
    /** 通过 key / data 设置节点选中状态 */
    setChecked: (data: string | number | TreeNodeData, checked: boolean, deep?: boolean) => void
    /** 获取半选中的节点 */
    getHalfCheckedNodes: () => TreeNodeData[]
    /** 获取半选中节点的 key */
    getHalfCheckedKeys: () => (string | number)[]
    /** 获取当前被选中节点的 key */
    getCurrentKey: () => string | number
    /** 获取当前选中节点的数据 */
    getCurrentNode: () => TreeNodeData
    /** 通过 key 设置当前选中的节点 */
    setCurrentKey: (key: string | number, shouldAutoExpandParent?: boolean) => void
    /** 通过 node 设置当前选中的节点 */
    setCurrentNode: (node: Node, shouldAutoExpandParent?: boolean) => void
    /** 通过 data 或 key 获取 node */
    getNode: (data: string | number | TreeNodeData) => Node
    /** 删除节点 */
    remove: (data: string | number | TreeNodeData) => void
    /** 为节点追加子节点 */
    append: (data: TreeNodeData, parentNode: Node | TreeNodeData) => void
    /** 在节点前面增加一个节点 */
    insertBefore: (data: TreeNodeData, refNode: Node | TreeNodeData) => void
    /** 在节点后面增加一个节点 */
    insertAfter: (data: TreeNodeData, refNode: Node | TreeNodeData) => void
    /** 树的 store */
    store: Ref<TreeStore>
}
```

---

## 5. ElCard 卡片

将信息聚合在卡片容器中展示。

### 5.1 Props

```TypeScript
interface CardProps {
    // 卡片的标题(也可通过 #header 插槽设置)
    header?: string
    // 卡片页脚(也可通过 #footer 插槽设置)
    footer?: string
    // body 的 CSS 样式
    bodyStyle?: CSSProperties
    // body 的自定义类名
    bodyClass?: string
    // 卡片阴影
    shadow?: 'always' | 'never' | 'hover' // 默认: 'always'
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <el-card shadow="hover">
    <template #header>
      <!-- header 插槽: 卡片标题内容 -->
      <span>卡片名称</span>
    </template>
    <!-- 默认插槽: 自定义默认内容 -->
    <p>卡片内容</p>
    <template #footer>
      <!-- footer 插槽: 卡片页脚内容 -->
      <span>页脚</span>
    </template>
  </el-card>
</template>
```

---

## 6. ElCarousel 走马灯

在有限空间内,循环播放同一类型的图片、文字等内容。

### 6.1 Props

```TypeScript
interface CarouselProps {
    // 走马灯高度
    height?: string
    // 初始状态激活的幻灯片索引(从 0 开始)
    initialIndex?: number // 默认: 0
    // 指示器触发方式
    trigger?: 'hover' | 'click' // 默认: 'hover'
    // 是否自动切换
    autoplay?: boolean // 默认: true
    // 自动切换时间间隔(毫秒)
    interval?: number // 默认: 3000
    // 指示器的位置
    indicatorPosition?: 'outside' | 'none'
    // 箭头显示时机
    arrow?: 'always' | 'hover' | 'never' // 默认: 'hover'
    // 走马灯类型
    type?: '' | 'card'
    // 当 type=card 时缩放比
    cardScale?: number // 默认: 0.83
    // 是否循环显示
    loop?: boolean // 默认: true
    // 展示方向
    direction?: 'horizontal' | 'vertical' // 默认: 'horizontal'
    // 鼠标悬浮时是否暂停自动切换
    pauseOnHover?: boolean // 默认: true
    // 是否添加动态模糊
    motionBlur?: boolean // 默认: false
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <el-carousel :interval="4000" height="200px">
    <!-- 默认插槽: 子标签 ElCarouselItem -->
    <el-carousel-item v-for="item in 4" :key="item">
      <h3>{{ item }}</h3>
    </el-carousel-item>
  </el-carousel>
</template>
```

### 6.3 Events

```TypeScript
interface CarouselEvents {
    // 幻灯片切换时触发
    change: (activeIndex: number, oldIndex: number) => void
}
```

### 6.4 Exposes

```TypeScript
/**
 * ElCarousel 对外暴露的属性/方法类型定义
 */
interface CarouselExpose {
    /** 手动切换幻灯片 */
    setActiveItem: (index: number | string) => void
    /** 切换至上一张幻灯片 */
    prev: () => void
    /** 切换至下一张幻灯片 */
    next: () => void
}
```

---

## 7. ElCollapse 折叠面板

通过折叠面板收纳内容区域。

### 7.1 Props

```TypeScript
interface CollapseProps {
    // 当前激活的面板(支持 v-model)
    modelValue?: string | number | array
    // 是否手风琴模式
    accordion?: boolean // 默认: false
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <el-collapse v-model="activeNames">
    <!-- 默认插槽: 子标签 ElCollapseItem -->
    <el-collapse-item title="一致性" name="1">
      <p>内容</p>
    </el-collapse-item>
    <el-collapse-item title="反馈" name="2">
      <p>内容</p>
    </el-collapse-item>
  </el-collapse>
</template>
```

### 7.3 Events

```TypeScript
interface CollapseEvents {
    // 激活面板改变时触发
    change: (activeNames: string[] | string) => void
}
```

---

## 8. ElCollapseItem 折叠面板项

### 8.1 Props

```TypeScript
interface CollapseItemProps {
    // 唯一标志符
    name?: string | number
    // 面板标题
    title?: string
    // 是否禁用
    disabled?: boolean // 默认: false
}
```

### 8.2 Slots与样式展示

```HTML
<template>
  <el-collapse-item title="标题" name="1">
    <template #title>
      <!-- title 插槽: 折叠面板标题内容 -->
      <span>自定义标题</span>
    </template>
    <template #icon>
      <!-- icon 插槽: 自定义折叠图标 -->
    </template>
    <!-- 默认插槽: 折叠面板内容 -->
    <p>内容区域</p>
  </el-collapse-item>
</template>
```

---

## 9. ElDescriptions 描述列表

列表形式展示多个字段。

### 9.1 Props

```TypeScript
interface DescriptionsProps {
    // 是否带有边框
    border?: boolean // 默认: false
    // 一行的列数
    column?: number // 默认: 3
    // 排列方向
    direction?: 'horizontal' | 'vertical' // 默认: 'horizontal'
    // 尺寸
    size?: 'large' | 'default' | 'small' // 默认: 'default'
    // 标题文本
    title?: string
    // 操作区文本(右上角)
    extra?: string
}
```

### 9.2 Slots与样式展示

```HTML
<template>
  <el-descriptions title="用户信息" :column="3" border>
    <template #title>
      <!-- title 插槽: 自定义标题 -->
    </template>
    <template #extra>
      <!-- extra 插槽: 自定义操作区 -->
      <el-button type="primary">操作</el-button>
    </template>
    <!-- 默认插槽: 子标签 ElDescriptionsItem -->
    <el-descriptions-item label="用户名">kooriookami</el-descriptions-item>
    <el-descriptions-item label="手机号">18100000000</el-descriptions-item>
  </el-descriptions>
</template>
```

---

## 10. ElDescriptionsItem 描述列表项

### 10.1 Props

```TypeScript
interface DescriptionsItemProps {
    // 标签文本
    label?: string
    // 列的数量
    span?: number // 默认: 1
    // 宽度(border 为 true 时生效)
    width?: string | number
    // 最小宽度(border 为 true 时生效)
    minWidth?: string | number
    // 列内容的对齐方式
    align?: 'left' | 'center' | 'right' // 默认: 'left'
    // 列标签的对齐方式
    labelAlign?: 'left' | 'center' | 'right'
    // 列内容自定义类名
    className?: string
    // 列标签自定义类名
    labelClassName?: string
}
```

### 10.2 Slots与样式展示

```HTML
<template>
  <el-descriptions-item>
    <template #label>
      <!-- label 插槽: 自定义标签文本 -->
      用户名
    </template>
    <!-- 默认插槽: 自定义默认内容 -->
    kooriookami
  </el-descriptions-item>
</template>
```

---

## 11. ElImage 图片

图片容器,在保留原生 img 属性下,支持懒加载和自定义占位等。

### 11.1 Props

```TypeScript
interface ImageProps {
    // 图片源地址(同原生 src)
    src?: string
    // 确定图片如何适应容器框
    fit?: 'fill' | 'contain' | 'cover' | 'none' | 'scale-down'
    // 点击遮罩层是否关闭预览
    hideOnClickModal?: boolean // 默认: false
    // 浏览器加载图片的策略
    loading?: 'eager' | 'lazy'
    // 是否使用懒加载
    lazy?: boolean // 默认: false
    // 懒加载时的滚动容器
    scrollContainer?: string | HTMLElement
    // 原生 alt 属性
    alt?: string
    // 原生 referrerPolicy
    referrerPolicy?: string
    // 开启图片预览,设置为图片 URL 列表
    previewSrcList?: string[]
    // 设置图片预览的 z-index
    zIndex?: number
    // 初始预览图片的位置
    initialIndex?: number // 默认: 0
    // 按下 ESC 是否关闭预览
    closeOnPressEscape?: boolean // 默认: true
    // 图片缩放比率
    zoomRate?: number // 默认: 1.2
    // 图片最小缩放比例
    minScale?: number // 默认: 0.2
    // 图片最大缩放比例
    maxScale?: number // 默认: 7
    // 预览是否 teleport 到 body
    previewTeleported?: boolean // 默认: false
    // 原生 crossorigin 属性
    crossorigin?: 'anonymous' | 'use-credentials'
}
```

### 11.2 Slots与样式展示

```HTML
<template>
  <el-image :src="url" fit="cover" :preview-src-list="srcList">
    <template #placeholder>
      <!-- placeholder 插槽: 图片未加载时的占位内容 -->
      <span>加载中...</span>
    </template>
    <template #error>
      <!-- error 插槽: 图片加载失败时的内容 -->
      <span>加载失败</span>
    </template>
    <template #viewer>
      <!-- viewer 插槽: 预览区域的内容 -->
    </template>
  </el-image>
</template>
```

### 11.3 Events

```TypeScript
interface ImageEvents {
    // 图片加载成功时触发
    load: (event: Event) => void
    // 图片加载失败时触发
    error: (event: Event) => void
    // 切换图片时触发
    switch: (index: number) => void
    // 预览关闭时触发
    close: () => void
    // 预览显示时触发
    show: () => void
}
```

---

## 12. ElStatistic 统计数值

用于突出展示某个或某组数字时,如统计数值、倒计时等。

### 12.1 Props

```TypeScript
interface StatisticProps {
    // 数值内容
    value?: number // 默认: 0
    // 小数点
    decimalSeparator?: string // 默认: '.'
    // 自定义数值格式化
    formatter?: (value: number) => string | number
    // 千分位分隔符
    groupSeparator?: string // 默认: ','
    // 数值精度
    precision?: number // 默认: 0
    // 数值前缀
    prefix?: string
    // 数值后缀
    suffix?: string
    // 数值标题
    title?: string
    // 数值样式
    valueStyle?: CSSProperties
}
```

### 12.2 Slots与样式展示

```HTML
<template>
  <el-statistic :value="268500" :precision="2">
    <template #prefix>
      <!-- prefix 插槽: 数值前缀 -->
      <el-icon><TrendCharts /></el-icon>
    </template>
    <template #suffix>
      <!-- suffix 插槽: 数值后缀 -->
      <span>元</span>
    </template>
    <template #title>
      <!-- title 插槽: 数值标题 -->
      <span>日活跃用户</span>
    </template>
  </el-statistic>
</template>
```

---

## 13. ElTabs 标签页

分隔内容上有关联但属于不同类别的数据集合。

### 13.1 Props

```TypeScript
interface TabsProps {
    // 当前激活的标签名(支持 v-model)
    modelValue?: string | number
    // 风格类型
    type?: '' | 'card' | 'border-card'
    // 标签是否可关闭
    closable?: boolean // 默认: false
    // 标签是否可增加
    addable?: boolean // 默认: false
    // 标签是否同时可增加和关闭
    editable?: boolean // 默认: false
    // 选项卡所在位置
    tabPosition?: 'top' | 'right' | 'bottom' | 'left' // 默认: 'top'
    // 标签宽度是否自撑开
    stretch?: boolean // 默认: false
    // 切换标签之前的钩子(返回 false 或 Promise.reject 可阻止切换)
    beforeLeave?: (activeName: string, oldActiveName: string) => boolean | Promise<boolean>
}
```

### 13.2 Slots与样式展示

```HTML
<template>
  <el-tabs v-model="activeName" type="card">
    <!-- 默认插槽: 子标签 ElTabPane -->
    <el-tab-pane label="用户管理" name="first">用户管理</el-tab-pane>
    <el-tab-pane label="配置管理" name="second">配置管理</el-tab-pane>
    <template #add-icon>
      <!-- add-icon 插槽: 自定义添加按钮图标 -->
    </template>
  </el-tabs>
</template>
```

### 13.3 Events

```TypeScript
interface TabsEvents {
    // 标签被选中时触发
    tabClick: (pane: TabsPaneContext, event: Event) => void
    // activeName 改变时触发
    tabChange: (name: TabPaneName) => void
    // 点击移除按钮时触发
    tabRemove: (name: TabPaneName) => void
    // 点击添加按钮时触发
    tabAdd: () => void
    // 点击移除或添加按钮后触发
    edit: (paneName: TabPaneName | undefined, action: 'remove' | 'add') => void
}
```

---

## 14. ElTabPane 标签面板

### 14.1 Props

```TypeScript
interface TabPaneProps {
    // 选项卡标题
    label?: string
    // 是否禁用
    disabled?: boolean // 默认: false
    // 与选项卡绑定值对应的标识符
    name?: string | number
    // 是否可关闭
    closable?: boolean // 默认: false
    // 标签是否延迟渲染
    lazy?: boolean // 默认: false
}
```

### 14.2 Slots与样式展示

```HTML
<template>
  <el-tab-pane label="用户管理" name="first">
    <template #label>
      <!-- label 插槽: 标签页标题区的内容 -->
      <span><el-icon><Calendar /></el-icon> 用户管理</span>
    </template>
    <!-- 默认插槽: 标签面板内容 -->
    <p>用户管理内容</p>
  </el-tab-pane>
</template>
```

---

## 15. ElSkeleton 骨架屏

在需要等待加载内容的位置设置一个骨架屏,某些场景下比 Loading 的用户体验更好。

### 15.1 Props

```TypeScript
interface SkeletonProps {
    // 是否使用动画
    animated?: boolean // 默认: false
    // 渲染多少个 template(如大于 1, 则进行复制)
    count?: number // 默认: 1
    // 是否显示骨架屏(true 显示骨架屏,false 显示子组件内容)
    loading?: boolean // 默认: true
    // 骨架屏段落数量
    rows?: number // 默认: 3
    // 延迟占位 DOM 渲染的时间(毫秒)
    throttle?: number // 默认: 0
}
```

### 15.2 Slots与样式展示

```HTML
<template>
  <el-skeleton :loading="loading" animated>
    <template #template="{ key }">
      <!-- template 插槽: 自定义骨架屏模板 -->
      <el-skeleton-item variant="image" style="width: 240px; height: 240px" />
      <el-skeleton-item variant="text" />
    </template>
    <template #default="{ key }">
      <!-- default 插槽: 真实的 UI 内容 -->
      <p>实际内容</p>
    </template>
  </el-skeleton>
</template>
```

---

## 16. ElResult 结果

用于对用户的操作结果或者异常状态做反馈。

### 16.1 Props

```TypeScript
interface ResultProps {
    // 标题
    title?: string
    // 二级标题
    subTitle?: string
    // 图标类型
    icon?: 'success' | 'warning' | 'info' | 'error' // 默认: 'info'
}
```

### 16.2 Slots与样式展示

```HTML
<template>
  <el-result icon="success" title="成功提示" sub-title="请根据提示进行操作">
    <template #icon>
      <!-- icon 插槽: 自定义图标 -->
    </template>
    <template #title>
      <!-- title 插槽: 自定义标题 -->
    </template>
    <template #sub-title>
      <!-- sub-title 插槽: 自定义二级标题 -->
    </template>
    <template #extra>
      <!-- extra 插槽: 自定义底部额外区域 -->
      <el-button type="primary">返回</el-button>
    </template>
  </el-result>
</template>
```

---

## 17. ElEmpty 空状态

空状态时的占位提示。

### 17.1 Props

```TypeScript
interface EmptyProps {
    // 图片 URL
    image?: string
    // 图片尺寸(宽度)
    imageSize?: number
    // 文本描述
    description?: string
}
```

### 17.2 Slots与样式展示

```HTML
<template>
  <el-empty description="暂无数据">
    <template #image>
      <!-- image 插槽: 自定义图片 -->
    </template>
    <template #description>
      <!-- description 插槽: 自定义描述文字 -->
    </template>
    <!-- 默认插槽: 自定义底部内容 -->
    <el-button type="primary">新增数据</el-button>
  </el-empty>
</template>
```
