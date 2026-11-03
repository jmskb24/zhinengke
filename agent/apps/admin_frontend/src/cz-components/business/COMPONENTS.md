# business - 业务场景类组件说明文档

本分组包含 5 个业务场景组件，用于部门选择、用户选择、应用链接、操作日志和验证码。

---

## 1. DeptSelectForm 部门选择表单

基于对话框的部门树选择组件，支持单选/多选和父子关联控制。

### 1.1 Props

```TypeScript
interface DeptSelectFormProps {
    // 是否严格遵守父子互不关联
    checkStrictly?: boolean // 默认: false
    // 是否支持多选
    multiple?: boolean // 默认: true
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <DeptSelectForm
    ref="deptSelectRef"
    :multiple="true"
    @confirm="handleDeptConfirm"
  />
</template>

<script setup lang="ts">
const deptSelectRef = ref()
// 打开部门选择对话框，可传入已选部门列表
deptSelectRef.value.open(selectedDeptList)
</script>
```

### 1.3 Events

```TypeScript
interface DeptSelectFormEvents {
    // 确认选择时触发，返回选中的部门节点数组
    confirm: (deptList: any[]) => void
}
```

### 1.4 Exposes

```TypeScript
interface DeptSelectFormExpose {
    /** 打开部门选择对话框，可传入已选部门列表 */
    open: (selectedList?: DeptApi.DeptVO[]) => Promise<void>
}
```

---

## 2. UserSelectForm 用户选择表单

基于对话框的用户选择组件，左侧部门树筛选，右侧用户列表多选。

### 2.1 Slots与样式展示

```HTML
<template>
  <UserSelectForm
    ref="userSelectRef"
    @confirm="handleUserConfirm"
  />
</template>

<script setup lang="ts">
const userSelectRef = ref()
// 打开用户选择对话框，传入活动 ID 和已选用户列表
userSelectRef.value.open(activityId, selectedUserList)
</script>
```

### 2.2 Events

```TypeScript
interface UserSelectFormEvents {
    // 确认选择时触发，返回活动 ID 和选中的用户数组
    confirm: (id: any, userList: any[]) => void
}
```

### 2.3 Exposes

```TypeScript
interface UserSelectFormExpose {
    /** 打开用户选择对话框，传入活动 ID 和可选的已选用户列表 */
    open: (id: number, selectedList?: any[]) => Promise<void>
}
```

---

## 3. AppLinkInput 应用链接输入

应用内链接选择输入框，支持从预定义链接列表中选择。

### 3.1 Props

```TypeScript
interface AppLinkInputProps {
    // 当前选中的链接（v-model）
    modelValue?: string // 默认: ''
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <AppLinkInput v-model="linkUrl" />
</template>
```

### 3.3 Events

```TypeScript
interface AppLinkInputEvents {
    // 链接值变更时触发
    'update:modelValue': (link: string) => void
}
```

---

## 4. OperateLogV2 操作日志时间线

以时间线形式展示操作日志列表，支持用户类型颜色区分。

### 4.1 Props

```TypeScript
interface OperateLogV2Props {
    // 操作日志列表
    logList?: OperateLogVO[] // 默认: []
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <OperateLogV2 :logList="logData" />
</template>
```

---

## 5. Verifition 验证码

滑块拼图/文字点选/图片文字等多种验证码组件，支持弹窗和嵌入两种展示模式。

### 5.1 Props

```TypeScript
interface VerifyProps {
    // 验证码类型（必填）: 'blockPuzzle' | 'clickWord' | 'pictureWord'
    captchaType: string
    // 展示模式: 'pop'（弹窗）或 'fixed'（嵌入）
    mode?: string // 默认: 'pop'
    // 图片文字验证参数
    figure?: number
    // 算术验证参数
    arith?: number
    // 垂直间距
    vSpace?: number
    // 说明文字
    explain?: string
    // 图片尺寸
    imgSize?: { width: string; height: string } // 默认: { width: '310px', height: '155px' }
    // 滑块尺寸
    blockSize?: { width: string; height: string }
    // 操作栏尺寸
    barSize?: { width: string; height: string }
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <Verify
    ref="verifyRef"
    captchaType="blockPuzzle"
    mode="pop"
    :imgSize="{ width: '310px', height: '155px' }"
  />
</template>

<script setup lang="ts">
const verifyRef = ref()
// 显示验证码弹窗
verifyRef.value.show()
</script>
```

### 5.3 Exposes

```TypeScript
interface VerifyExpose {
    /** 刷新验证码 */
    refresh: () => void
    /** 显示验证码弹窗（pop 模式） */
    show: () => void
    /** 关闭验证码弹窗（pop 模式） */
    closeBox: () => void
}
```
