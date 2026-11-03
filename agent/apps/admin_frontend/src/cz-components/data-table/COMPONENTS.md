# data-table - 数据表格类组件说明文档

本分组包含 4 个数据表格相关组件，用于表格展示、分页控制、描述列表和表格选择。

---

## 1. Table 数据表格

基于 ElTable 封装的增强表格组件，支持动态列配置、多选、展开行、分页和自定义插槽。

### 1.1 Props

```TypeScript
interface TableProps {
    // 每页条数
    pageSize?: number // 默认: 10
    // 当前页码
    currentPage?: number // 默认: 1
    // 是否启用多选模式
    selection?: boolean // 默认: false
    // 是否默认显示溢出提示（优先级低于列配置）
    showOverflowTooltip?: boolean // 默认: true
    // 表格列定义
    columns?: TableColumn[] // 默认: []
    // 是否启用展开行
    expand?: boolean // 默认: false
    // 分页配置对象
    pagination?: Pagination // 默认: undefined
    // 数据更新后是否保留之前的选中项（需设置 row-key）
    reserveSelection?: boolean // 默认: false
    // 加载状态
    loading?: boolean // 默认: false
    // 是否跨页累加索引
    reserveIndex?: boolean // 默认: false
    // 单元格对齐方式
    align?: 'left' | 'center' | 'right' // 默认: 'center'
    // 表头对齐方式
    headerAlign?: 'left' | 'center' | 'right' // 默认: 'center'
    // 表格数据
    data?: Recordable[] // 默认: []
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <Table
    :columns="tableColumns"
    :data="tableData"
    :loading="loading"
    :selection="true"
  >
    <!-- 自定义列内容插槽（以字段名命名） -->
    <template #action="{ row, column, $index }">
      <el-button type="primary" link>编辑</el-button>
      <el-button type="danger" link>删除</el-button>
    </template>
    <!-- 自定义列头插槽 -->
    <template #action-header>
      <span>操作栏</span>
    </template>
    <!-- 展开行插槽 -->
    <template #expand="{ row }">
      <p>详细信息: {{ row.detail }}</p>
    </template>
    <!-- 表格末尾追加内容 -->
    <template #append>
      <p>表格底部内容</p>
    </template>
  </Table>
</template>
```

### 1.3 Events

```TypeScript
interface TableEvents {
    // 每页条数变更
    'update:pageSize': (pageSize: number) => void
    // 当前页码变更
    'update:currentPage': (currentPage: number) => void
    // 组件挂载时触发，提供表格引用
    register: (tableParent: any, elTableRef: any) => void
}
```

### 1.4 Exposes

```TypeScript
interface TableExpose {
    /** 动态更新表格属性 */
    setProps: (props: TableProps) => void
    /** 更新指定列的属性 */
    setColumn: (columnProps: TableSetPropsType[], columnsChildren?: TableColumn[]) => void
    /** 当前选中的行数据数组 */
    selections: Recordable[]
}
```

---

## 2. TableSelectForm 表格选择对话框

基于对话框的表格多选组件，支持分页和自定义列。

### 2.1 Props

```TypeScript
interface TableSelectFormProps {
    // 已选项数组（v-model）
    modelValue?: any[] // 默认: []
    // 对话框标题
    title?: string // 默认: '选择'
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <TableSelectForm v-model="selectedItems" title="选择商品" ref="selectFormRef">
    <!-- 默认插槽: 自定义表格列 -->
    <el-table-column prop="name" label="名称" />
    <el-table-column prop="price" label="价格" />
  </TableSelectForm>
</template>

<script setup lang="ts">
const selectFormRef = ref()
// 打开选择对话框，传入获取列表数据的函数
selectFormRef.value.open(getListApi)
</script>
```

### 2.3 Events

```TypeScript
interface TableSelectFormEvents {
    // 确认选择时触发
    'update:modelValue': (selectedData: number[]) => void
}
```

### 2.4 Exposes

```TypeScript
interface TableSelectFormExpose {
    /** 打开选择对话框，传入获取列表数据的回调函数 */
    open: (getListFunc: Function) => Promise<void>
}
```

---

## 3. Pagination 分页器

基于 ElPagination 的分页组件，支持响应式布局和页码变更事件。

### 3.1 Props

```TypeScript
interface PaginationProps {
    // 总条目数（必填）
    total: number
    // 当前页码
    page?: number // 默认: 1
    // 每页条目数
    limit?: number // 默认: 20
    // 最大页码按钮数（移动端默认 5，桌面端默认 7）
    pagerCount?: number
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <Pagination
    :total="total"
    v-model:page="queryParams.pageNo"
    v-model:limit="queryParams.pageSize"
    @pagination="getList"
  />
</template>
```

### 3.3 Events

```TypeScript
interface PaginationEvents {
    // 当前页码变更
    'update:page': (page: number) => void
    // 每页条目数变更
    'update:limit': (limit: number) => void
    // 分页变更时触发，用于重新加载列表
    pagination: (params: { page: number; limit: number }) => void
}
```

---

## 4. Descriptions 描述列表

基于 ElDescriptions 的描述列表组件，支持 Schema 配置、折叠展开、字典渲染和日期格式化。

### 4.1 Props

```TypeScript
interface DescriptionsProps {
    // 标题
    title?: string // 默认: ''
    // 标题旁的提示信息
    message?: string // 默认: ''
    // 是否可折叠
    collapse?: boolean // 默认: true
    // 列数
    columns?: number // 默认: 1
    // 描述项 Schema 配置
    schema?: DescriptionsSchema[] // 默认: []
    // 数据对象
    data?: any // 默认: {}
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <Descriptions
    title="基本信息"
    message="以下为用户详细信息"
    :columns="2"
    :schema="descSchema"
    :data="detailData"
    :collapse="true"
  >
    <!-- 额外内容插槽 -->
    <template #extra>
      <el-button type="primary">编辑</el-button>
    </template>
    <!-- 自定义标签插槽 -->
    <template #status-label="{ row }">
      <span style="color: red">{{ row.label }}</span>
    </template>
    <!-- 自定义内容插槽 -->
    <template #status="{ row }">
      <el-tag>{{ row.status }}</el-tag>
    </template>
  </Descriptions>
</template>
```
