# Utils 工具函数说明文档

本项目工具函数库提供了认证、加密、文件处理、日期格式化、字典管理、DOM 操作、树形结构处理、路由生成等常用功能。

---

## 目录结构

```
src/utils/
├── auth.ts             # 认证与 Token 管理
├── color.ts            # 颜色处理工具
├── constants.ts        # 业务枚举常量
├── cron.ts             # CRON 表达式工具
├── dateUtil.ts         # dayjs 日期工具
├── dict.ts             # 字典数据管理
├── domUtils.ts         # DOM 操作工具
├── download.ts         # 文件下载
├── encrypt.ts          # API 加解密（AES/RSA）
├── file.ts             # 文件信息处理
├── filt.ts             # 窗口/Base64/下载工具
├── formatTime.ts       # 时间格式化（高级）
├── formatter.ts        # 表格列格式化器
├── formCreate.ts       # form-create 表单设计器工具
├── formRules.ts        # 通用表单验证规则
├── index.ts            # 通用工具函数集合
├── is.ts               # 类型判断工具
├── jsencrypt.ts        # JSEncrypt RSA 加解密
├── Logger.ts           # 彩色控制台日志
├── permission.ts       # 权限校验
├── propTypes.ts        # Vue Props 类型扩展
├── routerHelper.ts     # 路由生成助手
├── tree.ts             # 树形结构工具
└── tsxHelper.ts        # TSX 插槽辅助
```

---

## 1. auth.ts - 认证与 Token 管理

管理用户登录 Token、租户 ID、登录表单记忆等。

### 导出函数

| 函数 | 签名 | 说明 |
| --- | --- | --- |
| `getAccessToken` | `() => string` | 获取访问令牌 |
| `getRefreshToken` | `() => string` | 获取刷新令牌 |
| `setToken` | `(token: TokenType) => void` | 存储 Token（含 accessToken、refreshToken、expiresTime） |
| `removeToken` | `() => void` | 清除 Token |
| `formatToken` | `(token: string) => string` | 格式化 Token 为 `Bearer xxx` 格式 |
| `setLoginForm` | `(loginForm: LoginFormType) => void` | 加密保存登录表单（记住密码） |
| `getLoginForm` | `() => LoginFormType` | 获取并解密登录表单 |
| `getTenantId` | `() => string` | 获取租户 ID |
| `setTenantId` | `(id: string) => void` | 设置租户 ID |

---

## 2. color.ts - 颜色处理工具

提供颜色格式转换、明暗判断、混合计算等功能。

### 导出函数

| 函数                               | 说明                                |
| ---------------------------------- | ----------------------------------- |
| `isHexColor(color)`                | 判断是否为 Hex 颜色值               |
| `rgbToHex(r, g, b)`                | RGB 转 Hex                          |
| `hexToRGB(hex, opacity?)`          | Hex 转 RGB/RGBA 字符串              |
| `colorIsDark(color)`               | 判断颜色是否为深色                  |
| `darken(color, amount)`            | 颜色加深                            |
| `lighten(color, amount)`           | 颜色变浅                            |
| `mix(color1, color2, weight)`      | 两色混合                            |
| `calculateBestTextColor(hexColor)` | 根据背景色计算最佳文字颜色（黑/白） |
| `getCssColorVariable(key)`         | 从 CSS 变量获取颜色值               |

**常量**: `PREDEFINE_COLORS` - 预定义颜色数组

---

## 3. constants.ts - 业务枚举常量

定义项目中各业务模块使用的枚举常量。

### 主要枚举

