<template>
  <view class="chat-list-layout">
    <scroll-view
      :scroll-into-view="scrollTarget"
      class="chat-scroll-view"
      scroll-y
      :refresher-enabled="false"
      @scroll="onScroll"
      @scrolltoupper="loadMoreHistory"
      @scrolltolower="onReachedBottom"
    >
      <view class="message-container">
        <slot name="top" />
        <view v-if="isLoading" class="loading-more">
          <text>加载中...</text>
        </view>
        <view class="message-list">
          <view v-for="(item, index) in messageList" :key="item.id" class="message-item">
            <MessageListItem
              :message="item"
              :message-index="index"
              :message-list="messageList"
              @quick-reply="onQuickReply"
            />
          </view>
        </view>
        <view id="chat-bottom-anchor" class="chat-bottom-anchor" />
      </view>
    </scroll-view>

    <view v-if="showTip" class="back-bottom-row" @click="scrollToBottom">
      <text class="back-bottom-button">
        {{ showNewMessageTip ? '有新消息 · 回到底部' : '回到底部' }}
      </text>
    </view>

    <view class="chat-composer" :style="{ paddingBottom: safeAreaInsetsBottom }">
      <slot name="bottom" />
    </view>
  </view>
</template>

<script setup>
  import MessageListItem from '@/pages/chat/components/messageListItem.vue';
  import { getCurrentInstance, nextTick, onBeforeUnmount, onMounted, reactive, ref } from 'vue';
  import KeFuApi from '@/sheep/api/promotion/kefu';
  import { isEmpty, formatDate } from '@/sheep/helper/utils';
  import sheep from '@/sheep';
  import { loadDemoChatMessages, saveDemoChatMessages } from '@/pages/chat/mock-data';

  const props = defineProps({
    mockMode: {
      type: Boolean,
      default: false,
    },
    sessionId: {
      type: String,
      default: '',
    },
  });
  const emits = defineEmits(['quick-reply', 'keyboard-height', 'messages-changed']);
  const instance = getCurrentInstance();

  const { safeAreaInsets } = sheep.$platform.device;
  const safeAreaInsetsBottom = `${safeAreaInsets.bottom}px`;
  const messageList = ref([]);
  const showTip = ref(false);
  const showNewMessageTip = ref(false);
  const isLoading = ref(false);
  const hasMore = ref(true);
  const keyboardHeight = ref(0);
  const viewportHeight = ref(0);
  const isAtBottom = ref(true);
  const scrollTarget = ref('');
  const refreshMessage = ref(false);
  const queryParams = reactive({
    no: 1,
    limit: 20,
    createTime: undefined,
  });

  let resizeHandler;
  let keyboardHeightChangeHandler;
  let lastScrollTop = 0;

  function messageTime(message) {
    const value = message?.createTime;
    if (typeof value === 'number') return value;
    const time = new Date(value).getTime();
    return Number.isNaN(time) ? 0 : time;
  }

  // 列表统一按时间正序展示，页面底部是最新消息。
  function chronological(items = []) {
    return [...items].sort((left, right) => messageTime(left) - messageTime(right));
  }

  function getNewMessages(items) {
    const knownIds = new Set(messageList.value.map((item) => item.id).filter(Boolean));
    return items.filter((item) => {
      if (!item.id) return true;
      if (knownIds.has(item.id)) return false;
      knownIds.add(item.id);
      return true;
    });
  }

  function updateHistoryCursor(data) {
    const oldestMessage = [...data].sort(
      (left, right) => messageTime(left) - messageTime(right),
    )[0];
    if (oldestMessage) queryParams.createTime = formatDate(oldestMessage.createTime);
  }

  async function getMessageList() {
    isLoading.value = true;
    try {
      if (props.mockMode) {
        messageList.value = chronological(loadDemoChatMessages());
        emits('messages-changed', messageList.value);
        hasMore.value = false;
        await nextTick();
        measureScrollViewport();
        await scrollToBottom();
        return;
      }

      const { data } = await KeFuApi.getKefuMessageList({ ...queryParams, sessionId: props.sessionId });
      if (isEmpty(data)) {
        hasMore.value = false;
        refreshMessage.value = false;
        return;
      }

      if (refreshMessage.value) {
        const latestMessages = chronological(getNewMessages(data));
        messageList.value = chronological([...messageList.value, ...latestMessages]);
        emits('messages-changed', messageList.value);
        hasMore.value = data.length >= queryParams.limit;
        updateHistoryCursor(data);
        refreshMessage.value = false;
        await nextTick();
        measureScrollViewport();
        if (isAtBottom.value) {
          await scrollToBottom();
        } else if (latestMessages.length) {
          showTip.value = true;
          showNewMessageTip.value = true;
        }
        return;
      }

      if (queryParams.no > 1) {
        if (data.length < queryParams.limit) hasMore.value = false;
        const historyMessages = chronological(getNewMessages(data));
        if (historyMessages.length) {
          messageList.value = [...historyMessages, ...messageList.value];
        }
        updateHistoryCursor(data);
        return;
      }

      messageList.value = chronological(data);
      emits('messages-changed', messageList.value);
      hasMore.value = data.length >= queryParams.limit;
      updateHistoryCursor(data);
      await nextTick();
      measureScrollViewport();
      await scrollToBottom();
    } finally {
      isLoading.value = false;
    }
  }

  async function loadMoreHistory() {
    if (isLoading.value || !hasMore.value || props.mockMode) return;
    queryParams.no += 1;
    await getMessageList();
  }

  async function refreshMessageList(message = undefined) {
    const shouldFollow = isAtBottom.value;
    if (props.mockMode) {
      if (message) {
        messageList.value = chronological([...messageList.value, message]);
        emits('messages-changed', messageList.value);
        saveDemoChatMessages(messageList.value);
      } else {
        messageList.value = chronological(loadDemoChatMessages());
      }
      await nextTick();
      if (shouldFollow) {
        await scrollToBottom();
      } else if (message) {
        showTip.value = true;
        showNewMessageTip.value = true;
      }
      return;
    }

    if (typeof message !== 'undefined') {
      messageList.value = chronological([...messageList.value, message]);
      emits('messages-changed', messageList.value);
      await nextTick();
      if (shouldFollow) {
        await scrollToBottom();
      } else {
        showTip.value = true;
        showNewMessageTip.value = true;
      }
      return;
    }

    queryParams.no = 1;
    queryParams.createTime = undefined;
    refreshMessage.value = true;
    await getMessageList();
  }

  async function scrollToBottom() {
    isAtBottom.value = true;
    showTip.value = false;
    showNewMessageTip.value = false;
    scrollTarget.value = '';
    await nextTick();
    scrollTarget.value = 'chat-bottom-anchor';
  }

  function measureScrollViewport() {
    if (!instance) return;
    uni
      .createSelectorQuery()
      .in(instance.proxy)
      .select('.chat-scroll-view')
      .boundingClientRect((rect) => {
        if (rect) viewportHeight.value = rect.height;
      })
      .exec();
  }

  function onReachedBottom() {
    isAtBottom.value = true;
    showTip.value = false;
    showNewMessageTip.value = false;
  }

  function onScroll(event) {
    const { scrollTop, scrollHeight } = event.detail || {};
    if (Number.isFinite(scrollHeight) && viewportHeight.value > 0) {
      isAtBottom.value = scrollHeight - scrollTop - viewportHeight.value <= 56;
    } else if (Number.isFinite(scrollTop) && scrollTop < lastScrollTop - 2) {
      isAtBottom.value = false;
    }
    if (Number.isFinite(scrollTop)) lastScrollTop = scrollTop;
    showTip.value = !isAtBottom.value;
    if (isAtBottom.value) showNewMessageTip.value = false;
  }

  function setKeyboardHeight(height) {
    if (keyboardHeight.value === height) return;
    keyboardHeight.value = height;
    emits('keyboard-height', height);
    nextTick(() => {
      measureScrollViewport();
      if (height > 0) scrollToBottom();
    });
  }

  function setupKeyboardListeners() {
    // #ifdef H5
    resizeHandler = () => {
      const activeElement = document.activeElement;
      if (activeElement?.tagName === 'INPUT' || activeElement?.tagName === 'TEXTAREA') {
        const viewport = window.visualViewport;
        const visualHeight =
          viewport && viewport.height !== undefined && viewport.height !== null
            ? viewport.height
            : window.innerHeight;
        setKeyboardHeight(Math.max(0, window.innerHeight - visualHeight));
      } else {
        setKeyboardHeight(0);
      }
    };
    window.addEventListener('resize', resizeHandler);
    window.visualViewport?.addEventListener('resize', resizeHandler);
    // #endif

    // #ifdef MP-WEIXIN
    keyboardHeightChangeHandler = (result) => setKeyboardHeight(result.height || 0);
    uni.onKeyboardHeightChange(keyboardHeightChangeHandler);
    // #endif
  }

  function removeKeyboardListeners() {
    // #ifdef H5
    if (resizeHandler) window.removeEventListener('resize', resizeHandler);
    if (resizeHandler) window.visualViewport?.removeEventListener('resize', resizeHandler);
    // #endif

    // #ifdef MP-WEIXIN
    if (keyboardHeightChangeHandler && typeof uni.offKeyboardHeightChange === 'function') {
      uni.offKeyboardHeightChange(keyboardHeightChangeHandler);
    }
    // #endif
  }

  defineExpose({ getMessageList, refreshMessageList });

  function onQuickReply(reply) {
    emits('quick-reply', reply);
  }

  onMounted(() => {
    queryParams.no = 1;
    queryParams.createTime = undefined;
    setupKeyboardListeners();
    nextTick(measureScrollViewport);
    getMessageList();
  });

  onBeforeUnmount(removeKeyboardListeners);
