<template>
  <view class="chat-order-card">
    <view class="order-header">
      <text>订单号：{{ orderData.no || orderData.orderNo || orderData.id }}</text>
      <text class="order-status">{{ statusLabel }}</text>
    </view>
    <view v-for="item in items" :key="item.id" class="order-item">
      <view class="item-picture" :class="'item-picture-' + itemTheme(item)">
        <image v-if="item.picUrl" :src="resolveImage(item.picUrl)" mode="aspectFill" />
        <text v-else>{{ itemSymbol(item) }}</text>
      </view>
      <view class="item-info">
        <text class="item-name">{{ itemName(item) }}</text>
        <text class="item-spec">{{ itemSpec(item) }}</text>
        <text class="item-price">￥{{ itemPrice(item) }}</text>
      </view>
      <text class="item-count">x{{ item.count || 1 }}</text>
    </view>
    <view class="order-total">
      <text>共 {{ itemCount }} 件商品</text>
      <text class="total-price">￥{{ money(orderAmount(orderData)) }}</text>
    </view>
  </view>
</template>

<script setup>
  import { computed } from 'vue';
  import sheep from '@/sheep';
  import { fen2yuan, formatOrderStatus } from '@/sheep/hooks/useGoods';

  const props = defineProps({
    orderData: {
      type: Object,
      default: () => ({}),
    },
  });

  const orderData = computed(() => props.orderData || {});
  const items = computed(() => orderData.value.items || []);
  const itemCount = computed(() =>
    items.value.reduce((sum, item) => sum + Number(item.count || 1), 0),
  );
  const isDemoOrder = computed(() => orderData.value.total !== undefined);

  const statusLabel = computed(() => {
    const status = orderData.value.status;
    if (typeof status === 'string') {
      return (
        {
          unpaid: '待付款',
          shipping: '待发货',
          receiving: '待收货',
          comment: '待评价',
          'after-sale': '退款/售后',
          completed: '已完成',
          cancelled: '已取消',
          expired: '已关闭',
        }[status] || status
      );
    }
    try {
      return formatOrderStatus(orderData.value);
    } catch (error) {
      return '订单处理中';
    }
  });

  function itemName(item) {
    return item.spuName || item.name || '商品';
  }

  function itemSpec(item) {
    if (item.spec) return item.spec;
    return (item.properties || []).map((property) => property.valueName).join(' ') || '官方标配';
  }

  function itemPrice(item) {
    const price = item.price || 0;
    return isDemoOrder.value ? Number(price).toFixed(2) : fen2yuan(price);
  }

  function itemTheme(item) {
    return item.imageTheme || 'phone';
  }

  function resolveImage(url) {
    if (/^(https?:|wxfile:|blob:|data:|file:)/.test(url)) return url;
    return sheep.$url.cdn(url);
  }

  function itemSymbol(item) {
    return (
      { phone: '◫', headphone: '◉', laptop: '▱', camera: '◎', tea: '◌' }[itemTheme(item)] || '◇'
    );
  }

  function money(value) {
    if (isDemoOrder.value) return Number(value || 0).toFixed(2);
    return fen2yuan(value || 0);
  }

  function orderAmount(order) {
    if (!order) return 0;
    if (order.total !== undefined && order.total !== null) return order.total;
    return order.payPrice;
  }
</script>

<style lang="scss" scoped>
  .chat-order-card {
    width: 520rpx;
    overflow: hidden;
    border-radius: 16rpx;
    background: #fff;
    box-shadow: 0 4rpx 18rpx rgba(34, 37, 45, 0.06);
  }

  .order-header,
  .order-total {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 18rpx 22rpx;
    color: #85888f;
    font-size: 21rpx;
  }

  .order-header {
    border-bottom: 1rpx solid #f0f0f1;
  }

  .order-status {
    color: #ef4140;
  }

  .order-item {
    display: flex;
    align-items: center;
    padding: 18rpx 22rpx;
    border-bottom: 1rpx solid #f0f0f1;
  }

  .item-picture {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 92rpx;
    height: 92rpx;
    flex: 0 0 92rpx;
    overflow: hidden;
    border-radius: 8rpx;
    color: rgba(255, 255, 255, 0.9);
    font-size: 60rpx;
    background: linear-gradient(145deg, #eef0f1, #c7cdd2);
  }

  .item-picture image {
    width: 100%;
    height: 100%;
  }

  .item-picture-phone {
    background: linear-gradient(145deg, #e0e7eb, #8ea09f);
  }
  .item-picture-headphone {
    background: linear-gradient(145deg, #f2f3f4, #c4c9ce);
  }
  .item-picture-laptop {
    background: linear-gradient(145deg, #dae5f4, #96a5bd);
  }
  .item-picture-camera {
    background: linear-gradient(145deg, #e8dfd6, #a89d93);
  }

  .item-info {
    display: flex;
    flex: 1;
    min-width: 0;
    flex-direction: column;
    margin-left: 16rpx;
  }

  .item-name {
    overflow: hidden;
    color: #303238;
    font-size: 23rpx;
    font-weight: 700;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .item-spec {
    overflow: hidden;
    margin-top: 6rpx;
    color: #9b9ea5;
    font-size: 20rpx;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .item-price {
    margin-top: 6rpx;
    color: #ef4140;
    font-size: 24rpx;
    font-weight: 800;
  }

  .item-count {
    align-self: flex-end;
    margin-bottom: 5rpx;
    color: #9da0a7;
    font-size: 20rpx;
  }

  .order-total {
    justify-content: flex-end;
    gap: 10rpx;
  }

  .total-price {
    color: #24262b;
    font-size: 24rpx;
    font-weight: 800;
  }
</style>
