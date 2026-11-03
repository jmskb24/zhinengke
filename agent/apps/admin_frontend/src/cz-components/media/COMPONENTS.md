# media - 媒体处理类组件说明文档

本分组包含 7 个媒体处理组件，用于图片裁剪、文件上传、图片查看和二维码生成。

---

## 1. CropperImage 图片裁剪

基于 CropperJS 实现的图片裁剪工具，支持缩放、旋转、移动等操作。

### 1.1 Props

```TypeScript
interface CropperImageProps {
    // 图片源地址
    src?: string // 默认: ''
    // 图片替代文本
    alt?: string // 默认: ''
    // 是否显示圆形裁剪结果
    circled?: boolean // 默认: false
    // 是否实时预览
    realTimePreview?: boolean // 默认: true
    // 裁剪器容器高度
    height?: string // 默认: '360px'
    // 跨域设置
    crossorigin?: '' | 'anonymous' | 'use-credentials'
    // 图片自定义样式
    imageStyle?: CSSProperties // 默认: {}
    // CropperJS 配置选项
    options?: Cropper.Options // 默认: { aspectRatio: 1, zoomable: true, ... }
}
```

### 1.2 Slots与样式展示

```HTML
<template>
  <CropperImage
    :src="imageUrl"
    :height="'400px'"
    :circled="false"
    @cropend="handleCropEnd"
    @ready="handleReady"
  />
</template>
```

### 1.3 Events

```TypeScript
interface CropperImageEvents {
    // 裁剪完成时触发
    cropend: (data: { imgBase64: string; imgInfo: Cropper.Data }) => void
    // 裁剪器就绪时触发
    ready: (cropper: Cropper) => void
    // 裁剪出错时触发
    cropendError: () => void
}
```

---

## 2. CropperAvatar 头像裁剪

头像上传裁剪组件，包含选择图片、裁剪和上传的完整流程。

### 2.1 Props

```TypeScript
interface CropperAvatarProps {
    // 头像显示宽度
    width?: string // 默认: '200px'
    // 当前头像图片 URL
    value?: string // 默认: ''
    // 是否显示选择按钮
    showBtn?: boolean // 默认: true
    // 自定义按钮文本
    btnText?: string // 默认: ''
}
```

### 2.2 Slots与样式展示

```HTML
<template>
  <CropperAvatar
    ref="avatarRef"
    :value="avatarUrl"
    width="150px"
    @update:value="handleValueUpdate"
    @change="handleAvatarChange"
  />
</template>
```

### 2.3 Events

```TypeScript
interface CropperAvatarEvents {
    // 头像值变更时触发
    'update:value': (value: string) => void
    // 上传裁剪完成时触发
    change: (data: { source: string; data: Blob; filename: string }) => void
}
```

### 2.4 Exposes

```TypeScript
interface CropperAvatarExpose {
    /** 打开裁剪弹窗 */
    open: () => void
    /** 关闭裁剪弹窗 */
    close: () => void
}
```

---

## 3. UploadImg 单图上传

单图上传组件，支持拖拽上传、预览和删除。

### 3.1 Props

```TypeScript
interface UploadImgProps {
    // 已上传图片 URL（v-model）
    modelValue?: string // 默认: ''
    // 是否支持拖拽上传
    drag?: boolean // 默认: true
    // 是否禁用
    disabled?: boolean // 默认: false
    // 最大文件大小（MB）
    fileSize?: number // 默认: 5
    // 允许的文件类型
    fileType?: string[] // 默认: ['image/jpeg', 'image/png', 'image/gif']
    // 组件高度
    height?: string // 默认: '150px'
    // 组件宽度
    width?: string // 默认: '150px'
    // 边框圆角
    borderradius?: string // 默认: '8px'
    // 是否显示删除按钮
    showDelete?: boolean // 默认: true
    // 是否显示按钮文本
    showBtnText?: boolean // 默认: true
    // 上传目录
    directory?: string
}
```

### 3.2 Slots与样式展示

```HTML
<template>
  <UploadImg v-model="imageUrl" :fileSize="10" :drag="true">
    <!-- 空状态插槽 -->
    <template #empty>
      <el-icon><Plus /></el-icon>
      <span>点击上传</span>
    </template>
    <!-- 提示信息插槽 -->
    <template #tip>
      <div>支持 jpg、png 格式，不超过 10MB</div>
    </template>
  </UploadImg>
</template>
```

### 3.3 Events

```TypeScript
interface UploadImgEvents {
    // 图片上传或删除时触发
    'update:modelValue': (value: string) => void
}
```

---

## 4. UploadImgs 多图上传

多图上传组件，支持拖拽上传、预览、删除和数量限制。

### 4.1 Props

```TypeScript
interface UploadImgsProps {
    // 已上传图片 URL 数组或逗号分隔字符串（v-model，必填）
    modelValue: string | string[]
    // 是否支持拖拽上传
    drag?: boolean // 默认: true
    // 是否禁用
    disabled?: boolean // 默认: false
    // 最大上传数量
    limit?: number // 默认: 5
    // 最大文件大小（MB）
    fileSize?: number // 默认: 5
    // 允许的文件类型
    fileType?: string[] // 默认: ['image/jpeg', 'image/png', 'image/gif']
    // 组件高度
    height?: string // 默认: '150px'
    // 组件宽度
    width?: string // 默认: '150px'
    // 边框圆角
    borderradius?: string // 默认: '8px'
    // 上传目录
    directory?: string
}
```

