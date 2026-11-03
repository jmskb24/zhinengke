import { getDemoOrder, updateDemoOrder } from '@/sheep/demo/demo-order-data';

export const DEMO_AFTER_SALE_STORAGE_KEY = 'demo-after-sales';

const pad = (value) => `${value}`.padStart(2, '0');

export function formatAfterSaleDate(value, withSeconds = false) {
  const date = new Date(value || Date.now());
  const base = `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(
    date.getHours(),
  )}:${pad(date.getMinutes())}`;
  return withSeconds ? `${base}:${pad(date.getSeconds())}` : base;
}

function makeNo(timestamp) {
  const date = new Date(timestamp);
  return `AS${date.getFullYear()}${pad(date.getMonth() + 1)}${pad(date.getDate())}${pad(
    date.getHours(),
  )}${pad(date.getMinutes())}${pad(date.getSeconds())}`;
}

function normalizeItem(item = {}) {
  return {
    id: String(item.id || ''),
    orderItemId: String(item.id || ''),
    spuName: item.name || item.spuName || '商品',
    name: item.name || item.spuName || '商品',
    picUrl: item.picUrl || '',
    imageTheme: item.imageTheme || 'phone',
    properties: item.properties || [],
    spec:
      item.spec || item.properties?.map((property) => property.valueName).join(' ') || '官方标配',
    price: Number(item.price || item.payPrice || 0),
    payPrice: Number(item.payPrice || item.price || 0),
    count: Number(item.count || 1),
  };
}

export function loadDemoAfterSales() {
  const value = uni.getStorageSync(DEMO_AFTER_SALE_STORAGE_KEY);
  return Array.isArray(value) ? value : [];
}

export function saveDemoAfterSales(items) {
  uni.setStorageSync(DEMO_AFTER_SALE_STORAGE_KEY, items);
}

export function getDemoAfterSale(id) {
  return loadDemoAfterSales().find((item) => `${item.id}` === `${id}` || `${item.no}` === `${id}`);
}

export function createDemoAfterSale({
  orderId,
  itemId,
  way = '10',
  applyReason = '商品质量问题',
  refundMethod = '原路退回',
  refundPrice,
  applyDescription = '',
  applyPicUrls = [],
}) {
  const order = getDemoOrder(orderId);
  const rawItem = order?.items?.find((item) => `${item.id}` === `${itemId}`) || order?.items?.[0];
  const item = normalizeItem(rawItem);
  const previousOrderStatus =
    order?.status && order.status !== 'after-sale'
      ? order.status
      : order?.previousOrderStatus || 'completed';
  const createdAt = Date.now();
  const data = {
    id: `demo-after-sale-${createdAt}`,
    no: makeNo(createdAt),
    orderId: order?.id || orderId,
    orderNo: order?.no || '',
    orderItemId: item.id,
    status: 10,
    way: Number(way),
    applyReason,
    applyDescription,
    applyPicUrls: Array.isArray(applyPicUrls) ? applyPicUrls : [],
    refundMethod,
    refundPrice: Number(refundPrice ?? item.payPrice ?? 0),
    previousOrderStatus,
    createTime: createdAt,
    updateTime: createdAt,
    expectedFinishTime: createdAt + 2 * 24 * 60 * 60 * 1000,
    auditReason: '',
    item,
    spuName: item.spuName,
    picUrl: item.picUrl,
    properties: item.properties,
    count: item.count,
    buttons: ['cancel', 'evidence', 'service'],
  };
  const records = loadDemoAfterSales();
  records.unshift(data);
  saveDemoAfterSales(records);
  if (order?.id) {
    updateDemoOrder(order.id, {
      status: 'after-sale',
      afterSaleId: data.id,
      previousOrderStatus,
    });
  }
  return data;
}

export function updateDemoAfterSale(id, updates) {
  const records = loadDemoAfterSales();
  const index = records.findIndex((item) => `${item.id}` === `${id}` || `${item.no}` === `${id}`);
  if (index < 0) return null;
  const previous = records[index];
  const next = { ...previous, ...updates, updateTime: Date.now() };
  records[index] = next;
  saveDemoAfterSales(records);

  // 撤销售后申请时，将订单恢复为申请前的状态，避免订单一直停留在“退款/售后”。
  if (Number(next.status) === 61 && next.orderId) {
    const order = getDemoOrder(next.orderId);
    const belongsToThisAfterSale = !order?.afterSaleId || `${order.afterSaleId}` === `${next.id}`;
    if (order?.status === 'after-sale' && belongsToThisAfterSale) {
      const restorableStatuses = ['unpaid', 'shipping', 'receiving', 'comment', 'completed'];
      const restoredStatus = restorableStatuses.includes(next.previousOrderStatus)
        ? next.previousOrderStatus
        : restorableStatuses.includes(previous.previousOrderStatus)
        ? previous.previousOrderStatus
        : 'completed';
      updateDemoOrder(next.orderId, {
        status: restoredStatus,
        afterSaleId: null,
        previousOrderStatus: null,
      });
    }
  }
  return next;
}

export function getDemoAfterSaleStatusLabel(status) {
  return (
    {
      10: '待审核',
      20: '待退货',
      30: '商家待收货',
      40: '退款处理中',
      50: '退款完成',
      61: '已撤销',
      62: '审核未通过',
      63: '商家拒收',
    }[Number(status)] || '售后处理中'
  );
}

export function getDemoAfterSaleDescription(status) {
  return (
    {
      10: '客服将在 1 个工作日内完成审核，请耐心等待',
      20: '请按要求寄回商品并填写退货物流信息',
      30: '商家收到退货后会尽快处理',
      40: '退款正在处理中，请留意账户到账信息',
      50: '退款已完成，预计原路退回您的支付账户',
      61: '您已撤销售后申请',
      62: '商家未通过本次售后申请',
      63: '商家拒绝接收退回商品',
    }[Number(status)] || '售后申请正在处理中'
  );
}

export function getDemoAfterSaleStep(status) {
  if ([20, 30, 40].includes(Number(status))) return 1;
  if ([50, 61, 62, 63].includes(Number(status))) return 2;
  return 0;
}
