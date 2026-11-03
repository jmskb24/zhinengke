<template>
  <view class="chat-goods-card">
    <view class="goods-picture" :class="'goods-picture-' + (goodsData.imageTheme || 'phone')">
      <image v-if="goodsData.picUrl" :src="imageUrl" mode="aspectFill" />
      <text v-else>{{ symbol }}</text>
    </view>
    <view class="goods-info">
      <text class="goods-name">{{ goodsData.spuName || goodsData.name || '商品' }}</text>
      <text class="goods-spec">{{
        goodsData.introduction || goodsData.description || '官方精选商品'
      }}</text>
      <text v-if="specsText" class="goods-options">{{ specsText }}</text>
      <view class="goods-price-line">
        <text class="goods-price">{{ priceText }}</text>
        <text v-if="originalPriceText" class="goods-original-price">{{ originalPriceText }}</text>
      </view>
      <text v-if="salesOrCoupon" class="goods-extra">{{ salesOrCoupon }}</text>
    </view>
  </view>
</template>

<script setup>
  import { computed } from 'vue';
  import { fen2yuan } from '@/sheep/hooks/useGoods';
  import sheep from '@/sheep';

  const props = defineProps({
    goodsData: {
      type: Object,
      default: () => ({}),
    },
  });

  const goodsData = computed(() => props.goodsData || {});
  const symbol = computed(
    () =>
      ({ phone: '◫', headphone: '◉', laptop: '▱', camera: '◎', tea: '◌' }[
        goodsData.value.imageTheme
      ] || '◇'),
  );
  const imageUrl = computed(() => {
    const url = goodsData.value.picUrl;
    if (!url || /^(https?:|wxfile:|blob:|data:|file:)/.test(url)) return url;
    return sheep.$url.cdn(url);
  });

  const priceText = computed(() => {
    const price = goodsData.value.price;
    if (price === null || price === undefined || price === '') {
      return goodsData.value.priceNote || '\u4ef7\u683c\u4ee5\u8be6\u60c5\u4e3a\u51c6';
    }
    return `\uffe5${money(price)}`;
  });

  const originalPriceText = computed(() => {
    const original = Number(goodsData.value.originalPrice || 0);
    const current = Number(goodsData.value.price || 0);
    return original > current ? `\u5212\u7EBF\u4EF7 \uffe5${money(original)}` : '';
  });

  const specsText = computed(() => {
    const specs = goodsData.value.specs;
    if (!specs || typeof specs !== 'object') return '';
    return Object.entries(specs)
      .map(([name, values]) => `${name}\uff1a${Array.isArray(values) ? values.join('\u3001') : values}`)
      .filter((value) => !value.endsWith('\uff1a'))
      .join(' \u00b7 ');
  });

  const salesOrCoupon = computed(() => {
    const sales = goodsData.value.sales ? `\u5DF2\u552E ${goodsData.value.sales}` : '';
    const coupon = goodsData.value.coupon || '';
    return [sales, coupon].filter(Boolean).join(' \u00b7 ');
  });

  function money(value) {
    if (goodsData.value.imageTheme) return Number(value || 0).toFixed(2);
    return fen2yuan(value || 0);
  }
</script>

<style lang="scss" scoped>
  .chat-goods-card {
    display: flex;
    width: 520rpx;
    padding: 18rpx;
    border-radius: 16rpx;
    background: #fff;
  }

  .goods-picture {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 110rpx;
    height: 110rpx;
    flex: 0 0 110rpx;
    overflow: hidden;
    border-radius: 8rpx;
    color: rgba(255, 255, 255, 0.9);
    font-size: 72rpx;
    background: linear-gradient(145deg, #e9edef, #bec5ca);
  }

  .goods-picture image {
    width: 100%;
    height: 100%;
  }

  .goods-picture-phone {
    background: linear-gradient(145deg, #e0e8eb, #8e9f9f);
  }
  .goods-picture-headphone {
    background: linear-gradient(145deg, #f1f2f3, #c6cbd0);
  }
  .goods-picture-laptop {
    background: linear-gradient(145deg, #dce6f5, #96a7c0);
  }
  .goods-picture-camera {
    background: linear-gradient(145deg, #e8ded4, #a99d92);
  }

  .goods-info {
    display: flex;
    flex: 1;
    min-width: 0;
    flex-direction: column;
    margin-left: 18rpx;
  }

  .goods-name {
    overflow: hidden;
    color: #303238;
    font-size: 24rpx;
    font-weight: 700;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .goods-spec {
    display: -webkit-box;
    overflow: hidden;
    margin-top: 9rpx;
    color: #9a9da4;
    font-size: 21rpx;
    line-height: 1.4;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
  }

  .goods-price {
    color: #ef4140;
    font-size: 25rpx;
    font-weight: 800;
  }

  .goods-options {
    overflow: hidden;
    margin-top: 8rpx;
    color: #687080;
    font-size: 20rpx;
    line-height: 1.4;
  }

  .goods-price-line {
    display: flex;
    align-items: baseline;
    margin-top: 8rpx;
  }

  .goods-original-price {
    margin-left: 10rpx;
    color: #a7aab0;
    font-size: 19rpx;
    text-decoration: line-through;
  }

  .goods-extra {
    margin-top: 6rpx;
    color: #a05b42;
    font-size: 19rpx;
    line-height: 1.35;
  }
</style>
