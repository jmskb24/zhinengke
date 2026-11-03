<template>
  <s-layout
    class="chat-layout"
    :title="humanMode ? '人工客服' : '在线客服'"
    :inner-navbar-options="{ forceLight: true, opacity: false, bg: 'bg-white' }"
    navbar="inner"
  >
    <view class="chat-page" :style="chatPageStyle">
      <view class="service-header">
        <view class="service-avatar" :class="{ 'human-avatar': humanMode }">
          <uni-icons :type="humanMode ? 'person' : 'headphones'" size="26" color="#ef4140" />
          <view class="online-dot" />
        </view>
        <view class="service-copy">
          <text class="service-name">{{ humanMode ? '客服小棠' : '在线客服' }}</text>
          <text class="service-status">{{
            humanMode ? '工号：KF0086 · 已服务328人' : '工作时间 09:00-18:00'
          }}</text>
        </view>
        <view class="service-header-actions">
          <text v-if="!conversationEnded" class="end-service-button" @click="endConversation"
            >结束</text
          >
          <uni-icons v-if="humanMode" type="phone" size="21" color="#4c5057" @click="callService" />
          <uni-icons v-else type="info" size="21" color="#7f838b" @click="showServiceHours" />
        </view>
      </view>

      <MessageList
        ref="messageListRef"
        class="chat-message-panel"
        :session-id="conversationId"
        :mock-mode="isMock"
        @quick-reply="onQuickReply"
        @keyboard-height="onKeyboardHeight"
        @messages-changed="onMessagesChanged"
      >
        <template #top>
          <view v-if="chat.contextOrder" class="order-context-card">
            <view class="context-product-row">
              <view
                class="context-product-picture"
                :class="'context-picture-' + (chat.contextOrder.items?.[0]?.imageTheme || 'phone')"
              >
                <image
                  v-if="chat.contextOrder.items?.[0]?.picUrl"
                  :src="sheep.$url.cdn(chat.contextOrder.items[0].picUrl)"
                  mode="aspectFill"
                />
                <text v-else>{{ orderSymbol(chat.contextOrder.items?.[0]) }}</text>
              </view>
              <view class="context-product-info">
                <text class="context-product-name">
                  {{ chat.contextOrder.items?.[0]?.name || chat.contextOrder.items?.[0]?.spuName }}
                </text>
                <text class="context-order-price">
                  ￥{{ contextOrderPrice }}
                  <text>{{ orderStatusLabel(chat.contextOrder) }}</text>
                </text>
              </view>
            </view>
            <view class="context-actions">
              <view @click="openOrderDetail">
                <uni-icons type="paperplane" size="21" color="#ef4140" />
                <text>查物流</text>
              </view>
              <view @click="showAddressTip">
                <uni-icons type="location" size="21" color="#ef4140" />
                <text>改地址</text>
              </view>
              <view @click="openAfterSale">
                <uni-icons type="reload" size="21" color="#ef4140" />
                <text>申请售后</text>
              </view>
              <view @click="showInvoiceTip">
                <uni-icons type="list" size="21" color="#ef4140" />
                <text>开发票</text>
              </view>
            </view>
          </view>
        </template>
        <template #bottom>
          <view v-if="conversationEnded" class="conversation-ended-bar">
            <text>本次服务已结束</text>
            <text class="ended-evaluation-link" @click="openServiceEvaluation">去评价</text>
          </view>
          <message-input
            v-else
            v-model="chat.msg"
            :human-mode="humanMode"
            @on-tools="onTools"
            @send-message="onSendMessage"
            @on-camera="chooseImage"
            @call-service="callService"
            :auto-focus="false"
            :show-char-count="true"
            :max-length="500"
          />
        </template>
      </MessageList>

      <view v-if="showEvaluationCompleted && serviceEvaluation" class="evaluation-completed-card">
        <view class="evaluation-completed-copy">
          <text class="evaluation-completed-title">服务评价已完成</text>
          <view class="evaluation-completed-rating">
            <uni-icons
              v-for="star in 5"
              :key="star"
              type="star-filled"
              size="19"
              :color="star <= Number(serviceEvaluation.rating) ? '#f9bd00' : '#d7dbe1'"
            />
            <text>{{ evaluationRatingText }}</text>
          </view>
          <text v-if="evaluationTagsText" class="evaluation-completed-tags"
            >服务标签：{{ evaluationTagsText }}</text
          >
        </view>
        <text class="evaluation-completed-close" @click="dismissEvaluationCompleted">×</text>
      </view>
      <view
        v-else-if="showEvaluationPrompt"
        class="evaluation-prompt-card"
        @click="openServiceEvaluation"
      >
        <view class="evaluation-prompt-copy">
          <text class="evaluation-prompt-title">服务评价</text>
          <text class="evaluation-prompt-text">{{ evaluationPromptText }}</text>
        </view>
        <text class="evaluation-prompt-action" @click.stop="openServiceEvaluation">去评价</text>
        <text class="evaluation-prompt-close" @click.stop="dismissEvaluationPrompt">×</text>
      </view>
    </view>

    <tools-popup
      :show-tools="chat.showTools"
      :tools-mode="chat.toolsMode"
      @close="handleToolsClose"
      @on-emoji="onEmoji"
      @choose-image="chooseImage"
      @on-show-select="onShowSelect"
    >
      <message-input
        v-if="!conversationEnded"
        v-model="chat.msg"
        :human-mode="humanMode"
        @on-tools="onTools"
        @send-message="onSendMessage"
        @on-camera="chooseImage"
        @call-service="callService"
        :auto-focus="false"
        :show-char-count="true"
        :max-length="500"
      />
    </tools-popup>

    <SelectPopup
      :mode="chat.selectMode"
      :show="chat.showSelect"
      :mock-mode="isMock"
      @select="onSelect"
      @close="chat.showSelect = false"
    />
  </s-layout>
