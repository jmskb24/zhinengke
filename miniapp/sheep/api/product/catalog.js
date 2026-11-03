import SpuApi from '@/sheep/api/product/spu';

export function normalizeCatalogProduct(source = {}) {
  const price = Number(source.price ?? source.salePrice ?? source.minPrice ?? 0);
  const originalPrice = Number(source.originalPrice ?? source.marketPrice ?? source.maxPrice ?? price);
  const specs = source.specs || {};
  const colors = source.colors || specs['颜色'] || [];
  const storage = source.storage || specs['存储版本'] || specs['配置版本'] || specs['套装版本'] || specs['版本'] || [];
  const salesNumber = Number(source.salesNumber ?? source.sales ?? 0);
  return {
    ...source,
    id: source.id,
    spuId: source.spuId || source.id,
    name: source.name || source.spuName || '',
    keyword: source.keyword || (source.keywords || []).join(' '),
    introduction: source.introduction || source.description || '',
    description: source.description || source.introduction || '',
    price: price.toFixed(2),
    originalPrice: originalPrice.toFixed(2),
    sales: source.sales || source.soldCount || String(salesNumber),
    salesNumber,
    soldCount: source.soldCount || `已售 ${source.sales || salesNumber} 件`,
    imageTheme: source.imageTheme || 'phone',
    picUrl: source.picUrl || source.mainImageUrl || source.sliderPicUrls?.[0] || '',
    gallery: source.gallery || source.sliderPicUrls || [],
    colors: Array.isArray(colors) ? colors : [colors],
    storage: Array.isArray(storage) ? storage : [storage],
    specs,
    coupon: source.coupon || '满 1000 元立减 100 元',
  };
}

const CatalogApi = {
  async list(keyword = '') {
    const { data } = await SpuApi.getSpuPage({ pageNo: 1, pageSize: 100, keyword });
    const items = Array.isArray(data) ? data : (data?.list || data?.records || []);
    return items.map(normalizeCatalogProduct);
  },
  async detail(id) {
    const { data } = await SpuApi.getSpuDetail(id);
    return data ? normalizeCatalogProduct(data) : null;
  },
};

export default CatalogApi;
