<template>
  <view class="send-wrap ss-flex">
    <view v-if="humanMode" class="human-tool-button" @click.stop="onCallService">
      <uni-icons type="phone" size="22" color="#666970" />
    </view>
    <view v-if="humanMode" class="human-tool-button" @click.stop="onCamera">
      <uni-icons type="camera" size="22" color="#666970" />
    </view>
    <view
      v-else
      class="tool-button"
      :class="{ 'is-active': toolsMode === 'tools' }"
      role="button"
      aria-label="打开聊天工具"
      @click.stop="onTools('tools')"
    >
      <uni-icons type="plusempty" size="25" color="#777a81" />
    </view>
    <view class="left ss-flex ss-flex-1">
      <optimize-input
        class="ss-flex-1 ss-p-l-22"
        :inputBorder="false"
        :clearable="false"
        v-model="message"
        placeholder="请输入你要咨询的问题"
        @confirm="sendMessage"
      ></optimize-input>
    </view>
    <view
      class="ss-reset-button send-btn"
      :class="{ 'is-disabled': !message.trim() }"
      role="button"
      :aria-disabled="!message.trim()"
      @click.stop="sendMessage"
    >
      <text>发送</text>
    </view>
  </view>
</template>

<script setup>
  import { computed } from 'vue';
  import OptimizeInput from '@/pages/chat/components/optimize-input.vue';

  const props = defineProps({
    modelValue: {
      type: String,
      default: '',
    },
    toolsMode: {
      type: String,
      default: '',
    },
    humanMode: {
      type: Boolean,
      default: false,
    },
  });
  const emits = defineEmits([
    'update:modelValue',
    'onTools',
    'sendMessage',
    'onCamera',
    'callService',
  ]);
  const message = computed({
    get() {
      return props.modelValue;
    },
    set(newValue) {
      emits(`update:modelValue`, newValue);
    },
  });

  let lastToolsAt = 0;
  function onTools(mode) {
    const now = Date.now();
    if (now - lastToolsAt < 300) return;
    lastToolsAt = now;
    emits('onTools', mode);
  }

  let lastSendAt = 0;
  function sendMessage() {
    if (!String(message.value || '').trim()) return;
    const now = Date.now();
    if (now - lastSendAt < 250) return;
    lastSendAt = now;
    emits('sendMessage');
  }

  function onCamera() {
    emits('onCamera');
  }

  function onCallService() {
    emits('callService');
  }
</script>

<style scoped lang="scss">
  .send-wrap {
    position: relative;
    z-index: 21;
    padding: 18rpx 20rpx;
    background: #fff;
    pointer-events: auto;

    .left {
      height: 64rpx;
      border-radius: 32rpx;
      background: var(--ui-BG-1);
    }

    .tool-button {
      position: relative;
      z-index: 22;
      display: flex;
      align-items: center;
      justify-content: center;
      width: 88rpx;
      height: 88rpx;
      flex: 0 0 88rpx;
      margin-right: 10rpx;
      transform: rotate(0deg);
      transition: all linear 0.2s;
      pointer-events: auto;
      user-select: none;
      cursor: pointer;

      &.is-active {
        transform: rotate(45deg);
      }
    }

    .human-tool-button {
      position: relative;
      z-index: 22;
      display: flex;
      align-items: center;
      justify-content: center;
      width: 48rpx;
      height: 64rpx;
      flex: 0 0 48rpx;
      margin-right: 8rpx;
      pointer-events: auto;
    }

    .send-btn {
      position: relative;
      z-index: 22;
      width: 100rpx;
      height: 60rpx;
      line-height: 60rpx;
      border-radius: 30rpx;
      background: linear-gradient(90deg, var(--ui-BG-Main), var(--ui-BG-Main-gradient));
      font-size: 26rpx;
      color: #fff;
      margin-left: 11rpx;
      pointer-events: auto;
      user-select: none;
      cursor: pointer;
    }

    .send-btn.is-disabled {
      opacity: 0.72;
    }
  }
</style>
