// Local order data for the front-end demo. Replace these storage helpers with
// order APIs when the client is connected to its service.
export const DEMO_ORDER_STORAGE_KEY = 'demo-orders';
export const DEMO_CHECKOUT_STORAGE_KEY = 'demo-pending-checkout';

export const DEFAULT_DEMO_ADDRESS = {
  name: '陈思雨',
  mobile: '13800138000',
  detail: '上海市浦东新区',
};

function makeItem(id, name, price, originalPrice, imageTheme, spec, count = 1, productId = id) {
  const picUrlByTheme = {
    phone: '/static/img/shop/goods/product-huawei-mate60-pro.png',
    headphone: '/static/img/shop/goods/product-sony-wh-ch510.png',
    laptop: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png',
    camera: '/static/img/shop/goods/product-action-camera-kit.png',
  };
  return {
    id: `${id}`,
    productId,
    name,
    price: Number(price),
    originalPrice: Number(originalPrice || price),
    imageTheme,
    picUrl: picUrlByTheme[imageTheme] || '',
    spec,
    count: Number(count || 1),
  };
}

function createDefaultOrders() {
  const now = Date.now();
  return [
    {
      id: 'demo-order-2024010423188261',
      no: '2024010423188261',
      status: 'shipping',
      items: [
        makeItem(
          'seed-phone',
          'HUAWEI Mate 60 Pro 5G 智能手机',
          6999,
          7999,
          'phone',
          '雅川青｜12GB+512GB',
          1,
          102,
        ),
        makeItem(
          'seed-headphones',
          '索尼（SONY）WH-CH510 无线立体声耳机',
          329,
          399,
          'headphone',
          '白色｜店店式',
          1,
          101,
        ),
      ],
      subtotal: 7328,
      shipping: 0,
      couponDiscount: 0,
      total: 7328,
      address: { ...DEFAULT_DEMO_ADDRESS },
      remark: '',
      createdAt: now - 2 * 86400000,
      expiresAt: now + 3600000,
      payMethod: '微信支付',
    },
    {
      id: 'demo-order-20231224223271',
      no: '20231224223271',
      status: 'unpaid',
      items: [
        makeItem(
          'seed-headphones-unpaid',
          '索尼（SONY）WH-CH510 无线立体声耳机',
          329,
          399,
          'headphone',
          '蓝色｜店店式',
          1,
          101,
        ),
      ],
      subtotal: 329,
      shipping: 0,
      couponDiscount: 0,
      total: 329,
      address: { ...DEFAULT_DEMO_ADDRESS },
      remark: '',
      createdAt: now - 3600000,
      expiresAt: now + 3600000,
      payMethod: '',
    },
  ];
}

export function loadDemoOrders() {
  const orders = uni.getStorageSync(DEMO_ORDER_STORAGE_KEY);
  if (Array.isArray(orders)) {
    return orders;
  }
  const defaults = createDefaultOrders();
  saveDemoOrders(defaults);
  return defaults;
}

export function saveDemoOrders(orders) {
  uni.setStorageSync(DEMO_ORDER_STORAGE_KEY, orders);
}

export function savePendingCheckout(items) {
  uni.setStorageSync(DEMO_CHECKOUT_STORAGE_KEY, items);
}

export function takePendingCheckout() {
  const items = uni.getStorageSync(DEMO_CHECKOUT_STORAGE_KEY);
  uni.removeStorageSync(DEMO_CHECKOUT_STORAGE_KEY);
  return Array.isArray(items) ? items : [];
}

export function getDemoOrder(id) {
  return loadDemoOrders().find((order) => `${order.id}` === `${id}` || `${order.no}` === `${id}`);
}

export function createDemoOrder({ items, address, remark, couponDiscount = 0 }) {
  const normalizedItems = (items || []).map((item, index) =>
    makeItem(
      item.id || `${Date.now()}-${index}`,
      item.name,
      item.price,
      item.originalPrice,
      item.imageTheme,
      item.spec || '',
      item.count,
      item.productId || item.id,
    ),
  );
  const subtotal = Number(
    normalizedItems.reduce((sum, item) => sum + item.price * item.count, 0).toFixed(2),
  );
  const shipping = 0;
  const discount = Math.max(0, Math.min(Number(couponDiscount || 0), subtotal));
  const timestamp = Date.now();
  const order = {
    id: `demo-order-${timestamp}`,
    no: `${timestamp}`,
    status: 'unpaid',
    items: normalizedItems,
    subtotal,
    shipping,
    couponDiscount: discount,
    total: Number((subtotal + shipping - discount).toFixed(2)),
    address: { ...DEFAULT_DEMO_ADDRESS, ...(address || {}) },
    remark: remark || '',
    createdAt: timestamp,
    expiresAt: timestamp + 60 * 60 * 1000,
    payMethod: '',
  };
  const orders = loadDemoOrders();
  orders.unshift(order);
  saveDemoOrders(orders);
  return order;
}

export function updateDemoOrder(id, updates) {
  const orders = loadDemoOrders();
  const index = orders.findIndex((order) => `${order.id}` === `${id}` || `${order.no}` === `${id}`);
  if (index < 0) return null;
  orders[index] = { ...orders[index], ...updates };
  saveDemoOrders(orders);
  return orders[index];
}

export function formatDemoDate(value) {
  const date = new Date(value || Date.now());
  const pad = (number) => `${number}`.padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(
    date.getHours(),
  )}:${pad(date.getMinutes())}`;
}
