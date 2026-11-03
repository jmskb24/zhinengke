# 智能客服

本项目包含客服业务后端、Python Agent、管理端、小程序/H5 和 Windows 桌面客服端。各子项目保留自己的依赖与配置，联调启动入口是 `desktop-support\install-and-run.cmd`。

## 目录

```text
智能客服/
├─ backend/             # Node.js 共享后端、业务数据与静态资源
├─ agent/               # Python Agent、知识库、评估代码与运行数据
├─ admin-web/           # 独立客服管理端前端
├─ miniapp/             # uni-app 小程序与 H5 源码
├─ desktop-support/     # WPF 桌面客服端与本地联调脚本
├─ desktop-installer/   # Windows 安装程序工程及构建资源
├─ deployment/          # 部署包生成脚本和部署模板
├─ 服务器部署包/         # 当前服务器快照、部署补丁和构建输出
└─ README.md
```

`deployment\artifacts` 是指向 `服务器部署包` 的兼容 junction，部署包生成脚本会继续把新产物写入 `服务器部署包\构建产物`。当前服务器快照位于 `服务器部署包\当前生产包`；升级时应保留其中的业务数据和真实环境配置。

## 本地联调

清理过依赖后，先分别在 `admin-web` 和 `miniapp` 执行 `npm ci`。若使用 Agent 自带的“云小服”前端，再在 `agent\apps\admin_frontend` 执行 `pnpm install --frozen-lockfile`。

在项目根目录运行 `desktop-support\install-and-run.cmd`。它会启动共享后端 `48081`、Python Agent `8003`、管理端 `5173` 和小程序 H5 `5174`。

部署包可通过 PowerShell 脚本重新生成：

```powershell
.\deployment\Build-DeploymentPackage.ps1
```

前端构建输出、依赖目录、浏览器验证目录、历史部署包和临时补丁不属于源码；根目录 `.gitignore` 记录了这些产物的忽略规则。