</template>

<script setup>
  import { computed, reactive, ref, toRefs } from 'vue';
  import { nextTick } from 'vue';
  import { onBackPress, onHide, onLoad, onShow, onUnload } from '@dcloudio/uni-app';
  import sheep from '@/sheep';
  import MessageList from '@/pages/chat/components/messageList.vue';
  import ToolsPopup from '@/pages/chat/components/toolsPopup.vue';
  import MessageInput from '@/pages/chat/components/messageInput.vue';
  import SelectPopup from '@/pages/chat/components/select-popup.vue';
  import {
    KeFuMessageContentTypeEnum,
    UserTypeEnum,
    WebSocketMessageTypeConstants,
  } from '@/pages/chat/util/constants';
  import FileApi from '@/sheep/api/infra/file';
  import KeFuApi from '@/sheep/api/promotion/kefu';
  import { useWebSocket } from './util/useWebSocket';
  import { jsonParse } from '@/sheep/helper/utils';
  import {
    createImageMessage,
    createOrderMessage,
    createSystemMessage,
    createTextMessage,
    ensureDemoChatOrder,
  } from './mock-data';
  import { getServiceEvaluationResult } from './service-evaluation-data';
  import OrderApi from '@/sheep/api/trade/order';
  import { fen2yuan } from '@/sheep/hooks/useGoods';

  const isMock = import.meta.env.SHOPRO_MOCK_DATA === '1';
  const websocketEnabled = import.meta.env.SHOPRO_WEBSOCKET_ENABLED === '1';
  const messageListRef = ref();
  const humanMode = ref(false);
  const keyboardHeight = ref(0);
  const conversationEnded = ref(false);
  const showEvaluationPrompt = ref(false);
  const serviceEvaluation = ref(null);
  const showEvaluationCompleted = ref(false);
  const evaluationPromptDismissed = ref(false);
  const evaluationPromptReason = ref('ended');
  const waitingForServiceReply = ref(false);
  const lastAdminMessageAt = ref(0);
  const conversationId = ref('');
  let noReplyTimer = null;
  let messagePollTimer = null;
  const MESSAGE_POLL_INTERVAL = 3000;
  const NO_REPLY_TIMEOUT = 10 * 60 * 1000;
  const chatPageStyle = computed(() => ({
    position: 'fixed',
    top: `${sheep.$platform.navbar}px`,
    right: '0',
    bottom: `${Math.max(0, Number(keyboardHeight.value) || 0)}px`,
    left: '0',
  }));
  const chat = reactive({
    msg: '',
    showTools: false,
    toolsMode: '',
    showSelect: false,
    selectMode: '',
    contextOrder: null,
  });
  const contextOrderPrice = computed(() => {
    if (!chat.contextOrder) return '0.00';
    const amount =
      chat.contextOrder.total !== undefined && chat.contextOrder.total !== null
        ? chat.contextOrder.total
        : chat.contextOrder.payPrice;
    return isMock ? money(amount) : fen2yuan(amount || 0);
  });
  const evaluationPromptText = computed(() =>
    evaluationPromptReason.value === 'timeout'
      ? '客服暂时没有回复，欢迎留下本次服务体验'
      : '本次服务已结束，欢迎留下您的服务体验',
  );
  const ratingLabels = ['很不满意', '不满意', '一般', '满意', '非常满意'];
  const evaluationRatingText = computed(() => {
    const rating = Number(serviceEvaluation.value?.rating || 0);
    return rating ? `${rating}星 · ${ratingLabels[rating - 1] || '已评价'}` : '已提交评价';
  });
  const evaluationTagsText = computed(() =>
    Array.isArray(serviceEvaluation.value?.tags)
      ? serviceEvaluation.value.tags.filter(Boolean).join(' · ')
      : '',
  );

  async function refreshWithMessage(message) {
    await messageListRef.value?.refreshMessageList(message);
  }

  function stopMessagePolling() {
    if (messagePollTimer) clearInterval(messagePollTimer);
    messagePollTimer = null;
  }

  function startMessagePolling() {
    stopMessagePolling();
    if (isMock) return;
    messageListRef.value?.refreshMessageList();
    messagePollTimer = setInterval(() => messageListRef.value?.refreshMessageList(), MESSAGE_POLL_INTERVAL);
  }

  function clearNoReplyTimer(resetWaiting = false) {
    if (noReplyTimer) {
      clearTimeout(noReplyTimer);
      noReplyTimer = null;
    }
    if (resetWaiting) waitingForServiceReply.value = false;
  }

  function showEvaluationPromptFor(reason) {
    if (serviceEvaluation.value) return;
    if (evaluationPromptDismissed.value) return;
    clearNoReplyTimer();
    evaluationPromptReason.value = reason;
    showEvaluationPrompt.value = true;
  }

  function scheduleNoReplyEvaluation(timestamp) {
    if (conversationEnded.value || evaluationPromptDismissed.value) return;
    const messageTime = Number(timestamp) || Date.now();
    lastAdminMessageAt.value = messageTime;
    waitingForServiceReply.value = true;
    clearNoReplyTimer();
    const remaining = Math.max(0, NO_REPLY_TIMEOUT - (Date.now() - messageTime));
    noReplyTimer = setTimeout(() => {
      noReplyTimer = null;
      if (waitingForServiceReply.value && !conversationEnded.value) {
        showEvaluationPromptFor('timeout');
      }
    }, remaining);
  }

  function onMessagesChanged(messages = []) {
    const automaticHandoff = messages.some((message) => {
      if (Number(message?.contentType) !== KeFuMessageContentTypeEnum.SYSTEM && message?.senderType !== 3) {
        return false;
      }
      const raw = message?.content;
      let text = typeof raw === 'string' ? raw : '';
      try {
        const parsed = JSON.parse(text);
        text = typeof parsed?.text === 'string' ? parsed.text : text;
      } catch (_) {
        // Keep the raw content for older message records.
      }
      return /已转接人工客服|人工客服接管|切换人工客服/.test(text);
    });
    if (automaticHandoff) {
      humanMode.value = true;
      clearNoReplyTimer(true);
    }

    let lastAdmin = 0;
    let lastMember = 0;
    messages.forEach((message) => {
      const time = Number(message?.createTime) || new Date(message?.createTime).getTime() || 0;
      if (
        message?.senderType === UserTypeEnum.ADMIN &&
        message?.contentType !== KeFuMessageContentTypeEnum.SYSTEM &&
        time > lastAdmin
      ) {
        lastAdmin = time;
      }
      if (message?.senderType === UserTypeEnum.MEMBER && time > lastMember) lastMember = time;
    });
    if (lastAdmin > lastMember) {
      scheduleNoReplyEvaluation(lastAdmin);
    } else {
      clearNoReplyTimer(true);
    }
  }

  function dismissEvaluationPrompt() {
    showEvaluationPrompt.value = false;
    evaluationPromptDismissed.value = true;
  }

  function syncServiceEvaluation() {
    if (showEvaluationCompleted.value || !conversationId.value) return;
    const record = getServiceEvaluationResult(conversationId.value);
    if (!record) return;
    serviceEvaluation.value = record;
    showEvaluationCompleted.value = true;
    showEvaluationPrompt.value = false;
    evaluationPromptDismissed.value = true;
    clearNoReplyTimer(true);
  }

  function dismissEvaluationCompleted() {
    showEvaluationCompleted.value = false;
  }

  function resumeConversation() {
    if (conversationEnded.value) return;
    showEvaluationPrompt.value = false;
    evaluationPromptDismissed.value = false;
    serviceEvaluation.value = null;
    showEvaluationCompleted.value = false;
  }

  function openServiceEvaluation() {
    showEvaluationPrompt.value = false;
    evaluationPromptDismissed.value = true;
    const params = {
      conversationId: conversationId.value,
      orderId: chat.contextOrder?.id || '',
      agentType: humanMode.value ? 'human' : 'online',
      reason: evaluationPromptReason.value,
    };
    const query = Object.keys(params)
      .map((key) => `${key}=${encodeURIComponent(params[key])}`)
      .join('&');
    // 评价页是客服分包中的明确页面，直接使用 uni.navigateTo，避免旧版路由表未热更新时点击无反馈。
    uni.navigateTo({
      url: `/pages/chat/service-evaluation?${query}`,
      fail: () => {
        sheep.$router.go('/pages/chat/service-evaluation', params);
        uni.showToast({ title: '评价页面暂不可用，请重新打开客服', icon: 'none' });
      },
    });
  }

  function endConversation() {
    uni.showModal({
      title: '结束服务',
      content: '确定结束本次客服服务吗？结束后仍可自愿提交服务评价。',
      success: (result) => {
        if (!result.confirm) return;
        conversationEnded.value = true;
        chat.showTools = false;
        chat.showSelect = false;
        clearNoReplyTimer();
        showEvaluationPromptFor('ended');
      },
    });
  }

  function onKeyboardHeight(height) {
    keyboardHeight.value = height;
  }

  function mockReply(text, type = 'text') {
    const lowerText = text.toLowerCase();
    const autoHandoff = /破损|损坏|破了|裂屏|碎屏|瑕疵|质量问题|故障|错发|少件|漏发|缺件|货不对板|商品有问题|订单有问题|赔偿|索赔|补偿|退款失败|退货失败|商家拒绝/.test(text);
    if (text === '转人工客服' || lowerText.includes('人工') || autoHandoff) {
      humanMode.value = true;
      setTimeout(async () => {
        await refreshWithMessage(
          createSystemMessage(
            autoHandoff
              ? '已识别到该问题需要人工客服核验，已为您转接人工客服，客服小棠将尽快回复'
              : '已为您转接人工客服，客服小棠将尽快回复',
          ),
        );
        await refreshWithMessage(
          createTextMessage(
            '您好，我是客服小棠。看到您申请了人工服务，麻烦您提供一下订单号或问题截图，我这边帮您尽快处理。',
            UserTypeEnum.ADMIN,
          ),
        );
        scheduleNoReplyEvaluation(Date.now());
      }, 420);
      return;
    }

    const replies = {
      '什么时候发货？': '您的订单已进入备货流程，正常会在 1-2 个工作日内发出。',
      申请退货退款: '可以的，请先上传商品照片或视频，我会为您提交售后申请。',
      查询物流信息: '我已为您查询物流信息，包裹发出后可在订单详情中查看物流轨迹。',
      商品有破损: '很抱歉给您带来不好的体验，请上传商品破损的实拍图片，我来帮您处理。',
    };
    const reply =
      type === 'order'
        ? '已收到您的订单信息，我来帮您核对订单状态和售后权益。'
        : type === 'image'
        ? '已收到您上传的图片，我会根据图片内容为您核实处理。'
        : replies[text] || '好的，我已经记录您的问题，稍后为您跟进处理。';
    setTimeout(async () => {
      await refreshWithMessage(createTextMessage(reply, UserTypeEnum.ADMIN));
      scheduleNoReplyEvaluation(Date.now());
    }, 420);
  }

  async function onSendMessage() {
    const text = chat.msg.trim();
    if (!text) return;
    chat.msg = '';
    resumeConversation();
    clearNoReplyTimer(true);
    if (isMock) {
      await refreshWithMessage(createTextMessage(text, UserTypeEnum.MEMBER));
      mockReply(text);
      chat.showTools = false;
      return;
    }
    try {
      const result = await KeFuApi.sendKefuMessage({
        sessionId: conversationId.value,
        orderId: chat.contextOrder?.id || '',
        contentType: KeFuMessageContentTypeEnum.TEXT,
        content: JSON.stringify({ text }),
      });
      // The request wrapper resolves HTTP/API failures to a value instead of
      // always throwing. Treat every non-zero/empty response as a send error
      // so the customer does not lose the draft silently.
      if (!result || result.code !== 0) {
        throw new Error(result?.msg || '发送失败，请稍后重试');
      }
      await messageListRef.value?.refreshMessageList();
    } catch (error) {
      chat.msg = text;
      uni.showToast({
        title: error?.message || '发送失败，请检查网络连接',
        icon: 'none',
        mask: true,
      });
    } finally {
      chat.showTools = false;
    }
  }

  async function onQuickReply(reply) {
    if (!isMock && reply === '转人工客服') {
      const result = await KeFuApi.transferToHuman({
        sessionId: conversationId.value,
        orderId: chat.contextOrder?.id,
        reason: 'member_request',
      });
      if (result?.code === 0) {
        humanMode.value = true;
        await messageListRef.value?.refreshMessageList();
      }
      return;
    }
    chat.msg = reply;
    await onSendMessage();
  }

  function handleToolsClose() {
    chat.showTools = false;
    chat.toolsMode = '';
  }

  function onEmoji(item) {
    chat.msg += item.name;
  }

  function onTools(mode) {
    // When WebSocket is disabled (the local integrated demo's default), a
    // stale reconnect flag must never make the tools panel unavailable.
    if (!isMock && websocketEnabled && isReconnecting.value) {
      sheep.$helper.toast('您已掉线！请返回重试');
      return;
    }
    if (chat.showTools && chat.toolsMode === mode) {
      handleToolsClose();
      return;
    }
    chat.toolsMode = mode;
    chat.showTools = true;
  }

  async function onShowSelect(mode) {
    chat.showTools = false;
    chat.toolsMode = '';
    chat.showSelect = false;
    chat.selectMode = mode;
    await nextTick();
    chat.showSelect = true;
  }

  async function sendImage(path, local = false) {
    if (!path) return;
    resumeConversation();
    clearNoReplyTimer(true);
    if (isMock) {
      await refreshWithMessage(createImageMessage(path, local));
      mockReply(path, 'image');
      return;
    }
    try {
      const res = await FileApi.uploadFile(path, 'customer-evidence');
      const imageUrl =
        typeof res?.data === 'string'
          ? res.data
          : res?.data?.url || res?.data?.fileUrl || res?.data?.path;
      if (!imageUrl) throw new Error('服务器没有返回图片地址');
      const result = await KeFuApi.sendKefuMessage({
        sessionId: conversationId.value,
        orderId: chat.contextOrder?.id || '',
        contentType: KeFuMessageContentTypeEnum.IMAGE,
        content: JSON.stringify({
          picUrl: imageUrl,
          fileName: String(path).split(/[\\/]/).pop()?.split('?')[0] || 'evidence-image',
        }),
      });
      if (!result || result.code !== 0) {
        throw new Error(result?.msg || '图片已上传，但消息发送失败');
      }
      await messageListRef.value?.refreshMessageList();
    } catch (error) {
      uni.showToast({ title: error?.message || '图片上传失败，请重试', icon: 'none' });
    }
  }

  function chooseImage() {
    uni.showActionSheet({
      itemList: ['拍照', '从相册选择'],
      success: (result) => {
        const sourceType = result.tapIndex === 0 ? ['camera'] : ['album'];
        uni.chooseImage({
          count: 1,
          sourceType,
          success: (imageResult) => {
            const path = imageResult.tempFilePaths?.[0] || imageResult.tempFiles?.[0]?.path;
            if (!path) {
              uni.showToast({ title: '没有获取到所选图片', icon: 'none' });
              return;
            }
            sendImage(path, true);
            handleToolsClose();
          },
          fail: (error) => {
            if (!/cancel/i.test(error?.errMsg || '')) {
              uni.showToast({ title: error?.errMsg || '选择图片失败，请重试', icon: 'none' });
            }
          },
        });
      },
      fail: (error) => {
        if (!/cancel/i.test(error?.errMsg || '')) {
          uni.showToast({ title: error?.errMsg || '无法打开图片选择菜单', icon: 'none' });
        }
      },
    });
  }

  async function onSelect(selection = {}) {
    const { type, data } = selection || {};
    if (!data || !['order', 'goods'].includes(type)) return;
    resumeConversation();
    clearNoReplyTimer(true);
    try {
      if (type === 'order' && isMock) {
        await refreshWithMessage(createOrderMessage(data));
        mockReply('', 'order');
      } else if (type === 'order') {
        const result = await KeFuApi.sendKefuMessage({
          sessionId: conversationId.value,
          orderId: data.id || data.no || '',
          contentType: KeFuMessageContentTypeEnum.ORDER,
          content: JSON.stringify(data),
        });
        if (!result || result.code !== 0) {
          throw new Error(result?.msg || '发送订单失败，请重试');
        }
        await messageListRef.value?.refreshMessageList();
      } else if (type === 'goods' && isMock) {
        await refreshWithMessage({
          ...createTextMessage('', UserTypeEnum.MEMBER),
          contentType: KeFuMessageContentTypeEnum.PRODUCT,
          content: JSON.stringify(data),
        });
        mockReply('', 'order');
      } else if (type === 'goods') {
        const result = await KeFuApi.sendKefuMessage({
          sessionId: conversationId.value,
          contentType: KeFuMessageContentTypeEnum.PRODUCT,
          content: JSON.stringify(data),
        });
        if (!result || result.code !== 0) {
          throw new Error(result?.msg || '发送商品失败，请重试');
        }
        await messageListRef.value?.refreshMessageList();
      }
      chat.showTools = false;
      chat.showSelect = false;
      chat.selectMode = '';
    } catch (error) {
      uni.showToast({ title: error?.message || '发送失败，请检查网络后重试', icon: 'none' });
    }
  }

  function showServiceHours() {
    uni.showModal({
      title: '客服工作时间',
      content: ['在线客服：09:00-18:00', '人工客服：09:00-18:00'].join('\n'),
      showCancel: false,
    });
  }

  function callService() {
    uni.showToast({ title: '电话客服接口预留中', icon: 'none' });
  }

  function money(value) {
    return Number(value || 0).toFixed(2);
  }

  function orderSymbol(item = {}) {
    return (
      { phone: '◫', headphone: '◉', laptop: '▱', camera: '◎', tea: '◌' }[item.imageTheme] || '◇'
    );
  }

  function orderStatusLabel(order) {
    if (typeof order.status === 'string') {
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
        }[order.status] || order.status
      );
    }
    return order.payStatus ? '已支付' : '待付款';
  }

  function openOrderDetail() {
    const orderId = chat.contextOrder?.id;
    if (orderId) sheep.$router.go('/pages/order/detail', { id: orderId });
  }

  function showAddressTip() {
    uni.showToast({ title: '请在订单发货前联系人工客服修改地址', icon: 'none' });
  }

  function openAfterSale() {
    const orderId = chat.contextOrder?.id;
    const itemId = chat.contextOrder?.items?.[0]?.id;
    if (!orderId || !itemId) {
      uni.showToast({ title: '当前订单暂无可申请售后的商品', icon: 'none' });
      return;
    }
    sheep.$router.go('/pages/order/aftersale/apply', { orderId, itemId });
  }

  function showInvoiceTip() {
    uni.showToast({ title: '发票申请接口预留中', icon: 'none' });
  }

  async function attachOrderContext(orderId) {
    if (!orderId) return;
    const result = await OrderApi.getOrderDetail(orderId);
    if (isMock) {
      if (result?.code === 0 && result.data) {
        chat.contextOrder = result.data;
        ensureDemoChatOrder(result.data);
      }
      await nextTick();
      await messageListRef.value?.getMessageList();
      return;
    }
    // 联系客服时自动带上当前订单，后端收到 ORDER 类型消息后建立订单上下文。
    if (!result || result.code !== 0 || !result.data) return;
    const { data } = result;
    chat.contextOrder = data;
    await KeFuApi.sendKefuMessage({
      sessionId: conversationId.value,
      orderId: data.id || orderId,
      contentType: KeFuMessageContentTypeEnum.ORDER,
      content: JSON.stringify(data),
    });
    await messageListRef.value?.refreshMessageList();
  }

  const { options } = useWebSocket({
    enabled: !isMock && websocketEnabled,
    onConnected: async () => {},
    onMessage: async (data) => {
      if (data.type === WebSocketMessageTypeConstants.KEFU_MESSAGE_TYPE) {
        await messageListRef.value?.refreshMessageList(jsonParse(data.content));
      }
      if (data.type === WebSocketMessageTypeConstants.KEFU_MESSAGE_ADMIN_READ) {
        sheep.$helper.toast('客服已读消息');
      }
    },
  });
  const isReconnecting = toRefs(options).isReconnecting;

  onLoad((routeOptions) => {
    // 每次从“联系客服”进入时先进入在线客服，只有本次会话点击转人工后才切换模式。
    humanMode.value = false;
    conversationEnded.value = false;
    showEvaluationPrompt.value = false;
    evaluationPromptDismissed.value = false;
    waitingForServiceReply.value = false;
    const userId = sheep.$store('user').userInfo?.id || 'u_demo';
    conversationId.value = routeOptions?.sessionId || routeOptions?.orderId || `session-${userId}`;
    attachOrderContext(routeOptions?.orderId);
    setTimeout(() => messageListRef.value?.getMessageList(), 0);
  });

  onBackPress(() => {
    if (conversationEnded.value) return false;
    endConversation();
    return true;
  });

  onShow(() => {
    syncServiceEvaluation();
    startMessagePolling();
    if (waitingForServiceReply.value && lastAdminMessageAt.value) {
      scheduleNoReplyEvaluation(lastAdminMessageAt.value);
    }
  });

  onHide(() => {
    stopMessagePolling();
    clearNoReplyTimer();
  });

  onUnload(() => {
    stopMessagePolling();
    clearNoReplyTimer();
  });
