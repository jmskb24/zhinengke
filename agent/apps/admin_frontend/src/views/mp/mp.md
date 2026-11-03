# MP 微信公众号模块

微信公众号管理模块，实现公众号账号管理、素材管理、菜单配置、消息管理、自动回复、粉丝管理及数据统计。

---

## 目录结构

```
views/mp/
├── account/                    # 公众号账号
│   ├── index.vue               # 账号列表
│   └── AccountForm.vue
├── material/                   # 素材管理
│   └── index.vue               # 图片/视频/语音/图文素材库
├── menu/                       # 菜单管理
│   └── index.vue               # 公众号菜单可视化编辑
├── message/                    # 消息管理
│   └── index.vue               # 粉丝消息列表与回复
├── messageTemplate/            # 模板消息
│   ├── index.vue               # 模板列表
│   └── MessageTemplateForm.vue
├── autoReply/                  # 自动回复
│   └── index.vue               # 关键词/关注/默认回复规则配置
├── draft/                      # 草稿箱
│   └── index.vue               # 图文草稿管理
├── freePublish/                # 已发布
│   └── index.vue               # 已发布的图文列表
├── tag/                        # 粉丝标签
│   ├── index.vue
│   └── TagForm.vue
├── user/                       # 粉丝管理
│   └── index.vue               # 粉丝列表
├── statistics/                 # 数据统计
│   └── index.vue               # 粉丝增长/消息量/接口调用统计
├── components/                 # 公共组件
│   ├── wx-account-select/      # 公众号选择器
│   ├── wx-material-select/     # 素材选择器
│   ├── wx-msg/                 # 消息展示组件
│   ├── wx-reply/               # 回复编辑组件
│   ├── wx-news/                # 图文展示
│   ├── wx-music/               # 音乐展示
│   └── wx-video-play/          # 视频播放
└── hooks/
    └── ...                     # MP 专属 hooks
```

---

## 页面功能说明

### 1. 公众号账号 (`account/`)

- **路由**: `/mp/account`
- **功能**: 绑定微信公众号（AppID、AppSecret），支持多公众号管理

### 2. 素材管理 (`material/`)

- **路由**: `/mp/material`
- **功能**: 微信素材库管理（图片/视频/语音/图文），支持同步微信服务器素材

### 3. 菜单管理 (`menu/`)

- **路由**: `/mp/menu`
- **功能**: 可视化编辑公众号底部菜单（点击/跳转链接/发送消息等），一键同步到微信

### 4. 消息管理 (`message/`)

- **路由**: `/mp/message`
- **功能**: 查看粉丝发来的消息，支持手动回复

### 5. 模板消息 (`messageTemplate/`)

- **路由**: `/mp/message-template`
- **功能**: 管理公众号模板消息，配置模板参数

### 6. 自动回复 (`autoReply/`)

- **路由**: `/mp/auto-reply`
- **功能**: 配置自动回复规则
  - **关注回复**: 用户关注时的自动回复
  - **关键词回复**: 根据关键词匹配回复
  - **默认回复**: 无匹配时的默认回复

### 7. 草稿箱 (`draft/`)

- **路由**: `/mp/draft`
- **功能**: 图文消息草稿管理

### 8. 已发布 (`freePublish/`)

- **路由**: `/mp/free-publish`
- **功能**: 已发布的图文消息查看

### 9. 粉丝标签 (`tag/`)

- **路由**: `/mp/tag`
- **功能**: 粉丝标签管理，同步微信标签

### 10. 粉丝管理 (`user/`)

- **路由**: `/mp/user`
- **功能**: 公众号粉丝列表、标签管理、同步粉丝

### 11. 数据统计 (`statistics/`)

- **路由**: `/mp/statistics`
- **功能**: 粉丝增长趋势、消息收发量、接口调用量图表
