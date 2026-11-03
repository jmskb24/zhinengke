# Layout 布局系统说明文档

## 目录结构

```
src/layout/
  Layout.vue                          # 布局入口组件
  components/
    AppView.vue                       # 路由视图容器（含 keep-alive 缓存）
    ToolHeader.vue                    # 顶部工具栏（聚合多个工具按钮）
    useRenderLayout.tsx               # 四种布局模式的 TSX 渲染逻辑
    Breadcrumb/src/Breadcrumb.vue     # 面包屑导航
    Menu/src/Menu.vue                 # 侧边栏/顶部菜单
    TabMenu/src/TabMenu.vue           # 分栏菜单（cutMenu 模式专用）
    TagsView/src/TagsView.vue         # 标签页导航
    UserInfo/src/UserInfo.vue         # 用户信息下拉菜单
    Setting/src/Setting.vue           # 主题与布局设置面板
    Logo/src/Logo.vue                 # Logo 区域
    Footer/src/Footer.vue             # 页脚
    Collapse/src/Collapse.vue         # 菜单折叠按钮
    Screenfull/src/Screenfull.vue     # 全屏切换按钮
    SizeDropdown/src/SizeDropdown.vue # 组件尺寸切换
    LocaleDropdown/src/LocaleDropdown.vue # 多语言切换
    ThemeSwitch/src/ThemeSwitch.vue   # 暗黑模式开关
    Message/src/Message.vue           # 站内消息通知
    ContextMenu/src/ContextMenu.vue   # 右键上下文菜单
    TenantVisit/index.vue             # 租户切换选择器
```

---

## 一、整体架构

### 数据流

```
AppStore (Pinia)
  ├── layout: 'classic' | 'topLeft' | 'top' | 'cutMenu'
  ├── collapse / mobile / fixedHeader / tagsView / logo ...
  └── theme: { elColorPrimary, leftMenuBgColor, topHeaderBgColor ... }
       │
       ▼
  Layout.vue ─── useRenderLayout.tsx ─── 根据 layout 值选择渲染函数
       │              │
       │         ┌────┼────┬────────┐
       │         ▼    ▼    ▼        ▼
       │     Classic TopLeft Top  CutMenu
       │
       ├── Setting（右侧抽屉修改 AppStore）
       └── Backtop（回到顶部）
```

### 依赖的 Store

| Store             | 用途                                   |
| ----------------- | -------------------------------------- |
| `appStore`        | 布局配置、主题、折叠状态、移动端检测等 |
| `permissionStore` | 路由菜单数据、菜单分栏路由             |
| `tagsViewStore`   | 已访问页面标签、缓存组件列表           |
| `userStore`       | 用户头像、昵称                         |
| `lockStore`       | 锁屏状态及密码信息                     |
| `localeStore`     | 多语言切换                             |

---

## 二、四种布局模式

### 1. Classic（经典布局）

```
┌──────────────────────────────────────┐
│ Logo  │  ToolHeader (面包屑 + 工具)   │
│───────│──────────────────────────────│
│       │  TagsView                    │
│ Menu  │──────────────────────────────│
│ (侧边)│                              │
│       │        AppView               │
│       │      (路由内容)               │
│       │                              │
└──────────────────────────────────────┘
```

- **特点**：左侧固定菜单 + 右侧内容区
- **Logo**：位于左侧菜单顶部，背景色跟随菜单主题
- **菜单模式**：`vertical`（垂直），支持折叠
- **折叠行为**：菜单宽度在 `--left-menu-min-width` 和 `--left-menu-max-width` 之间切换
- **移动端**：菜单变为 fixed 定位覆盖层，点击遮罩关闭

### 2. TopLeft（顶部+左侧布局）

```
┌──────────────────────────────────────┐
│ Logo │       ToolHeader              │
│──────┴───────────────────────────────│
│       │  TagsView                    │
│ Menu  │──────────────────────────────│
│ (侧边)│                              │
│       │        AppView               │
│       │      (路由内容)               │
│       │                              │
└──────────────────────────────────────┘
```

