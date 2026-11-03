#!/usr/bin/env bash
set -Eeuo pipefail

# Only deploys the 智服云 management UI static files and additive /agent-api/ proxy.
# It does not touch yudao-server.jar, yudao.log, database files, or other routes.

PACKAGE_ZIP="${1:-/root/yunxiaofu-zhifuyun-menu-update-20261013-202950.zip}"
SITE_ROOT="${SITE_ROOT:-/www/wwwroot/yudao}"
# 宝塔当前 43.139.31.40 站点使用该配置文件；可通过 NGINX_CONF 环境变量覆盖。
NGINX_CONF="${NGINX_CONF:-/www/server/panel/vhost/nginx/www.com.conf}"
STAMP="$(date +%Y%m%d-%H%M%S)"
BACKUP_ROOT="/root/yunxiaofu-zhifuyun-backups/${STAMP}"
WORK_DIR="/tmp/yunxiaofu-zhifuyun-${STAMP}"

fail() { echo "ERROR: $*" >&2; exit 1; }
[ "$(id -u)" -eq 0 ] || fail "请使用 root 执行。"
[ -f "$PACKAGE_ZIP" ] || fail "找不到部署包: $PACKAGE_ZIP"
[ -d "$SITE_ROOT" ] || fail "找不到站点目录: $SITE_ROOT"
command -v unzip >/dev/null 2>&1 || fail "服务器缺少 unzip。"
command -v nginx >/dev/null 2>&1 || fail "服务器缺少 nginx 命令。"

mkdir -p "$BACKUP_ROOT" "$WORK_DIR"
unzip -q "$PACKAGE_ZIP" -d "$WORK_DIR"
# 兼容两种压缩包结构：直接包含 yudao-admin-web，或外层再包一层版本目录。
if [ -d "$WORK_DIR/yudao-admin-web" ]; then
  PACKAGE_DIR="$WORK_DIR"
elif [ -d "$WORK_DIR/yunxiaofu-zhifuyun-menu-update-20261013-202950/yudao-admin-web" ]; then
  PACKAGE_DIR="$WORK_DIR/yunxiaofu-zhifuyun-menu-update-20261013-202950"
else
  fail "部署包目录结构不正确，未找到 yudao-admin-web。"
fi

# Backup only the existing front-end files that this deployment may overwrite.
mkdir -p "$BACKUP_ROOT/site"
for item in index.html favicon.ico logo.gif assets static; do
  if [ -e "$SITE_ROOT/$item" ]; then
    cp -a "$SITE_ROOT/$item" "$BACKUP_ROOT/site/"
  fi
done
[ -f "$NGINX_CONF" ] && cp -a "$NGINX_CONF" "$BACKUP_ROOT/" || true

# Keep runtime/backend files intact. Copy only the package's static frontend tree.
cp -a "$PACKAGE_DIR/yudao-admin-web/." "$SITE_ROOT/"
chown -R www:www "$SITE_ROOT/assets" "$SITE_ROOT/static" 2>/dev/null || true
chown www:www "$SITE_ROOT/index.html" "$SITE_ROOT/favicon.ico" "$SITE_ROOT/logo.gif" 2>/dev/null || true

# Add the proxy exactly once to the existing site config, if the config path exists.
if [ -f "$NGINX_CONF" ]; then
  if ! grep -qF 'location ^~ /agent-api/' "$NGINX_CONF"; then
    cp -a "$NGINX_CONF" "$NGINX_CONF.before-agent-api-$STAMP"
    python3 - "$NGINX_CONF" <<'PY'
from pathlib import Path
import sys
p = Path(sys.argv[1])
s = p.read_text(encoding='utf-8')
block = '''\n    # 智服云 AI Agent additive proxy\n    location ^~ /agent-api/ {\n        proxy_pass http://1.14.139.54:8081/agent-api/;\n        proxy_http_version 1.1;\n        proxy_set_header Host $proxy_host;\n        proxy_set_header X-Real-IP $remote_addr;\n        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;\n        proxy_set_header X-Forwarded-Proto $scheme;\n        proxy_read_timeout 120s;\n    }\n'''
# Insert before the final closing brace of the first/only server block.
pos = s.rfind('}')
if pos < 0:
    raise SystemExit('Nginx config has no closing brace; not modified.')
p.write_text(s[:pos] + block + s[pos:], encoding='utf-8')
PY
  fi
  nginx -t
  nginx -s reload
else
  echo "WARNING: Nginx config not found at $NGINX_CONF; static files deployed, proxy not changed."
fi

rm -rf "$WORK_DIR"
echo "部署完成。"
echo "备份目录: $BACKUP_ROOT"
echo "站点目录: $SITE_ROOT"
echo "请访问: http://43.139.31.40/index"
