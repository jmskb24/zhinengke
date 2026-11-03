# 通用页面模块

包含登录、首页、个人中心、错误页、重定向、报表等通用页面。

---

## 一、Login 登录模块

### 目录结构

```
views/Login/
├── Login.vue               # 登录主页面
├── SocialLogin.vue         # 社交登录回调页
└── components/
    ├── LoginForm.vue           # 账号密码登录表单
    ├── MobileForm.vue          # 手机号验证码登录
    ├── QrCodeForm.vue          # 扫码登录
    ├── RegisterForm.vue        # 用户注册
    ├── ForgetPasswordForm.vue  # 忘记密码
    ├── SSOLogin.vue            # SSO 单点登录
    └── LoginFormTitle.vue      # 登录页标题组件
```

### 功能说明

- **路由**: `/login` | `/social-login`
- **功能**: 多种登录方式（账号密码、手机验证码、扫码、SSO、社交登录）
- **记住密码**: 加密存储登录表单到本地
- **租户切换**: 支持多租户选择登录

---

## 二、Home 首页模块

### 目录结构

```
views/Home/
├── Index.vue               # 主数据看板
└── Index2.vue              # 备选看板布局
```

### 功能说明

- **路由**: `/home`
- **功能**: 系统首页仪表盘，展示核心业务数据指标和快捷入口

---

## 三、Profile 个人中心

### 目录结构

```
views/Profile/
├── Index.vue               # 个人中心主页
└── components/
    ├── ProfileUser.vue         # 用户信息展示卡片
    ├── BasicInfo.vue           # 基本信息编辑
    ├── ResetPwd.vue            # 修改密码
    ├── UserAvatar.vue          # 头像上传裁剪
    └── UserSocial.vue          # 社交账号绑定
```

### 功能说明

- **路由**: `/user/profile`
- **功能**: 个人信息查看和编辑、修改密码、头像上传裁剪、社交账号绑定/解绑

---

## 四、Error 错误页面

### 目录结构

```
views/Error/
├── 403.vue                 # 无权限
├── 404.vue                 # 页面不存在
└── 500.vue                 # 服务器错误
```

### 功能说明

- **路由**: `/403` / `/404` / `/500`
- **功能**: 标准 HTTP 错误页面，包含返回首页按钮

---

## 五、Redirect 重定向

### 目录结构

```
views/Redirect/
└── Redirect.vue            # 重定向中转页
```

### 功能说明

- **路由**: `/redirect/:path(.*)`
- **功能**: 页面刷新中转，通过跳转到 redirect 再跳回目标页实现组件重新挂载

---

## 六、Report 报表模块

### 目录结构

```
views/report/
├── goview/
│   └── index.vue           # GoView 大屏可视化
└── jmreport/
    ├── index.vue           # 积木报表
    └── bi.vue              # BI 分析看板
```

### 功能说明

- **路由**: `/report/goview` / `/report/jmreport` / `/report/jmreport/bi`
- **功能**:
  - **GoView**: 数据大屏可视化编辑和展示（iframe 集成）
  - **积木报表**: JimuReport 报表设计和查看（iframe 集成）
  - **BI 看板**: 积木报表的 BI 分析模式