| 枚举                   | 说明           | 关键值                           |
| ---------------------- | -------------- | -------------------------------- |
| `CommonStatusEnum`     | 通用状态       | `ENABLE(0)`, `DISABLE(1)`        |
| `SystemMenuTypeEnum`   | 菜单类型       | `DIR(1)`, `MENU(2)`, `BUTTON(3)` |
| `PayChannelEnum`       | 支付渠道       | 微信/支付宝各子渠道              |
| `ProductSpuStatusEnum` | 商品 SPU 状态  | 回收站、仓库中、上架             |
| `BpmModelType`         | 工作流模型类型 | BPMN、SIMPLE                     |
| `TradeOrderStatusEnum` | 交易订单状态   | 待付款、待发货、待收货等         |
| `AfterSaleStatusEnum`  | 售后状态       | 申请中、通过、拒绝等             |
| `AfterSaleTypeEnum`    | 售后类型       | 退款、退货退款                   |

---

## 4. cron.ts - CRON 表达式工具

CRON 表达式的解析、验证、格式化、下次执行时间计算。

### 导出

| 导出                   | 说明                                                   |
| ---------------------- | ------------------------------------------------------ |
| `CronFieldType` (enum) | 字段类型：SECOND, MINUTE, HOUR, DAY, MONTH, WEEK, YEAR |
| `CRON_FIELD_CONFIGS`   | 各字段的配置（范围、标签、名称映射）                   |
| `CRON_PRESETS`         | 常用预设（每秒、每分、每时、每天、工作日等）           |
| `CronUtils` (class)    | 工具类                                                 |

### CronUtils 方法

| 方法                                    | 说明                               |
| --------------------------------------- | ---------------------------------- |
| `validate(cron)`                        | 验证表达式格式                     |
| `parse(cron)`                           | 解析为 `ParsedCronExpression` 对象 |
| `format(cron)`                          | 格式化为可读中文描述               |
| `getPresets()`                          | 获取预设列表                       |
| `getNextExecutionTime(cron, fromDate?)` | 计算下次执行时间                   |
| `getFrequencyDescription(cron)`         | 获取频率描述                       |
| `willExecuteAt(cron, targetDate)`       | 判断指定时间是否会执行             |

---

## 5. dateUtil.ts - dayjs 日期工具

对 dayjs 的简单封装。

| 导出                              | 说明                           |
| --------------------------------- | ------------------------------ |
| `dateUtil`                        | dayjs 实例                     |
| `formatToDateTime(date, format?)` | 格式化为 `YYYY-MM-DD HH:mm:ss` |
| `formatToDate(date, format?)`     | 格式化为 `YYYY-MM-DD`          |

---

## 6. dict.ts - 字典数据管理

基于缓存的字典数据获取工具，与后端字典系统配合使用。

### 导出函数

| 函数                            | 说明                             |
| ------------------------------- | -------------------------------- |
| `getDictOptions(dictType)`      | 获取字典选项列表（原始值）       |
| `getIntDictOptions(dictType)`   | 获取字典选项（value 转 number）  |
| `getStrDictOptions(dictType)`   | 获取字典选项（value 转 string）  |
| `getBoolDictOptions(dictType)`  | 获取字典选项（value 转 boolean） |
| `getDictObj(dictType, value)`   | 获取字典对象                     |
| `getDictLabel(dictType, value)` | 获取字典标签名                   |

### DICT_TYPE 枚举

包含系统内所有字典类型常量，如：

- `COMMON_STATUS` - 通用状态
- `SYSTEM_USER_SEX` - 用户性别
- `SYSTEM_ROLE_TYPE` - 角色类型
- `SYSTEM_MENU_TYPE` - 菜单类型
- 以及各业务模块的字典类型...

---

## 7. domUtils.ts - DOM 操作工具

提供 CSS 类名管理、事件绑定、样式操作、滚动容器检测等功能。

### 导出函数