</script>

<style lang="scss" scoped>
  .chat-list-layout {
    position: relative;
    display: flex;
    flex: 1 1 0;
    flex-direction: column;
    width: 100%;
    height: 100%;
    min-height: 0;
    overflow: hidden;
  }

  .chat-scroll-view {
    width: 100%;
    height: 0;
    flex: 1 1 0;
    min-height: 0;
    background-color: #f5f6f8;
  }

  .message-container {
    display: flex;
    width: 100%;
    min-height: 100%;
    flex-direction: column;
    justify-content: flex-start;
    box-sizing: border-box;
    padding: 16rpx 0 20rpx;
  }

  .message-list {
    display: flex;
    width: 100%;
    margin-top: auto;
    flex-direction: column;
  }

  .message-item {
    margin-bottom: 10px;
  }

  .chat-bottom-anchor {
    width: 1px;
    height: 1px;
    flex: 0 0 1px;
  }

  .loading-more {
    display: flex;
    width: 100%;
    height: 40px;
    flex: 0 0 40px;
    align-items: center;
    justify-content: center;
    color: #999;
    font-size: 14px;
  }

  .back-bottom-row {
    display: flex;
    flex: 0 0 auto;
    align-items: center;
    justify-content: center;
    padding: 8px 12px;
    background: #f5f6f8;
  }

  .back-bottom-button {
    min-width: 120px;
    padding: 7px 16px;
    border: 1px solid #f2c7c5;
    border-radius: 20px;
    color: #df4642;
    background: #fff;
    box-shadow: 0 2px 8px rgba(45, 50, 60, 0.08);
    font-size: 12px;
    line-height: 1.2;
    text-align: center;
  }

  .chat-composer {
    position: relative;
    z-index: 20;
    flex: 0 0 auto;
    background: #fff;
    pointer-events: auto;
    box-shadow: 0 -2px 12px rgba(40, 44, 52, 0.06);
  }
</style>
