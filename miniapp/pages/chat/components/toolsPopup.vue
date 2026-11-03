<template>
  <su-popup class="chat-tools-popup" :show="showTools" @close="handleClose">
    <view class="ss-modal-box ss-flex-col">
      <slot></slot>
      <view class="content ss-flex ss-flex-1">
        <template v-if="toolsMode === 'emoji'">
          <swiper
            class="emoji-swiper"
            :indicator-dots="true"
            circular
            indicator-active-color="#7063D2"
            indicator-color="rgba(235, 231, 255, 1)"
            :autoplay="false"
            :interval="3000"
            :duration="1000"
          >
            <swiper-item v-for="emoji in emojiPage" :key="emoji">
              <view class="ss-flex ss-flex-wrap">
                <image
                  v-for="item in emoji"
                  :key="item"
                  class="emoji-img"
                  :src="sheep.$url.cdn(`/static/img/chat/emoji/${item.file}`)"
                  @click.stop="onEmoji(item)"
                >
                </image>
              </view>
            </swiper-item>
          </swiper>
        </template>
        <template v-else>
          <view class="image" @click.stop="chooseImage">
            <uni-icons type="camera" size="30" color="#646870" />
            <view>图片</view>
          </view>
          <view class="goods" @click.stop="onShowSelect('goods')">
            <uni-icons type="shop" size="30" color="#646870" />
            <view>商品</view>
          </view>
          <view class="order" @click.stop="onShowSelect('order')">
            <uni-icons type="list" size="30" color="#646870" />
            <view>订单</view>
          </view>
        </template>
      </view>
    </view>
  </su-popup>
</template>

<script setup>
  import { emojiPage } from '@/pages/chat/util/emoji';
  import sheep from '@/sheep';

  const props = defineProps({
    toolsMode: {
      type: String,
      default: '',
    },
    showTools: {
      type: Boolean,
      default: () => false,
    },
  });
  const emits = defineEmits(['onEmoji', 'imageSelect', 'chooseImage', 'onShowSelect', 'close']);

  function handleClose() {
    emits('close');
  }

  function onEmoji(emoji) {
    emits('onEmoji', emoji);
  }

  function chooseImage() {
    emits('chooseImage');
  }

  function onShowSelect(mode) {
    emits('onShowSelect', mode);
  }
</script>

<style scoped lang="scss">
  /* #ifdef H5 */
  :deep([name='content']) {
    transform: translateY(0) !important;
  }

  :deep([name='mask']) {
    opacity: 1 !important;
  }

  :deep(.uni-popup__wrapper) {
    width: 100%;
    box-sizing: border-box;
  }
  /* #endif */

  .content {
    width: 100%;
    align-content: space-around;
    border-top: 1px solid #dfdfdf;
    padding: 20rpx 0 0;

    .emoji-swiper {
      width: 100%;
      height: 280rpx;
      padding: 0 20rpx;

      .emoji-img {
        width: 50rpx;
        height: 50rpx;
        display: inline-block;
        margin: 10rpx;
      }
    }

    .image,
    .goods,
    .order {
      position: relative;
      z-index: 2;
      width: 33.3%;
      height: 280rpx;
      text-align: center;
      font-size: 24rpx;
      color: #333;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      pointer-events: auto;
      cursor: pointer;

      :deep(.uni-icons) {
        width: 50rpx;
        height: 50rpx;
        margin-bottom: 21rpx;
      }
    }
  }
</style>