- **特点**：Logo 和 ToolHeader 在同一行顶部，下方左侧为菜单
- **Logo**：位于顶部栏最左侧
- **菜单模式**：`vertical`（垂直），支持折叠
- **与 Classic 的区别**：顶部工具栏横跨整个宽度，Logo 不在菜单区域内

### 3. Top（顶部菜单布局）

```
┌──────────────────────────────────────┐
│ Logo │    Menu (水平)    │ ToolHeader│
│──────────────────────────────────────│
│ TagsView                             │
│──────────────────────────────────────│
│                                      │
│            AppView                   │
│          (路由内容)                   │
│                                      │
└──────────────────────────────────────┘
```

- **特点**：所有导航元素都在顶部，没有侧边栏
- **菜单模式**：`horizontal`（水平），不支持折叠，不显示折叠按钮
- **ToolHeader**：不显示面包屑和折叠图标
- **适用场景**：菜单项较少、希望最大化内容区宽度

### 4. CutMenu（分栏菜单布局）

```
┌──────────────────────────────────────┐
│ Logo │       ToolHeader              │
│──────┴───────────────────────────────│
│    │       │ TagsView                │
│Tab │ Menu  │─────────────────────────│
│Menu│(子菜单)│                         │
│    │       │       AppView           │
│    │       │     (路由内容)           │
│    │       │                         │
└──────────────────────────────────────┘
```

- **特点**：左侧分为两栏——TabMenu（一级图标菜单）+ Menu（二级子菜单）
- **TabMenu**：显示一级路由的图标和标题，点击展开对应子菜单
- **Menu**：显示当前一级路由的子菜单项，菜单数据来自 `permissionStore.getMenuTabRouters`
- **固定菜单**（fixedMenu）：开启后子菜单始终可见
- **折叠行为**：TabMenu 宽度在 `--tab-menu-min-width` / `--tab-menu-max-width` 之间切换
- **不显示折叠按钮**：hamburger 在此模式下隐藏

---

## 三、核心组件说明

### 1. Layout.vue

**路径**：`src/layout/Layout.vue`

布局系统入口组件。根据 `appStore.getLayout` 的值（`classic` / `topLeft` / `top` / `cutMenu`）调用 `useRenderLayout` 中对应的渲染函数。

**功能**：

- 根据布局模式调用不同渲染函数
- 移动端展开菜单时显示半透明遮罩层
- 始终渲染 `<Backtop>` 和 `<Setting>` 组件

### 2. AppView.vue

**路径**：`src/layout/components/AppView.vue`

路由视图容器，负责渲染当前页面内容。

**功能**：

- 使用 `<keep-alive :include="getCaches">` 对页面进行缓存
- 缓存列表由 `tagsViewStore.getCachedViews` 提供
- 提供 `reload` 方法（通过 `provide('reload', reload)`），子孙组件可调用实现无感刷新
- 根据 `appStore.getFooter` 决定是否显示 `<Footer>`

### 3. ToolHeader.vue

**路径**：`src/layout/components/ToolHeader.vue`

顶部工具栏聚合组件，根据 AppStore 配置条件渲染各工具按钮。

**渲染内容**：

| 左侧区域                                   | 右侧区域                  |
| ------------------------------------------ | ------------------------- |
| Collapse（折叠按钮，top/cutMenu 模式隐藏） | TenantVisit（需租户权限） |
| Breadcrumb（面包屑，top 模式隐藏）         | Screenfull（全屏按钮）    |
|                                            | RouterSearch（搜索）      |
|                                            | SizeDropdown（尺寸切换）  |
|                                            | LocaleDropdown（多语言）  |
|                                            | Message（站内信）         |
|                                            | UserInfo（用户信息）      |

**可配置性**：每个工具按钮都可通过 AppStore 的对应配置项（`hamburger`、`breadcrumb`、`screenfull`、`size`、`locale`、`message`、`search`）独立开关。

