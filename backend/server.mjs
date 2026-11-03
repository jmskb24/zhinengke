import http from 'node:http';
import crypto from 'node:crypto';
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const port = Number(process.env.PORT || 48081);
const host = process.env.HOST || '0.0.0.0';
const dataDir = path.join(__dirname, 'data');
const dataFile = path.join(dataDir, 'db.json');
const uploadDir = path.join(dataDir, 'uploads');
// Product artwork is owned by the mini-program project. Serving it through
// the shared API keeps the desktop and admin clients on one image origin.
const miniStaticRoot = process.env.MINI_STATIC_ROOT || path.resolve(__dirname, '..', 'miniapp', 'static');
const packagedStaticRoot = path.resolve(__dirname, 'static');
const tokenSecret = process.env.TOKEN_SECRET || 'local-development-secret';
const agentApiBaseUrl = (process.env.AGENT_API_BASE_URL || 'http://127.0.0.1:8003').replace(/\/$/, '');
const agentServiceToken = process.env.AGENT_SERVICE_TOKEN || '';
// Yudao is the source of truth for store products/categories.  The shared
// backend remains the public gateway so the mini-program does not need to
// know (or expose) the Yudao server directly.  Keep a local fallback because
// customer-service tickets, historical order snapshots and offline startup
// must continue to work when the remote platform is unavailable.
const yudaoEnabled = process.env.YUDAO_ENABLED !== '0';
const yudaoBaseUrl = (process.env.YUDAO_BASE_URL || 'http://43.139.31.40:48080').replace(/\/$/, '');
const yudaoAppApiPath = `/${String(process.env.YUDAO_APP_API_PATH || '/app-api').replace(/^\/+|\/+$/g, '')}`;
const yudaoTenantId = String(process.env.YUDAO_TENANT_ID || '1');
const yudaoTerminal = String(process.env.YUDAO_TERMINAL || 'WECHAT_MINI_PROGRAM');
const yudaoToken = String(process.env.YUDAO_TOKEN || '').trim();
const yudaoTimeoutMs = Math.max(1000, Number(process.env.YUDAO_TIMEOUT_MS || 8000));
const yudaoFallbackLocal = process.env.YUDAO_FALLBACK_LOCAL !== '0';
const yudaoImageFallbackLocal = process.env.YUDAO_IMAGE_FALLBACK_LOCAL !== '0';
const yudaoHomeProductIds = String(process.env.YUDAO_HOME_PRODUCT_IDS || '691,688,684,683')
  .split(',').map((value) => value.trim()).filter(Boolean);
let yudaoLastErrorAt = 0;
let yudaoCategoriesCache = null;
let yudaoCategoriesCacheAt = 0;
const yudaoProductCache = new Map();
// Demo-only until a real SMS provider is connected. Never use a public fixed
// verification code for a production mini-program account system.
const fixedSmsLoginCode = process.env.FIXED_SMS_LOGIN_CODE || '123456';
const FIXED_HUMAN_AGENT_ID = 'agent_lin';
const FIXED_HUMAN_AGENT_NAME = '\u5ba2\u670d\u5c0f\u6167';
const FIXED_HUMAN_QUEUE = '\u4eba\u5de5\u5ba2\u670d';
// Cart/address state is kept outside the JSON business schema. The existing
// database remains unchanged while the original mini-program cart contract
// still works for the current browser/session.
const miniappCartStore = new Map();
const TICKET_STATUS_LABELS = Object.freeze({
  PENDING_ASSIGNMENT: '\u5f85\u5206\u914d',
  PENDING: '\u5f85\u5904\u7406',
  PROCESSED: '\u5df2\u5904\u7406',
});

function ticketStatusCode(value, fallback = 'PENDING_ASSIGNMENT') {
  const raw = String(value || '').trim();
  if (['PENDING_ASSIGNMENT', '\u5f85\u5206\u914d', 'UNASSIGNED', 'WAITING_ASSIGNMENT'].includes(raw)) return 'PENDING_ASSIGNMENT';
  if (['PENDING', 'IN_PROGRESS', 'WAITING_CUSTOMER', '\u5f85\u5904\u7406', '\u5904\u7406\u4e2d', '\u7b49\u5f85\u5ba2\u6237'].includes(raw)) return 'PENDING';
  if (['PROCESSED', 'RESOLVED', 'CLOSED', '\u5df2\u5904\u7406', '\u5df2\u89e3\u51b3', '\u5df2\u5173\u95ed'].includes(raw)) return 'PROCESSED';
  return fallback;
}

function ticketStatusLabel(value, fallback = 'PENDING_ASSIGNMENT') {
  return TICKET_STATUS_LABELS[ticketStatusCode(value, fallback)] || TICKET_STATUS_LABELS.PENDING_ASSIGNMENT;
}

function isTicketProcessed(ticket = {}) {
  return ticketStatusCode(ticket.statusCode || ticket.status, 'PENDING_ASSIGNMENT') === 'PROCESSED';
}

function isTicketAssigned(ticket = {}) {
  const assignee = String(ticket.assignee || ticket.owner || '').trim();
  const agentId = String(ticket.assigneeAgentId || '').trim();
  return Boolean(agentId || (assignee && !['\u672a\u5206\u914d', '\u5f85\u5206\u914d'].includes(assignee)));
}

function clearTicketAssignment(ticket) {
  ticket.owner = '\u672a\u5206\u914d';
  ticket.assignee = null;
  ticket.assigneeAgentId = null;
  ticket.assignedAt = null;
  return ticket;
}

function assignTicketToAgent(ticket, agentOrName, agentId = '') {
  const raw = typeof agentOrName === 'object' && agentOrName !== null ? agentOrName : null;
  const requestedName = String(raw?.name || agentOrName || '').trim();
  const requestedId = String(raw?.id || agentId || '').trim();
  const agent = db.agents.find((item) => (requestedId && String(item.id) === requestedId) || (requestedName && String(item.name) === requestedName));
  if (!agent && (!requestedName || ['\u672a\u5206\u914d', '\u5f85\u5206\u914d'].includes(requestedName))) return clearTicketAssignment(ticket);
  if (!agent) return null;
  ticket.owner = agent.name;
  ticket.assignee = agent.name;
  ticket.assigneeAgentId = agent.id;
  ticket.queue = agent.queue || FIXED_HUMAN_QUEUE;
  ticket.assignedAt = ticket.assignedAt || now();
  if (!isTicketProcessed(ticket)) {
    ticket.status = TICKET_STATUS_LABELS.PENDING;
    ticket.statusCode = 'PENDING';
  }
  return ticket;
}

function syncTicketSession(ticket) {
  if (!ticket?.sessionId || !db.sessions?.[ticket.sessionId]) return;
  const session = db.sessions[ticket.sessionId];
  const code = ticketStatusCode(ticket.statusCode || ticket.status, 'PENDING_ASSIGNMENT');
  if (code === 'PROCESSED') {
    session.humanMode = false;
    session.status = 'resolved';
  } else {
    session.humanMode = true;
    session.status = code === 'PENDING' ? 'human_serving' : 'waiting';
  }
  session.updatedAt = now();
}

