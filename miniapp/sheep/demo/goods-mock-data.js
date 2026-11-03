// Offline fallback only. Normal H5/mini-program builds read /app-api/product/spu.
export const mockProducts = [
  { id: 102, name: 'HUAWEI Mate 60 Pro 5G 智能手机', price: '6999.00', originalPrice: '7999.00', sales: '1.2k', salesNumber: 1200, imageTheme: 'phone', picUrl: '/static/img/shop/goods/product-huawei-mate60-pro.png', introduction: '搭载麒麟性能处理器，全新双向卫星通信功能。', description: '超可靠玄武架构，极致美学设计，智能拍摄系统为您带来卓越体验。', colors: ['雅川青', '曜金黑', '砾青'], storage: ['256GB', '512GB', '1TB'], soldCount: '已售 1.2k 件' },
  { id: 103, name: '联想小新 Pro 14 高性能轻薄笔记本电脑', price: '4299.00', originalPrice: '4699.00', sales: '860', salesNumber: 860, imageTheme: 'laptop', picUrl: '/static/img/shop/goods/product-lenovo-xiaoxin-pro14.png', introduction: '2.8K 高清屏，长续航，轻薄便携。', description: '办公学习和创作都能轻松应对。', colors: ['深空灰', '冰晶白'], storage: ['16GB+512GB', '32GB+1TB'], soldCount: '已售 860 件' },
  { id: 104, name: '便携式智能运动相机套装', price: '899.00', originalPrice: '1099.00', sales: '532', salesNumber: 532, imageTheme: 'camera', picUrl: '/static/img/shop/goods/product-action-camera-kit.png', introduction: '超清防抖，轻巧耐用。', description: '记录每个精彩瞬间，适合旅行和户外运动。', colors: ['曜石黑'], storage: ['标准套装', '大容量套装'], soldCount: '已售 532 件' },
  { id: 101, name: '索尼（SONY）WH-CH510 无线立体声耳机', price: '329.00', originalPrice: '399.00', sales: '1.2k', salesNumber: 1200, imageTheme: 'headphone', picUrl: '/static/img/shop/goods/product-sony-wh-ch510.png', introduction: '学生网课、商务办公均适用。', description: '续航持久，轻巧舒适，随时享受清晰好声音。', colors: ['白色', '黑色', '蓝色'], storage: ['标准版'], soldCount: '已售 1.2k 件' },
];

export function getMockProduct(id) {
  const target = Number(id);
  return mockProducts.find((item) => Number(item.id) === target) || mockProducts[0];
}