| 函数                                  | 说明                         |
| ------------------------------------- | ---------------------------- |
| `hasClass(el, cls)`                   | 判断元素是否含有指定类名     |
| `addClass(el, cls)`                   | 添加类名（支持空格分隔多个） |
| `removeClass(el, cls)`                | 移除类名                     |
| `getViewportOffset(el)`               | 获取元素相对视口的偏移       |
| `on(el, event, handler)`              | 绑定事件                     |
| `off(el, event, handler)`             | 解绑事件                     |
| `once(el, event, handler)`            | 一次性事件绑定               |
| `getStyle(el, styleName)`             | 获取计算样式值               |
| `setStyle(el, styleName, value)`      | 设置样式（支持对象批量设置） |
| `isScroll(el, isVertical?)`           | 判断元素是否为滚动容器       |
| `getScrollContainer(el, isVertical?)` | 获取最近的滚动容器           |
| `isInContainer(el, container)`        | 判断元素是否在容器可见区域内 |

---

## 8. download.ts - 文件下载

基于 Blob 的各类文件下载工具。

### 导出函数

| 函数                                      | 说明                             |
| ----------------------------------------- | -------------------------------- |
| `download.excel(data, fileName)`          | 下载 Excel（.xls）               |
| `download.word(data, fileName)`           | 下载 Word（.doc）                |
| `download.zip(data, fileName)`            | 下载 Zip                         |
| `download.html(data, fileName)`           | 下载 HTML                        |
| `download.markdown(data, fileName)`       | 下载 Markdown                    |
| `download.json(data, fileName)`           | 下载 JSON                        |
| `download.image(url)`                     | 通过 Canvas 下载图片（支持跨域） |
| `download.base64ToFile(base64, fileName)` | Base64 转文件下载                |

---

## 9. encrypt.ts - API 加解密

支持 AES 和 RSA 两种加密算法的 API 数据加解密，通过环境变量配置。

### 环境变量

| 变量                                | 说明                             |
| ----------------------------------- | -------------------------------- |
| `VITE_APP_API_ENCRYPT_ENABLE`       | 是否启用加密                     |
| `VITE_APP_API_ENCRYPT_HEADER`       | 加密头名称，默认 `X-Api-Encrypt` |
| `VITE_APP_API_ENCRYPT_ALGORITHM`    | 算法：`AES` 或 `RSA`             |
| `VITE_APP_API_ENCRYPT_REQUEST_KEY`  | 请求加密密钥（AES密钥/RSA公钥）  |
| `VITE_APP_API_ENCRYPT_RESPONSE_KEY` | 响应解密密钥（AES密钥/RSA私钥）  |

### 导出类

| 类 | 方法 | 说明 |
| --- | --- | --- |
| `AES` | `encrypt(data, key)` / `decrypt(data, key)` | AES-ECB-PKCS7 加解密，密钥 32 位 |
| `RSA` | `encrypt(data, publicKey)` / `decrypt(data, privateKey)` | RSA 公钥加密/私钥解密 |
| `ApiEncrypt` | `encryptRequest(data)` / `decryptResponse(data)` / `getEncryptHeader()` | API 加解密主类，自动读取环境变量配置 |

---

## 10. file.ts - 文件信息处理

文件名、类型、大小相关的工具函数。

| 函数                      | 说明                                      |
| ------------------------- | ----------------------------------------- |
| `getFileNameFromUrl(url)` | 从 URL 提取文件名                         |
| `isImage(filename)`       | 判断是否为图片（jpg/png/gif/webp/svg 等） |
| `formatFileSize(bytes)`   | 格式化文件大小（B/KB/MB/GB）              |
| `getFileIcon(filename)`   | 根据文件类型返回图标名                    |

---

## 11. filt.ts - 窗口/Base64/下载工具

低层级的窗口打开、Base64 转 Blob、文件下载等工具。

| 函数                                         | 说明                                    |
| -------------------------------------------- | --------------------------------------- |
| `openWindow(url, opt?)`                      | 打开新窗口（默认 noopener, noreferrer） |
| `dataURLtoBlob(base64Buf)`                   | Base64 DataURL 转 Blob                  |
| `urlToBase64(url, mineType?)`                | 图片 URL 转 Base64                      |
| `downloadByOnlineUrl(url, filename)`         | 通过在线 URL 下载（先转 Base64）        |
| `downloadByBase64(buf, filename)`            | 通过 Base64 下载文件                    |
| `downloadByData(data, filename, mime?)`      | 通过 BlobPart 数据下载文件              |
| `downloadByUrl({ url, target?, fileName? })` | 通过文件地址下载                        |