### 4. Menu.vue

**路径**：`src/layout/components/Menu/src/Menu.vue`

侧边栏/顶部菜单组件，基于 Element Plus 的 `ElMenu` 实现。

**Props**：

| 属性         | 类型                      | 说明             |
| ------------ | ------------------------- | ---------------- |
| `menuSelect` | `(index: string) => void` | 菜单选中回调函数 |

**功能**：

- 根据布局模式自动切换 `vertical` / `horizontal` 菜单方向
- `classic` / `topLeft` / `cutMenu` 为垂直模式，`top` 为水平模式
- `cutMenu` 模式下菜单数据来自 `permissionStore.getMenuTabRouters`（子菜单），其他模式来自 `permissionStore.getRouters`（全量菜单）
- 支持 `uniqueOpened`（手风琴模式）
- 菜单项为外链时使用 `window.open` 打开
- 使用 TSX 递归渲染菜单项（`useRenderMenuItem` / `useRenderMenuTitle`）

**CSS 变量**：

- `--left-menu-bg-color`：菜单背景色
- `--left-menu-text-color`：菜单文字颜色
- `--left-menu-text-active-color`：选中文字颜色
- `--left-menu-bg-active-color`：选中背景色
- `--left-menu-bg-light-color`：子菜单背景色
- `--left-menu-min-width`：折叠宽度
- `--left-menu-max-width`：展开宽度

### 5. TabMenu.vue

**路径**：`src/layout/components/TabMenu/src/TabMenu.vue`

分栏菜单组件，仅在 `cutMenu` 布局模式下使用。

**功能**：

- 左侧展示一级路由的图标和标题
- 点击一级路由项时，将其子菜单设置到 `permissionStore.menuTabRouters`，由 Menu 组件渲染
- 如果一级路由无子菜单，直接导航到该路由
- 支持折叠/展开（底部折叠按钮）
- 支持 `fixedMenu` 配置：固定子菜单始终显示
- 鼠标移出时自动收起子菜单（非固定模式）

**CSS 变量**：

- `--tab-menu-min-width`：折叠宽度
- `--tab-menu-max-width`：展开宽度
- `--tab-menu-collapse-height`：底部折叠按钮区域高度

### 6. TagsView.vue

**路径**：`src/layout/components/TagsView/src/TagsView.vue`

标签页导航组件，管理已访问页面的标签列表。

**功能**：

- 自动添加 `affix` 固定标签（路由 meta 中标记 `affix: true` 的页面）
- 路由变化时自动添加标签并滚动到当前标签
- 右键菜单操作：刷新、关闭、关闭左侧/右侧/其他/全部
- 鼠标中键点击标签关闭该标签
- 左右箭头按钮控制标签列表水平滚动
- 右侧刷新按钮和菜单按钮
- 支持沉浸式标签样式（`tagsViewImmerse`）
- 支持标签显示图标（`tagsViewIcon`）

**右键菜单项**：

| 菜单项         | 说明                               |
| -------------- | ---------------------------------- |
| 重新加载       | 刷新当前标签页                     |
| 关闭标签页     | 关闭当前标签（affix 标签不可关闭） |
| 关闭左侧标签页 | 关闭当前标签左侧所有标签           |
| 关闭右侧标签页 | 关闭当前标签右侧所有标签           |
| 关闭其他标签页 | 关闭除当前外所有标签               |
| 关闭全部标签页 | 关闭所有标签                       |

### 7. Breadcrumb.vue

**路径**：`src/layout/components/Breadcrumb/src/Breadcrumb.vue`

面包屑导航组件，基于 Element Plus 的 `ElBreadcrumb` 实现。

**功能**：

- 监听路由变化，根据当前路径匹配菜单树生成面包屑层级
- 支持显示图标（通过 `appStore.getBreadcrumbIcon` 配置）
- 带有 `animate.js` 进入动画效果
- 不显示在 `top` 布局模式中

