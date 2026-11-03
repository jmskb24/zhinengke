// 购物车本地演示数据。
// 接入后端时，可保留字段结构并将 loadDemoCart/saveDemoCart 替换为接口调用。
export const DEMO_CART_STORAGE_KEY = 'demo-cart-items';

export function createDefaultCartItems() {
  return [
    {
      id: 101,
      productId: 101,
      spuId: 'spu_sony_wh_ch510',
      name: '索尼（SONY）WH-CH510 无线立体声耳机',
      price: 329,
      originalPrice: 399,
      imageTheme: 'headphone',
      picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png',
      spec: '颜色：白色｜版本：标准版',
      count: 1,
      selected: true,
    },
    {
      id: 102,
      productId: 102,
      spuId: 'spu_huawei_mate_60_pro_5g',
      name: 'HUAWEI Mate 60 Pro 5G 智能手机',
      price: 6999,
      originalPrice: 7999,
      imageTheme: 'phone',
      picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png',
      spec: '颜色：雅川青｜存储：512GB',
      count: 1,
      selected: true,
    },
    {
      id: 103,
      productId: 103,
      spuId: 'spu_lenovo_xiaoxin_pro_14',
      name: '联想小新 Pro 14 高性能轻薄笔记本电脑',
      price: 4299,
      originalPrice: 4699,
      imageTheme: 'laptop',
      picUrl: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png',
      spec: '颜色：深空灰｜配置：16GB+512GB',
      count: 1,
      selected: true,
    },
    {
      id: 104,
      productId: 104,
      spuId: 'spu_portable_smart_action_camera_kit',
      name: '便携式智能运动相机套装',
      price: 899,
      originalPrice: 1099,
      imageTheme: 'camera',
      picUrl: '/static/img/shop/goods/product-action-camera-kit.png',
      spec: '颜色：曜石黑｜套装：标准套装',
      count: 1,
      selected: true,
    },
  ];
}

export function loadDemoCart() {
  const cached = uni.getStorageSync(DEMO_CART_STORAGE_KEY);
  if (Array.isArray(cached)) {
    const catalog = Object.fromEntries(createDefaultCartItems().map((item) => [String(item.id), item]));
    const normalized = cached
      .map((item) => {
        const canonical = catalog[String(item?.id)];
        if (!canonical) return null;
        return {
          ...canonical,
          ...item,
          productId: canonical.productId,
          spuId: canonical.spuId,
          picUrl: canonical.picUrl,
          count: Math.max(1, Number(item.count || 1)),
        };
      })
      .filter(Boolean);
    if (normalized.length !== cached.length || normalized.some((item, index) => item.picUrl !== cached[index]?.picUrl)) {
      saveDemoCart(normalized);
    }
    return normalized;
  }
  const defaults = createDefaultCartItems();
  saveDemoCart(defaults);
  return defaults;
}

export function saveDemoCart(items) {
  uni.setStorageSync(DEMO_CART_STORAGE_KEY, items);
}