---

## 12. formatTime.ts - 时间格式化（高级）

丰富的时间格式化和日期范围计算工具。

### 导出函数

| 函数 | 说明 |
| --- | --- |
| `defaultShortcuts` | el-date-picker 快捷选项（今天、昨天、最近7/30天、本月、今年） |
| `formatDate(date, format?)` | 日期格式化，默认 `YYYY-MM-DD HH:mm:ss` |
| `getNowDateTime()` | 获取当前 dayjs 对象 |
| `getWeek(dateTime)` | 获取日期是第几周 |
| `formatPast(param, format?)` | 相对时间（刚刚/x秒前/x分钟前/x小时前/x天前） |
| `formatAxis(param)` | 时间问候语（凌晨好/早上好/上午好/中午好/下午好/傍晚好/晚上好/夜里好） |
| `formatPast2(ms)` | 毫秒转可读时长（x天x小时x分钟） |
| `dateFormatter(row, column, cellValue)` | el-table 日期格式化器（YYYY-MM-DD HH:mm:ss） |
| `dateFormatter2(row, column, cellValue)` | el-table 日期格式化器（YYYY-MM-DD） |
| `beginOfDay(date)` | 设置为当天 00:00:00 |
| `endOfDay(date)` | 设置为当天 23:59:59 |
| `betweenDay(date1, date2)` | 计算两日期间隔天数 |
| `addTime(date, ms)` | 日期加时间 |
| `convertDate(param)` | 字符串/Date 转 Date |
| `isSameDay(a, b)` | 判断是否同一天 |
| `getDayRange(date, days)` | 获取某天的起止时间 |
| `getLast7Days()` | 最近 7 天的起止时间 |
| `getLast30Days()` | 最近 30 天的起止时间 |
| `getLast1Year()` | 最近 1 年的起止时间 |
| `getDateRange(begin, end)` | 指定日期范围的起止时间字符串 |

---

## 13. formatter.ts - 表格列格式化器

用于 el-table 列的 `formatter` 属性。

| 函数                                      | 说明                        |
| ----------------------------------------- | --------------------------- |
| `fenToYuanFormat(row, column, cellValue)` | 分转元格式化，输出 `￥x.xx` |

---

## 14. formCreate.ts - form-create 表单设计器工具

针对 `@form-create/element-ui` 和 `form-create-designer` 的编解码工具。

| 函数 | 说明 |
| --- | --- |
| `encodeConf(designerRef)` | 编码表单配置为 JSON 字符串 |
| `decodeConf(conf)` | 解码 JSON 字符串为表单配置 |
| `encodeFields(designerRef)` | 编码表单字段规则为 JSON 字符串数组 |
| `decodeFields(fields)` | 解码 JSON 字符串数组为字段规则 |
| `setConfAndFields(designerRef, conf, fields)` | 设置 FcDesigner 的配置和字段 |
| `setConfAndFields2(detailPreview, conf, fields, value?)` | 设置 form-create 的配置和字段（支持 Ref） |

---

## 15. formRules.ts - 通用表单验证规则

简单的必填规则常量。

```ts
export const required = {
  required: true,
  message: t('common.required') // 国际化必填提示
}
```

---

## 16. index.ts - 通用工具函数集合

项目核心通用工具函数集合。

### 导出函数