### 4.2 Slots与样式展示

```HTML
<template>
  <UploadImgs v-model="imageList" :limit="9" :fileSize="5">
    <!-- 空状态插槽 -->
    <template #empty>
      <el-icon><Plus /></el-icon>
    </template>
    <!-- 提示信息插槽 -->
    <template #tip>
      <div>最多上传 9 张图片</div>
    </template>
  </UploadImgs>
</template>
```

### 4.3 Events

```TypeScript
interface UploadImgsEvents {
    // 图片列表变更时触发
    'update:modelValue': (value: string[]) => void
}
```

---

## 5. UploadFile 文件上传

文件上传组件，支持多文件上传、拖拽上传和文件类型限制。

### 5.1 Props

```TypeScript
interface UploadFileProps {
    // 已上传文件 URL（v-model，必填）
    modelValue: string | string[]
    // 允许的文件扩展名
    fileType?: string[] // 默认: ['doc', 'xls', 'ppt', 'txt', 'pdf']
    // 最大文件大小（MB）
    fileSize?: number // 默认: 5
    // 最大上传数量
    limit?: number // 默认: 5
    // 是否自动上传
    autoUpload?: boolean // 默认: true
    // 是否支持拖拽上传
    drag?: boolean // 默认: false
    // 是否显示文件类型和大小提示
    isShowTip?: boolean // 默认: true
    // 是否禁用
    disabled?: boolean // 默认: false
    // 上传目录
    directory?: string
}
```

### 5.2 Slots与样式展示

```HTML
<template>
  <UploadFile
    v-model="fileList"
    :limit="3"
    :fileType="['pdf', 'doc', 'docx']"
    :fileSize="20"
  >
    <!-- 自定义提示插槽 -->
    <template #tip>
      <div>仅支持 PDF、DOC 格式，不超过 20MB</div>
    </template>
  </UploadFile>
</template>
```

### 5.3 Events

```TypeScript
interface UploadFileEvents {
    // 文件列表变更时触发（limit=1 时返回逗号分隔字符串，否则返回数组）
    'update:modelValue': (value: string | string[]) => void
}
```

---

## 6. ImageViewer 图片查看器

支持编程式调用的图片查看器，可在 DOM 外创建浮层展示图片列表。

### 6.1 Props

```TypeScript
interface ImageViewerProps {
    // 图片 URL 列表
    urlList?: string[] // 默认: []
    // 层级
    zIndex?: number // 默认: 200
    // 初始显示索引
    initialIndex?: number // 默认: 0
    // 是否无限循环
    infinite?: boolean // 默认: true
    // 点击遮罩层是否关闭
    hideOnClickModal?: boolean // 默认: false
    // 是否传送到 document.body
    teleported?: boolean // 默认: false
    // 是否显示
    show?: boolean // 默认: false
}
```

### 6.2 Slots与样式展示

```HTML
<template>
  <!-- 声明式使用 -->
  <ImageViewer :urlList="imageUrls" :show="showViewer" />
</template>

<script setup lang="ts">
import { createImageViewer } from '@/cz-components/media'
// 编程式创建
createImageViewer({ urlList: ['img1.jpg', 'img2.jpg'] })
</script>
```

---

## 7. Qrcode 二维码生成

基于 QRCode.js 的二维码生成器，支持 Canvas 和 IMG 渲染，可嵌入 Logo。

### 7.1 Props

```TypeScript
interface QrcodeProps {
    // 渲染标签
    tag?: 'canvas' | 'img' // 默认: 'canvas'
    // 二维码内容
    text?: string | Recordable[] | null // 默认: null
    // QRCode.js 配置选项
    options?: QRCodeRenderersOptions // 默认: {}
    // 宽度（px）
    width?: number // 默认: 200
    // Logo 配置（字符串为图片 URL，对象可配置大小和边框）
    logo?: string | QrcodeLogo // 默认: ''
    // 是否过期/禁用
    disabled?: boolean // 默认: false
    // 过期提示文字
    disabledText?: string // 默认: ''
}

interface QrcodeLogo {
    // Logo 图片 URL
    src?: string
    // Logo 相对大小 (0-1)
    logoSize?: number // 默认: 0.15
    // 背景色
    bgColor?: string // 默认: '#ffffff'
    // 边框大小比例
    borderSize?: number // 默认: 0.05
    // 跨域设置
    crossOrigin?: string // 默认: 'anonymous'
    // 边框圆角（px）
    borderRadius?: number // 默认: 8
    // Logo 圆角（px）
    logoRadius?: number // 默认: 0
}
```

### 7.2 Slots与样式展示

```HTML
<template>
  <Qrcode
    :text="qrcodeUrl"
    :width="200"
    :logo="logoConfig"
    :disabled="isExpired"
    disabledText="二维码已过期"
    @done="handleDone"
    @click="handleClick"
    @disabled-click="handleDisabledClick"
  />
</template>
```

### 7.3 Events

```TypeScript
interface QrcodeEvents {
    // 二维码生成完成时触发
    done: (dataUrl: string) => void
    // 点击二维码时触发（非禁用状态）
    click: () => void
    // 点击已禁用的二维码时触发
    'disabled-click': () => void
}
```
