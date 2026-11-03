// 客服本地演示数据。接入后端时，页面会切换回 sheep/api/promotion/kefu.js。
import { KeFuMessageContentTypeEnum, UserTypeEnum } from './util/constants';

export const DEMO_CHAT_STORAGE_KEY = 'demo-kefu-messages';

const now = () => Date.now();
const createId = (prefix) => prefix + '-' + Date.now() + '-' + Math.random().toString(16).slice(2);

export function createTextMessage(text, senderType = UserTypeEnum.ADMIN, extra = {}) {
  return {
    id: createId('chat'),
    senderType,
    senderAvatar: '',
    contentType: KeFuMessageContentTypeEnum.TEXT,
    content: JSON.stringify({ text, ...extra }),
    createTime: now(),
  };
}

export function createSystemMessage(text) {
  return {
    id: createId('chat-system'),
    senderType: UserTypeEnum.ADMIN,
    contentType: KeFuMessageContentTypeEnum.SYSTEM,
    content: text,
    createTime: now(),
  };
}

export function createImageMessage(picUrl, local = false) {
  return {
    id: createId('chat-image'),
    senderType: UserTypeEnum.MEMBER,
    contentType: KeFuMessageContentTypeEnum.IMAGE,
    content: JSON.stringify({ picUrl, local }),
    createTime: now(),
  };
}

export function createOrderMessage(order) {
  return {
    id: 'chat-order-' + order.id + '-' + Date.now(),
    senderType: UserTypeEnum.MEMBER,
    contentType: KeFuMessageContentTypeEnum.ORDER,
    content: JSON.stringify(order),
    createTime: now(),
  };
}

function createWelcomeMessage() {
  return createTextMessage(
    '您好，我是智能客服小助手，已为您调取当前订单信息~\n请问您有什么问题呢？',
    UserTypeEnum.ADMIN,
    {
      quickReplies: ['什么时候发货？', '申请退货退款', '查询物流信息', '商品有破损', '转人工客服'],
    },
  );
}

export function createDefaultChatMessages() {
  return [createWelcomeMessage(), createSystemMessage('客服工作时间 09:00-18:00')];
}

export function loadDemoChatMessages() {
  const messages = uni.getStorageSync(DEMO_CHAT_STORAGE_KEY);
  if (Array.isArray(messages) && messages.length) return messages;
  const defaults = createDefaultChatMessages();
  saveDemoChatMessages(defaults);
  return defaults;
}

export function saveDemoChatMessages(messages) {
  uni.setStorageSync(DEMO_CHAT_STORAGE_KEY, messages);
}

export function appendDemoChatMessage(message) {
  const messages = loadDemoChatMessages();
  messages.push(message);
  saveDemoChatMessages(messages);
  return messages;
}

export function hasDemoOrderMessage(orderId) {
  return loadDemoChatMessages().some((message) => {
    if (message.contentType !== KeFuMessageContentTypeEnum.ORDER) return false;
    try {
      return String(JSON.parse(message.content).id) === String(orderId);
    } catch (error) {
      return false;
    }
  });
}

export function ensureDemoChatOrder(order) {
  if (!order || hasDemoOrderMessage(order.id)) return loadDemoChatMessages();
  const messages = loadDemoChatMessages();
  messages.push(createOrderMessage(order));
  messages.push(
    createTextMessage('已收到您的订单信息，我来帮您查询，请稍等。', UserTypeEnum.ADMIN),
  );
  messages.push(
    createTextMessage(
      '您好，我是智能客服小助手，已为您调取当前订单信息~\n请问您有什么问题呢？',
      UserTypeEnum.ADMIN,
      {
        quickReplies: [
          '什么时候发货？',
          '申请退货退款',
          '查询物流信息',
          '商品有破损',
          '转人工客服',
        ],
      },
    ),
  );
  saveDemoChatMessages(messages);
  return messages;
}

export function clearDemoChatMessages() {
  const defaults = createDefaultChatMessages();
  saveDemoChatMessages(defaults);
  return defaults;
}