| 函数                                        | 说明                       |
| ------------------------------------------- | -------------------------- |
| `withInstall(component)`                    | 为组件添加 `install` 方法  |
| `humpToUnderline(str)`                      | 驼峰转下划线               |
| `underlineToHump(str)`                      | 下划线转驼峰               |
| `setCssVar(prop, val, dom?)`                | 设置 CSS 变量              |
| `findIndex(ary, fn)`                        | 查找数组索引               |
| `formatTime(time, fmt?)`                    | 时间格式化                 |
| `toAnyString()`                             | 生成随机字符串             |
| `generateRandomStr()`                       | 生成随机字符串             |
| `generateUUID()`                            | 生成 UUID                  |
| `generateAcceptedFileTypes(types)`          | 生成文件类型 accept 字符串 |
| `fileSizeFormatter(bytes)`                  | 文件大小格式化             |
| `copyValueToTarget(target, source)`         | 对象属性复制               |
| `getUrlValue(url, key)`                     | 从 URL 获取参数值          |
| `buildSortingField(params)`                 | 构建排序字段参数           |
| `getSumValue(list, field)`                  | 数组求和                   |
| `formatToFraction(num)`                     | 数值转分数格式             |
| `floatToFixed2(num)`                        | 浮点数保留两位小数         |
| `convertToInteger(num)`                     | 转整数                     |
| `yuanToFen(yuan)`                           | 元转分                     |
| `fenToYuan(fen)`                            | 分转元                     |
| `calculateRelativeRate(current, reference)` | 计算环比/同比增长率        |
| `erpPriceInputFormatter(val)`               | ERP 价格输入格式化         |
| `erpPriceMultiplyFormatter(val)`            | ERP 数量乘法格式化         |
| `erpCountInputFormatter(val)`               | ERP 数量输入格式化         |
| `erpPercentInputFormatter(val)`             | ERP 百分比输入格式化       |
| `areaReplace(text)`                         | 地区文本替换               |
| `jsonParse(str)`                            | 安全 JSON 解析             |
| `subString(str, length)`                    | 字符串截断                 |

---

## 17. is.ts - 类型判断工具

全面的 JavaScript 类型检测工具集。

### 导出函数

| 函数                  | 说明                                   |
| --------------------- | -------------------------------------- |
| `is(val, type)`       | 通用类型判断                           |
| `isDef(val)`          | 是否已定义                             |
| `isUnDef(val)`        | 是否未定义                             |
| `isObject(val)`       | 是否为对象                             |
| `isEmpty(val)`        | 是否为空（支持数组、字符串、Map、Set） |
| `isDate(val)`         | 是否为 Date                            |
| `isNull(val)`         | 是否为 null                            |
| `isNullAndUnDef(val)` | 是否为 null 且 undefined               |
| `isNullOrUnDef(val)`  | 是否为 null 或 undefined               |
| `isNumber(val)`       | 是否为数字                             |
| `isPromise(val)`      | 是否为 Promise                         |
| `isString(val)`       | 是否为字符串                           |
| `isFunction(val)`     | 是否为函数                             |
| `isBoolean(val)`      | 是否为布尔值                           |
| `isRegExp(val)`       | 是否为正则                             |
| `isArray(val)`        | 是否为数组                             |
| `isWindow(val)`       | 是否为 Window 对象                     |
| `isElement(val)`      | 是否为 DOM 元素                        |
| `isMap(val)`          | 是否为 Map                             |
| `isServer`            | 是否为服务端环境                       |
| `isClient`            | 是否为客户端环境                       |
| `isUrl(path)`         | 是否为有效 URL                         |
| `isDark()`            | 当前是否为暗色模式                     |
| `isImgPath(path)`     | 是否为图片路径                         |
| `isEmptyVal(val)`     | 值是否为空                             |

---

## 18. jsencrypt.ts - JSEncrypt RSA 加解密

基于 `jsencrypt` 库的 RSA 加解密（内置公私钥对）。

```ts
export const encrypt: (txt: string) => string | false // RSA 公钥加密
export const decrypt: (txt: string) => string | false // RSA 私钥解密
```

> 注意：内置密钥仅用于开发调试，生产环境应替换为安全密钥。

---

## 19. Logger.ts - 彩色控制台日志

带颜色样式的 console 日志工具。

### 方法