function canonicalImageUrl(value) {
  return String(value || '').replace(
    /^(\/static\/img\/shop\/goods\/[^?#]+)\.svg([?#]|$)/i,
    '$1.png$2',
  );
}

// Canonical local catalog. The JSON store keeps the same product fields used
// by the mini-program demo (name, description, price, originalPrice, specs,
// sales and imageTheme); API adapters below also expose the standard SPU
// aliases expected by the Uni-App and admin clients.
const PRODUCT_CATALOG = [
  {
    id: 102,
    spuId: 'spu_huawei_mate_60_pro_5g',
    name: 'HUAWEI Mate 60 Pro 5G 智能手机',
    keyword: '华为 Mate 60 Pro 手机 5G 卫星通信',
    introduction: '搭载麒麟性能处理器，全新双向卫星通信功能。',
    description: '搭载麒麟性能处理器，全新双向卫星通信功能。超可靠玄武架构，极致美学设计，智能拍摄系统为您带来卓越体验。',
    price: 6999.00,
    originalPrice: 7999.00,
    sales: '1.2k',
    salesNumber: 1200,
    soldCount: '已售 1.2k 件',
    badge: '新品',
    imageTheme: 'phone',
    picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png',
    gallery: ['主图展示', '背部设计', '影像系统', '包装清单'],
    colors: ['雅川青', '曜金黑', '砾青'],
    storage: ['256GB', '512GB', '1TB'],
    specs: { 颜色: ['雅川青', '曜金黑', '砾青'], 存储版本: ['256GB', '512GB', '1TB'] },
    coupon: '满 1000 元立减 100 元',
    keywords: ['华为', 'Mate 60 Pro', '手机', '5G', '卫星通信'],
    createTime: 4,
    stock: 999,
  },
  {
    id: 103,
    spuId: 'spu_lenovo_xiaoxin_pro_14',
    name: '联想小新 Pro 14 高性能轻薄笔记本电脑',
    keyword: '联想 小新 Pro 14 笔记本 电脑',
    introduction: '2.8K 高清屏，长续航，轻薄便携，办公学习和创作都能轻松应对。',
    description: '2.8K 高清屏，长续航，轻薄便携，办公学习和创作都能轻松应对。',
    price: 4299.00,
    originalPrice: 4699.00,
    sales: '860',
    salesNumber: 860,
    soldCount: '已售 860 件',
    badge: '精选',
    imageTheme: 'laptop',
    picUrl: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png',
    gallery: ['主图展示', '开合视角', '轻薄侧面', '包装清单'],
    colors: ['深空灰', '冰晶白'],
    storage: ['16GB+512GB', '32GB+1TB'],
    specs: { 颜色: ['深空灰', '冰晶白'], 配置版本: ['16GB+512GB', '32GB+1TB'] },
    coupon: '满 1000 元立减 100 元',
    keywords: ['联想', '小新 Pro 14', '笔记本', '电脑', '轻薄'],
    createTime: 3,
    stock: 860,
  },
  {
    id: 104,
    spuId: 'spu_portable_smart_action_camera_kit',
    name: '便携式智能运动相机套装',
    keyword: '运动相机 摄像 便携 户外 vlog',
    introduction: '超清防抖，轻巧耐用，记录每个精彩瞬间，适合旅行和户外运动。',
    description: '超清防抖，轻巧耐用，记录每个精彩瞬间，适合旅行和户外运动。',
    price: 899.00,
    originalPrice: 1099.00,
    sales: '532',
    salesNumber: 532,
    soldCount: '已售 532 件',
    badge: '好评',
    imageTheme: 'camera',
    picUrl: '/static/img/shop/goods/product-action-camera-kit.png',
    gallery: ['主图展示', '套装配件', '镜头细节', '包装清单'],
    colors: ['曜石黑'],
    storage: ['标准套装', '大容量套装'],
    specs: { 颜色: ['曜石黑'], 套装版本: ['标准套装', '大容量套装'] },
    coupon: '满 1000 元立减 100 元',
    keywords: ['运动相机', '相机', '防抖', '旅行', '户外'],
    createTime: 1,
    stock: 532,
  },
  {
    id: 101,
    spuId: 'spu_sony_wh_ch510',
    name: '索尼（SONY）WH-CH510 无线立体声耳机',
    keyword: '索尼 SONY WH-CH510 耳机 无线 学生网课',
    introduction: '学生网课、商务办公均适用，续航持久，轻巧舒适，随时享受清晰好声音。',
    description: '学生网课、商务办公均适用，续航持久，轻巧舒适，随时享受清晰好声音。',
    price: 329.00,
    originalPrice: 399.00,
    sales: '1.2k',
    salesNumber: 1200,
    soldCount: '已售 1.2k 件',
    badge: '热卖',
    imageTheme: 'headphone',
    picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png',
    gallery: ['主图展示', '佩戴侧面', '按键细节', '包装清单'],
    colors: ['白色', '黑色', '蓝色'],
    storage: ['标准版'],
    specs: { 颜色: ['白色', '黑色', '蓝色'], 版本: ['标准版'] },
    coupon: '满 1000 元立减 100 元',
    keywords: ['索尼', 'SONY', 'WH-CH510', '耳机', '无线', '网课'],
    createTime: 2,
    stock: 1200,
  },
];

const isHumanHandoffTicket = (ticket = {}) => Boolean(
  ticket.handoff === true ||
  ticket.serviceMode === 'human_handoff' ||
  ticket.service_mode === 'human_handoff' ||
  ticket.queue === FIXED_HUMAN_QUEUE ||
  ticket.queue === '\u4eba\u5de5\u5ba2\u670d\u961f' ||
  ticket.owner === FIXED_HUMAN_AGENT_NAME ||
  ticket.assignee === FIXED_HUMAN_AGENT_NAME
);

function classifyAfterSales(text = '') {
  const value = String(text || '').toLowerCase();
  const categoryValue = value.replace(/[\s-]/g, '_');
  if (categoryValue.includes('after_sales_return_refund')) return { tag: '退货退款处理', categoryCode: 'AFTER_SALES_RETURN_REFUND', title: '售后退货退款处理' };
  if (categoryValue.includes('after_sales_refund')) return { tag: '退款处理', categoryCode: 'AFTER_SALES_REFUND', title: '售后退款处理' };
  if (categoryValue.includes('after_sales_return')) return { tag: '退货处理', categoryCode: 'AFTER_SALES_RETURN', title: '售后退货处理' };
  if (categoryValue.includes('after_sales_exchange')) return { tag: '换货处理', categoryCode: 'AFTER_SALES_EXCHANGE', title: '售后换货处理' };
  if (categoryValue.includes('after_sales_quality')) return { tag: '质量问题', categoryCode: 'AFTER_SALES_QUALITY', title: '售后质量问题' };
  if (categoryValue.includes('after_sales_logistics')) return { tag: '物流异常', categoryCode: 'AFTER_SALES_LOGISTICS', title: '售后物流异常处理' };
  if (categoryValue.includes('after_sales_complaint')) return { tag: '投诉申诉', categoryCode: 'AFTER_SALES_COMPLAINT', title: '售后投诉申诉处理' };
  if (categoryValue.includes('after_sales')) return { tag: '售后人工处理', categoryCode: 'AFTER_SALES', title: '售后人工处理' };
  const hasReturn = ['退货', '退回', '寄回', '退掉'].some((word) => value.includes(word));
  const hasRefund = ['退款', '退费', '返款'].some((word) => value.includes(word));
  if (hasReturn && hasRefund) return { tag: '退货退款处理', categoryCode: 'AFTER_SALES_RETURN_REFUND', title: '售后退货退款处理' };
  if (hasRefund) return { tag: '退款处理', categoryCode: 'AFTER_SALES_REFUND', title: '售后退款处理' };
  if (hasReturn) return { tag: '退货处理', categoryCode: 'AFTER_SALES_RETURN', title: '售后退货处理' };
  if (['换货', '换新'].some((word) => value.includes(word))) return { tag: '换货处理', categoryCode: 'AFTER_SALES_EXCHANGE', title: '售后换货处理' };
  if (['破损', '损坏', '裂', '碎', '质量', '坏了', '故障'].some((word) => value.includes(word))) return { tag: '质量问题', categoryCode: 'AFTER_SALES_QUALITY', title: '售后质量问题' };
  if (['错发', '少件', '漏发', '缺件'].some((word) => value.includes(word))) return { tag: '错发少件', categoryCode: 'AFTER_SALES_MISSING_ITEM', title: '售后错发少件处理' };
  if (['超时', '物流不动', '一直没更新', '未送达', '配送异常', '快递异常'].some((word) => value.includes(word))) return { tag: '物流异常', categoryCode: 'AFTER_SALES_LOGISTICS', title: '售后物流异常处理' };
  if (['投诉', '申诉', '平台介入'].some((word) => value.includes(word))) return { tag: '投诉申诉', categoryCode: 'AFTER_SALES_COMPLAINT', title: '售后投诉申诉处理' };
  if (['售后', '商品问题', '商品有问题', '订单问题', '订单有问题', '赔偿', '索赔', '补偿'].some((word) => value.includes(word))) return { tag: '售后人工处理', categoryCode: 'AFTER_SALES', title: '售后人工处理' };
  return null;
}

function isHumanAfterSalesTicket(ticket = {}) {
  const issueText = [ticket.title, ticket.tag, ticket.categoryCode, ticket.description].filter(Boolean).join(' ');
  return isHumanHandoffTicket(ticket) && Boolean(classifyAfterSales(issueText));
}

function formatAfterSalesTitle(issue, orderId = '') {
  return issue.title + ' · ' + (orderId || '待补充订单');
}

function assignFixedHumanAgent(ticket) {
  return assignTicketToAgent(ticket, FIXED_HUMAN_AGENT_NAME, FIXED_HUMAN_AGENT_ID) || ticket;
}

const now = () => new Date().toISOString();
const id = (prefix) => `${prefix}_${crypto.randomUUID().replaceAll('-', '').slice(0, 18)}`;
const ticketNo = () => `TK-${String(Date.now()).slice(-6)}${Math.floor(Math.random() * 90 + 10)}`;

// One local order source is shared by the mini-program, admin console,
// desktop customer-service client and Python Agent.
const DEMO_ORDERS = [
  {
    id: 'ORD20260813001', no: 'ORD20260813001', userId: 'u_demo', customerId: 'customer_demo',
    status: 'receiving', payPrice: 32900, total: 329, subtotal: 329, shipping: 0, couponDiscount: 0,
    payMethod: '\u5fae\u4fe1\u652f\u4ed8', paidAt: '2026-08-13T09:12:00.000Z', createdAt: '2026-08-13T09:10:00.000Z',
    logistics: '\u8fd0\u8f93\u4e2d\uff0c\u9884\u8ba1\u660e\u5929\u9001\u8fbe', trackingNo: 'SF1459002233',
    items: [{ id: 'ORD20260813001-1', spuId: 'spu_sony_wh_ch510', spuName: '\u7d22\u5c3c\uff08SONY\uff09WH-CH510 \u65e0\u7ebf\u7acb\u4f53\u58f0\u8033\u673a', name: '\u7d22\u5c3c\uff08SONY\uff09WH-CH510 \u65e0\u7ebf\u7acb\u4f53\u58f0\u8033\u673a', picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png', price: 329, count: 1, imageTheme: 'headphone', spec: '\u9ed1\u8272\u00b7\u6807\u51c6\u7248' }],
    receiver: { name: '\u9648\u601d\u96e8', mobile: '13800138000', address: '\u4e0a\u6d77\u5e02\u6d66\u4e1c\u65b0\u533a' },
  },
  {
    id: 'ORD20260812002', no: 'ORD20260812002', userId: 'u_demo', customerId: 'customer_demo',
    status: 'completed', payPrice: 89900, total: 899, subtotal: 899, shipping: 0, couponDiscount: 0,
    payMethod: '\u5fae\u4fe1\u652f\u4ed8', paidAt: '2026-08-12T08:20:00.000Z', createdAt: '2026-08-12T08:18:00.000Z',
    logistics: '\u5df2\u7b7e\u6536', trackingNo: 'YT8831008899',
    items: [{ id: 'ORD20260812002-1', spuId: 'spu_portable_smart_action_camera_kit', spuName: '\u4fbf\u643a\u5f0f\u667a\u80fd\u8fd0\u52a8\u76f8\u673a\u5957\u88c5', name: '\u4fbf\u643a\u5f0f\u667a\u80fd\u8fd0\u52a8\u76f8\u673a\u5957\u88c5', picUrl: '/static/img/shop/goods/product-action-camera-kit.png', price: 899, count: 1, imageTheme: 'camera', spec: '\u6807\u51c6\u5957\u88c5' }],
    receiver: { name: '\u9648\u601d\u96e8', mobile: '13800138000', address: '\u4e0a\u6d77\u5e02\u6d66\u4e1c\u65b0\u533a' },
  },
  {
    id: 'ORD20260811003', no: 'ORD20260811003', userId: 'u_demo', customerId: 'customer_demo',
    status: 'shipping', payPrice: 429900, total: 4299, subtotal: 4299, shipping: 0, couponDiscount: 0,
    payMethod: '\u5fae\u4fe1\u652f\u4ed8', paidAt: '2026-08-11T07:35:00.000Z', createdAt: '2026-08-11T07:33:00.000Z',
    logistics: '\u5546\u5bb6\u5907\u8d27\u4e2d\uff0c\u5c06\u4e8e1-2\u4e2a\u5de5\u4f5c\u65e5\u53d1\u51fa', trackingNo: '',
    items: [{ id: 'ORD20260811003-1', spuId: 'spu_lenovo_xiaoxin_pro_14', spuName: '\u8054\u60f3\u5c0f\u65b0 Pro 14 \u9ad8\u6027\u80fd\u8f7b\u8584\u7b14\u8bb0\u672c\u7535\u8111', name: '\u8054\u60f3\u5c0f\u65b0 Pro 14 \u9ad8\u6027\u80fd\u8f7b\u8584\u7b14\u8bb0\u672c\u7535\u8111', picUrl: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png', price: 4299, count: 1, imageTheme: 'laptop', spec: '\u6df1\u7a7a\u7070\u00b716GB+512GB' }],
    receiver: { name: '\u9648\u601d\u96e8', mobile: '13800138000', address: '\u4e0a\u6d77\u5e02\u6d66\u4e1c\u65b0\u533a' },
  },
  {
    id: 'ORD20260930004', no: 'ORD20260930004', userId: 'u_demo', customerId: 'customer_demo',
    status: 'unpaid', payPrice: 699900, total: 6999, subtotal: 6999, shipping: 0, couponDiscount: 0,
    payMethod: '', createdAt: '2026-09-30T08:30:00.000Z', logistics: '\u5f85\u652f\u4ed8', trackingNo: '',
    items: [{ id: 'ORD20260930004-1', spuId: 'spu_huawei_mate_60_pro_5g', spuName: 'HUAWEI Mate 60 Pro 5G \u667a\u80fd\u624b\u673a', name: 'HUAWEI Mate 60 Pro 5G \u667a\u80fd\u624b\u673a', picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png', price: 6999, count: 1, imageTheme: 'phone', spec: '\u66dc\u91d1\u9ed1\u00b7256GB' }],
    receiver: { name: '\u9648\u601d\u96e8', mobile: '13800138000', address: '\u4e0a\u6d77\u5e02\u6d66\u4e1c\u65b0\u533a' },
  },
];

const seed = {
  users: [
    { id: 'u_demo', nickname: '陈思雨', mobile: '13800138000', avatar: '', level: '高级会员', balance: 20480 },
  ],
  admins: [
    { id: 'admin_demo', username: 'admin', password: 'admin123', displayName: '管理员', role: 'SUPER_ADMIN', status: 'ACTIVE' },
  ],
  agents: [
    { id: 'agent_lin', name: '林小慧', role: '高级客服', status: '在线', group: '一组', solved: 28, active: 5, satisfaction: '4.9', ai: 82, color: '#10b981' },
    { id: 'agent_chen', name: '陈小锋', role: '客服专员', status: '在线', group: '一组', solved: 21, active: 3, satisfaction: '4.7', ai: 75, color: '#0ea5e9' },
    { id: 'agent_wu', name: '吴小磊', role: '技术支持', status: '忙碌', group: '二组', solved: 19, active: 7, satisfaction: '4.8', ai: 68, color: '#f59e0b' },
    { id: 'agent_zhang', name: '张小雅', role: '客服专员', status: '离线', group: '二组', solved: 0, active: 0, satisfaction: '4.6', ai: 79, color: '#8b5cf6' },
    { id: 'agent_zhao', name: '赵小博', role: '组长', status: '在线', group: '一组', solved: 32, active: 4, satisfaction: '4.95', ai: 88, color: '#ef4444' },
    { id: 'agent_sun', name: '孙小丽', role: '客服专员', status: '休息', group: '二组', solved: 14, active: 2, satisfaction: '4.5', ai: 71, color: '#0d9488' },
  ],
  tickets: [],
  sessions: {},
  messages: {},
  xianyuOutbound: [],
  evaluations: [],
  orders: DEMO_ORDERS,
  products: PRODUCT_CATALOG,
  settings: { platformName: '智能客服中心', supportEmail: 'support@company.com', workStart: '09:00', workEnd: '18:00', timezone: 'Asia/Shanghai', aiThreshold: 80, sla: { HIGH: 2, MEDIUM: 8, LOW: 24 } },
  integrations: [
    { id: 'wechat-work', name: '企业微信', desc: '同步客服群与通知', icon: '企', color: '#16a34a', connected: true },
    { id: 'dingtalk', name: '钉钉', desc: '组织架构与消息通知', icon: '钉', color: '#1677ff', connected: false },
    { id: 'webhook', name: 'Webhook', desc: '推送工单事件到业务系统', icon: '↗', color: '#8b5cf6', connected: false },
    { id: 'warehouse', name: '数据仓库', desc: '同步分析数据与报表', icon: 'DB', color: '#f59e0b', connected: true },
  ],
  auditLogs: [],
};

let db;
const clone = (value) => JSON.parse(JSON.stringify(value));

function yudaoLogError(error, endpoint) {
  const nowMs = Date.now();
  // Do not fill production logs when the Yudao server is temporarily down.
  if (nowMs - yudaoLastErrorAt < 30_000) return;
  yudaoLastErrorAt = nowMs;
  console.warn(`[yudao] ${endpoint}: ${error?.message || error}`);
}

async function yudaoRequest(req, pathname, query = {}) {
  if (!yudaoEnabled) throw new Error('YUDAO_ENABLED=0');
  const target = new URL(`${yudaoBaseUrl}${yudaoAppApiPath}/${String(pathname).replace(/^\/+/, '')}`);
  Object.entries(query || {}).forEach(([key, value]) => {
    if (value !== undefined && value !== null && String(value) !== '') target.searchParams.set(key, String(value));
  });
  const headers = {
    Accept: 'application/json',
    'tenant-id': yudaoTenantId,
    terminal: yudaoTerminal,
  };
  if (yudaoToken) headers.Authorization = /^Bearer\s/i.test(yudaoToken) ? yudaoToken : `Bearer ${yudaoToken}`;
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), yudaoTimeoutMs);
  try {
    const response = await fetch(target, { method: 'GET', headers, signal: controller.signal });
    const payload = await response.json().catch(() => null);
    if (!response.ok || !payload || Number(payload.code) !== 0) {
      throw new Error(`HTTP ${response.status}${payload?.msg ? `: ${payload.msg}` : ''}`);
    }
    return payload.data;
  } finally {
    clearTimeout(timer);
  }
}

function remotePriceYuan(value) {
  const price = Number(value);
  return Number.isFinite(price) ? price / 100 : 0;
}

function isExpiredSignedUrl(value) {
  try {
    const parsed = new URL(String(value || ''));
    const signedAt = parsed.searchParams.get('X-Amz-Date');
    const expires = Number(parsed.searchParams.get('X-Amz-Expires') || 0);
    if (!signedAt || !expires) return false;
    const match = signedAt.match(/^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})Z$/);
    if (!match) return false;
    const parts = match.slice(1).map(Number);
    const createdAt = Date.UTC(parts[0], parts[1] - 1, parts[2], parts[3], parts[4], parts[5]);
    return Number.isFinite(createdAt) && Date.now() > createdAt + expires * 1000;
  } catch {
    return false;
  }
}

function localProductImageFallback(source = {}) {
  const text = `${source.name || ''} ${source.introduction || ''}`;
  if (/(耳机|音箱|蓝牙|音响)/.test(text)) return '/static/img/shop/goods/product-sony-wh-ch510.png';
  if (/(相机|摄像|拍摄)/.test(text)) return '/static/img/shop/goods/product-action-camera-kit.png';
  if (/(电脑|笔记本|键盘|鼠标)/.test(text)) return '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png';
  return '/static/img/shop/goods/product-huawei-mate60-pro.png';
}

function yudaoImageUrl(source = {}, value = '') {
  const remote = String(value || '').trim();
  if (!remote) return localProductImageFallback(source);
  if (yudaoImageFallbackLocal && isExpiredSignedUrl(remote)) return localProductImageFallback(source);
  return remote;
}

function yudaoProductToLocal(source = {}) {
  const skus = Array.isArray(source.skus) ? source.skus : [];
  const specs = {};
  for (const sku of skus) {
    for (const property of Array.isArray(sku.properties) ? sku.properties : []) {
      const name = String(property.propertyName || property.name || property.propertyId || '规格').trim() || '规格';
      const value = String(property.valueName || property.value || '').trim();
      if (!value) continue;
      specs[name] = Array.from(new Set([...(specs[name] || []), value]));
    }
  }
  const price = remotePriceYuan(source.price);
  const marketPrice = remotePriceYuan(source.marketPrice ?? source.price);
  const remotePicUrl = source.picUrl || source.mainImageUrl || '';
  const remoteSliderPicUrls = Array.isArray(source.sliderPicUrls)
    ? source.sliderPicUrls
    : (remotePicUrl ? [remotePicUrl] : []);
  const localPicUrl = yudaoImageUrl(source, remotePicUrl);
  const localSliderPicUrls = remoteSliderPicUrls.map((value) => yudaoImageUrl(source, value));
  const normalizedSkus = skus.map((sku, index) => ({
    ...sku,
    id: Number(sku.id ?? (Number(source.id) * 100 + index + 1)),
    spuId: Number(source.id),
    price: remotePriceYuan(sku.price),
    marketPrice: remotePriceYuan(sku.marketPrice ?? sku.price),
    salePrice: remotePriceYuan(sku.salePrice ?? sku.price),
    picUrl: yudaoImageUrl(source, sku.picUrl || remotePicUrl) || localPicUrl,
    properties: (Array.isArray(sku.properties) ? sku.properties : []).map((property, propertyIndex) => ({
      propertyId: Number(property.propertyId ?? (Number(source.id) * 10 + propertyIndex + 1)),
      propertyName: property.propertyName || property.name || String(property.propertyId || '规格'),
      valueId: Number(property.valueId ?? (Number(source.id) * 1000 + propertyIndex + 1)),
      valueName: property.valueName || property.value || '',
    })),
  }));
  const local = normalizeProduct({
    ...source,
    id: Number.isFinite(Number(source.id)) ? Number(source.id) : source.id,
    spuId: source.spuId || `spu_${source.id}`,
    spuNo: source.spuNo || `SPU-${source.id}`,
    introduction: source.introduction || source.description || '',
    description: source.description || source.introduction || '',
    price,
    originalPrice: marketPrice || price,
    marketPrice: marketPrice || price,
    sales: source.salesCount ?? source.sales_count ?? 0,
    salesNumber: source.salesCount ?? source.sales_count ?? 0,
    stock: source.stock ?? 0,
    specs,
    skus: normalizedSkus,
    picUrl: localPicUrl,
    sliderPicUrls: localSliderPicUrls,
    remoteSource: 'yudao',
    remoteHasSkus: normalizedSkus.length > 0,
    remotePicUrl,
    remoteSliderPicUrls,
    imageFallback: localPicUrl !== remotePicUrl,
  });
  return { ...local, skus: normalizedSkus };
}

async function yudaoCategoryList(req) {
  const cacheAge = Date.now() - yudaoCategoriesCacheAt;
  if (Array.isArray(yudaoCategoriesCache) && cacheAge < 30_000) return clone(yudaoCategoriesCache);
  try {
    const data = await yudaoRequest(req, 'product/category/list');
    if (!Array.isArray(data)) throw new Error('分类接口返回格式不正确');
    yudaoCategoriesCache = data.map((category) => ({
      ...category,
      id: Number(category.id),
      parentId: Number(category.parentId || 0),
      sort: Number(category.sort || 0),
      remotePicUrl: category.picUrl || '',
      picUrl: yudaoImageUrl(category, category.picUrl || ''),
    }));
    yudaoCategoriesCacheAt = Date.now();
    return clone(yudaoCategoriesCache);
  } catch (error) {
    yudaoLogError(error, 'product/category/list');
    if (!yudaoFallbackLocal) throw error;
    return clone(MINIAPP_CATEGORIES);
  }
}

async function yudaoProductPage(req, query = {}) {
  try {
    const data = await yudaoRequest(req, 'product/spu/page', query);
    const list = Array.isArray(data?.list) ? data.list.map(yudaoProductToLocal) : [];
    list.forEach((product) => {
      yudaoProductCache.set(String(product.id), product);
      if (product.spuId) yudaoProductCache.set(String(product.spuId), product);
    });
    return {
      list,
      total: Number(data?.total ?? list.length),
      current: Number(data?.pageNo ?? data?.current ?? query.pageNo ?? 1),
      pageNo: Number(data?.pageNo ?? data?.current ?? query.pageNo ?? 1),
      pageSize: Number(data?.pageSize ?? query.pageSize ?? list.length),
      pages: Number(data?.pages ?? Math.ceil(Number(data?.total ?? list.length) / Number(data?.pageSize ?? query.pageSize ?? 1))),
      remote: true,
    };
  } catch (error) {
    yudaoLogError(error, 'product/spu/page');
    if (!yudaoFallbackLocal) throw error;
    return null;
  }
}

async function yudaoProductListByIds(req, ids) {
  try {
    const data = await yudaoRequest(req, 'product/spu/list-by-ids', { ids: ids.join(',') });
    if (!Array.isArray(data)) throw new Error('商品列表接口返回格式不正确');
    // Older saved page layouts may still reference the retired local SPU IDs.
    // An empty remote result should use the local compatibility catalog rather
    // than making those existing cards silently disappear.
    if (ids.length && data.length === 0) return null;
    const list = data.map(yudaoProductToLocal);
    list.forEach((product) => {
      yudaoProductCache.set(String(product.id), product);
      if (product.spuId) yudaoProductCache.set(String(product.spuId), product);
    });
    return list;
  } catch (error) {
    yudaoLogError(error, 'product/spu/list-by-ids');
    if (!yudaoFallbackLocal) throw error;
    return null;
  }
}

async function yudaoProductDetail(req, idValue) {
  try {
    const data = await yudaoRequest(req, 'product/spu/get-detail', { id: idValue });
    if (!data || typeof data !== 'object') throw new Error('商品详情接口返回格式不正确');
    const product = yudaoProductToLocal(data);
    yudaoProductCache.set(String(product.id), product);
    if (product.spuId) yudaoProductCache.set(String(product.spuId), product);
    return product;
  } catch (error) {
    yudaoLogError(error, `product/spu/get-detail?id=${idValue}`);
    if (!yudaoFallbackLocal) throw error;
    return null;
  }
}

const canonicalProductBySpu = new Map(PRODUCT_CATALOG.map((product) => [product.spuId, product]));
const canonicalOrderByReference = new Map(
  DEMO_ORDERS.flatMap((order) => [[String(order.id), order], [String(order.no), order]]),
);

function canonicalProductFor(value = {}) {
  const source = value || {};
  const spuId = String(source.spuId || source.spu_id || source.productId || '').trim();
  const remoteId = String(source.id || source.spuId || '').trim();
  if (remoteId && yudaoProductCache.has(remoteId)) return yudaoProductCache.get(remoteId);
  if (spuId && canonicalProductBySpu.has(spuId)) return canonicalProductBySpu.get(spuId);
  const picUrl = String(source.picUrl || source.pic_url || '').toLowerCase();
  const name = String(source.name || source.spuName || source.spu_name || '').toLowerCase();
  return PRODUCT_CATALOG.find((product) =>
    picUrl.includes(product.picUrl.replace('/static/img/shop/goods/', '').replace('.png', '')) ||
    name.includes(String(product.name).toLowerCase()) ||
    String(product.keywords || []).toLowerCase().split(',').some((keyword) => keyword && name.includes(keyword)),
  );
}

function canonicalProductPayload(value = {}) {
  const cached = canonicalProductFor(value);
  const product = cached || (value?.remoteSource === 'yudao'
    ? (value.priceYuan !== undefined
      ? normalizeProduct({ ...value, price: value.priceYuan, originalPrice: value.originalPriceYuan ?? value.priceYuan })
      : yudaoProductToLocal(value))
    : (value?.id && value?.name && value?.categoryId ? normalizeProduct(value) : null));
  if (!product) return null;
  return {
    ...value,
    spuId: product.spuId,
    spuName: product.name,
    name: product.name,
    introduction: product.introduction,
    description: product.description,
    price: product.price,
    originalPrice: product.originalPrice,
    specs: clone(product.specs),
    sales: product.sales,
    salesNumber: product.salesNumber,
    coupon: product.coupon,
    picUrl: product.picUrl,
    imageTheme: product.imageTheme,
    // Remote Yudao SPUs do not always include optional fields such as
    // keywords. JSON-based clone(undefined) throws and turns product-card
    // sends into an opaque HTTP 500, so normalize the absent list here.
    keywords: clone(Array.isArray(product.keywords) ? product.keywords : []),
  };
}

function canonicalOrderPayload(value = {}) {
  const reference = String(value.id || value.no || value.orderId || '').trim();
  const knownOrder = canonicalOrderByReference.get(reference);
  if (knownOrder) return clone(knownOrder);
  const items = Array.isArray(value.items) ? value.items : [];
  const normalizedItems = items.map((item) => {
    const product = canonicalProductPayload(item);
    return product
      ? { ...item, ...product, id: item.id || `${value.id || value.no || 'order'}-item`, count: Number(item.count || 1), spec: item.spec || '' }
      : item;
  });
  return { ...value, items: normalizedItems };
}

function canonicalMessageContent(message) {
  const raw = typeof message.content === 'string'
    ? message.content
    : JSON.stringify(message.content || { text: message.text || '' });
  try {
    const value = JSON.parse(raw);
    if (Number(message.contentType) === 11) return JSON.stringify(canonicalOrderPayload(value));
    if (Number(message.contentType) === 10) {
      const product = canonicalProductPayload(value);
      return product ? JSON.stringify(product) : raw;
    }
    if (Number(message.contentType) === 2 && value?.picUrl) {
      return JSON.stringify({ ...value, picUrl: canonicalImageUrl(value.picUrl) });
    }
  } catch {
    // Keep non-JSON text messages intact.
  }
  return raw;
}

function productMatches(product, value) {
  const target = String(value ?? '').trim().toLowerCase();
  if (!target) return true;
  return [product.id, product.spuId, product.name, product.keyword, ...(product.keywords || [])]
    .some((candidate) => String(candidate ?? '').toLowerCase().includes(target));
}

function normalizeProduct(product) {
  const source = { ...product };
  const price = Number(source.price || 0);
  const originalPrice = Number(source.originalPrice || source.marketPrice || price);
  const specs = source.specs && typeof source.specs === 'object'
    ? source.specs
    : { 颜色: source.colors || [], 版本: source.storage || [] };
  const skuValues = [];
  Object.entries(specs).forEach(([name, values]) => {
    (Array.isArray(values) ? values : [values]).forEach((value) => skuValues.push({ name, valueName: String(value) }));
  });
  return {
    ...source,
    id: Number.isFinite(Number(source.id)) ? Number(source.id) : source.id,
    spuId: source.spuId || `spu_${source.id}`,
    spuNo: source.spuNo || source.spuId || `SPU-${source.id}`,
    introduction: source.introduction || source.description || '',
    description: source.description || source.introduction || '',
    picUrl: canonicalImageUrl(source.picUrl || source.mainImageUrl || ''),
    sliderPicUrls: (Array.isArray(source.sliderPicUrls)
      ? source.sliderPicUrls
      : [source.picUrl || source.mainImageUrl].filter(Boolean)
    ).map(canonicalImageUrl),
    price,
    originalPrice,
    marketPrice: originalPrice,
    salePrice: price,
    priceYuan: price,
    originalPriceYuan: originalPrice,
    sales: source.sales ?? source.soldCount ?? 0,
    stock: Number(source.stock ?? 0),
    specs,
    propertyList: Object.entries(specs).map(([name, values], index) => ({
      id: index + 1,
      name,
      values: (Array.isArray(values) ? values : [values]).map((value, valueIndex) => ({
        id: valueIndex + 1,
        name,
        valueName: String(value),
      })),
    })),
    skus: [{
      id: Number(source.id) * 1000 + 1,
      spuId: Number(source.id),
      name: Object.values(specs).flat().join(' / '),
      price,
      marketPrice: originalPrice,
      salePrice: price,
      stock: Number(source.stock ?? 0),
      picUrl: canonicalImageUrl(source.picUrl || ''),
      properties: skuValues,
    }],
  };
}

function productList() {
  const source = Array.isArray(db?.products) && db.products.length ? db.products : PRODUCT_CATALOG;
  const local = source.map(normalizeProduct);
  // Values in the remote cache are already normalized and retain the Yudao
  // SKU IDs. Re-normalizing them here would replace those IDs with local
  // synthetic SKUs and break cart/settlement lookups.
  const remote = [...new Map(
    [...yudaoProductCache.entries()]
      .map(([key, product]) => [String(product.id), product]),
  ).values()];
  if (!remote.length) return local;
  const remoteIds = new Set(remote.map((product) => String(product.id)));
  return [...remote, ...local.filter((product) => !remoteIds.has(String(product.id)))];
}

// The original Uni-App pages use the Yudao/Shopro app contract: prices are
// integer fen, category records are a flat parentId tree, and every SPU has
// SKU property IDs. Keep the shared JSON/admin/Agent catalog in yuan and
// adapt only app-api responses so other clients and stored data are unchanged.
const MINIAPP_CATEGORIES = [
  { id: 10, parentId: 0, name: '数码产品', picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png', sort: 1 },
  { id: 11, parentId: 10, name: '智能手机', picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png', sort: 1 },
  { id: 12, parentId: 10, name: '轻薄笔记本', picUrl: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png', sort: 2 },
  { id: 13, parentId: 10, name: '运动相机', picUrl: '/static/img/shop/goods/product-action-camera-kit.png', sort: 3 },
  { id: 20, parentId: 0, name: '影音配件', picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png', sort: 2 },
  { id: 21, parentId: 20, name: '无线耳机', picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png', sort: 1 },
];
const MINIAPP_CATEGORY_BY_PRODUCT_ID = new Map([
  [102, 11], // HUAWEI Mate 60 Pro
  [103, 12], // Lenovo Xiaoxin Pro 14
  [104, 13], // action camera kit
  [101, 21], // SONY WH-CH510
]);

function miniappPrice(priceYuan) {
  return Math.round((Number(priceYuan) || 0) * 100);
}

function miniappProduct(product, categories = MINIAPP_CATEGORIES) {
  const remoteSkuSource = product?.remoteHasSkus === true && Array.isArray(product.skus)
    ? product.skus
    : null;
  const source = normalizeProduct(product);
  const categoryFromProduct = Number(source.categoryId);
  const validChildCategory = categories.some(
    (category) => category.parentId !== 0 && category.id === categoryFromProduct,
  );
  const categoryId = validChildCategory
    ? categoryFromProduct
    : (MINIAPP_CATEGORY_BY_PRODUCT_ID.get(Number(source.id)) || categoryFromProduct || 0);
  const propertyDefinitions = Object.entries(source.specs || {}).map(([propertyName, rawValues], propertyIndex) => ({
    propertyId: Number(source.id) * 10 + propertyIndex + 1,
    propertyName,
    values: (Array.isArray(rawValues) ? rawValues : [rawValues])
      .filter((value) => value !== undefined && value !== null && String(value).trim())
      .map((value, valueIndex) => ({
        valueId: Number(source.id) * 1000 + propertyIndex * 100 + valueIndex + 1,
        valueName: String(value),
      })),
  })).filter((property) => property.values.length);

  let combinations = [[]];
  for (const property of propertyDefinitions) {
    combinations = combinations.flatMap((combination) => property.values.map((value) => [
      ...combination,
      {
        propertyId: property.propertyId,
        propertyName: property.propertyName,
        valueId: value.valueId,
        valueName: value.valueName,
      },
    ]));
  }
  if (!combinations.length) combinations = [[]];

  const totalStock = Math.max(0, Number(source.stock) || 0);
  const price = miniappPrice(source.price);
  const marketPrice = miniappPrice(source.originalPrice);
  const generatedSkus = combinations.map((properties, index) => ({
    id: Number(source.id) * 100 + index + 1,
    spuId: Number(source.id),
    name: properties.map((property) => property.valueName).join(' / '),
    price,
    salePrice: price,
    marketPrice,
    stock: Math.floor(totalStock / combinations.length) + (index < totalStock % combinations.length ? 1 : 0),
    picUrl: source.picUrl,
    properties,
  }));
  // Yudao detail responses include real SKU IDs/properties.  Preserve those
  // records when available so selecting a product from the mini-program still
  // points at the platform's SKU/stock data; list responses without SKU data
  // continue to use the deterministic local combination fallback above.
  const remoteSkus = remoteSkuSource?.length
    ? remoteSkuSource.map((sku, index) => ({
      id: Number(sku.id ?? (Number(source.id) * 100 + index + 1)),
      spuId: Number(source.id),
      name: sku.name || (sku.properties || []).map((property) => property.valueName).join(' / '),
      price: miniappPrice(sku.price),
      salePrice: miniappPrice(sku.salePrice ?? sku.price),
      marketPrice: miniappPrice(sku.marketPrice ?? sku.price),
      stock: Math.max(0, Number(sku.stock ?? 0)),
      picUrl: canonicalImageUrl(sku.picUrl || source.picUrl),
      properties: Array.isArray(sku.properties) ? sku.properties : [],
    }))
    : null;
  const skus = remoteSkus || generatedSkus;

  return {
    ...source,
    categoryId,
    deliveryTypes: [1],
    status: 1,
    price,
    originalPrice: marketPrice,
    salePrice: price,
    marketPrice,
    priceYuan: Number(source.price) || 0,
    originalPriceYuan: Number(source.originalPrice) || 0,
    salesCount: Number(source.salesNumber ?? source.sales_count ?? 0),
    propertyList: propertyDefinitions.map((property) => ({
      id: property.propertyId,
      name: property.propertyName,
      values: property.values.map((value) => ({ id: value.valueId, name: value.valueName, valueName: value.valueName })),
    })),
    skus,
  };
}

function miniappCategoryMatches(product, requestedCategoryId, categories = MINIAPP_CATEGORIES) {
  if (!requestedCategoryId) return true;
  const categoryId = Number(requestedCategoryId);
  const category = categories.find((item) => item.id === categoryId);
  const allowedIds = category?.parentId === 0
    ? categories.filter((item) => item.parentId === category.id).map((item) => item.id)
    : [categoryId];
  return allowedIds.includes(Number(product.categoryId));
}

function miniappSkuById(skuId) {
  const target = String(skuId ?? '').trim();
  if (!target) return null;
  for (const product of productList().map((item) => miniappProduct(item))) {
    const sku = product.skus.find((candidate) => String(candidate.id) === target);
    if (sku) return { product, sku };
  }
  return null;
}

function miniappDefaultAddress(user) {
  return {
    id: 1,
    name: user?.nickname || '\u5c0f\u7a0b\u5e8f\u7528\u6237',
    mobile: user?.mobile || '',
    areaName: '\u5e7f\u4e1c\u7701\u5e7f\u5dde\u5e02',
    detailAddress: '\u9ec4\u57d4\u533a\u4e91\u5c0f\u670d\u6570\u7801\u5546\u52a1\u4e2d\u5fc3',
    defaultStatus: true,
  };
}

function miniappOrderPayload(order) {
  const normalized = normalizeOrder(order);
  const items = normalized.items.map((item) => {
    const product = productList().find((candidate) => String(candidate.spuId) === String(item.spuId)) ||
      productList().find((candidate) => String(candidate.id) === String(item.spuId));
    const miniProduct = product ? miniappProduct(product) : null;
    const selectedSku = miniProduct?.skus.find((sku) => String(sku.id) === String(item.skuId)) ||
      miniProduct?.skus.find((sku) => item.spec && String(item.spec).split(/[·|]/).filter(Boolean).every((value) => sku.name.includes(value))) ||
      miniProduct?.skus[0];
    const storedPriceYuan = Number(item.price || miniProduct?.priceYuan || 0);
    return {
      ...item,
      spuId: miniProduct?.id || item.spuId,
      spuName: item.spuName || miniProduct?.name || '\u5546\u54c1',
      name: item.name || item.spuName || miniProduct?.name || '\u5546\u54c1',
      picUrl: canonicalImageUrl(item.picUrl || miniProduct?.picUrl || ''),
      price: miniappPrice(storedPriceYuan),
      count: Number(item.count || 1),
      properties: Array.isArray(item.properties) ? item.properties : (selectedSku?.properties || []),
      skuId: item.skuId || selectedSku?.id || null,
    };
  });
  const status = normalized.status;
  const buttons = status === 'unpaid' ? ['cancel', 'pay']
    : status === 'shipping' ? ['express']
      : status === 'receiving' ? ['confirm', 'express']
        : status === 'comment' ? ['comment']
          : status === 'cancelled' || status === 'expired' ? ['delete'] : [];
  return {
    ...normalized,
    items,
    productCount: items.reduce((total, item) => total + item.count, 0),
    buttons,
    payOrderId: status === 'unpaid' ? normalized.id : 0,
    address: normalized.receiver?.name ? {
      ...miniappDefaultAddress({ nickname: normalized.receiver.name, mobile: normalized.receiver.mobile }),
      detailAddress: normalized.receiver.address || normalized.receiver.detail || '',
    } : null,
  };
}

function miniappCartForUser(user) {
  const key = String(user?.id || 'u_demo');
  if (!miniappCartStore.has(key)) miniappCartStore.set(key, []);
  return miniappCartStore.get(key);
}

function miniappCartItem(user, skuId, count = 1) {
  const found = miniappSkuById(skuId);
  if (!found) return null;
  const list = miniappCartForUser(user);
  const existing = list.find((item) => String(item.skuId) === String(skuId));
  if (existing) existing.count += Math.max(1, Number(count) || 1);
  else list.push({ id: `cart-${user.id}-${skuId}`, skuId: Number(skuId), count: Math.max(1, Number(count) || 1), selected: true });
  return list.find((item) => String(item.skuId) === String(skuId));
}

function miniappCartResponse(user) {
  const validList = miniappCartForUser(user).map((item) => {
    const found = miniappSkuById(item.skuId);
    return {
      ...item,
      sku: found?.sku || {},
      spu: found?.product || {},
      picUrl: found?.product?.picUrl || found?.sku?.picUrl || '',
      spuName: found?.product?.name || '\u5546\u54c1',
    };
  });
  return { validList, invalidList: [] };
}

async function loadDb() {
  await fs.mkdir(dataDir, { recursive: true });
  await fs.mkdir(uploadDir, { recursive: true });
  try {
    db = JSON.parse(await fs.readFile(dataFile, 'utf8'));
  } catch {
    db = JSON.parse(JSON.stringify(seed));
    await saveDb();
  }
  db.agents = Array.isArray(db.agents) ? db.agents : [];
  db.users = Array.isArray(db.users) ? db.users : clone(seed.users || []);
  db.tickets = Array.isArray(db.tickets) ? db.tickets : [];
  db.orders = Array.isArray(db.orders) ? db.orders : [];
  if (!Array.isArray(db.products) || !db.products.length) {
    db.products = clone(PRODUCT_CATALOG);
  } else {
    for (const product of PRODUCT_CATALOG) {
      const index = db.products.findIndex((item) => String(item.spuId || item.id) === String(product.spuId));
      if (index < 0) db.products.push(clone(product));
      else db.products[index] = { ...product, ...db.products[index], specs: product.specs, colors: product.colors, storage: product.storage, picUrl: product.picUrl };
    }
  }
  // The local demo is intentionally limited to the four requested products.
  // Drop older placeholder rows instead of allowing them to leak back into
  // the mini-program, admin console, or desktop client.
  db.products = db.products.filter((product) => canonicalProductFor(product));
  // Remove the pre-integration placeholder order; the four orders below are
  // the canonical local records used by every client.
  db.orders = db.orders.filter((order) => order.id !== 'order_demo_1');
  // Upgrade an existing local db.json without deleting conversations or
  // tickets created during earlier tests.
  for (const demoOrder of DEMO_ORDERS) {
    const existing = db.orders.find((order) => order.id === demoOrder.id || order.no === demoOrder.no);
    if (!existing) db.orders.push(JSON.parse(JSON.stringify(demoOrder)));
  }
  // Rewrite legacy order items (including old SVG URLs and placeholder
  // products) to the canonical four-product records while preserving the
  // order/session history around them.
  db.orders.forEach((order) => {
    const canonical = canonicalOrderByReference.get(String(order.id || order.no));
    if (canonical) {
      const currentItems = Array.isArray(order.items) ? order.items : [];
      order.items = clone(canonical.items).map((item, index) => ({
        ...item,
        ...(currentItems[index] || {}),
        ...item,
        id: currentItems[index]?.id || item.id,
      }));
    } else {
      order.items = (order.items || []).map((item) => {
        const product = canonicalProductPayload(item);
        return product ? { ...item, ...product } : item;
      });
    }
  });
  db.sessions = db.sessions && typeof db.sessions === 'object' ? db.sessions : {};
  db.messages = db.messages && typeof db.messages === 'object' ? db.messages : {};
  db.xianyuOutbound = Array.isArray(db.xianyuOutbound) ? db.xianyuOutbound : [];
  const isDemoCustomer = (value) => String(value || '').trim() === '演示客户' || String(value || '').trim() === 'customer_demo';
  for (const [sessionId, session] of Object.entries(db.sessions)) {
    if (isDemoCustomer(session.customer) || isDemoCustomer(session.userId) || sessionId.startsWith('customer_demo')) {
      delete db.sessions[sessionId];
      delete db.messages[sessionId];
    }
  }
  db.users = db.users.filter((user) => !isDemoCustomer(user.nickname) && user.id !== 'customer_demo');
  db.tickets = db.tickets.filter((ticket) => {
    const session = db.sessions[ticket.sessionId];
    const demoTicket = isDemoCustomer(ticket.customer) ||
      isDemoCustomer(ticket.userId) ||
      isDemoCustomer(ticket.customerId) ||
      String(ticket.sessionId || '').startsWith('customer_demo');
    if (demoTicket) return false;
    const source = ticket.sourceChannel || ticket.source_channel || ticket.channel || session?.sourceChannel;
    const isMiniProgramTicket = source === 'wechat_miniapp' || source === '微信小程序';
    if (!isMiniProgramTicket) return true;
    const issue = classifyAfterSales([ticket.title, ticket.tag, ticket.categoryCode, ticket.description].filter(Boolean).join(' '));
    if (!ticket.handoff && !isHumanHandoffTicket(ticket)) return false;
    if (!issue) return false;
    ticket.handoff = true;
    ticket.serviceMode = 'human_handoff';
    ticket.service_mode = 'human_handoff';
    ticket.tag = issue.tag;
    ticket.categoryCode = issue.categoryCode;
    ticket.title = formatAfterSalesTitle(issue, ticket.orderId);
    return true;
  });
  for (const [sessionId, messages] of Object.entries(db.messages)) {
    if (!Array.isArray(messages)) continue;
    db.messages[sessionId] = messages
      .map((message) => ({ ...message, content: canonicalMessageContent(message) }))
      .filter((message) => {
        if (![10, 11].includes(Number(message.contentType))) return true;
        try {
          const value = JSON.parse(message.content);
          if (Number(message.contentType) === 10) return Boolean(canonicalProductFor(value));
          const reference = String(value.id || value.no || value.orderId || '').trim();
          if (canonicalOrderByReference.has(reference)) return true;
          return Array.isArray(value.items) && value.items.some((item) => canonicalProductFor(item));
        } catch {
          return false;
        }
      });
  }
  let fixedAgent = db.agents.find((agent) => agent.id === FIXED_HUMAN_AGENT_ID);
  if (!fixedAgent) {
    fixedAgent = { id: FIXED_HUMAN_AGENT_ID, name: FIXED_HUMAN_AGENT_NAME, role: '\u9ad8\u7ea7\u5ba2\u670d', status: '\u5728\u7ebf', group: '\u4e00\u7ec4', solved: 0, active: 0, satisfaction: '-', ai: 0, color: '#10b981' };
    db.agents.unshift(fixedAgent);
  } else {
    fixedAgent.name = FIXED_HUMAN_AGENT_NAME;
    fixedAgent.role = fixedAgent.role || '\u9ad8\u7ea7\u5ba2\u670d';
    fixedAgent.queue = FIXED_HUMAN_QUEUE;
  }
  for (const ticket of db.tickets) {
    if (isHumanHandoffTicket(ticket)) {
      ticket.handoff = true;
      ticket.serviceMode = 'human_handoff';
      ticket.service_mode = 'human_handoff';
      if (!ticket.assignmentSource && ticket.assigneeAgentId === FIXED_HUMAN_AGENT_ID && !isTicketProcessed(ticket)) {
        clearTicketAssignment(ticket);
      }
      if (isTicketProcessed(ticket)) {
        ticket.status = TICKET_STATUS_LABELS.PROCESSED;
        ticket.statusCode = 'PROCESSED';
      } else if (isTicketAssigned(ticket)) {
        ticket.status = TICKET_STATUS_LABELS.PENDING;
        ticket.statusCode = 'PENDING';
      } else {
        clearTicketAssignment(ticket);
        ticket.status = TICKET_STATUS_LABELS.PENDING_ASSIGNMENT;
        ticket.statusCode = 'PENDING_ASSIGNMENT';
      }
      syncTicketSession(ticket);
    }
  }
  await saveDb();
}
let writeQueue = Promise.resolve();
function saveDb() {
  writeQueue = writeQueue.then(() => fs.writeFile(dataFile, JSON.stringify(db, null, 2), 'utf8'));
  return writeQueue;
}

const json = (code, data, msg = '') => ({ code, data, msg });
const ok = (res, data = null) => send(res, 200, json(0, data));
const fail = (res, status, message, code = status) => send(res, status, json(code, null, message));
function send(res, status, body, headers = {}) {
  const payload = JSON.stringify(body);
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8', 'Access-Control-Allow-Origin': '*', 'Access-Control-Allow-Headers': 'Content-Type, Authorization, tenant-id, terminal, platform', 'Access-Control-Allow-Methods': 'GET,POST,PUT,PATCH,DELETE,OPTIONS', ...headers });
  res.end(payload);
}
function sendHtml(res, html) {
  res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store', 'Access-Control-Allow-Origin': '*' });
  res.end(html);
}

const MIME_TYPES = {
  '.avif': 'image/avif',
  '.bmp': 'image/bmp',
  '.gif': 'image/gif',
  '.jpeg': 'image/jpeg',
  '.jpg': 'image/jpeg',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
  '.webp': 'image/webp',
};

function safeUploadName(name = '') {
  const extension = path.extname(String(name)).toLowerCase();
  return `${Date.now()}-${crypto.randomUUID().replaceAll('-', '').slice(0, 12)}${MIME_TYPES[extension] ? extension : '.bin'}`;
}

async function readMultipartUpload(req) {
  const contentType = String(req.headers['content-type'] || '');
  const boundaryMatch = contentType.match(/boundary=(?:"([^"]+)"|([^;]+))/i);
  if (!boundaryMatch) throw new Error('上传请求缺少 multipart boundary');
  const boundaryText = (boundaryMatch[1] || boundaryMatch[2] || '').trim();
  const boundary = Buffer.from(`--${boundaryText}`);
  const chunks = [];
  let total = 0;
  await new Promise((resolve, reject) => {
    req.on('data', (chunk) => {
      total += chunk.length;
      if (total > 12 * 1024 * 1024) {
        reject(new Error('图片不能超过 12MB'));
        req.destroy();
        return;
      }
      chunks.push(Buffer.from(chunk));
    });
    req.on('end', resolve);
    req.on('error', reject);
  });
  const raw = Buffer.concat(chunks);
  const headerSeparator = Buffer.from('\r\n\r\n');
  let cursor = 0;
  let filePart = null;
  while (cursor < raw.length) {
    const partStart = raw.indexOf(boundary, cursor);
    if (partStart < 0) break;
    let headerStart = partStart + boundary.length;
    if (raw.subarray(headerStart, headerStart + 2).toString() === '--') break;
    if (raw.subarray(headerStart, headerStart + 2).toString() === '\r\n') headerStart += 2;
    const headerEnd = raw.indexOf(headerSeparator, headerStart);
    if (headerEnd < 0) break;
    const headers = raw.subarray(headerStart, headerEnd).toString('utf8');
    const dispositionLine = headers.match(/Content-Disposition:\s*([^\r\n]+)/i)?.[1] || '';
    const fieldName = dispositionLine.match(/\bname="([^"]*)"/i)?.[1] || '';
    const filename = dispositionLine.match(/\bfilename="([^"]*)"/i)?.[1];
    const filenameStar = dispositionLine.match(/\bfilename\*=UTF-8''([^;\r\n]+)/i)?.[1];
    const nextBoundary = raw.indexOf(boundary, headerEnd + headerSeparator.length);
    if (nextBoundary < 0) break;
    let dataEnd = nextBoundary;
    if (raw.subarray(dataEnd - 2, dataEnd).toString() === '\r\n') dataEnd -= 2;
    if (filename !== undefined || filenameStar || fieldName === 'file') {
      const contentTypeMatch = headers.match(/Content-Type:\s*([^\r\n]+)/i);
      filePart = {
        data: raw.subarray(headerEnd + headerSeparator.length, dataEnd),
        originalName: filenameStar
          ? decodeURIComponent(filenameStar)
          : filename || 'upload',
        mime: String(contentTypeMatch?.[1] || '').trim().toLowerCase(),
      };
      break;
    }
    cursor = nextBoundary;
  }

  if (!filePart) throw new Error('上传内容中没有名为 file 的图片');
  const { data, originalName } = filePart;
  const mime = filePart.mime;
  if (!data.length) throw new Error('没有收到图片内容');
  const mimeExtensions = {
    'image/avif': '.avif',
    'image/bmp': '.bmp',
    'image/gif': '.gif',
    'image/jpeg': '.jpg',
    'image/png': '.png',
    'image/svg+xml': '.svg',
    'image/webp': '.webp',
  };
  const providedExtension = path.extname(originalName).toLowerCase();
  const extension = MIME_TYPES[providedExtension]
    ? providedExtension
    : mimeExtensions[mime] || '';
  if (!extension) throw new Error('仅支持 JPG、PNG、GIF、WEBP、AVIF、BMP 或 SVG 图片');
  const fileName = safeUploadName(`upload${extension}`);
  const filePath = path.join(uploadDir, fileName);
  await fs.writeFile(filePath, data);
  return { fileName, filePath, mime: MIME_TYPES[extension] };
}

async function sendStaticFile(res, filePath, fallbackType = 'application/octet-stream') {
  try {
    const stat = await fs.stat(filePath);
    if (!stat.isFile()) return false;
    const extension = path.extname(filePath).toLowerCase();
    const payload = await fs.readFile(filePath);
    res.writeHead(200, {
      'Content-Type': MIME_TYPES[extension] || fallbackType,
      'Content-Length': payload.length,
      'Cache-Control': 'public, max-age=86400',
      'Access-Control-Allow-Origin': '*',
    });
    res.end(payload);
    return true;
  } catch (error) {
    if (error?.code === 'ENOENT') return false;
    throw error;
  }
}
function parseBody(req) {
  return new Promise((resolve, reject) => {
    let raw = '';
    req.on('data', (chunk) => { raw += chunk; if (raw.length > 2_000_000) reject(new Error('request too large')); });
    req.on('end', () => { if (!raw) return resolve({}); try { resolve(JSON.parse(raw)); } catch { resolve({}); } });
    req.on('error', reject);
  });
}
function authUser(req) {
  const value = req.headers.authorization || '';
  if (!value) return null;
  const token = value.replace(/^Bearer\s+/i, '');
  return db.users.find((user) => user.token === token) || db.admins.find((admin) => admin.token === token) || null;
}
function tokenFor(subject) {
  const raw = `${subject.id}:${Date.now()}:${tokenSecret}`;
  return crypto.createHash('sha256').update(raw).digest('hex');
}
function normalizeTicket(ticket) {
  const ageMs = Date.now() - new Date(ticket.updatedAt || ticket.createdAt || Date.now()).getTime();
  const age = ageMs < 60_000 ? '刚刚' : ageMs < 3_600_000 ? `${Math.max(1, Math.floor(ageMs / 60_000))}分钟前` : `${Math.floor(ageMs / 3_600_000)}小时前`;
  const conversationMessages = ticket.sessionId ? (db.messages[ticket.sessionId] || []) : (ticket.messages || []);
  const lastMessage = conversationMessages[conversationMessages.length - 1];
  const code = ticketStatusCode(ticket.statusCode || ticket.status, isTicketAssigned(ticket) ? 'PENDING' : 'PENDING_ASSIGNMENT');
  const owner = isTicketAssigned(ticket) ? (ticket.owner || ticket.assignee) : '\u672a\u5206\u914d';
  return {
    ...ticket,
    id: ticket.ticketNo || ticket.id,
    internalId: ticket.id,
    age,
    owner,
    assignee: isTicketAssigned(ticket) ? (ticket.assignee || owner) : null,
    assigneeAgentId: ticket.assigneeAgentId || null,
    status: TICKET_STATUS_LABELS[code],
    statusCode: code,
    sessionHumanMode: Boolean(db.sessions[ticket.sessionId]?.humanMode),
    lastMessageText: lastMessage ? getMessageText(lastMessage) : '',
    lastSenderType: lastMessage?.senderType || '',
    lastSenderName: lastMessage?.senderName || '',
    messages: undefined,
  };
}
function normalizeMessage(message) {
  return { id: message.id, senderType: message.senderType === 'member' ? 1 : message.senderType === 'system' ? 3 : 2, senderName: message.senderName || (message.senderType === 'member' ? '客户' : message.senderType === 'system' ? '系统' : message.ai ? 'AI 客服' : '客服'), contentType: message.contentType || 1, content: canonicalMessageContent(message), createTime: new Date(message.createTime || Date.now()).getTime(), traceId: message.traceId || undefined };
}
function unreadMemberMessageCount(session, messages) {
  const list = Array.isArray(messages) ? messages : [];
  const cursorId = String(session?.lastReadMessageId || '');
  let startIndex = 0;
  if (cursorId) {
    const cursorIndex = list.findIndex((message) => String(message.id) === cursorId);
    startIndex = cursorIndex >= 0 ? cursorIndex + 1 : list.length;
  } else {
    const lastAgentIndex = list.findLastIndex((message) => message.senderType === 'agent');
    startIndex = lastAgentIndex + 1;
  }
  return list.slice(startIndex).filter((message) => message.senderType === 'member').length;
}
function normalizeConversation(session) {
  const messages = db.messages[session.id] || [];
  const lastMessage = messages[messages.length - 1];
  const ticket = db.tickets.find((item) => item.sessionId === session.id && isHumanAfterSalesTicket(item));
  const ticketCode = ticket ? ticketStatusCode(ticket.statusCode || ticket.status, isTicketAssigned(ticket) ? 'PENDING' : 'PENDING_ASSIGNMENT') : null;
  const assignedToAgent = Boolean(ticket && isTicketAssigned(ticket) && ticketCode !== 'PROCESSED');
  const ageMs = Date.now() - new Date(session.updatedAt || session.createdAt || Date.now()).getTime();
  const age = ageMs < 60_000 ? '刚刚' : ageMs < 3_600_000 ? Math.max(1, Math.floor(ageMs / 60_000)) + '分钟前' : Math.floor(ageMs / 3_600_000) + '小时前';
  return {
    id: session.id,
    sessionId: session.id,
    userId: session.userId,
    customer: session.customer || db.users.find((user) => user.id === session.userId)?.nickname || '小程序客户',
    sourceChannel: session.sourceChannel || 'wechat_miniapp',
    channel: session.sourceChannel === 'wechat_miniapp' ? '微信小程序' : session.sourceChannel === 'xianyu' ? '闲鱼' : (session.sourceChannel || '桌面客服'),
    storeId: session.storeId || null,
    status: ticketCode === 'PROCESSED' ? 'resolved' : session.status || 'active',
    sessionHumanMode: assignedToAgent,
    ticketStatus: ticketCode ? TICKET_STATUS_LABELS[ticketCode] : null,
    ticketStatusCode: ticketCode,
    assignee: ticket && isTicketAssigned(ticket) ? ticket.assignee : null,
    assigneeAgentId: ticket?.assigneeAgentId || null,
    topic: ticket?.tag || session.topic || '客户咨询',
    tag: ticket?.tag || session.topic || '客户咨询',
    ticketId: ticket?.id || null,
    ticketNo: ticket?.ticketNo || null,
    orderId: session.orderId || ticket?.orderId || (/^ORD/i.test(session.id) ? session.id : ''),
    lastMessageText: lastMessage ? getMessageText(lastMessage) : '',
    lastSenderType: lastMessage?.senderType || '',
    lastSenderName: lastMessage?.senderName || '',
    unreadCount: unreadMemberMessageCount(session, messages),
    age,
    updatedAt: session.updatedAt || session.createdAt || now(),
  };
}
function appendSupportMessage(sessionId, body) {
  const session = db.sessions[sessionId];
  const contentType = Number(body.contentType || body.content_type || 1);
  if (![1, 10].includes(contentType)) return null;
  let content;
  if (contentType === 10) {
    let productValue = body.product || body.content || {};
    if (typeof productValue === 'string') {
      try { productValue = JSON.parse(productValue); } catch { return null; }
    }
    const product = canonicalProductPayload(productValue);
    if (!product) return null;
    content = JSON.stringify(product);
  } else {
    const text = String(body.text || body.content || '').trim();
    if (!text) return null;
    content = JSON.stringify({ text });
  }
  const senderName = body.senderName || '管理员';
  const isAiReply = body.ai === true || String(senderName).startsWith('AI');
  const message = { id: id('msg'), senderType: 'agent', senderName, contentType, content, createTime: now(), userId: session.userId || null, ai: isAiReply };
  db.messages[sessionId] = db.messages[sessionId] || [];
  db.messages[sessionId].push(message);
  if (!isAiReply) {
    session.humanMode = true;
    session.status = 'human_serving';
  }
  session.updatedAt = now();
  const ticket = db.tickets.find((item) => item.sessionId === sessionId);
  if (ticket) {
    ticket.updatedAt = now();
    syncTicketSession(ticket);
  }
  if (session.sourceChannel === 'xianyu' && contentType === 1) {
    enqueueXianyuOutbound({
      storeId: session.storeId,
      sessionId,
      cid: session.platformConversationId,
      receiverId: session.platformCustomerId,
      text: JSON.parse(content).text,
      sourceMessageId: message.id,
    });
  }
  return message;
}
function getMessageText(message) {
  const content = message?.content;
  if (typeof content !== 'string') return '';
  try {
    const value = JSON.parse(content);
    if (typeof value?.text === 'string') return value.text;
    if (Number(message?.contentType) === 2) return '客户上传了一张图片凭证';
    if (Number(message?.contentType) === 11) {
      const orderNo = value?.no || value?.orderNo || value?.id;
      const itemName = value?.items?.[0]?.name || value?.items?.[0]?.spuName;
      return orderNo ? `客户发送订单 ${orderNo}${itemName ? ` · ${itemName}` : ''}` : '客户发送了订单信息';
    }
    if (Number(message?.contentType) === 10) {
      const productName = value?.spuName || value?.name;
      return productName ? `\u5546\u54c1\u63a8\u8350\uff1a${productName}` : '\u5546\u54c1\u63a8\u8350';
    }
    return '';
  } catch {
    return content;
  }
}

const ORDER_STATUS_LABELS = {
  unpaid: '\u5f85\u4ed8\u6b3e',
  shipping: '\u5f85\u53d1\u8d27',
  receiving: '\u5f85\u6536\u8d27',
  comment: '\u5f85\u8bc4\u4ef7',
  completed: '\u5df2\u5b8c\u6210',
  cancelled: '\u5df2\u53d6\u6d88',
  expired: '\u5df2\u5173\u95ed',
  'after-sale': '\u9000\u6b3e/\u552e\u540e',
};

function normalizeOrderStatus(value) {
  const raw = String(value || '').trim().toLowerCase();
  if (Object.prototype.hasOwnProperty.call(ORDER_STATUS_LABELS, raw)) return raw;
  if (['shipped', 'delivered', '待收货', '已发货', 'transporting'].includes(raw)) return raw === 'delivered' ? 'completed' : 'receiving';
  if (['paid', '待发货', '备货中', 'processing'].includes(raw)) return 'shipping';
  if (['cancel', 'closed', '已关闭'].includes(raw)) return raw === 'closed' || raw === '已关闭' ? 'expired' : 'cancelled';
  return 'shipping';
}

function orderBelongsToCustomer(order, customerId) {
  if (!customerId) return true;
  const expected = String(customerId);
  return [order.userId, order.user_id, order.customerId, order.customer_id].filter(Boolean).map(String).includes(expected);
}

function normalizeOrder(order) {
  const receiver = order.receiver || order.address || {};
  const items = Array.isArray(order.items) ? order.items.map((item) => ({
    ...item,
    id: String(item.id || `${order.id}-item`),
    name: item.name || item.spuName || '\u5546\u54c1',
    spuName: item.spuName || item.name || '\u5546\u54c1',
    price: Number(item.price ?? 0),
    count: Number(item.count || 1),
    picUrl: canonicalImageUrl(item.picUrl || ''),
  })) : [];
  const total = Number(order.total ?? (Number(order.payPrice || 0) / 100));
  return {
    ...order,
    id: String(order.id || order.no),
    no: String(order.no || order.id),
    status: normalizeOrderStatus(order.status),
    statusLabel: ORDER_STATUS_LABELS[normalizeOrderStatus(order.status)],
    total,
    payPrice: Number(order.payPrice ?? Math.round(total * 100)),
    subtotal: Number(order.subtotal ?? total),
    shipping: Number(order.shipping ?? 0),
    couponDiscount: Number(order.couponDiscount ?? 0),
    items,
    address: {
      name: receiver.name || '',
      mobile: receiver.mobile || '',
      detail: receiver.detail || receiver.address || '',
    },
    receiver: { ...receiver },
  };
}

function orderForAgent(order) {
  const normalized = normalizeOrder(order);
  const items = normalized.items.map((item) => {
    const product = canonicalProductPayload(item);
    return product
      ? {
          ...item,
          ...product,
          // Keep the actual ordered quantity and selected SKU while exposing
          // the canonical catalog details used by the desktop order card.
          count: item.count,
          price: item.price || product.price,
          spec: item.spec || '',
          picUrl: canonicalImageUrl(item.picUrl || product.picUrl || ''),
        }
      : item;
  });
  const item = items[0] || {};
  const status = normalized.status === 'receiving' ? '\u5df2\u53d1\u8d27' :
    normalized.status === 'completed' ? '\u5df2\u5b8c\u6210' :
    normalized.status === 'unpaid' ? '\u5f85\u652f\u4ed8' : '\u5907\u8d27\u4e2d';
  return {
    found: true,
    order_id: normalized.no,
    order_no: normalized.no,
    customer_id: order.customerId || 'customer_demo',
    product: item.name || item.spuName || '\u5546\u54c1',
    amount: normalized.total,
    status,
    tracking_no: order.trackingNo || '',
    logistics: order.logistics || ORDER_STATUS_LABELS[normalized.status],
    after_sales: normalized.status === 'completed' ? '\u53ef\u7533\u8bf7\u552e\u540e' : '\u53ef\u8054\u7cfb\u5ba2\u670d\u5904\u7406',
    items,
  };
}

function findOrder(reference, customerId = '') {
  const ref = String(reference || '').trim();
  return db.orders.find((order) => (order.id === ref || order.no === ref) && orderBelongsToCustomer(order, customerId));
}

function customerOrders(customerId = '') {
  return db.orders.filter((order) => orderBelongsToCustomer(order, customerId)).sort((a, b) => new Date(b.createdAt || 0) - new Date(a.createdAt || 0));
}
function ensureSession(sessionId, user, source = 'wechat_miniapp') {
  const session = db.sessions[sessionId] || {
    id: sessionId,
    userId: user.id,
    customer: user.nickname || '小程序用户',
    sourceChannel: source,
    status: 'active',
    humanMode: false,
    createdAt: now(),
  };
  if (session.userId !== user.id) return null;
  session.updatedAt = now();
  db.sessions[sessionId] = session;
  return session;
}

function xianyuSessionId(storeId, customerId, cid = '') {
  const store = String(storeId || 'xianyu-main').trim() || 'xianyu-main';
  const customer = String(customerId || cid || 'buyer').trim() || 'buyer';
  const conversation = String(cid || customer).trim() || customer;
  return `xianyu-${store}-${customer}-${conversation}`.replace(/[^a-zA-Z0-9_-]/g, '_');
}

function enqueueXianyuOutbound({ storeId, sessionId, cid, receiverId, text, sourceMessageId = '' }) {
  const content = String(text || '').trim();
  if (!content) return null;
  const duplicate = db.xianyuOutbound.find((item) =>
    item.status === 'pending' && item.sessionId === sessionId && item.sourceMessageId && item.sourceMessageId === sourceMessageId);
  if (duplicate) return duplicate;
  const item = {
    id: id('xyout'),
    storeId: String(storeId || 'xianyu-main'),
    sessionId,
    cid: String(cid || ''),
    receiverId: String(receiverId || ''),
    text: content,
    sourceMessageId: String(sourceMessageId || ''),
    status: 'pending',
    attempts: 0,
    createdAt: now(),
    updatedAt: now(),
  };
  db.xianyuOutbound.push(item);
  return item;
}

function xianyuMessageUser(body = {}) {
  const idValue = String(body.customerId || body.customer_id || body.sendUserId || body.send_user_id || body.userId || body.cid || 'xianyu-buyer');
  const nickname = String(body.customerName || body.customer_name || body.sendUserName || body.send_user_name || body.userName || '闲鱼买家');
  return { id: idValue, nickname, avatar: body.avatar || '' };
}
function recentCustomerContext(sessionId, currentText = '') {
  const previous = (db.messages[sessionId] || [])
    .filter((message) => message.senderType === 'member')
    .slice(-12)
    .map((message) => getMessageText(message))
    .filter(Boolean);
  if (currentText && previous[previous.length - 1] !== currentText) previous.push(currentText);
  return previous.join(' ');
}
function ensureAfterSalesTicket(sessionId, user, text, orderId = '', agentTicketId = '') {
  const issue = classifyAfterSales(text);
  if (!issue) return null;
  let ticket = db.tickets.find((item) => item.sessionId === sessionId);
  if (!ticket && agentTicketId) ticket = db.tickets.find((item) => item.id === agentTicketId || item.ticketNo === agentTicketId || item.agentTicketId === agentTicketId);
  const timestamp = now();
  if (!ticket) {
    ticket = { id: id('ticket'), ticketNo: ticketNo(), sessionId, userId: user.id, customer: user.nickname || '小程序用户', createdAt: timestamp, messages: [] };
    db.tickets.unshift(ticket);
  }
  const wasAssigned = isTicketAssigned(ticket);
  const previousOwner = ticket.owner;
  const previousAssignee = ticket.assignee;
  const previousAssigneeAgentId = ticket.assigneeAgentId;
  Object.assign(ticket, {
    title: formatAfterSalesTitle(issue, orderId || ticket.orderId),
    description: text,
    agentTicketId: agentTicketId || ticket.agentTicketId || null,
    sessionId,
    userId: user.id,
    customerId: user.id,
    customer: user.nickname || ticket.customer || '小程序用户',
    orderId: orderId || ticket.orderId || null,
    tag: issue.tag,
    categoryCode: issue.categoryCode,
    priority: '高',
    priorityCode: 'HIGH',
    status: wasAssigned && !isTicketProcessed(ticket) ? '待处理' : isTicketProcessed(ticket) ? '已处理' : '待分配',
    statusCode: wasAssigned && !isTicketProcessed(ticket) ? 'PENDING' : isTicketProcessed(ticket) ? 'PROCESSED' : 'PENDING_ASSIGNMENT',
    owner: wasAssigned ? previousOwner : '未分配',
    assignee: wasAssigned ? previousAssignee : null,
    assigneeAgentId: wasAssigned ? previousAssigneeAgentId : null,
    queue: FIXED_HUMAN_QUEUE,
    serviceMode: 'human_handoff',
    service_mode: 'human_handoff',
    handoff: true,
    channel: session.sourceChannel === 'xianyu' ? '闲鱼' : '微信小程序',
    sourceChannel: session.sourceChannel || 'wechat_miniapp',
    updatedAt: timestamp,
  });
  return ticket;
}
async function runAgentForCustomerMessage({ sessionId, user, text, orderId, sourceChannel = 'wechat_miniapp' }) {
  if (!text.trim() || db.sessions[sessionId]?.humanMode) return { status: db.sessions[sessionId]?.humanMode ? 'human_handoff' : 'skipped' };
  let ticket = null;
  try {
    const response = await fetch(`${agentApiBaseUrl}/demo/v1/messages`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', ...(agentServiceToken ? { Authorization: `Bearer ${agentServiceToken}` } : {}) },
      // Local development uses the shared demo identity; a configured service token carries the real customer ID.
      body: JSON.stringify({ channel: sourceChannel, conversation_id: sessionId, customer_id: agentServiceToken ? user.id : 'customer_demo', order_id: orderId || '', text }),
      signal: AbortSignal.timeout(20_000),
    });
    if (!response.ok) throw new Error(`Agent API returned ${response.status}`);
    const result = await response.json();
    const outbound = typeof result?.outbound_message?.content === 'string' ? result.outbound_message.content.trim() : '';
    const traceId = result?.trace_id || '';
    const products = Array.isArray(result?.outbound_message?.products) ? result.outbound_message.products : [];
    const productMessages = products
      .map((product) => {
        const spuId = String(product?.spu_id || product?.spuId || '').trim();
        const spuName = String(product?.spu_name || product?.spuName || product?.name || '').trim();
        const canonical = canonicalProductFor({ spuId, name: spuName, picUrl: product?.pic_url || product?.picUrl });
        if (!canonical) return null;
        const content = {
          ...canonical,
          spuId: canonical.spuId,
          spuName: canonical.name,
          name: canonical.name,
        };
        return { id: id('msg'), senderType: 'agent', senderName: 'AI \u5ba2\u670d', ai: true, traceId, contentType: 10, content: JSON.stringify(content), createTime: now(), userId: user.id };
      })
      .filter(Boolean);
    const succeeded = result.status === 'succeeded';
    const hasReply = succeeded && (Boolean(outbound) || productMessages.length > 0);
    if (hasReply) {
      db.messages[sessionId] = db.messages[sessionId] || [];
      if (outbound) {
        const replyMessage = { id: id('msg'), senderType: 'agent', senderName: 'AI \u5ba2\u670d', ai: true, traceId, contentType: 1, content: JSON.stringify({ text: outbound }), createTime: now(), userId: user.id };
        db.messages[sessionId].push(replyMessage);
        if (sourceChannel === 'xianyu') {
          const session = db.sessions[sessionId];
          enqueueXianyuOutbound({ storeId: session.storeId, sessionId, cid: session.platformConversationId, receiverId: session.platformCustomerId, text: outbound, sourceMessageId: replyMessage.id });
        }
      }
      db.messages[sessionId].push(...productMessages);
      db.sessions[sessionId].status = 'ai_serving';
      return { status: 'succeeded', traceId, productCount: productMessages.length };
    }
    const handoff = result.status === 'handoff_requested' || result.status === 'guardrail_blocked' || result.status === 'failed' || !hasReply;
    if (handoff) {
      db.sessions[sessionId].humanMode = true;
      db.sessions[sessionId].status = 'waiting';
      db.messages[sessionId] = db.messages[sessionId] || [];
      const agentTicketId = result?.metadata?.ticket?.ticket_id || result?.ticket?.ticket_id || '';
      ticket = ensureAfterSalesTicket(sessionId, user, recentCustomerContext(sessionId, text), orderId, agentTicketId);
      if (ticket) {
        if (agentTicketId) ticket.agentTicketId = agentTicketId;
      }
      const note = result.handoff?.summary || '\u5df2\u4e3a\u60a8\u8f6c\u63a5\u4eba\u5de5\u5ba2\u670d\uff0c\u8bf7\u7a0d\u5019\u3002';
      const handoffText = sourceChannel === 'xianyu'
        ? '\u5df2\u4e3a\u60a8\u8f6c\u63a5\u5e97\u94fa\u4eba\u5de5\u5ba2\u670d\uff0c\u8bf7\u7a0d\u5019\uff0c\u5e97\u94fa\u5ba2\u670d\u4f1a\u5c3d\u5feb\u56de\u590d\u60a8\u3002'
        : `\u5df2\u8f6c\u63a5\u4eba\u5de5\u5ba2\u670d\uff1a${note}`;
      const handoffMessage = { id: id('msg'), senderType: 'system', senderName: '\u7cfb\u7edf', contentType: 5, content: JSON.stringify({ text: handoffText }), createTime: now(), userId: user.id };
      db.messages[sessionId].push(handoffMessage);
      if (sourceChannel === 'xianyu') {
        const session = db.sessions[sessionId];
        enqueueXianyuOutbound({ storeId: session.storeId, sessionId, cid: session.platformConversationId, receiverId: session.platformCustomerId, text: handoffText, sourceMessageId: handoffMessage.id });
      }
    }
    if (ticket) ticket.updatedAt = now();
    return { status: result.status || 'no_reply', traceId };
  } catch (error) {
    console.warn(`[shared-backend] Agent unavailable for ${sessionId}: ${error.message}`);
    db.sessions[sessionId].humanMode = true;
    db.sessions[sessionId].status = 'waiting';
    db.messages[sessionId] = db.messages[sessionId] || [];
    ticket = ensureAfterSalesTicket(sessionId, user, recentCustomerContext(sessionId, text), orderId);
    const unavailableText = sourceChannel === 'xianyu'
      ? '\u667a\u80fd\u5ba2\u670d\u6682\u65f6\u4e0d\u53ef\u7528\uff0c\u5df2\u4e3a\u60a8\u8f6c\u63a5\u5e97\u94fa\u4eba\u5de5\u5ba2\u670d\uff0c\u8bf7\u7a0d\u5019。'
      : '\u667a\u80fd\u5ba2\u670d\u6682\u65f6\u4e0d\u53ef\u7528\uff0c\u5df2\u8f6c\u63a5\u5ba2\u670d\u5c0f\u6167\u5904\u7406\u3002';
    const unavailableMessage = { id: id('msg'), senderType: 'system', senderName: '\u7cfb\u7edf', contentType: 5, content: JSON.stringify({ text: unavailableText }), createTime: now(), userId: user.id };
    db.messages[sessionId].push(unavailableMessage);
    if (sourceChannel === 'xianyu') {
      const session = db.sessions[sessionId];
      enqueueXianyuOutbound({ storeId: session.storeId, sessionId, cid: session.platformConversationId, receiverId: session.platformCustomerId, text: unavailableText, sourceMessageId: unavailableMessage.id });
    }
    if (ticket) ticket.updatedAt = now();
    return { status: 'unavailable', assignee: null };
  }
}

function sourceChannelIsXianyuProductQuestion(text) {
  const value = String(text || '').trim();
  if (!value) return false;
  return ['商品', '尺码', '码数', '码', '偏小', '偏大', '库存', '有没有', '多少钱', '价格', '材质', '颜色', '成色', '型号', '规格', '鞋子', '靴子', '衣服'].some((keyword) => value.includes(keyword));
}
function dashboard() {
  const tickets = db.tickets;
  const processed = tickets.filter((t) => ticketStatusCode(t.statusCode || t.status, 'PENDING_ASSIGNMENT') === 'PROCESSED').length;
  const pending = tickets.filter((t) => ticketStatusCode(t.statusCode || t.status, 'PENDING_ASSIGNMENT') === 'PENDING').length;
  const pendingAssignment = tickets.filter((t) => ticketStatusCode(t.statusCode || t.status, 'PENDING_ASSIGNMENT') === 'PENDING_ASSIGNMENT').length;
  return { totalSessions: 1284 + db.messagesCount || 1284, aiResolutionRate: 73.4, averageResolutionMinutes: 4.2, satisfaction: 4.8, ticketTotal: tickets.length, pendingAssignment, processing: pending, pending, resolved: processed, processed, slaOverdue: 0, volume: [['周一', 98, 142, 28], ['周二', 112, 168, 34], ['周三', 104, 155, 22], ['周四', 131, 189, 41], ['周五', 148, 201, 29], ['周六', 62, 87, 15], ['周日', 51, 73, 12]] };
}
async function route(req, res) {
  if (req.method === 'OPTIONS') return send(res, 204, '');
  const requestUrl = new URL(req.url, `http://${req.headers.host || 'localhost'}`);
  const pathname = requestUrl.pathname.replace(/\/+/g, '/').replace(/\/$/, '') || '/';
  const parts = pathname.split('/').filter(Boolean);
  if (pathname.startsWith('/uploads/') && req.method === 'GET') {
    const fileName = path.basename(decodeURIComponent(pathname.slice('/uploads/'.length)));
    if (await sendStaticFile(res, path.join(uploadDir, fileName))) return;
    return fail(res, 404, '文件不存在', 404);
  }
  if (pathname.startsWith('/static/') && req.method === 'GET') {
    const relative = pathname.slice('/static/'.length).replaceAll('/', path.sep);
    const roots = [miniStaticRoot, packagedStaticRoot];
    for (const root of roots) {
      const filePath = path.resolve(root, relative);
      if (!filePath.startsWith(path.resolve(root) + path.sep)) return fail(res, 403, '非法文件路径', 403);
      if (await sendStaticFile(res, filePath)) return;
    }
    return fail(res, 404, '静态资源不存在', 404);
  }
  let body = {};
  if (pathname === '/app-api/infra/file/upload' && req.method === 'POST') {
    try {
      body = await readMultipartUpload(req);
    } catch (error) {
      return fail(res, 400, error?.message || '图片上传失败', 400);
    }
  } else if (['POST', 'PUT', 'PATCH'].includes(req.method)) {
    body = await parseBody(req);
  }

  if (pathname === '/health') return ok(res, { service: 'smart-support-shared-backend', status: 'ok', time: now(), storage: 'json' });
  if (pathname === '/') return ok(res, {
    service: 'smart-support-shared-backend',
    status: 'ok',
    health: '/health',
    message: '这是共享 API 服务，请访问管理端或小程序 H5 页面。',
    frontends: {
      admin: 'http://127.0.0.1:5173/',
      miniProgramH5: 'http://127.0.0.1:5174/',
    },
  });
  if (pathname === '/customer-chat.html' || pathname === '/customer-chat') {
    return sendHtml(res, await fs.readFile(path.join(__dirname, 'customer-chat.html'), 'utf8'));
  }
  if (parts[0] === 'api' && parts[1] === 'agent') return agentRoute(req, res, parts.slice(2), requestUrl, body);
  if (parts[0] === 'api') return adminRoute(req, res, parts.slice(1), requestUrl, body);
  if (parts[0] === 'app-api') return appRoute(req, res, parts.slice(1), requestUrl, body);
  return fail(res, 404, '接口不存在', 404);
}

// Python Agent business tools can use the same local order/ticket store when
// BUSINESS_API_BASE_URL points at this server.  Responses intentionally match
// the existing Agent demo contracts so the desktop client needs no changes.
async function agentRoute(req, res, parts, url, body) {
  const [resource, item, sub] = parts;
  const customerId = String(url.searchParams.get('customer_id') || body.customer_id || body.customerId || 'customer_demo');
  if (resource === 'orders') {
    if (item === 'current' && req.method === 'GET') {
      const current = customerOrders(customerId).find((order) => !['unpaid', 'cancelled', 'expired'].includes(normalizeOrderStatus(order.status))) || customerOrders(customerId)[0];
      return ok(res, current ? orderForAgent(current) : { found: false, customer_id: customerId, message: '\u5f53\u524d\u5ba2\u6237\u6ca1\u6709\u8ba2\u5355' });
    }
    if (item && req.method === 'GET') {
      const order = findOrder(item, customerId);
      return ok(res, order ? orderForAgent(order) : { found: false, order_id: item, message: '\u672a\u627e\u5230\u5f53\u524d\u5ba2\u6237\u7684\u8ba2\u5355' });
    }
  }
  if (resource === 'customers' && item && req.method === 'GET') {
    if (sub === 'timeline') {
      const orders = customerOrders(item).map(orderForAgent);
      const tickets = db.tickets.filter((ticket) => String(ticket.userId || ticket.customerId || '') === String(item) || (item === 'customer_demo' && String(ticket.userId || '') === 'u_demo'));
      return ok(res, { customer_id: item, orders, tickets, items: [...orders, ...tickets] });
    }
    const user = db.users.find((candidate) => candidate.id === item || candidate.customerId === item || (item === 'customer_demo' && candidate.id === 'u_demo'));
    return ok(res, { found: Boolean(user), customer_id: item, display_name: user?.nickname || '\u6f14\u793a\u5ba2\u6237', vip_level: user?.level || '\u666e\u901a', order_count: customerOrders(item).length, service_status: '\u6b63\u5e38' });
  }
  if (resource === 'knowledge' && item === 'search' && req.method === 'GET') return ok(res, { query: url.searchParams.get('query') || url.searchParams.get('q') || '', hits: [] });
  if (resource === 'tickets' && !item) {
    if (req.method === 'GET') {
      const matchesCustomer = (ticket) => String(ticket.userId || ticket.customerId || '') === customerId ||
        (customerId === 'customer_demo' && String(ticket.userId || ticket.customerId || '') === 'u_demo');
      return ok(res, { items: db.tickets.filter(matchesCustomer) });
    }
    if (req.method === 'POST') {
      const handoff = body.handoff === true || body.service_mode === 'human_handoff' || body.serviceMode === 'human_handoff';
      const issueText = [body.title, body.category, body.description].filter(Boolean).join(' ');
      const issue = classifyAfterSales(issueText);
      if (!handoff || !issue) return ok(res, { created: false, skipped: true, reason: 'only_human_after_sales_tickets_are_stored' });
      const conversationRef = String(body.conversation_id || body.sessionId || '');
      const isMiniProgram = conversationRef.startsWith('customer_demo:');
      const sessionId = isMiniProgram ? conversationRef.slice('customer_demo:'.length) : conversationRef;
      const externalCustomerId = body.customer_id || body.userId || customerId;
      const customer = externalCustomerId === 'customer_demo'
        ? db.users.find((user) => user.id === 'u_demo')
        : db.users.find((user) => user.id === externalCustomerId);
      const userId = customer?.id || externalCustomerId;
      const orderId = body.order_id || body.orderId || null;
      let ticket = db.tickets.find((candidate) => candidate.sessionId === sessionId && candidate.sourceChannel === (isMiniProgram ? 'wechat_miniapp' : 'desktop'));
      if (!ticket) {
        ticket = { id: id('ticket'), ticketNo: ticketNo(), createdAt: now(), messages: [] };
        db.tickets.unshift(ticket);
      }
      const wasAssigned = isTicketAssigned(ticket);
      const wasProcessed = isTicketProcessed(ticket);
      const existingOwner = ticket.owner;
      const existingAssignee = ticket.assignee;
      const existingAssigneeAgentId = ticket.assigneeAgentId;
      Object.assign(ticket, {
        title: formatAfterSalesTitle(issue, orderId),
        description: body.description || issue.title,
        customer: body.customer || body.customer_name || customer?.nickname || '小程序客户',
        userId,
        customerId: userId,
        sessionId: sessionId || null,
        orderId,
        tag: issue.tag,
        categoryCode: issue.categoryCode,
        priority: body.priority || 'high',
        priorityCode: String(body.priority || 'HIGH').toUpperCase(),
        status: wasProcessed ? '已处理' : wasAssigned ? '待处理' : '待分配',
        statusCode: wasProcessed ? 'PROCESSED' : wasAssigned ? 'PENDING' : 'PENDING_ASSIGNMENT',
        owner: wasAssigned ? existingOwner : '未分配',
        assignee: wasAssigned ? existingAssignee : null,
        assigneeAgentId: wasAssigned ? existingAssigneeAgentId : null,
        queue: FIXED_HUMAN_QUEUE,
        serviceMode: 'human_handoff',
        service_mode: 'human_handoff',
        handoff: true,
        channel: isMiniProgram ? '微信小程序' : '桌面客服',
        sourceChannel: isMiniProgram ? 'wechat_miniapp' : 'desktop',
        updatedAt: now(),
      });
      await saveDb();
      return ok(res, { ticket_id: ticket.ticketNo, ...ticket });
    }
  }
  if (resource === 'tickets' && item && sub && req.method === 'POST') {
    const ticket = db.tickets.find((candidate) => candidate.id === item || candidate.ticketNo === item);
    if (!ticket) return ok(res, { updated: false, ticket_id: item, message: '\u672a\u627e\u5230\u5de5\u5355' });
    if (sub === 'assign') {
      const assigned = assignTicketToAgent(ticket, body.assignee || body.owner, body.assigneeAgentId || body.assignee_agent_id);
      if (!assigned) return fail(res, 422, '\u672a\u627e\u5230\u6307\u5b9a\u5ba2\u670d', 422);
      syncTicketSession(ticket);
    }
    if (sub === 'status') {
      const code = ticketStatusCode(body.statusCode || body.status, ticket.statusCode || 'PENDING_ASSIGNMENT');
      if (code === 'PROCESSED' && !isTicketAssigned(ticket)) return fail(res, 409, '\u5de5\u5355\u8fd8\u672a\u5206\u914d\uff0c\u4e0d\u80fd\u76f4\u63a5\u6807\u8bb0\u5df2\u5904\u7406', 409);
      ticket.statusCode = code;
      ticket.status = TICKET_STATUS_LABELS[code];
      syncTicketSession(ticket);
    }
    ticket.updatedAt = now(); await saveDb(); return ok(res, { updated: true, ...ticket });
  }
  if (req.method === 'POST') return ok(res, { accepted: true, status: 'pending_manual_review', ...body });
  return ok(res, {});
}

async function adminRoute(req, res, parts, url, body) {
  const [resource, item, sub] = parts;
  if (resource === 'xianyu') {
    if (item === 'status' && req.method === 'POST') {
      const storeId = String(body.storeId || body.store_id || 'xianyu-main');
      db.xianyuBridgeStatus[storeId] = {
        ...(db.xianyuBridgeStatus?.[storeId] || {}),
        ...(body.connected ? { lastSeen: now(), error: '' } : { error: String(body.error || '闲鱼桥接未连接') }),
      };
      await saveDb();
      return ok(res, db.xianyuBridgeStatus[storeId]);
    }
    if (item === 'status' && req.method === 'GET') {
      const storeId = url.searchParams.get('storeId') || 'xianyu-main';
      const pending = db.xianyuOutbound.filter((entry) => entry.storeId === storeId && entry.status === 'pending').length;
      const sessions = Object.values(db.sessions).filter((session) => session.sourceChannel === 'xianyu' && session.storeId === storeId).length;
      const lastSeen = db.xianyuBridgeStatus?.[storeId]?.lastSeen || '';
      const bridgeError = String(db.xianyuBridgeStatus?.[storeId]?.error || '');
      const connected = Boolean(lastSeen && Date.now() - new Date(lastSeen).getTime() < 30_000);
      return ok(res, { storeId, connected, configured: true, pending, sessions, lastSeen, error: bridgeError, message: connected ? '闲鱼桥接已连接' : (bridgeError || '等待闲鱼桥接进程连接') });
    }
    if (item === 'inbound' && req.method === 'POST') {
      const rawText = String(body.text || body.message || body.content || '').trim();
      const itemContext = body.itemContext && typeof body.itemContext === 'object' ? {
        itemId: String(body.itemContext.itemId || body.itemContext.item_id || '').trim(),
        title: String(body.itemContext.title || body.itemContext.itemTitle || body.itemContext.item_name || '').trim(),
        price: body.itemContext.price ?? '',
        imageUrl: String(body.itemContext.imageUrl || body.itemContext.image_url || '').trim(),
      } : {};
      const hasItemContext = Boolean(itemContext.itemId || itemContext.title);
      if (!rawText && !hasItemContext) return fail(res, 400, '闲鱼消息内容不能为空', 400);
      const text = rawText || '我想咨询这个商品';
      const storeId = String(body.storeId || body.store_id || 'xianyu-main');
      const cid = String(body.cid || body.conversationId || body.conversation_id || '');
      const user = xianyuMessageUser(body);
      const sessionId = String(body.sessionId || xianyuSessionId(storeId, user.id, cid));
      const session = db.sessions[sessionId] || {
        id: sessionId,
        userId: user.id,
        customer: user.nickname,
        sourceChannel: 'xianyu',
        storeId,
        platform: 'xianyu',
        platformConversationId: cid,
        platformCustomerId: user.id,
        status: 'active',
        humanMode: false,
        createdAt: now(),
      };
      session.customer = user.nickname || session.customer;
      session.platformConversationId = cid || session.platformConversationId || '';
      session.platformCustomerId = user.id || session.platformCustomerId || '';
      if (body.autoReply !== false && session.sourceChannel === 'xianyu') {
        session.humanMode = false;
        if (session.status === 'waiting' || session.status === 'human_serving') session.status = 'active';
      }
      if (hasItemContext) session.xianyuItem = { ...session.xianyuItem, ...itemContext, updatedAt: now() };
      session.updatedAt = now();
      db.sessions[sessionId] = session;
      db.messages[sessionId] = db.messages[sessionId] || [];
      const externalMessageId = String(body.messageId || body.message_id || body.msgId || '');
      if (externalMessageId && db.messages[sessionId].some((message) => message.externalMessageId === externalMessageId)) {
        return ok(res, { accepted: true, duplicate: true, sessionId });
      }
      const message = {
        id: id('msg'),
        externalMessageId: externalMessageId || null,
        senderType: 'member',
        senderName: user.nickname,
        contentType: 1,
        content: JSON.stringify({
          text: hasItemContext && itemContext.title ? `${text} · 商品：${itemContext.title}` : text,
          ...(hasItemContext ? { itemContext } : {}),
        }),
        createTime: body.createTime || now(),
        userId: user.id,
      };
      db.messages[sessionId].push(message);
      await saveDb();
      if (body.autoReply !== false) {
        const productQuestion = sourceChannelIsXianyuProductQuestion(text);
        const agentText = (hasItemContext || productQuestion)
          ? `[闲鱼商品咨询] 请围绕买家当前点击的闲鱼在售商品回答，只依据已提供的闲鱼商品信息，不得推荐其他商城商品。商品：${itemContext.title || itemContext.itemId || '当前会话商品'}${itemContext.price ? `，当前页面价格：${itemContext.price}` : ''}。当前未取得商品规格和库存数据；涉及尺码、颜色或库存时，不得猜测有货或无货，请说明无法从当前商品数据核验，并请买家查看商品页面的可选规格或等待人工确认。买家问题：${text}`
          : text;
        void runAgentForCustomerMessage({ sessionId, user, text: agentText, orderId: String(body.orderId || ''), sourceChannel: 'xianyu' })
          .then(() => saveDb())
          .catch((error) => console.error(`[shared-backend] Xianyu Agent reply persistence failed: ${error.message}`));
      }
      return ok(res, { accepted: true, sessionId, message: normalizeMessage(message), agent_status: body.autoReply === false ? 'disabled' : 'queued' });
    }
    if (item === 'outbound' && req.method === 'GET') {
      const storeId = url.searchParams.get('storeId') || 'xianyu-main';
      db.xianyuBridgeStatus = db.xianyuBridgeStatus && typeof db.xianyuBridgeStatus === 'object' ? db.xianyuBridgeStatus : {};
      db.xianyuBridgeStatus[storeId] = { ...(db.xianyuBridgeStatus?.[storeId] || {}), lastSeen: now(), error: '' };
      const list = db.xianyuOutbound
        .filter((entry) => entry.storeId === storeId && entry.status === 'pending')
        .sort((left, right) => new Date(left.createdAt) - new Date(right.createdAt))
        .slice(0, 50);
      for (const entry of list) { entry.attempts = Number(entry.attempts || 0) + 1; entry.updatedAt = now(); }
      await saveDb();
      return ok(res, { list, total: list.length });
    }
    if (item === 'outbound' && sub && parts[3] === 'ack' && req.method === 'POST') {
      const entry = db.xianyuOutbound.find((candidate) => candidate.id === decodeURIComponent(sub));
      if (!entry) return fail(res, 404, '闲鱼出站消息不存在', 404);
      entry.status = body.success === false ? 'pending' : 'sent';
      entry.error = body.error || '';
      entry.sentAt = entry.status === 'sent' ? now() : null;
      entry.updatedAt = now();
      await saveDb();
      return ok(res, entry);
    }
    return fail(res, 404, '闲鱼接口不存在', 404);
  }
  if (resource === 'auth' && item === 'login' && req.method === 'POST') {
    const admin = db.admins.find((x) => x.username === body.username && x.password === body.password);
    if (!admin) return fail(res, 401, '账号或密码错误', 401);
    admin.token = tokenFor(admin); admin.lastLoginAt = now(); await saveDb();
    return ok(res, { accessToken: admin.token, refreshToken: admin.token, user: { id: admin.id, name: admin.displayName, role: admin.role } });
  }
  if (resource === 'dashboard' && item === 'analytics' && req.method === 'GET') return ok(res, dashboard());
  if (resource === 'orders' && !item && req.method === 'GET') {
    const status = url.searchParams.get('status');
    const query = (url.searchParams.get('query') || '').trim().toLowerCase();
    const list = db.orders
      .map(normalizeOrder)
      .filter((order) => (!status || status === '\u5168\u90e8' || order.status === status || order.statusLabel === status) && (!query || `${order.no}${order.id}${order.customerId}${order.receiver?.name}${order.items?.map((item) => item.name).join('')}`.toLowerCase().includes(query)));
    return ok(res, { list, total: list.length, page: 1, pageSize: list.length });
  }
  if (resource === 'orders' && item) {
    const order = db.orders.find((candidate) => candidate.id === item || candidate.no === item);
    if (!order) return fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
    if (req.method === 'GET') return ok(res, normalizeOrder(order));
    if (req.method === 'PATCH' || req.method === 'PUT') {
      if (body.status) order.status = normalizeOrderStatus(body.status);
      if (body.receiver) order.receiver = { ...order.receiver, ...body.receiver };
      order.updatedAt = now(); await saveDb(); return ok(res, normalizeOrder(order));
    }
  }
  if (resource === 'products' && !item && req.method === 'GET') {
    const query = url.searchParams.get('query') || url.searchParams.get('keyword') || '';
    const remotePage = await yudaoProductPage(req, {
      pageNo: 1,
      pageSize: Math.min(100, Math.max(1, Number(url.searchParams.get('pageSize') || 100))),
      keyword: query,
      name: query,
    });
    if (remotePage) {
      const list = remotePage.list.filter((product) => productMatches(product, query));
      return ok(res, { list, total: remotePage.total, page: 1, pageSize: list.length, remote: true });
    }
    const list = productList().filter((product) => productMatches(product, query));
    return ok(res, { list, total: list.length, page: 1, pageSize: list.length, remote: false });
  }
  if (resource === 'products' && item && req.method === 'GET') {
    const remoteProduct = await yudaoProductDetail(req, item);
    if (remoteProduct) return ok(res, remoteProduct);
    const product = productList().find((candidate) => String(candidate.id) === String(item) || candidate.spuId === item);
    return product ? ok(res, product) : fail(res, 404, '商品不存在', 404);
  }
  if (resource === 'support' && item === 'conversations' && !sub && req.method === 'GET') {
    const sourceChannel = url.searchParams.get('sourceChannel');
    const storeId = url.searchParams.get('storeId');
    const list = Object.values(db.sessions)
      .filter((session) => (!sourceChannel || session.sourceChannel === sourceChannel) && (!storeId || session.storeId === storeId))
      .sort((left, right) => new Date(right.updatedAt || right.createdAt || 0) - new Date(left.updatedAt || left.createdAt || 0))
      .map(normalizeConversation);
    return ok(res, { list, total: list.length });
  }
  if (resource === 'support' && item === 'conversations' && sub) {
    const sessionId = decodeURIComponent(sub);
    const session = db.sessions[sessionId];
    if (!session) return fail(res, 404, '客服会话不存在', 404);
    if (req.method === 'GET') {
      return ok(res, { ...normalizeConversation(session), messages: (db.messages[sessionId] || []).map(normalizeMessage) });
    }
    if (req.method === 'POST' && parts[3] === 'read') {
      const messages = db.messages[sessionId] || [];
      const requestedId = String(body.throughMessageId || '').trim();
      let requestedIndex = messages.length - 1;
      if (requestedId) {
        requestedIndex = messages.findIndex((message) => String(message.id) === requestedId);
        if (requestedIndex < 0) return fail(res, 409, '已读位置对应的消息不存在，请刷新会话后重试', 409);
      }
      const currentIndex = messages.findIndex((message) => String(message.id) === String(session.lastReadMessageId || ''));
      const readIndex = Math.max(currentIndex, requestedIndex);
      if (readIndex >= 0) session.lastReadMessageId = messages[readIndex].id;
      await saveDb();
      return ok(res, normalizeConversation(session));
    }
    if (req.method === 'PATCH' || req.method === 'PUT') {
      const requestedStatus = String(body.statusCode || body.status || '').trim();
      const relatedTickets = db.tickets.filter((item) => item.sessionId === sessionId && isHumanAfterSalesTicket(item));
      if (['PROCESSED', 'RESOLVED', 'CLOSED', '已处理', '已解决', '已关闭'].includes(requestedStatus) && relatedTickets.some((ticket) => !isTicketAssigned(ticket))) {
        return fail(res, 409, '未分配的工单不能直接标记为已处理', 409);
      }
      const statusMap = { PROCESSED: 'resolved', RESOLVED: 'resolved', CLOSED: 'resolved', PENDING_ASSIGNMENT: 'waiting', PENDING: 'human_serving', IN_PROGRESS: 'human_serving', '已处理': 'resolved', '已解决': 'resolved', '已关闭': 'resolved', '待分配': 'waiting', '待处理': 'human_serving', '处理中': 'human_serving' };
      session.status = statusMap[requestedStatus] || requestedStatus || session.status;
      if (session.status === 'resolved' || session.status === 'closed') {
        session.humanMode = false;
        for (const ticket of db.tickets.filter((item) => item.sessionId === sessionId)) {
          ticket.status = TICKET_STATUS_LABELS.PROCESSED;
          ticket.statusCode = 'PROCESSED';
          syncTicketSession(ticket);
          ticket.updatedAt = now();
        }
      }
      session.updatedAt = now();
      await saveDb();
      return ok(res, normalizeConversation(session));
    }
    if (req.method === 'DELETE') {
      if (!['resolved', 'closed', '已解决', '已关闭'].includes(String(session.status || '').toLowerCase())) return fail(res, 409, '只有已处理的会话可以删除', 409);
      const relatedTickets = db.tickets.filter((ticket) => ticket.sessionId === sessionId);
      const activeTicket = relatedTickets.find((ticket) => !isTicketProcessed(ticket));
      if (activeTicket) return fail(res, 409, '关联工单尚未解决，请先完成工单', 409);
      for (const ticket of relatedTickets) db.auditLogs.push({ id: id('audit'), action: 'ticket.delete', targetId: ticket.id, createTime: now() });
      db.tickets = db.tickets.filter((ticket) => ticket.sessionId !== sessionId);
      delete db.messages[sessionId];
      delete db.sessions[sessionId];
      await saveDb();
      return ok(res, { deleted: true, sessionId });
    }
    if (req.method === 'POST' && parts[3] === 'messages') {
      const message = appendSupportMessage(sessionId, body);
      if (!message) return fail(res, 400, '回复内容不能为空', 400);
      await saveDb();
      return ok(res, normalizeMessage(message));
    }
  }
  if (resource === 'support' && item === 'tickets' && parts.length === 2) {
    if (req.method === 'GET') {
      const status = url.searchParams.get('status'); const priority = url.searchParams.get('priority'); const sourceChannel = url.searchParams.get('sourceChannel'); const query = (url.searchParams.get('query') || '').trim().toLowerCase();
      const list = db.tickets.filter((ticket) => {
        const miniProgramTicket = ticket.sourceChannel === 'wechat_miniapp' || ticket.channel === '微信小程序';
        const searchable = String(ticket.ticketNo || '') + String(ticket.title || '') + String(ticket.customer || '') + String(ticket.tag || '');
        const normalizedStatus = ticketStatusLabel(ticket.statusCode || ticket.status, isTicketAssigned(ticket) ? 'PENDING' : 'PENDING_ASSIGNMENT');
        return (!miniProgramTicket || isHumanAfterSalesTicket(ticket)) &&
          (!status || status === '全部' || normalizedStatus === status || ticketStatusCode(status) === ticketStatusCode(ticket.statusCode || ticket.status, isTicketAssigned(ticket) ? 'PENDING' : 'PENDING_ASSIGNMENT')) &&
          (!priority || priority === '全部' || ticket.priority === priority || ticket.priorityCode === priority) &&
          (!sourceChannel || ticket.sourceChannel === sourceChannel) &&
          (!query || searchable.toLowerCase().includes(query));
      }).map(normalizeTicket);
      return ok(res, { list, total: list.length, page: 1, pageSize: list.length });
    }
    if (req.method === 'POST') {
      const requestedQueue = body.queue || body.queueName || '\u4f20\u7edf\u961f\u5217';
      const serviceMode = body.serviceMode || body.service_mode || (body.handoff === true ? 'human_handoff' : 'semi_auto_ticket');
      const handoff = body.handoff === true || serviceMode === 'human_handoff' || requestedQueue === FIXED_HUMAN_QUEUE || requestedQueue === '\u4eba\u5de5\u5ba2\u670d\u961f' || body.owner === FIXED_HUMAN_AGENT_NAME || body.assignee === FIXED_HUMAN_AGENT_NAME;
      const ticket = {
        id: id('ticket'),
        ticketNo: body.ticketNo || body.ticket_no || ticketNo(),
        title: body.title || '\u65b0\u5efa\u5ba2\u6237\u5de5\u5355',
        description: body.description || '',
        customer: body.customer || body.customerName || '\u672a\u767b\u5f55\u5ba2\u6237',
        userId: body.userId || body.user_id || null,
        sessionId: body.sessionId || body.session_id || null,
        orderId: body.orderId || body.order_id || null,
        sourceRef: body.sourceRef || body.source_ref || null,
        agentTicketId: body.agentTicketId || body.agent_ticket_id || null,
        tag: body.tag || '\u53cd\u9988',
        categoryCode: body.categoryCode || body.category_code || 'FEEDBACK',
        priority: body.priority || '\u4e2d',
        priorityCode: body.priorityCode || body.priority_code || 'MEDIUM',
        status: body.status || '\u5f85\u5206\u914d',
        statusCode: ticketStatusCode(body.statusCode || body.status_code || body.status, 'PENDING_ASSIGNMENT'),
        owner: '\u672a\u5206\u914d',
        assignee: null,
        assigneeAgentId: null,
        queue: requestedQueue,
        serviceMode,
        service_mode: serviceMode,
        handoff,
        channel: body.channel || '\u7ba1\u7406\u7aef',
        sourceChannel: body.sourceChannel || body.source_channel || 'admin',
        createdAt: now(),
        updatedAt: now(),
        messages: [],
      };
      const existingTicket = db.tickets.find((candidate) =>
        (ticket.sessionId && candidate.sessionId === ticket.sessionId && candidate.sourceChannel === ticket.sourceChannel && candidate.categoryCode === ticket.categoryCode) ||
        (ticket.agentTicketId && (candidate.ticketNo === ticket.agentTicketId || candidate.id === ticket.agentTicketId || candidate.agentTicketId === ticket.agentTicketId)));
      if (existingTicket) {
        const existingWasAssigned = isTicketAssigned(existingTicket);
        const existingWasProcessed = isTicketProcessed(existingTicket);
        const previousAssignment = { owner: existingTicket.owner, assignee: existingTicket.assignee, assigneeAgentId: existingTicket.assigneeAgentId, assignedAt: existingTicket.assignedAt, assignmentSource: existingTicket.assignmentSource };
        for (const [key, value] of Object.entries(ticket)) {
          if (!['id', 'ticketNo', 'createdAt', 'messages', 'owner', 'assignee', 'assigneeAgentId', 'assignedAt', 'assignmentSource', 'status', 'statusCode'].includes(key)) existingTicket[key] = value;
        }
        Object.assign(existingTicket, previousAssignment);
        existingTicket.agentTicketId = ticket.agentTicketId || existingTicket.agentTicketId;
        if (body.assignee || body.owner || body.assigneeAgentId || body.assignee_agent_id) {
          if (!assignTicketToAgent(existingTicket, body.assignee || body.owner, body.assigneeAgentId || body.assignee_agent_id)) return fail(res, 422, '\u672a\u627e\u5230\u6307\u5b9a\u5ba2\u670d', 422);
          existingTicket.assignmentSource = 'admin';
        } else if (existingWasProcessed) {
          existingTicket.status = TICKET_STATUS_LABELS.PROCESSED;
          existingTicket.statusCode = 'PROCESSED';
        } else if (existingWasAssigned) {
          existingTicket.status = TICKET_STATUS_LABELS.PENDING;
          existingTicket.statusCode = 'PENDING';
        } else {
          clearTicketAssignment(existingTicket);
          existingTicket.status = TICKET_STATUS_LABELS.PENDING_ASSIGNMENT;
          existingTicket.statusCode = 'PENDING_ASSIGNMENT';
        }
        syncTicketSession(existingTicket);
        existingTicket.updatedAt = now();
        db.auditLogs.push({ id: id('audit'), action: 'ticket.update', targetId: existingTicket.id, to: body, createTime: now() });
        await saveDb();
        return ok(res, normalizeTicket(existingTicket));
      }
      if (body.assignee || body.owner || body.assigneeAgentId || body.assignee_agent_id) {
        if (!assignTicketToAgent(ticket, body.assignee || body.owner, body.assigneeAgentId || body.assignee_agent_id)) return fail(res, 422, '\u672a\u627e\u5230\u6307\u5b9a\u5ba2\u670d', 422);
      }
      if (handoff && ticket.sessionId && db.sessions[ticket.sessionId]) {
        syncTicketSession(ticket);
      }
      db.tickets.unshift(ticket); db.auditLogs.push({ id: id('audit'), action: 'ticket.create', targetId: ticket.id, createTime: now() }); await saveDb();
      return ok(res, normalizeTicket(ticket));
    }
  }
  if (resource === 'support' && item === 'tickets' && sub) {
    const ticket = db.tickets.find((x) => x.id === sub || x.ticketNo === sub);
    if (!ticket) return fail(res, 404, '工单不存在', 404);
    if (req.method === 'GET') {
      const conversationMessages = ticket.sessionId ? (db.messages[ticket.sessionId] || []) : [];
      const messages = conversationMessages.length ? conversationMessages : (ticket.messages || []);
      return ok(res, { ...normalizeTicket(ticket), session: ticket.sessionId ? db.sessions[ticket.sessionId] || null : null, messages: messages.map(normalizeMessage) });
    }
    if (req.method === 'DELETE') {
      if (!isTicketProcessed(ticket)) {
        return fail(res, 409, '只有已处理的工单可以删除', 409);
      }
      if (ticket.sessionId) {
        delete db.messages[ticket.sessionId];
        delete db.sessions[ticket.sessionId];
      }
      db.tickets = db.tickets.filter((candidate) => candidate.id !== ticket.id);
      db.auditLogs.push({ id: id('audit'), action: 'ticket.delete', targetId: ticket.id, createTime: now() });
      await saveDb();
      return ok(res, { deleted: true, ticketId: ticket.ticketNo || ticket.id });
    }
    if (req.method === 'PATCH' || req.method === 'PUT') {
      const previous = { status: ticket.status, priority: ticket.priority, owner: ticket.owner };
      const hasAssignment = body.assignee !== undefined || body.owner !== undefined || body.assigneeAgentId !== undefined || body.assignee_agent_id !== undefined;
      if (hasAssignment) {
        const requestedAssignee = body.assignee !== undefined ? body.assignee : body.owner;
        const assigned = assignTicketToAgent(ticket, requestedAssignee, body.assigneeAgentId || body.assignee_agent_id);
        if (!assigned && requestedAssignee) return fail(res, 422, '\u672a\u627e\u5230\u6307\u5b9a\u5ba2\u670d', 422);
        if (!isTicketAssigned(ticket) && !isTicketProcessed(ticket)) {
          ticket.status = TICKET_STATUS_LABELS.PENDING_ASSIGNMENT;
          ticket.statusCode = 'PENDING_ASSIGNMENT';
        }
        if (isTicketAssigned(ticket)) ticket.assignmentSource = 'admin';
      }
      if (body.statusCode || body.status) {
        const requestedCode = ticketStatusCode(body.statusCode || body.status, ticket.statusCode || (isTicketAssigned(ticket) ? 'PENDING' : 'PENDING_ASSIGNMENT'));
        if (requestedCode === 'PENDING' && !isTicketAssigned(ticket)) return fail(res, 409, '\u5de5\u5355\u8fd8\u672a\u5206\u914d\uff0c\u4e0d\u80fd\u8fdb\u5165\u5f85\u5904\u7406', 409);
        if (requestedCode === 'PROCESSED' && !isTicketAssigned(ticket)) return fail(res, 409, '\u5de5\u5355\u8fd8\u672a\u5206\u914d\uff0c\u4e0d\u80fd\u76f4\u63a5\u6807\u8bb0\u5df2\u5904\u7406', 409);
        ticket.statusCode = requestedCode;
        ticket.status = TICKET_STATUS_LABELS[requestedCode];
      }
      if (body.priorityCode) { ticket.priorityCode = body.priorityCode; ticket.priority = ({ LOW: '低', MEDIUM: '中', HIGH: '高', URGENT: '紧急' })[body.priorityCode] || body.priorityCode; }
      if (body.priority) { ticket.priority = body.priority; ticket.priorityCode = ({ 低: 'LOW', 中: 'MEDIUM', 高: 'HIGH', 紧急: 'URGENT' })[body.priority] || body.priority; }
      if (body.queue !== undefined) ticket.queue = body.queue;
      if (body.serviceMode !== undefined || body.service_mode !== undefined) {
        ticket.serviceMode = body.serviceMode || body.service_mode;
        ticket.service_mode = ticket.serviceMode;
      }
      if (body.agentTicketId !== undefined || body.agent_ticket_id !== undefined) ticket.agentTicketId = body.agentTicketId || body.agent_ticket_id;
      if (body.resolution !== undefined) ticket.resolution = body.resolution;
      if (body.resolutionReason !== undefined || body.resolution_reason !== undefined) ticket.resolutionReason = body.resolutionReason || body.resolution_reason;
      if (body.processedBy !== undefined || body.processed_by !== undefined) ticket.processedBy = body.processedBy || body.processed_by;
      const requestedOwner = body.owner !== undefined ? body.owner : body.assignee;
      const handoffUpdate = body.handoff === true || isHumanHandoffTicket({ ...ticket, ...body, owner: requestedOwner ?? ticket.owner, assignee: requestedOwner ?? ticket.assignee });
      if (handoffUpdate) {
        ticket.handoff = true;
        ticket.serviceMode = 'human_handoff';
        ticket.service_mode = 'human_handoff';
        if (!isTicketAssigned(ticket) && !isTicketProcessed(ticket)) {
          ticket.status = TICKET_STATUS_LABELS.PENDING_ASSIGNMENT;
          ticket.statusCode = 'PENDING_ASSIGNMENT';
        }
      }
      syncTicketSession(ticket);
      ticket.updatedAt = now(); db.auditLogs.push({ id: id('audit'), action: 'ticket.update', targetId: ticket.id, from: previous, to: body, createTime: now() }); await saveDb();
      return ok(res, normalizeTicket(ticket));
    }
    if (req.method === 'POST' && parts[3] === 'messages') {
      const text = String(body.text || body.content || '').trim();
      if (!text) return fail(res, 400, '回复内容不能为空', 400);
      const message = { id: id('msg'), senderType: 'agent', senderName: body.senderName || '管理员', contentType: 1, content: JSON.stringify({ text }), createTime: now(), userId: ticket.userId || null };
      const isAiReply = body.ai === true || String(body.senderName || '').startsWith('AI');
      if (ticket.sessionId) {
        db.messages[ticket.sessionId] = db.messages[ticket.sessionId] || [];
        db.messages[ticket.sessionId].push({ ...message, ai: isAiReply });
        const session = db.sessions[ticket.sessionId];
        if (session) { if (!isAiReply) { session.humanMode = true; session.status = 'human_serving'; } session.updatedAt = now(); }
      } else {
        ticket.messages = ticket.messages || []; ticket.messages.push({ ...message, text });
      }
      ticket.updatedAt = now();
      if (body.status || body.statusCode || body.complete === true || body.processed === true) {
        const requestedCode = ticketStatusCode(body.statusCode || body.status || (body.complete || body.processed ? 'PROCESSED' : ticket.statusCode), ticket.statusCode || 'PENDING');
        if (requestedCode === 'PENDING' && !isTicketAssigned(ticket)) return fail(res, 409, '工单还未分配', 409);
        if (requestedCode === 'PROCESSED' && !isTicketAssigned(ticket)) return fail(res, 409, '工单还未分配', 409);
        ticket.statusCode = requestedCode;
        ticket.status = TICKET_STATUS_LABELS[requestedCode];
      }
      syncTicketSession(ticket);
      await saveDb(); return ok(res, normalizeMessage(message));
    }
  }
  if (resource === 'team' && item === 'members') {
    if (req.method === 'GET') return ok(res, { list: db.agents, total: db.agents.length });
    if (req.method === 'POST') { const agent = { id: id('agent'), name: body.name || '新成员', role: body.role || '客服专员', status: body.status || '在线', group: body.group || '一组', solved: 0, active: 0, satisfaction: '-', ai: 0, color: body.color || '#ec4899' }; db.agents.push(agent); await saveDb(); return ok(res, agent); }
  }
  if (resource === 'team' && item === 'members' && sub) {
    const agent = db.agents.find((x) => x.id === sub); if (!agent) return fail(res, 404, '坐席不存在', 404); Object.assign(agent, body); await saveDb(); return ok(res, agent);
  }
  if (resource === 'settings') {
    if (req.method === 'GET') return ok(res, db.settings);
    if (req.method === 'PUT' || req.method === 'PATCH') { db.settings = { ...db.settings, ...body, sla: { ...db.settings.sla, ...(body.sla || {}) } }; await saveDb(); return ok(res, db.settings); }
  }
  if (resource === 'integrations') {
    if (req.method === 'GET') return ok(res, db.integrations);
    if (sub && (req.method === 'PATCH' || req.method === 'PUT')) { const integration = db.integrations.find((x) => x.id === sub); if (!integration) return fail(res, 404, '集成不存在', 404); Object.assign(integration, body); await saveDb(); return ok(res, integration); }
  }
  return fail(res, 404, '管理端接口不存在', 404);
}

async function appRoute(req, res, parts, url, body) {
  const [module, resource, action] = parts;
  if (module === 'product' && resource === 'category' && action === 'list' && req.method === 'GET') {
    try {
      return ok(res, await yudaoCategoryList(req));
    } catch (error) {
      return fail(res, 502, `芋道分类服务不可用：${error?.message || error}`, 502);
    }
  }
  if (module === 'product' && resource === 'category' && action === 'list-by-ids' && req.method === 'GET') {
    const ids = String(url.searchParams.get('ids') || '').split(',').map((value) => Number(value.trim())).filter(Number.isFinite);
    try {
      const categories = await yudaoCategoryList(req);
      return ok(res, categories.filter((category) => !ids.length || ids.includes(category.id)));
    } catch (error) {
      return fail(res, 502, `芋道分类服务不可用：${error?.message || error}`, 502);
    }
  }
  if (module === 'product' && resource === 'spu' && action === 'page' && req.method === 'GET') {
    const keyword = url.searchParams.get('keyword') || url.searchParams.get('name') || '';
    const categoryId = url.searchParams.get('categoryId') || '';
    const pageNo = Math.max(1, Number(url.searchParams.get('pageNo') || url.searchParams.get('page') || 1));
    const pageSize = Math.max(1, Math.min(100, Number(url.searchParams.get('pageSize') || 10)));
    const remotePage = await yudaoProductPage(req, {
      pageNo,
      pageSize,
      keyword,
      name: keyword,
      categoryId,
    });
    if (remotePage) {
      const categories = await yudaoCategoryList(req);
      const list = remotePage.list
        .map((product) => miniappProduct(product, categories))
        .filter((product) => productMatches(product, keyword) && miniappCategoryMatches(product, categoryId, categories));
      return ok(res, { ...remotePage, list, pageNo, current: pageNo, pageSize });
    }
    const all = productList()
      .map((product) => miniappProduct(product))
      .filter((product) => productMatches(product, keyword) && miniappCategoryMatches(product, categoryId));
    const list = all.slice((pageNo - 1) * pageSize, pageNo * pageSize);
    return ok(res, { list, total: all.length, current: pageNo, pageNo, pageSize, pages: Math.ceil(all.length / pageSize), remote: false });
  }
  if (module === 'product' && resource === 'spu' && action === 'list-by-ids' && req.method === 'GET') {
    const ids = String(url.searchParams.get('ids') || '').split(',').map((value) => value.trim()).filter(Boolean);
    const remoteList = await yudaoProductListByIds(req, ids);
    if (remoteList) return ok(res, remoteList.map((product) => miniappProduct(product)));
    const list = productList()
      .filter((product) => !ids.length || ids.some((value) => String(product.id) === value || product.spuId === value))
      .map((product) => miniappProduct(product));
    return ok(res, list);
  }
  if (module === 'product' && resource === 'spu' && action === 'get-detail' && req.method === 'GET') {
    const target = String(url.searchParams.get('id') || '').trim();
    const remoteProduct = await yudaoProductDetail(req, target);
    if (remoteProduct) return ok(res, miniappProduct(remoteProduct));
    const product = productList().find((candidate) => String(candidate.id) === target || candidate.spuId === target || candidate.spuNo === target);
    return product ? ok(res, miniappProduct(product)) : fail(res, 404, '商品不存在', 404);
  }
  if (module === 'trade' && resource === 'order' && action === 'settlement-product' && req.method === 'GET') {
    const ids = String(url.searchParams.get('spuIds') || '').split(',').map((value) => value.trim()).filter(Boolean);
    // Warm the shared cache from Yudao before cart/checkout code resolves
    // SKU information. This keeps settlement prices and stock aligned with
    // the same catalog used by the product pages.
    await Promise.all(ids.map((idValue) => yudaoProductDetail(req, idValue)));
    const products = productList()
      .filter((product) => !ids.length || ids.some((value) => String(product.id) === value || product.spuId === value))
      .map((product) => miniappProduct(product));
    return ok(res, products.map((product) => ({
      spuId: product.id,
      price: product.price,
      marketPrice: product.marketPrice,
      stock: product.stock,
      skus: product.skus.map((sku) => ({
        id: sku.id,
        spuId: sku.spuId,
        price: sku.price,
        marketPrice: sku.marketPrice,
        salePrice: sku.salePrice,
        promotionPrice: 0,
        promotionType: 0,
        stock: sku.stock,
        picUrl: sku.picUrl,
        properties: sku.properties,
      })),
    })));
  }
  if (module === 'trade' && resource === 'order' && action === 'settlement' && req.method === 'GET') {
    const user = authUser(req) || db.users[0];
    const requestedItems = [];
    for (const [key, value] of url.searchParams.entries()) {
      const match = key.match(/^items\[(\d+)\]\.(skuId|count)$/);
      if (!match) continue;
      const index = Number(match[1]);
      requestedItems[index] = requestedItems[index] || {};
      requestedItems[index][match[2]] = value;
    }
    const items = requestedItems.filter(Boolean).map((item) => {
      const found = miniappSkuById(item.skuId);
      if (!found) return null;
      return {
        skuId: found.sku.id,
        spuId: found.product.id,
        spuName: found.product.name,
        name: found.product.name,
        picUrl: found.product.picUrl,
        price: found.sku.price,
        count: Math.max(1, Number(item.count) || 1),
        properties: found.sku.properties,
        categoryId: found.product.categoryId,
      };
    }).filter(Boolean);
    if (!items.length) return fail(res, 400, '\u8ba2\u5355\u5546\u54c1\u4e0d\u80fd\u4e3a\u7a7a', 400);
    const totalPrice = items.reduce((sum, item) => sum + item.price * item.count, 0);
    return ok(res, {
      type: 0,
      items,
      price: { totalPrice, payPrice: totalPrice, deliveryPrice: 0, couponPrice: 0, discountPrice: 0, vipPrice: 0 },
      totalPoint: Number(user.point ?? 0),
      usePoint: 0,
      coupons: [],
      address: miniappDefaultAddress(user),
    });
  }
  if (module === 'trade' && resource === 'config' && action === 'get' && req.method === 'GET') {
    return ok(res, { deliveryExpressEnabled: true, deliveryPickUpEnabled: false, expressFreePrice: 0, deliveryFreePrice: 0 });
  }
  if (module === 'trade' && resource === 'cart' && action === 'list' && req.method === 'GET') {
    const user = authUser(req) || db.users[0];
    return ok(res, miniappCartResponse(user));
  }
  if (module === 'trade' && resource === 'cart' && action === 'add' && req.method === 'POST') {
    const user = authUser(req) || db.users[0];
    const item = miniappCartItem(user, body.skuId, body.count);
    return item ? ok(res, item) : fail(res, 404, '\u5546\u54c1\u89c4\u683c\u4e0d\u5b58\u5728', 404);
  }
  if (module === 'trade' && resource === 'cart' && action === 'update-count' && req.method === 'PUT') {
    const user = authUser(req) || db.users[0];
    const item = miniappCartForUser(user).find((candidate) => String(candidate.id) === String(body.id));
    if (!item) return fail(res, 404, '\u8d2d\u7269\u8f66\u5546\u54c1\u4e0d\u5b58\u5728', 404);
    item.count = Math.max(1, Number(body.count) || 1);
    return ok(res, item);
  }
  if (module === 'trade' && resource === 'cart' && action === 'update-selected' && req.method === 'PUT') {
    const user = authUser(req) || db.users[0];
    const ids = Array.isArray(body.ids) ? body.ids.map(String) : String(body.ids || '').split(',').filter(Boolean);
    miniappCartForUser(user).forEach((item) => { if (ids.includes(String(item.id))) item.selected = Boolean(body.selected); });
    return ok(res, true);
  }
  if (module === 'trade' && resource === 'cart' && action === 'delete' && req.method === 'DELETE') {
    const user = authUser(req) || db.users[0];
    const ids = String(url.searchParams.get('ids') || '').split(',').filter(Boolean);
    const list = miniappCartForUser(user);
    miniappCartStore.set(String(user.id), list.filter((item) => !ids.includes(String(item.id))));
    return ok(res, true);
  }
  if (module === 'member' && resource === 'auth' && action === 'sms-login' && req.method === 'POST') {
    const mobile = String(body.mobile || '').trim();
    const code = String(body.code || '').trim();
    if (!/^1\d{10}$/.test(mobile)) return fail(res, 400, '手机号格式不正确', 400);
    if (code !== fixedSmsLoginCode) return fail(res, 400, '验证码错误或不存在', 400);
    let user = db.users.find((candidate) => candidate.mobile === mobile);
    if (!user) {
      user = {
        id: id('u'),
        nickname: `用户${mobile.slice(-4)}`,
        mobile,
        avatar: '',
        level: '普通会员',
        balance: 0,
      };
      db.users.push(user);
    }
    user.token = tokenFor(user);
    await saveDb();
    return ok(res, { accessToken: user.token, refreshToken: user.token, userId: user.id });
  }
  if (module === 'member' && resource === 'auth' && action === 'login' && req.method === 'POST') {
    const user = db.users.find((candidate) => candidate.mobile === body.mobile) || db.users[0];
    user.token = tokenFor(user);
    await saveDb();
    return ok(res, { accessToken: user.token, refreshToken: user.token, userId: user.id });
  }
  if (module === 'member' && resource === 'auth' && action === 'logout' && req.method === 'POST') {
    const currentUser = authUser(req);
    if (currentUser) {
      // 使当前访问令牌立即失效；客户端仍会清理本地 token，兼容离线退出。
      currentUser.token = '';
      await saveDb();
    }
    return ok(res, true);
  }
  if (module === 'member' && resource === 'auth' && action === 'send-sms-code' && req.method === 'POST') return ok(res, { code: '123456', expireTime: 300 });
  if (module === 'member' && resource === 'auth' && action === 'weixin-mini-app-login' && req.method === 'POST') { const user = db.users[0]; user.token = tokenFor(user); await saveDb(); return ok(res, { accessToken: user.token, refreshToken: user.token, userId: user.id }); }
  if (module === 'member' && resource === 'auth' && action === 'refresh-token') { const user = authUser(req) || db.users[0]; user.token = tokenFor(user); await saveDb(); return ok(res, { accessToken: user.token, refreshToken: user.token }); }
  if (module === 'member' && resource === 'user' && action === 'get') {
    const user = authUser(req) || db.users[0];
    return ok(res, {
      id: user.id,
      nickname: user.nickname,
      mobile: user.mobile,
      avatar: user.avatar || '',
      level: user.level || '普通会员',
      point: Number(user.point ?? 0),
      gender: Number(user.gender ?? 0),
    });
  }
  if (module === 'member' && resource === 'user' && action === 'update') { const user = authUser(req) || db.users[0]; Object.assign(user, body); await saveDb(); return ok(res, user); }
  if (module === 'member' && resource === 'address' && action === 'list' && req.method === 'GET') {
    const user = authUser(req) || db.users[0];
    return ok(res, [miniappDefaultAddress(user)]);
  }
  if (module === 'member' && resource === 'address' && ['get', 'create', 'update'].includes(action)) {
    const user = authUser(req) || db.users[0];
    const address = { ...miniappDefaultAddress(user), ...body, id: Number(body.id || url.searchParams.get('id') || 1) };
    return ok(res, address);
  }
  if (module === 'member' && resource === 'address' && action === 'delete' && req.method === 'DELETE') return ok(res, true);
  if (module === 'pay' && resource === 'wallet' && action === 'get' && req.method === 'GET') {
    const user = authUser(req) || db.users[0];
    return ok(res, { id: `wallet-${user.id}`, userId: user.id, balance: Number(user.balance ?? 0), totalBalance: Number(user.balance ?? 0), freezePrice: 0 });
  }
  if (module === 'promotion' && resource === 'coupon' && action === 'get-unused-count' && req.method === 'GET') {
    const user = authUser(req) || db.users[0];
    const coupons = Array.isArray(db.coupons) ? db.coupons : [];
    return ok(res, coupons.filter((coupon) => String(coupon.userId || coupon.user_id || user.id) === String(user.id) && ['unused', '1', ''].includes(String(coupon.status ?? 'unused'))).length);
  }
  if (module === 'promotion' && resource === 'coupon-template' && ['list', 'page', 'list-by-ids'].includes(action) && req.method === 'GET') {
    const templates = productList().map((product) => ({
      id: Number(product.id) + 10000,
      name: product.coupon || '\u6ee1\u5343\u51cf\u767e',
      title: product.coupon || '\u6ee1\u5343\u51cf\u767e',
      discountPrice: 10000,
      usePrice: 100000,
      validityType: 1,
      status: 1,
      productScope: 2,
      spuId: Number(product.id),
    }));
    const ids = String(url.searchParams.get('ids') || '').split(',').filter(Boolean);
    const list = action === 'list-by-ids' && ids.length ? templates.filter((item) => ids.includes(String(item.id))) : templates;
    return action === 'page' ? ok(res, { list, total: list.length, current: 1, pageNo: 1, pageSize: list.length, pages: 1 }) : ok(res, list);
  }
  if (module === 'promotion' && resource === 'coupon-template' && action === 'get' && req.method === 'GET') {
    const idValue = Number(url.searchParams.get('id') || 0);
    const product = productList().find((candidate) => Number(candidate.id) + 10000 === idValue);
    return product ? ok(res, { id: idValue, name: product.coupon || '\u6ee1\u5343\u51cf\u767e', discountPrice: 10000, usePrice: 100000, status: 1, spuId: Number(product.id) }) : fail(res, 404, '\u4f18\u60e0\u5238\u4e0d\u5b58\u5728', 404);
  }
  if (module === 'promotion' && resource === 'coupon' && action === 'page' && req.method === 'GET') return ok(res, { list: [], total: 0, current: 1, pageNo: 1, pageSize: 10, pages: 0 });
  if (module === 'promotion' && resource === 'coupon' && action === 'get' && req.method === 'GET') return fail(res, 404, '\u4f18\u60e0\u5238\u4e0d\u5b58\u5728', 404);
  if (module === 'promotion' && resource === 'coupon' && action === 'take' && req.method === 'POST') return ok(res, { id: id('coupon'), templateId: body.templateId, status: 'unused' });
  if (module === 'system' && resource === 'tenant' && action === 'get-by-website') return ok(res, { id: 1, name: '本地商城' });
  if (module === 'infra' && resource === 'tenant' && action === 'get-id-by-website') return ok(res, { id: 1 });
  if (module === 'infra' && resource === 'file' && action === 'upload' && req.method === 'POST') {
    if (!body?.fileName) return fail(res, 400, '图片上传失败', 400);
    const publicBase = (process.env.PUBLIC_URL || `http://127.0.0.1:${port}`).replace(/\/$/, '');
    // The response shape matches the existing Uni-App FileApi contract.
    return ok(res, `${publicBase}/uploads/${encodeURIComponent(body.fileName)}`);
  }
  if (module === 'promotion' && resource === 'kefu-message' && action === 'send' && req.method === 'POST') {
    const user = authUser(req) || db.users[0];
    const sessionId = String(body.sessionId || body.conversationId || `session-${user.id}`);
    const session = ensureSession(sessionId, user);
    if (!session) return fail(res, 403, '无权访问该客服会话', 403);
    if (session.status === 'resolved' || session.status === 'closed') {
      session.status = 'active';
      session.humanMode = false;
    }
    db.messages[sessionId] = db.messages[sessionId] || [];
    const contentType = Number(body.contentType || 1);
    const content = typeof body.content === 'string' ? body.content : JSON.stringify(body.content || {});
    const message = { id: id('msg'), senderType: 'member', senderName: user.nickname || '小程序用户', contentType, content, createTime: now(), userId: user.id };
    db.messages[sessionId].push(message);
    const messageText = getMessageText(message);
    const orderId = String(body.orderId || '').trim();
    if (orderId) session.orderId = orderId;
    await saveDb();
    if (contentType === 1 && messageText.trim()) {
      void runAgentForCustomerMessage({ sessionId, user, text: messageText, orderId })
        .then(() => saveDb())
        .catch((error) => console.error(`[shared-backend] Agent reply persistence failed: ${error.message}`));
    }
    if (contentType === 2) {
      // An uploaded evidence image is part of the same business flow. Keep
      // the image message visible and let the Agent acknowledge it so the
      // customer gets an immediate, auditable next step.
      void runAgentForCustomerMessage({
        sessionId,
        user,
        text: `客户已上传图片作为订单 ${orderId || '当前订单'} 的处理凭证，请确认图片并继续售后流程。`,
        orderId,
      })
        .then(() => saveDb())
        .catch((error) => console.error(`[shared-backend] Image acknowledgement persistence failed: ${error.message}`));
    }
    return ok(res, { message: normalizeMessage(message), agent_status: 'queued', trace_id: null });
  }
  if (module === 'promotion' && resource === 'kefu-message' && action === 'list') {
    const user = authUser(req) || db.users[0];
    const sessionId = String(url.searchParams.get('sessionId') || url.searchParams.get('conversationId') || `session-${user.id}`);
    const session = db.sessions[sessionId];
    if (session && session.userId !== user.id) return fail(res, 403, '无权访问该客服会话', 403);
    const list = (db.messages[sessionId] || []).slice().sort((a, b) => new Date(a.createTime) - new Date(b.createTime)); return ok(res, list.map(normalizeMessage));
  }
  if (module === 'promotion' && resource === 'kefu-session' && action === 'transfer') {
    const user = authUser(req) || db.users[0]; const sessionId = String(body.sessionId || body.conversationId || `session-${user.id}`);
    const session = ensureSession(sessionId, user); if (!session) return fail(res, 403, '无权访问该客服会话', 403);
    session.humanMode = true; session.status = 'waiting'; session.updatedAt = now();
    db.messages[sessionId] = db.messages[sessionId] || [];
    db.messages[sessionId].push({ id: id('msg'), senderType: 'system', senderName: '系统', contentType: 5, content: JSON.stringify({ text: '已为您转接人工客服，客服将尽快回复。' }), createTime: now(), userId: user.id });
    const ticket = ensureAfterSalesTicket(sessionId, user, recentCustomerContext(sessionId), session.orderId || '');
    if (ticket) syncTicketSession(ticket);
    await saveDb(); return ok(res, session);
  }
  if (module === 'promotion' && resource === 'kefu-session' && action === 'evaluate') { const user = authUser(req) || db.users[0]; const existing = db.evaluations.find((x) => x.conversationId === body.conversationId); if (existing) return ok(res, existing); const evaluation = { id: id('evaluation'), ...body, userId: user.id, createTime: now() }; db.evaluations.push(evaluation); await saveDb(); return ok(res, evaluation); }
  if (module === 'trade' && resource === 'order' && action === 'create' && req.method === 'POST') {
    const user = authUser(req) || db.users[0];
    const rawItems = Array.isArray(body.items) ? body.items : [];
    if (!rawItems.length) return fail(res, 400, '\u8ba2\u5355\u5546\u54c1\u4e0d\u80fd\u4e3a\u7a7a', 400);
    const items = rawItems.map((item, index) => {
      const found = miniappSkuById(item.skuId || item.id);
      const product = found?.product;
      const sku = found?.sku;
      return {
        id: String(item.id || `${Date.now()}-${index}`),
        skuId: item.skuId || sku?.id || null,
        spuId: item.spuId || product?.spuId || item.productId || String(item.id || ''),
        spuName: item.spuName || product?.name || item.name || '\u5546\u54c1',
        name: item.name || product?.name || item.spuName || '\u5546\u54c1',
        picUrl: item.picUrl || product?.picUrl || '',
        price: Number(item.price || (sku ? sku.price / 100 : product?.priceYuan) || 0),
        count: Number(item.count || 1),
        imageTheme: item.imageTheme || product?.imageTheme || 'phone',
        spec: item.spec || sku?.name || '',
        properties: item.properties || sku?.properties || [],
      };
    });
    const total = Number(body.total ?? items.reduce((sum, item) => sum + item.price * item.count, 0));
    const createdAt = now();
    const orderNo = `ORD${Date.now()}`;
    const order = { id: orderNo, no: orderNo, userId: user.id, customerId: user.id === 'u_demo' ? 'customer_demo' : user.id, status: 'unpaid', payPrice: Math.round(total * 100), total, subtotal: Number(body.subtotal ?? total), shipping: Number(body.shipping ?? 0), couponDiscount: Number(body.couponDiscount ?? 0), payMethod: '', createdAt, expiresAt: new Date(Date.now() + 3600000).toISOString(), remark: body.remark || '', items, receiver: body.receiver || body.address || { name: user.nickname || '\u5c0f\u7a0b\u5e8f\u7528\u6237', mobile: user.mobile || '', address: '' }, logistics: '\u5f85\u652f\u4ed8', trackingNo: '' };
    db.orders.unshift(order); await saveDb(); return ok(res, miniappOrderPayload(order));
  }
  if (module === 'trade' && resource === 'order' && action === 'pay' && req.method === 'POST') {
    const user = authUser(req) || db.users[0];
    const order = findOrder(body.id || body.orderId, user?.id) || findOrder(body.id || body.orderId, 'customer_demo');
    if (!order) return fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
    if (order.status !== 'unpaid') return ok(res, miniappOrderPayload(order));
    order.status = 'shipping';
    order.payMethod = body.payMethod || '微信支付';
    order.paidAt = now();
    order.updatedAt = now();
    order.logistics = '商家备货中，将于1-2个工作日发出';
    await saveDb();
    return ok(res, miniappOrderPayload(order));
  }
  if (module === 'trade' && resource === 'order' && action === 'get-detail') {
    const user = authUser(req) || db.users[0];
    const order = findOrder(url.searchParams.get('id'), user?.id) || findOrder(url.searchParams.get('id'), 'customer_demo');
    return order ? ok(res, miniappOrderPayload(order)) : fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
  }
  if (module === 'trade' && resource === 'order' && action === 'page') {
    const user = authUser(req) || db.users[0];
    const page = Number(url.searchParams.get('page') || 1);
    const statusParam = url.searchParams.get('status');
    const status = ({ '0': 'unpaid', '10': 'shipping', '20': 'receiving', '30': 'comment' })[String(statusParam)] || statusParam;
    const list = customerOrders(user?.id).map(miniappOrderPayload).filter((order) => !status || status === 'all' || order.status === status);
    return ok(res, { list, current_page: page, pageNo: page, pageSize: list.length, last_page: 1, pages: 1, total: list.length });
  }
  if (module === 'trade' && resource === 'order' && action === 'get-count') {
    const user = authUser(req) || db.users[0];
    const list = customerOrders(user?.id).map(normalizeOrder);
    return ok(res, { allCount: list.length, unpaidCount: list.filter((order) => order.status === 'unpaid').length, undeliveredCount: list.filter((order) => order.status === 'shipping').length, deliveredCount: list.filter((order) => order.status === 'receiving').length, uncommentedCount: list.filter((order) => order.status === 'comment').length, afterSaleCount: list.filter((order) => order.status === 'after-sale').length });
  }
  if (module === 'trade' && resource === 'order' && action === 'cancel') {
    const user = authUser(req) || db.users[0]; const order = findOrder(url.searchParams.get('id'), user?.id);
    if (!order) return fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
    order.status = 'cancelled'; order.updatedAt = now(); await saveDb(); return ok(res, miniappOrderPayload(order));
  }
  if (module === 'trade' && resource === 'order' && action === 'receive') {
    const user = authUser(req) || db.users[0]; const order = findOrder(url.searchParams.get('id'), user?.id);
    if (!order) return fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
    order.status = 'comment'; order.updatedAt = now(); await saveDb(); return ok(res, miniappOrderPayload(order));
  }
  if (module === 'trade' && resource === 'order' && action === 'delete' && req.method === 'DELETE') {
    const user = authUser(req) || db.users[0];
    const reference = url.searchParams.get('id');
    const index = db.orders.findIndex((candidate) => String(candidate.id || candidate.no) === String(reference) && orderBelongsToCustomer(candidate, user?.id));
    if (index < 0) return fail(res, 404, '\u8ba2\u5355\u4e0d\u5b58\u5728', 404);
    db.orders.splice(index, 1); await saveDb(); return ok(res, true);
  }
  // The Uni-App client requires a complete enabled template during startup.
  // Keep a deterministic local template in the integrated demo so a fresh
  // JSON database does not send the H5 client to TemplateError.
  if (module === 'promotion' && resource === 'diy-template' && ['used', 'get'].includes(action)) {
    return ok(res, createLocalDiyTemplate());
  }
  if (module === 'promotion' && resource === 'diy-page' && action === 'get') {
    // Keep the legacy home decoration in the new backend, but replace
    // expired MinIO signed URLs and retired product IDs with local assets.
    return ok(res, createLocalDiyPage(Number(url.searchParams.get('id') || 6)));
  }
  if (module === 'system' && resource === 'area') return ok(res, []);
  if (module === 'system' && resource === 'dict') return ok(res, []);
  return genericAppResponse(res, req, parts, body);
}
function createLocalDiyPage(id = 6) {
  const menuBadge = { show: false, text: '', textColor: '#fff', bgColor: '#FF6000' };
  const menus = [
    ['拼团', '/static/home-icons/group.svg', '/pages/activity/groupon/list'],
    ['秒杀', '/static/home-icons/seckill.svg', '/pages/activity/seckill/list'],
    ['充值', '/static/home-icons/recharge.svg', '/pages/pay/recharge'],
    ['领券', '/static/home-icons/coupon.svg', '/pages/coupon/list'],
    ['签到', '/static/home-icons/sign.svg', '/pages/app/sign'],
    ['分销', '/static/home-icons/commission.svg', '/pages/commission/index'],
    ['商品', '/static/home-icons/goods.svg', '/pages/goods/list'],
    ['收藏', '/static/home-icons/collect.svg', '/pages/user/goods-collect'],
  ];
  return {
    id,
    name: '首页',
    property: {
      page: { description: '', backgroundColor: '#f5f5f5', backgroundImage: '' },
      navigationBar: {
        bgType: 'color',
        bgColor: '#fff',
        bgImg: '',
        styleType: 'normal',
        alwaysShow: true,
        mpCells: [{ type: 'search', textColor: '#969799', text: '商城首页', placeholderPosition: 'left', backgroundColor: '#EEEEEE', borderRadius: 9, showScan: true }],
        otherCells: [{ type: 'search', textColor: '#969799', placeholderPosition: 'center', backgroundColor: '#EEEEEE', placeholder: '搜索商品' }],
        _local: { previewMp: false, previewOther: true },
      },
      components: [
        {
          id: 'Carousel',
          property: {
            type: 'default', indicator: 'dot', autoplay: false, interval: 3, height: 174,
            items: [
              { type: 'img', imgUrl: 'https://static.iocoder.cn/mall/banner-01.jpg', videoUrl: '', url: '' },
              { type: 'img', imgUrl: 'https://static.iocoder.cn/mall/banner-02.jpg', videoUrl: '', url: '' },
            ],
            style: { bgType: 'color', bgColor: '#fff', marginBottom: 8 },
          },
        },
        {
          id: 'MenuSwiper',
          property: {
            layout: 'iconText', row: 2, column: 4,
            list: menus.map(([title, iconUrl, url]) => ({ title, titleColor: '#333', iconUrl, url, badge: clone(menuBadge) })),
            style: { bgType: 'color', bgColor: '#fff', marginBottom: 8 },
          },
        },
        {
          id: 'SearchBar',
          property: {
            height: 31, showScan: false, borderRadius: 10, placeholder: '搜索商品', placeholderPosition: 'left',
            backgroundColor: 'rgb(238, 238, 238)', textColor: 'rgb(150, 151, 153)', hotKeywords: [],
            style: { bgType: 'color', bgColor: '#fff', marginBottom: 8, paddingTop: 8, paddingRight: 8, paddingBottom: 8, paddingLeft: 8 },
          },
        },
        {
          id: 'ProductCard',
          property: {
            layoutType: 'twoCol',
            fields: {
              name: { show: true, color: '#000' },
              introduction: { show: true, color: '#999' },
              price: { show: true, color: '#ff3000' },
              marketPrice: { show: true, color: '#c4c4c4' },
              salesCount: { show: true, color: '#c4c4c4' },
              stock: { show: false, color: '#c4c4c4' },
            },
            badge: { show: false, imgUrl: '' },
            btnBuy: { type: 'text', text: '立即购买', bgBeginColor: '#FF6000', bgEndColor: '#FE832A', imgUrl: '' },
            borderRadiusTop: 6, borderRadiusBottom: 6, space: 8,
            // The legacy page referenced IDs from the retired商城 database.
            // Keep the existing home layout; only the SPU IDs are sourced
            // from Yudao so the cards show the current platform catalog.
            spuIds: yudaoHomeProductIds,
            style: { bgType: 'color', bgColor: '', marginLeft: 8, marginRight: 8, marginBottom: 8 },
          },
        },
      ],
    },
  };
}

function createLocalDiyTemplate() {
  const home = createLocalDiyPage(6).property;
  return {
    property: {
      tabBar: {
        theme: 'orange',
        mode: 1,
        style: { color: '#777777', activeColor: '#f0443e', bgType: 'color', bgColor: '#ffffff' },
        items: [
          { text: '首页', url: '/pages/index/index', iconUrl: '/static/home-icons/home.svg', activeIconUrl: '/static/home-icons/home.svg' },
          { text: '分类', url: '/pages/index/category', iconUrl: '/static/home-icons/category.svg', activeIconUrl: '/static/home-icons/category.svg' },
          { text: '购物车', url: '/pages/index/cart', iconUrl: '/static/home-icons/cart.svg', activeIconUrl: '/static/home-icons/cart.svg' },
          { text: '我的', url: '/pages/index/user', iconUrl: '/static/home-icons/user.svg', activeIconUrl: '/static/home-icons/user.svg' },
        ],
      },
    },
    home,
    user: {
      page: { backgroundColor: '#f5f6f8' },
      navigationBar: { titleText: '个人中心', backgroundColor: '#ffffff' },
      components: [
        {
          id: 'UserCard',
          property: {
            nickname: '请先登录',
            vip: '普通会员',
            space: 0,
            style: { bgType: 'color', bgColor: '#ffffff', marginBottom: 8, paddingTop: 0, paddingBottom: 0 },
          },
        },
        {
          id: 'UserOrder',
          property: {
            space: 0,
            style: { bgType: 'color', bgColor: '#ffffff', marginBottom: 8 },
          },
        },
        {
          id: 'UserWallet',
          property: {
            space: 0,
            style: { bgType: 'color', bgColor: '#ffffff', marginBottom: 8 },
          },
        },
        {
          id: 'UserCoupon',
          property: {
            space: 0,
            style: { bgType: 'color', bgColor: '#ffffff', marginBottom: 8 },
          },
        },
      ],
    },
  };
}
function genericAppResponse(res, req, parts, body) {
  if (req.method === 'GET') return ok(res, []);
  return ok(res, { id: id('record'), ...body });
}

await loadDb();
const server = http.createServer((req, res) => route(req, res).catch((error) => { console.error(error); fail(res, 500, '服务器内部错误', 500); }));
server.listen(port, host, () => console.log(`[shared-backend] listening on http://${host}:${port}`));