### 8. UserInfo.vue

**路径**：`src/layout/components/UserInfo/src/UserInfo.vue`

用户信息下拉菜单组件。

**功能**：

- 显示用户头像和昵称
- 下拉菜单项：个人中心、项目文档、锁定屏幕、退出登录
- 锁屏功能：弹出 `LockDialog` 输入密码 -> 显示 `LockPage` 全屏锁定页面
- 退出登录：确认弹框 -> 清除标签 -> 跳转登录页

**子组件**：

| 组件         | 说明                         |
| ------------ | ---------------------------- |
| `LockDialog` | 锁屏密码输入对话框           |
| `LockPage`   | 全屏锁定页面，需输入密码解锁 |

### 9. Setting.vue

**路径**：`src/layout/components/Setting/src/Setting.vue`

主题与布局设置面板，固定在页面右侧的齿轮图标触发。

**功能**：

- 暗黑/亮色主题切换（ThemeSwitch 组件）
- 布局模式选择（LayoutRadioPicker 组件，4 种布局的可视化缩略图）
- 系统主题色选择（8 种预设主题色）
- 头部主题色选择（8 种预设颜色）
- 菜单主题色选择（8 种预设颜色，`top` 模式下隐藏）
- 界面显示开关（InterfaceDisplay 组件）
- 复制当前配置到剪贴板
- 清空缓存并重置

**InterfaceDisplay 可配置项**：

| 配置项          | 说明                     |
| --------------- | ------------------------ |
| breadcrumb      | 面包屑显示               |
| breadcrumbIcon  | 面包屑图标               |
| hamburger       | 折叠按钮                 |
| screenfull      | 全屏按钮                 |
| size            | 尺寸切换                 |
| locale          | 多语言                   |
| message         | 消息通知                 |
| tagsView        | 标签页                   |
| tagsViewImmerse | 标签页沉浸模式           |
| tagsViewIcon    | 标签页图标               |
| logo            | Logo 显示                |
| uniqueOpened    | 菜单手风琴               |
| fixedHeader     | 固定头部                 |
| footer          | 页脚                     |
| greyMode        | 灰色模式                 |
| fixedMenu       | 固定菜单（cutMenu 模式） |
| watermark       | 水印文字                 |

### 10. Logo.vue

**路径**：`src/layout/components/Logo/src/Logo.vue`

Logo 区域组件，显示应用图标和标题。

**功能**：

- 点击跳转首页（`/`）
- 折叠时隐藏标题文字（带延迟动画）
- `topLeft` / `cutMenu` / `top` 模式下标题始终显示
- 标题文字颜色根据布局模式自动切换

**CSS 变量**：

- `--logo-height`：Logo 区域高度
- `--logo-title-text-color`：标题文字颜色（classic 模式）
- `--top-header-text-color`：标题文字颜色（top/topLeft/cutMenu 模式）

### 11. Footer.vue

**路径**：`src/layout/components/Footer/src/Footer.vue`

页脚组件，显示版权信息。

**功能**：

- 显示 `Copyright (c){年份} {应用标题}`
- 年份自动取当前年份
- 是否显示由 `appStore.getFooter` 控制

**CSS 变量**：

- `--app-footer-height`：页脚高度

---

## 四、工具类组件说明

### 12. Collapse.vue

**路径**：`src/layout/components/Collapse/src/Collapse.vue`

菜单折叠/展开切换按钮。

| Props   | 类型     | 默认值 | 说明     |
| ------- | -------- | ------ | -------- |
| `color` | `string` | `''`   | 图标颜色 |

**行为**：点击切换 `appStore.collapse` 状态，图标在 `ep:expand` / `ep:fold` 之间切换。

### 13. Screenfull.vue

**路径**：`src/layout/components/Screenfull/src/Screenfull.vue`

全屏切换按钮，基于 `@vueuse/core` 的 `useFullscreen`。

