param(
    [string]$PackageName = 'yunxiaofu-support-deployment'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $projectRoot '服务器部署包\构建产物'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$stageRoot = Join-Path $artifactRoot "$PackageName-$stamp"
$zipPath = "$stageRoot.zip"
$adminRoot = Join-Path $projectRoot 'admin-web'
$backendRoot = Join-Path $projectRoot 'backend'
$agentRoot = Join-Path $projectRoot 'agent'
$desktopProject = Join-Path $projectRoot 'desktop-support\YunXiaoZhu.Desktop.csproj'
$templates = Join-Path $PSScriptRoot 'templates'

function Copy-SourceTree([string]$source, [string]$destination) {
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    $sourceRoot = (Get-Item -LiteralPath $source -Force).FullName.TrimEnd('\')
    foreach ($file in Get-ChildItem -LiteralPath $sourceRoot -Recurse -Force -File | Where-Object {
        $_.FullName -notmatch '\\(?:__pycache__|node_modules|dist|build|bin|obj|\.git|\.venv|venv|\.pytest_cache)(?:\\|$)' -and
        $_.Extension -notin @('.pyc', '.pyo')
    }) {
        $relative = $file.FullName.Substring($sourceRoot.Length).TrimStart('\')
        $target = Join-Path $destination $relative
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target -Force
    }
}

if (Test-Path -LiteralPath $stageRoot) { throw "Output already exists: $stageRoot" }
if (Test-Path -LiteralPath $zipPath) { throw "Output already exists: $zipPath" }
foreach ($path in @($adminRoot, $backendRoot, $agentRoot, $desktopProject)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required project path is missing: $path" }
}

New-Item -ItemType Directory -Force -Path $artifactRoot | Out-Null
foreach ($relative in @(
    'admin-web', 'backend', 'backend\data', 'backend\static',
    'agent', 'agent\apps\agent_api', 'agent\src\customer_service',
    'agent\knowledge_base', 'agent\data', 'agent\var',
    'nginx', 'tools', 'desktop-support'
)) {
    New-Item -ItemType Directory -Force -Path (Join-Path $stageRoot $relative) | Out-Null
}

Write-Host '[1/5] Building production customer-service admin website...'
$hadApiBase = Test-Path Env:VITE_API_BASE_URL
$oldApiBase = $env:VITE_API_BASE_URL
try {
    Remove-Item Env:VITE_API_BASE_URL -ErrorAction SilentlyContinue
    Push-Location $adminRoot
    & npm run build
    if ($LASTEXITCODE -ne 0) { throw "Admin build failed with exit code $LASTEXITCODE" }
} finally {
    Pop-Location
    if ($hadApiBase) { $env:VITE_API_BASE_URL = $oldApiBase }
    else { Remove-Item Env:VITE_API_BASE_URL -ErrorAction SilentlyContinue }
}
Copy-Item -Path (Join-Path $adminRoot 'dist\*') -Destination (Join-Path $stageRoot 'admin-web') -Recurse -Force

Write-Host '[2/5] Staging backend, current business data, uploads and product artwork...'
foreach ($name in @('server.mjs', 'package.json', 'customer-chat.html')) {
    Copy-Item -LiteralPath (Join-Path $backendRoot $name) -Destination (Join-Path $stageRoot 'backend') -Force
}
Copy-Item -LiteralPath (Join-Path $backendRoot 'data') -Destination (Join-Path $stageRoot 'backend') -Recurse -Force
$staticRoot = Join-Path $projectRoot 'miniapp\static'
# Keep both legacy Shopro account-center artwork (stored in backend/static)
# and current mini-program artwork. Copy the mini-program tree second so its
# files take precedence when the same relative path exists in both sources.
Get-ChildItem -LiteralPath (Join-Path $backendRoot 'static') -Force | Copy-Item -Destination (Join-Path $stageRoot 'backend\static') -Recurse -Force
Get-ChildItem -LiteralPath $staticRoot -Force | Copy-Item -Destination (Join-Path $stageRoot 'backend\static') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $templates 'backend.env.example') -Destination (Join-Path $stageRoot 'backend\.env.example') -Force

# Existing demo messages may contain development-machine upload URLs. Keep the
# files and make those image links same-origin for the deployed Nginx site.
$packagedJsonFiles = @(Get-ChildItem -LiteralPath (Join-Path $stageRoot 'backend\data') -Filter '*.json' -File -Recurse)
foreach ($file in $packagedJsonFiles) {
    $content = [System.IO.File]::ReadAllText($file.FullName)
    $content = $content.Replace('http://127.0.0.1:48081', '').Replace('http://localhost:48081', '')
    [System.IO.File]::WriteAllText($file.FullName, $content, [System.Text.UTF8Encoding]::new($false))
    $null = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
}

Write-Host '[3/5] Staging Python Agent source, knowledge base and runtime data...'
Copy-SourceTree (Join-Path $agentRoot 'apps\agent_api') (Join-Path $stageRoot 'agent\apps\agent_api')
Copy-SourceTree (Join-Path $agentRoot 'src\customer_service') (Join-Path $stageRoot 'agent\src\customer_service')
Copy-SourceTree (Join-Path $agentRoot 'knowledge_base') (Join-Path $stageRoot 'agent\knowledge_base')
Copy-SourceTree (Join-Path $agentRoot 'data') (Join-Path $stageRoot 'agent\data')
Copy-Item -LiteralPath (Join-Path $agentRoot 'pyproject.toml') -Destination (Join-Path $stageRoot 'agent') -Force
foreach ($runtimeFile in @(Get-ChildItem -LiteralPath (Join-Path $agentRoot 'var') -File -Force | Where-Object {
    $_.Name -eq 'service-mode.json' -or $_.Name -like 'agent-runtime.sqlite3*'
})) {
    Copy-Item -LiteralPath $runtimeFile.FullName -Destination (Join-Path $stageRoot 'agent\var') -Force
}
Copy-Item -LiteralPath (Join-Path $templates 'agent.env.example') -Destination (Join-Path $stageRoot 'agent\.env.example') -Force

Write-Host '[4/5] Publishing the WPF client as a self-contained Windows x64 application...'
$publishArgs = @(
    'publish', $desktopProject,
    '-c', 'Release',
    '-r', 'win-x64',
    '--self-contained', 'true',
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-o', (Join-Path $stageRoot 'desktop-support')
)
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "WPF publish failed with exit code $LASTEXITCODE" }
Copy-Item -LiteralPath (Join-Path $templates 'Start-DesktopSupport.cmd') -Destination (Join-Path $stageRoot 'desktop-support') -Force

Write-Host '[5/5] Adding server tools, Nginx configuration and deployment instructions...'
Copy-Item -LiteralPath (Join-Path $templates 'nginx-smart-support.conf') -Destination (Join-Path $stageRoot 'nginx\smart-support.conf') -Force
foreach ($file in @('install-agent-runtime.ps1', 'start-services.ps1', 'start-services.cmd', 'stop-services.ps1')) {
    Copy-Item -LiteralPath (Join-Path $templates $file) -Destination (Join-Path $stageRoot "tools\$file") -Force
}
$deploymentReadme = Get-ChildItem -LiteralPath $templates -File -Filter 'README-*.md' | Select-Object -First 1
if (-not $deploymentReadme) { throw 'Deployment README template is missing.' }
Copy-Item -LiteralPath $deploymentReadme.FullName -Destination (Join-Path $stageRoot 'DEPLOYMENT-README.md') -Force

Write-Host '[final] Creating ZIP and checking package contents...'
$packageAgentEnv = Join-Path $stageRoot 'agent\.env'
$packageBackendEnv = Join-Path $stageRoot 'backend\.env'
if ((Test-Path -LiteralPath $packageAgentEnv) -or (Test-Path -LiteralPath $packageBackendEnv)) {
    throw 'A real .env file was found in the package; refusing to archive secrets.'
}
if (Test-Path -LiteralPath (Join-Path $stageRoot 'miniapp')) {
    throw 'Mini-program source unexpectedly entered the server package.'
}
if (Test-Path -LiteralPath (Join-Path $stageRoot 'yudao-admin-web')) {
    throw 'Yudao admin frontend unexpectedly entered the customer-service package.'
}
if (-not (Test-Path -LiteralPath (Join-Path $stageRoot 'backend\static\img\shop\goods\product-huawei-mate60-pro.png'))) {
    throw 'Expected product image is missing from the server package.'
}
foreach ($requiredAsset in @(
    'img\shop\order\no_pay.png',
    'img\shop\order\no_take.png',
    'img\shop\order\no_comment.png',
    'img\shop\order\change_order.png',
    'img\shop\order\all_order.png',
    'img\shop\order\nouse_coupon.png',
    'img\shop\order\useend_coupon.png',
    'img\shop\order\out_coupon.png',
    'img\shop\order\all_coupon.png',
    'img\shop\user\wallet_icon.png'
)) {
    if (-not (Test-Path -LiteralPath (Join-Path $stageRoot "backend\static\$requiredAsset"))) {
        throw "Required account-center image is missing from the server package: $requiredAsset"
    }
}
$packageItems = @(Get-ChildItem -LiteralPath $stageRoot -Force)
Compress-Archive -Path $packageItems.FullName -DestinationPath $zipPath -CompressionLevel Optimal
$files = @(Get-ChildItem -LiteralPath $stageRoot -File -Recurse)
$bytes = ($files | Measure-Object -Property Length -Sum).Sum
Write-Host "Package folder: $stageRoot"
Write-Host "Package ZIP:    $zipPath"
Write-Host "Files: $($files.Count), uncompressed size: $([math]::Round($bytes / 1MB, 1)) MB"