</script>

<style scoped lang="scss">
  .chat-page {
    position: fixed;
    display: flex;
    flex-direction: column;
    width: 100%;
    box-sizing: border-box;
    height: auto;
    min-height: 0;
    overflow: hidden;
    background: #f5f6f8;
  }

  .chat-page :deep(.chat-message-panel) {
    display: flex;
    flex: 1 1 0;
    height: 0;
    min-height: 0;
    overflow: hidden;
  }

  .service-header {
    display: flex;
    align-items: center;
    flex: 0 0 auto;
    min-height: 112rpx;
    padding: 18rpx 28rpx;
    background: #fff;
    box-sizing: border-box;
  }

  .service-header-actions {
    display: flex;
    align-items: center;
    gap: 22rpx;
  }

  .end-service-button {
    color: #777b83;
    font-size: 22rpx;
  }

  .conversation-ended-bar {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 94rpx;
    color: #9599a0;
    background: #fff;
    font-size: 22rpx;
    gap: 18rpx;
  }

  .ended-evaluation-link {
    color: #ef4140;
    font-weight: 700;
  }

  .evaluation-prompt-card {
    position: absolute;
    right: 20rpx;
    bottom: 118rpx;
    left: 20rpx;
    z-index: 12;
    display: flex;
    align-items: center;
    min-height: 94rpx;
    padding: 18rpx 24rpx;
    border: 1rpx solid #ffe2a1;
    border-radius: 18rpx;
    background: #fffaf0;
    box-shadow: 0 8rpx 24rpx rgba(41, 38, 31, 0.12);
    box-sizing: border-box;
  }

  .evaluation-completed-card {
    position: absolute;
    right: 20rpx;
    bottom: 118rpx;
    left: 20rpx;
    z-index: 12;
    display: flex;
    align-items: center;
    min-height: 106rpx;
    padding: 18rpx 24rpx;
    border: 1rpx solid #d9eddf;
    border-radius: 18rpx;
    background: #f6fff8;
    box-shadow: 0 8rpx 24rpx rgba(41, 55, 45, 0.12);
    box-sizing: border-box;
  }

  .evaluation-completed-copy {
    display: flex;
    flex: 1;
    min-width: 0;
    flex-direction: column;
  }

  .evaluation-completed-title {
    color: #2d7444;
    font-size: 25rpx;
    font-weight: 700;
  }

  .evaluation-completed-rating {
    display: flex;
    align-items: center;
    margin-top: 7rpx;
    gap: 3rpx;
  }

  .evaluation-completed-rating text {
    margin-left: 10rpx;
    color: #5f6862;
    font-size: 20rpx;
  }

  .evaluation-completed-tags {
    margin-top: 5rpx;
    overflow: hidden;
    color: #7c8780;
    font-size: 19rpx;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .evaluation-completed-close {
    width: 34rpx;
    height: 34rpx;
    color: #93a198;
    font-size: 34rpx;
    line-height: 27rpx;
    text-align: center;
  }

  .evaluation-prompt-copy {
    display: flex;
    flex: 1;
    min-width: 0;
    flex-direction: column;
  }

  .evaluation-prompt-title {
    color: #3b3325;
    font-size: 25rpx;
    font-weight: 700;
  }

  .evaluation-prompt-text {
    margin-top: 6rpx;
    overflow: hidden;
    color: #8a8172;
    font-size: 20rpx;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .evaluation-prompt-action {
    margin: 0 26rpx;
    color: #ef4140;
    font-size: 23rpx;
    font-weight: 700;
  }

  .evaluation-prompt-close {
    width: 34rpx;
    height: 34rpx;
    color: #a8a09a;
    font-size: 34rpx;
    line-height: 27rpx;
    text-align: center;
  }

  .order-context-card {
    flex: 0 0 auto;
    margin: 14rpx 20rpx;
    padding: 18rpx 20rpx 12rpx;
    border-radius: 18rpx;
    background: #fff;
  }

  .context-product-row {
    display: flex;
    align-items: center;
    padding-bottom: 16rpx;
    border-bottom: 1rpx solid #f0f0f1;
  }

  .context-product-picture {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 92rpx;
    height: 92rpx;
    flex: 0 0 92rpx;
    border-radius: 9rpx;
    color: rgba(255, 255, 255, 0.9);
    background: linear-gradient(145deg, #f0f2f3, #c6ccd1);
    font-size: 58rpx;
  }

  .context-picture-phone {
    background: linear-gradient(145deg, #e0e7eb, #8ea09f);
  }
  .context-picture-headphone {
    background: linear-gradient(145deg, #f2f3f4, #c4c9ce);
  }
  .context-picture-laptop {
    background: linear-gradient(145deg, #dae5f4, #96a5bd);
  }
  .context-picture-camera {
    background: linear-gradient(145deg, #e8dfd6, #a89d93);
  }

  .context-product-info {
    display: flex;
    flex: 1;
    min-width: 0;
    flex-direction: column;
    margin-left: 18rpx;
  }

  .context-product-name {
    overflow: hidden;
    color: #34363b;
    font-size: 24rpx;
    font-weight: 700;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .context-order-price {
    margin-top: 8rpx;
    color: #ef4140;
    font-size: 24rpx;
    font-weight: 800;
  }

  .context-order-price text {
    margin-left: 12rpx;
    font-size: 20rpx;
    font-weight: 400;
  }

  .context-actions {
    display: flex;
    align-items: center;
    justify-content: space-around;
    padding-top: 13rpx;
  }

  .context-actions view {
    display: flex;
    align-items: center;
    flex-direction: column;
    min-width: 100rpx;
    color: #85888f;
    font-size: 19rpx;
    gap: 5rpx;
  }

  .service-avatar {
    position: relative;
    display: flex;
    align-items: center;
    justify-content: center;
    width: 76rpx;
    height: 76rpx;
    border: 2rpx solid #ef4140;
    border-radius: 50%;
    background: #fff4f3;
  }

  .human-avatar {
    background: #fff;
  }

  .online-dot {
    position: absolute;
    right: -1rpx;
    bottom: 3rpx;
    width: 17rpx;
    height: 17rpx;
    border: 3rpx solid #fff;
    border-radius: 50%;
    background: #19b95a;
  }

  .service-copy {
    display: flex;
    flex: 1;
    flex-direction: column;
    margin-left: 18rpx;
  }

  .service-name {
    color: #282a2f;
    font-size: 29rpx;
    font-weight: 700;
  }

  .service-status {
    margin-top: 6rpx;
    color: #9b9ea5;
    font-size: 21rpx;
  }
</style>
