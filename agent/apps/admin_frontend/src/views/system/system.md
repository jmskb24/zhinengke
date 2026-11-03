# System 系统管理模块

系统核心管理模块，包含用户、角色、菜单、部门、岗位、字典、租户、日志、消息通知等基础功能。

---

## 目录结构

```
views/system/
├── user/                   # 用户管理
│   ├── index.vue           # 用户列表页（含部门树筛选）
│   ├── UserForm.vue        # 用户新增/编辑表单
│   ├── UserAssignRoleForm.vue  # 分配角色弹窗
│   └── UserImportForm.vue  # 用户导入弹窗
├── role/                   # 角色管理
│   ├── index.vue           # 角色列表页
│   ├── RoleForm.vue        # 角色新增/编辑表单
│   ├── RoleAssignMenuForm.vue  # 分配菜单权限
│   └── RoleDataPermissionForm.vue  # 数据权限配置
├── menu/                   # 菜单管理
│   ├── index.vue           # 菜单树形列表
│   └── MenuForm.vue        # 菜单新增/编辑表单
├── dept/                   # 部门管理
│   ├── index.vue           # 部门树形列表
│   └── DeptForm.vue        # 部门新增/编辑表单
├── post/                   # 岗位管理
│   ├── index.vue           # 岗位列表页
│   └── PostForm.vue        # 岗位新增/编辑表单
├── area/                   # 地区管理
│   └── index.vue           # 地区树形列表
├── dict/                   # 字典管理
│   ├── index.vue           # 字典类型列表
│   └── data/
│       └── index.vue       # 字典数据列表
├── notice/                 # 通知公告
│   ├── index.vue           # 公告列表页
│   └── NoticeForm.vue      # 公告新增/编辑表单
├── mail/                   # 邮件系统
│   ├── account/            # 邮箱账号配置
│   │   ├── index.vue
│   │   └── AccountForm.vue
│   ├── template/           # 邮件模板
│   │   ├── index.vue
│   │   └── TemplateForm.vue
│   └── log/                # 邮件发送日志
│       └── index.vue
├── sms/                    # 短信系统
│   ├── channel/            # 短信渠道配置
│   │   ├── index.vue
│   │   └── ChannelForm.vue
│   ├── template/           # 短信模板
│   │   ├── index.vue
│   │   └── TemplateForm.vue
│   └── log/                # 短信发送日志
│       └── index.vue
├── notify/                 # 站内信系统
│   ├── template/           # 通知模板
│   │   ├── index.vue
│   │   └── NotifyTemplateForm.vue
│   ├── message/            # 站内信消息
│   │   └── index.vue
│   └── my/                 # 我的站内信
│       └── index.vue
├── oauth2/                 # OAuth2 管理
│   ├── client/             # OAuth2 客户端
│   │   ├── index.vue
│   │   └── ClientForm.vue
│   └── token/              # 令牌管理
│       └── index.vue
├── social/                 # 社交登录
│   ├── client/             # 社交平台配置
│   │   ├── index.vue
│   │   └── SocialClientForm.vue
│   └── user/               # 社交用户绑定
│       └── index.vue
├── tenant/                 # 租户管理
│   ├── index.vue
│   └── TenantForm.vue
├── tenantPackage/          # 租户套餐
│   ├── index.vue
│   └── TenantPackageForm.vue
├── loginlog/               # 登录日志
│   └── index.vue
└── operatelog/             # 操作日志
    └── index.vue
```

---

## 页面功能说明

### 1. 用户管理 (`user/`)

- **路由**: `/system/user`
- **功能**: 系统用户的 CRUD 操作，支持部门树左侧筛选，角色分配，Excel 批量导入/导出
- **关键交互**: 左侧部门树 + 右侧用户表格联动

### 2. 角色管理 (`role/`)

- **路由**: `/system/role`
- **功能**: 角色的 CRUD 操作，菜单权限分配（树形勾选），数据权限范围配置
- **数据权限类型**: 全部、本部门、本部门及下级、自定义、仅本人

### 3. 菜单管理 (`menu/`)

- **路由**: `/system/menu`
- **功能**: 树形菜单管理，支持目录、菜单、按钮三种类型
- **菜单类型**: DIR(目录) / MENU(菜单) / BUTTON(按钮权限)

### 4. 部门管理 (`dept/`)

- **路由**: `/system/dept`
- **功能**: 组织架构树形管理，支持负责人配置

### 5. 岗位管理 (`post/`)

- **路由**: `/system/post`
- **功能**: 岗位的 CRUD 操作，含编码、名称、排序

### 6. 地区管理 (`area/`)

- **路由**: `/system/area`
- **功能**: 省/市/区三级地区树形展示

### 7. 字典管理 (`dict/`)

- **路由**: `/system/dict` → `/system/dict/data?dictType=xxx`
- **功能**: 字典类型管理 → 字典数据管理（二级联动）

### 8. 通知公告 (`notice/`)

- **路由**: `/system/notice`
- **功能**: 系统公告的发布和管理

### 9. 邮件系统 (`mail/`)

- **路由**: `/system/mail/account` / `template` / `log`
- **功能**: 邮箱账号配置 → 邮件模板管理 → 发送日志查看

### 10. 短信系统 (`sms/`)

- **路由**: `/system/sms/channel` / `template` / `log`
- **功能**: 短信渠道配置 → 短信模板管理 → 发送日志查看

### 11. 站内信 (`notify/`)

- **路由**: `/system/notify/template` / `message` / `my`
- **功能**: 通知模板管理 → 站内信发送 → 个人站内信查看

### 12. OAuth2 管理 (`oauth2/`)

- **路由**: `/system/oauth2/client` / `token`
- **功能**: OAuth2 客户端应用管理，令牌在线管理

### 13. 社交登录 (`social/`)

- **路由**: `/system/social/client` / `user`
- **功能**: 微信、钉钉等社交平台配置，社交用户绑定记录

### 14. 租户管理 (`tenant/`)

- **路由**: `/system/tenant`
- **功能**: SaaS 多租户管理，租户开通/禁用

### 15. 租户套餐 (`tenantPackage/`)

- **路由**: `/system/tenant-package`
- **功能**: 租户套餐管理，配置不同套餐可用的菜单权限

### 16. 登录日志 (`loginlog/`)

- **路由**: `/system/login-log`
- **功能**: 用户登录日志审计，IP、浏览器、登录状态

### 17. 操作日志 (`operatelog/`)

- **路由**: `/system/operate-log`
- **功能**: 用户操作日志审计，请求方法、参数、耗时