| 方法                                   | 说明                                              |
| -------------------------------------- | ------------------------------------------------- |
| `Logger.print(type, text, back?)`      | 打印日志（type: primary/success/info/warn/error） |
| `Logger.printBack(type, text)`         | 打印带背景色的日志                                |
| `Logger.pretty(type, title, text)`     | 打印带标题的格式化日志                            |
| `Logger.prettyPrimary(title, ...text)` | 蓝色主题日志                                      |
| `Logger.prettySuccess(title, ...text)` | 绿色成功日志                                      |
| `Logger.prettyWarn(title, ...text)`    | 橙色警告日志                                      |
| `Logger.prettyError(title, ...text)`   | 红色错误日志                                      |
| `Logger.prettyInfo(title, ...text)`    | 灰色信息日志                                      |

---

## 20. permission.ts - 权限校验

基于 Store 中用户权限数据进行按钮/角色权限判断。

```ts
export const checkPermi = (value: string[]): boolean   // 校验按钮权限
export const checkRole = (value: string[]): boolean     // 校验角色权限
```

---

## 21. propTypes.ts - Vue Props 类型扩展

基于 `vue-types` 的 Props 类型定义扩展，增加了 `style` 类型。

```ts
export class propTypes extends VueTypes {
  static style: VueTypeValidableDef<CSSProperties> // CSS 样式 Props 类型
  // 继承: func, bool, string, number, object, integer
}
```

---

## 22. routerHelper.ts - 路由生成助手

将后端返回的路由配置转换为 Vue Router 路由对象。

### 导出

| 导出                            | 说明                                       |
| ------------------------------- | ------------------------------------------ |
| `Layout`                        | 布局组件引用                               |
| `registerComponent(component)`  | 动态注册路由组件                           |
| `generateRoute(routes)`         | 将后端路由数据转换为 `AppRouteRecordRaw[]` |
| `pathResolve(parentPath, path)` | 路径拼接解析                               |
| `flatMultiLevelRoutes(routes)`  | 多级路由扁平化（保留组件层级）             |
| `ascending(arr)`                | 路由按 meta.sort 升序排列                  |
| `getRawRoute(route)`            | 获取路由原始信息（去除响应式代理）         |

---

## 23. tree.ts - 树形结构工具

完整的树形数据处理工具集。

### 导出函数

| 函数                                                    | 说明                             |
| ------------------------------------------------------- | -------------------------------- |
| `listToTree(list, config?)`                             | 列表转树形结构                   |
| `treeToList(tree, config?)`                             | 树形转扁平列表                   |
| `findNode(tree, func, config?)`                         | 查找第一个匹配节点               |
| `findNodeAll(tree, func, config?)`                      | 查找所有匹配节点                 |
| `findPath(tree, func, config?)`                         | 查找节点路径                     |
| `findPathAll(tree, func, config?)`                      | 查找所有匹配路径                 |
| `filter(tree, func, config?)`                           | 过滤树（保留匹配节点及祖先）     |
| `forEach(tree, func, config?)`                          | 遍历树的所有节点                 |
| `treeMap(tree, opt)`                                    | 树形映射转换                     |
| `eachTree(tree, func, parentNode?)`                     | 遍历树（带父节点参数）           |
| `handleTree(data, id?, parentId?, children?, rootId?)`  | 列表构建树（支持自定义字段名）   |
| `handleTree2(data, id?, parentId?, children?, rootId?)` | 列表构建树（变体，根据根ID过滤） |
| `checkSelectedNode(tree, selectedId, config?)`          | 检查选中节点是否在树中           |
| `treeToString(tree, separator?)`                        | 树形结构转字符串                 |

**config 默认值**: `{ id: 'id', children: 'children', pid: 'pid' }`

---

## 24. tsxHelper.ts - TSX 插槽辅助

在 TSX/JSX 中安全获取组件插槽内容。

```ts
export const getSlot = (
  slots: Slots,
  slot?: string,     // 插槽名，默认 'default'
  data?: Recordable   // 传递给作用域插槽的数据
) => VNode[] | null
```