| Props   | 类型     | 默认值 | 说明     |
| ------- | -------- | ------ | -------- |
| `color` | `string` | `''`   | 图标颜色 |

**行为**：点击切换浏览器全屏状态，图标在 `zmdi:fullscreen` / `zmdi:fullscreen-exit` 之间切换。

### 14. SizeDropdown.vue

**路径**：`src/layout/components/SizeDropdown/src/SizeDropdown.vue`

组件尺寸切换下拉菜单，可切换 Element Plus 的全局组件尺寸。

| Props   | 类型     | 默认值 | 说明     |
| ------- | -------- | ------ | -------- |
| `color` | `string` | `''`   | 图标颜色 |

**可选尺寸**：由 `appStore.sizeMap` 提供（通常为 `default` / `large` / `small`）。

### 15. LocaleDropdown.vue

**路径**：`src/layout/components/LocaleDropdown/src/LocaleDropdown.vue`

多语言切换下拉菜单。

| Props   | 类型     | 默认值 | 说明     |
| ------- | -------- | ------ | -------- |
| `color` | `string` | `''`   | 图标颜色 |

**行为**：选择语言后调用 `localeStore.setCurrentLocale` 并重载页面。

### 16. ThemeSwitch.vue

**路径**：`src/layout/components/ThemeSwitch/src/ThemeSwitch.vue`

暗黑/亮色模式切换开关，使用 `ElSwitch` 实现。

**行为**：切换时调用 `appStore.setIsDark(val)`，图标为太阳/月亮。

### 17. Message.vue

**路径**：`src/layout/components/Message/src/Message.vue`

站内消息通知组件。

| Props   | 类型     | 默认值 | 说明     |
| ------- | -------- | ------ | -------- |
| `color` | `string` | `''`   | 图标颜色 |

**功能**：

- 铃铛图标 + 未读消息红点提示
- 点击弹出 Popover 显示未读消息列表
- 每 2 分钟轮询一次未读消息数量
- "查看全部" 按钮跳转到我的站内信页面

### 18. ContextMenu.vue

**路径**：`src/layout/components/ContextMenu/src/ContextMenu.vue`

右键上下文菜单组件，基于 `ElDropdown` 封装。

| Props     | 类型                                             | 默认值          | 说明           |
| --------- | ------------------------------------------------ | --------------- | -------------- |
| `schema`  | `contextMenuSchema[]`                            | `[]`            | 菜单项配置数组 |
| `trigger` | `'click' \| 'hover' \| 'focus' \| 'contextmenu'` | `'contextmenu'` | 触发方式       |
| `tagItem` | `RouteLocationNormalizedLoaded`                  | `{}`            | 关联的路由对象 |

| Events          | 参数                                 | 说明             |
| --------------- | ------------------------------------ | ---------------- |
| `visibleChange` | `(visible: boolean, tagItem: Route)` | 菜单可见状态变化 |

| Slots     | 说明           |
| --------- | -------------- |
| `default` | 触发菜单的元素 |

**Expose**：`elDropdownMenuRef`、`tagItem`

### 19. TenantVisit.vue

**路径**：`src/layout/components/TenantVisit/index.vue`

租户切换选择器，仅在多租户功能开启且用户拥有 `system:tenant:visit` 权限时显示。

**功能**：

- 可搜索的租户下拉选择框
- 切换租户后关闭其他标签页并刷新当前页面
- 切换成功显示提示消息

---

## 五、CSS 变量汇总

布局系统大量使用 CSS 变量实现动态主题和尺寸控制，以下是主要变量：

### 尺寸相关

