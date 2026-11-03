<template>
  <su-popup :show="show" showClose round="10" backgroundColor="#eee" @close="emits('close')">
    <view class="select-popup">
      <view class="title">
        <span>{{ mode == 'goods' ? '选择商品' : '选择订单' }}</span>
      </view>
      <scroll-view
        class="scroll-box"
        scroll-y="true"
        :scroll-with-animation="true"
        :show-scrollbar="false"
        @scrolltolower="loadmore"
      >
        <view
          class="item"
          v-for="item in state.pagination.data"
          :key="item.id || item.spuId || item.no"
          @click="emits('select', { type: mode, data: item })"
        >
          <template v-if="mode == 'goods'">
            <GoodsItem :goodsData="item" />
          </template>
          <template v-if="mode == 'order'">
            <OrderItem :orderData="item" />
          </template>
        </view>
        <view v-if="state.loadStatus === 'noMore' && !state.pagination.data.length" class="empty-tip">
          {{ mode === 'goods' ? '暂无可发送的商品' : '暂无可发送的订单' }}
        </view>
        <uni-load-more :status="state.loadStatus" :content-text="{ contentdown: '上拉加载更多' }" />
      </scroll-view>
    </view>
  </su-popup>
</template>

<script setup>
  import { reactive, watch } from 'vue';
  import GoodsItem from './goods.vue';
  import OrderItem from './order.vue';
  import OrderApi from '@/sheep/api/trade/order';
  import SpuHistoryApi from '@/sheep/api/product/history';

  const emits = defineEmits(['select', 'close']);
  const props = defineProps({
    mode: {
      type: String,
      default: 'goods',
    },
    show: {
      type: Boolean,
      default: false,
    },
    mockMode: {
      type: Boolean,
      default: false,
    },
  });

  const state = reactive({
    loadStatus: 'noMore',
    loading: false,
    pagination: {
      data: [],
      current_page: 1,
      total: 0,
      last_page: 1,
    },
  });

  let requestGeneration = 0;

  watch(
    [() => props.show, () => props.mode],
    ([isVisible]) => {
      requestGeneration += 1;
      if (!isVisible) return;
      state.pagination = { data: [], current_page: 1, total: 0, last_page: 1 };
      state.loadStatus = 'more';
      state.loading = false;
      getList(1, requestGeneration);
    },
    { immediate: true },
  );

  async function getList(page, generation = requestGeneration, listRows = 5) {
    if (state.loading || generation !== requestGeneration || !props.show) return;
    state.loadStatus = 'loading';
    state.loading = true;
    const mode = props.mode;
    try {
      const response =
        mode === 'goods'
          ? await SpuHistoryApi.getBrowseHistoryPage({
              page,
              list_rows: listRows,
            })
          : await OrderApi.getOrderPage({
              page,
              list_rows: listRows,
            });
      if (generation !== requestGeneration || !props.show || mode !== props.mode) return;
      if (!response || response.code !== 0) {
        throw new Error(response?.msg || '列表加载失败');
      }
      const payload = response.data;
      const source = Array.isArray(payload?.list)
        ? payload.list.filter(isRecord)
        : Array.isArray(payload)
          ? payload.filter(isRecord)
          : [];
      const totalSource =
        payload && payload.total !== undefined && payload.total !== null
          ? payload.total
          : payload && payload.totalCount !== undefined && payload.totalCount !== null
            ? payload.totalCount
            : source.length;
      const total = Number(totalSource) || 0;
      const lastPageSource =
        payload && payload.last_page !== undefined && payload.last_page !== null
          ? payload.last_page
          : payload && payload.pages;
      const responseLastPage = Number(lastPageSource) || 0;
      const lastPage = Math.max(1, responseLastPage, Math.ceil(total / listRows) || 1);
      const data =
        source.length > listRows
          ? source.slice((page - 1) * listRows, page * listRows)
          : source;
      applyPage(data, page, total, lastPage, generation);
    } catch (error) {
      if (generation !== requestGeneration) return;
      console.warn('[chat] failed to load selectable items', error);
      state.loadStatus = 'noMore';
      uni.showToast({ title: error?.message || '商品或订单加载失败', icon: 'none' });
    } finally {
      if (generation === requestGeneration) state.loading = false;
    }
  }

  function applyPage(data, page, total, lastPage, generation) {
    if (generation !== requestGeneration || !props.show) return;
    const existing = page === 1 ? [] : state.pagination.data;
    const seen = new Set(existing.map((item) => String(item.id || item.spuId || item.no || '')));
    const uniqueData = data.filter((item) => {
      const key = String(item.id || item.spuId || item.no || '');
      if (!key || seen.has(key)) return false;
      seen.add(key);
      return true;
    });
    state.pagination = {
      data: [...existing, ...uniqueData],
      current_page: page,
      total,
      last_page: lastPage,
    };
    state.loadStatus = page < lastPage ? 'more' : 'noMore';
  }

  function isRecord(value) {
    return Boolean(value && typeof value === 'object' && !Array.isArray(value));
  }

  function loadmore() {
    if (state.loading || state.loadStatus !== 'more') return;
    getList(state.pagination.current_page + 1, requestGeneration);
  }
</script>

<style lang="scss" scoped>
  .select-popup {
    max-height: 600rpx;

    .title {
      height: 100rpx;
      line-height: 100rpx;
      padding: 0 26rpx;
      background: #fff;
      border-radius: 20rpx 20rpx 0 0;

      span {
        font-size: 32rpx;
        position: relative;

        &::after {
          content: '';
          display: block;
          width: 100%;
          height: 2px;
          z-index: 1;
          position: absolute;
          left: 0;
          bottom: -15px;
          background: var(--ui-BG-Main);
          pointer-events: none;
        }
      }
    }

    .scroll-box {
      height: 500rpx;
    }

    .empty-tip {
      padding: 52rpx 0 30rpx;
      color: #999;
      font-size: 26rpx;
      text-align: center;
    }

    .item {
      background: #fff;
      margin: 26rpx 26rpx 0;
      border-radius: 20rpx;

      :deep() {
        .image {
          width: 140rpx;
          height: 140rpx;
        }
      }
    }
  }
</style>
