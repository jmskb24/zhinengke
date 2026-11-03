# 云小服智能客服 Windows 部署包

本包只包含智能客服所需的独立管理端静态站点、共享 Node.js 后端、业务数据与上传图片、Python Agent、知识库、Agent 运行库和 WPF 桌面客服端。芋道管理端本身不在本包内；小程序应用源码也没有放入服务器包。后端需要展示商品卡片时所需的商品图片已放在 `backend/static`。

## 部署目录

将压缩包内容解压到服务器的一个固定目录。下面用 `$APP_ROOT` 表示这个实际目录；例如你可以继续使用已有的 `yunxiaofu-support-deployment-20261005-133555` 目录，也可以新建一个版本目录。不要把 `$APP_ROOT` 原样输入命令，先替换成服务器上的真实绝对路径。

```text
$APP_ROOT\
├─ admin-web\          # 独立客服运营端 dist
├─ backend\            # Node 后端、data\db.json、uploads、商品图片
├─ agent\              # Python Agent、知识库、业务数据、运行 SQLite
├─ desktop-support\    # Windows x64 自包含桌面客服端
├─ nginx\              # Nginx 站点配置（独立客服入口）
└─ tools\              # 安装、启动、停止服务脚本
```

## 服务器软件

- Node.js 18 或更新版本。
- Python 3.11 或更新版本，以及可访问 PyPI 的网络连接（用于首次安装 Agent 依赖）。
- Windows x64 服务器。桌面包为自包含发布，不需要另装 .NET Runtime。
- Windows 版 Nginx，或能提供静态文件和反向代理的现有网关。

## 配置和启动

1. 在 `backend` 目录复制 `.env.example` 为 `.env`，填写正式域名、随机 `TOKEN_SECRET` 和 `AGENT_SERVICE_TOKEN`。商品和分类默认通过共享后端读取芋道平台 `http://43.139.31.40:48080/app-api`，相关 `YUDAO_*` 配置保持启用；如需临时切回本地商品，把 `YUDAO_ENABLED=0`。
2. 在 `agent` 目录复制 `.env.example` 为 `.env`，设置模型 API Key。这里的 `AGENT_SERVICE_TOKEN` 必须与 `backend\.env` 完全相同。不要把密钥提交到代码仓库或发到公开位置。
3. 在 `$APP_ROOT` 以 PowerShell 运行（把 `$APP_ROOT` 换成实际目录）：

   ```powershell
   .\tools\install-agent-runtime.ps1
   .\tools\start-services.cmd
   ```

4. 将 `nginx\smart-support.conf` 的 server 配置放进 Nginx 的 `http {}` 中，或在 `http {}` 中添加 `include C:/实际目录/nginx/smart-support.conf;`。把 `server_name`、`listen` 和 `root C:/实际目录/admin-web;` 改成你的实际值；如果已有 `server` 块，不要重复新增端口，只合并其中的 `location` 配置。随后执行 `nginx -t` 并重载 Nginx。本包不接管芋道管理端的 `/admin-api/` 和 `/infra/ws` 路由；这两个路由请继续保留在芋道平台自己的 Nginx 配置中。
5. 配置 HTTPS 证书，并只向公网开放 80/443。Node 48081 和 Agent 8003 默认绑定回环地址，不要将这两个端口开放到公网。

配置完成后可检查：

```powershell
Invoke-RestMethod http://127.0.0.1:48081/health
Invoke-RestMethod http://127.0.0.1:8003/health
```

浏览器打开 `https://YOUR_DOMAIN/` 查看独立客服管理端。客户 Web 测试窗口可用 `https://YOUR_DOMAIN/customer-chat.html?api=https://YOUR_DOMAIN`。桌面客服端若在服务器上运行，双击 `desktop-support\Start-DesktopSupport.cmd`；若客服端运行在其他电脑，需要在该脚本中把两个 API 地址改为服务器可访问的内网地址，并按内网安全策略开放 Agent 端口。

停止服务可运行 `tools\stop-services.ps1`。服务日志写入 `logs`。

## 远程桌面客服端（服务器 `1.14.139.54`）

桌面客服端使用管理端入口 `http://1.14.139.54:8081/`：共享后端走根地址，Python Agent 走 `/agent-api/`。请把 `nginx\smart-support.conf` 中的 `/agent-api/` location 合并到当前 Nginx 的 `server` 块，然后执行 `nginx -t` 并重载 Nginx。

从客服电脑验证：

```powershell
Invoke-RestMethod http://1.14.139.54:8081/health
Invoke-RestMethod http://1.14.139.54:8081/agent-api/health
```

第二个地址应返回 Python Agent 的 `status: ok`。验证通过后，双击桌面客服安装包创建的桌面快捷方式即可连接服务器；客户端电脑只需要能访问服务器的 8081 端口，不需要开放 48081 或 8003。

如果 `agent\.env` 中配置了 `AGENT_SERVICE_TOKEN`，请在客户端安装目录的 `Start-DesktopSupport.cmd` 中取消注释 `CLOUD_AGENT_SERVICE_TOKEN`，填入完全相同的令牌；不要把真实令牌提交到代码仓库或公开下载包中。

## 数据与更新

本包已带入当前共享后端数据、上传图片、Agent 知识库、数据集文件和 `agent-runtime.sqlite3`。运行后新增数据继续保存在 `backend\data` 和 `agent\var`。部署前请备份这两个目录及 `.env`；更新程序时替换代码和 `admin-web`，保留服务器已有的 `backend\data`、`agent\data`、`agent\knowledge_base`、`agent\var` 与 `.env`。

`.env.example` 不含本地模型密钥。部署前必须填入可用的模型 API Key；否则 Agent 会回退到内置基础回复模式。

### 商品数据说明

- `/app-api/product/spu/page`、`list-by-ids`、`get-detail`、`/product/category/list` 和管理端 `/api/products` 会优先读取已配置的商品服务；当前后端仍支持芋道商品接口，但本包不部署芋道管理端页面。
- 芋道价格单位是“分”，共享后端会转换为原项目所需的元后，再按小程序接口约定返回分；不要手动乘除价格字段。
- 当前部署包保留本地客服工单、会话、订单快照和数据库，不会把 `backend/data/db.json` 替换成芋道数据库。
- 芋道接口目前返回的部分 MinIO 图片签名链接可能已经过期。`YUDAO_IMAGE_FALLBACK_LOCAL=1` 时，商品仍会显示项目内本地图片；芋道文件服务恢复有效签名后，接口会自动使用远程图片。不要把带 `X-Amz-*` 参数的临时链接写入 `db.json`。
- 如果首页装修卡片需要指定芋道商品，可在 `.env` 设置 `YUDAO_HOME_PRODUCT_IDS=691,688,684,683`，只改商品 ID，不改现有页面组件布局；商品服务地址按现有后端配置填写。

本包不携带真实 `.env`、`.git` 或 Python 虚拟环境。共享 Node 后端只使用 Node.js 内置模块，不需要上传 `node_modules`；Agent 首次部署运行 `tools\install-agent-runtime.ps1` 会在本包内创建 `agent\.venv`。

## 本地重新生成部署包

在开发机项目根目录执行：

```powershell
.\deployment\Build-DeploymentPackage.ps1
```

生成的目录和 ZIP 位于项目根目录的 `服务器部署包\构建产物`。本脚本只构建独立客服管理端；由 Nginx 将 `/api/`、`/app-api/`、`/static/` 和 `/uploads/` 反向代理到共享后端，不会构建或覆盖芋道管理端。