| 变量名                       | 说明                     |
| ---------------------------- | ------------------------ |
| `--left-menu-min-width`      | 侧边菜单折叠宽度         |
| `--left-menu-max-width`      | 侧边菜单展开宽度         |
| `--top-tool-height`          | 顶部工具栏高度           |
| `--tags-view-height`         | 标签栏高度               |
| `--logo-height`              | Logo 区域高度            |
| `--app-content-padding`      | 内容区内边距             |
| `--app-footer-height`        | 页脚高度                 |
| `--tab-menu-min-width`       | TabMenu 折叠宽度         |
| `--tab-menu-max-width`       | TabMenu 展开宽度         |
| `--tab-menu-collapse-height` | TabMenu 底部折叠按钮高度 |
| `--transition-time-02`       | 过渡动画时间             |
| `--top-tool-p-x`             | 工具栏水平内边距         |

### 颜色相关

| 变量名                                 | 说明               |
| -------------------------------------- | ------------------ |
| `--left-menu-bg-color`                 | 菜单背景色         |
| `--left-menu-bg-light-color`           | 子菜单背景色       |
| `--left-menu-bg-active-color`          | 菜单选中背景色     |
| `--left-menu-collapse-bg-active-color` | 折叠菜单选中背景色 |
| `--left-menu-text-color`               | 菜单文字颜色       |
| `--left-menu-text-active-color`        | 菜单选中文字颜色   |
| `--left-menu-border-color`             | 菜单边框颜色       |
| `--top-header-bg-color`                | 顶部工具栏背景色   |
| `--top-header-text-color`              | 顶部工具栏文字颜色 |
| `--top-header-hover-color`             | 顶部工具栏悬停颜色 |
| `--top-tool-border-color`              | 工具栏边框颜色     |
| `--logo-title-text-color`              | Logo 标题文字颜色  |
| `--logo-border-color`                  | Logo 边框颜色      |
| `--app-content-bg-color`               | 内容区背景色       |

---

## 六、配置与定制

### 通过 Setting 面板定制

点击页面右侧固定的齿轮图标打开设置面板，可实时修改：

1. **主题模式**：亮色/暗黑
2. **布局模式**：Classic / TopLeft / Top / CutMenu
3. **主题色**：系统主题色、头部主题色、菜单主题色
4. **界面元素开关**：面包屑、标签页、全屏按钮等 16+ 项配置

修改后可点击"复制"按钮将配置导出，粘贴到 AppStore 初始化配置中实现持久化。

### 通过 AppStore 配置

所有布局配置存储在 `src/store/modules/app.ts` 中，修改默认值即可改变初始布局。配置会通过 `localStorage`（CACHE_KEY.LAYOUT / CACHE_KEY.THEME）缓存。

---

## 七、组件交互关系

```
Layout.vue
├── useRenderLayout.tsx
│   ├── Logo
│   ├── Menu ←── permissionStore.getRouters
│   ├── TabMenu (cutMenu only) ←── permissionStore.getMenuTabRouters
│   ├── ToolHeader
│   │   ├── Collapse ──→ appStore.setCollapse()
│   │   ├── Breadcrumb ←── currentRoute + menuRouters
│   │   ├── Screenfull ──→ useFullscreen()
│   │   ├── RouterSearch
│   │   ├── SizeDropdown ──→ appStore.setCurrentSize()
│   │   ├── LocaleDropdown ──→ localeStore.setCurrentLocale()
│   │   ├── Message ←── NotifyMessageApi
│   │   ├── TenantVisit ──→ setVisitTenantId()
│   │   └── UserInfo
│   │       ├── LockDialog ──→ lockStore.setLockInfo()
│   │       └── LockPage ←── lockStore.getLockInfo
│   ├── TagsView ←── tagsViewStore.getVisitedViews
│   │   └── ContextMenu
│   └── AppView
│       ├── <keep-alive> ←── tagsViewStore.getCachedViews
│       ├── <router-view>
│       └── Footer
├── Setting
│   ├── ThemeSwitch ──→ appStore.setIsDark()
│   ├── LayoutRadioPicker ──→ appStore.setLayout()
│   ├── ColorRadioPicker ──→ setCssVar() + appStore.setTheme()
│   └── InterfaceDisplay ──→ appStore.set*() 系列方法
└── Backtop
```
