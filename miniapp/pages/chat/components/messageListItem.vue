<template>
  <view class="chat-box">
    <!--  消息渲染  -->
    <view class="message-item ss-flex-col scroll-item">
      <view class="ss-flex ss-row-center ss-col-center">
        <!-- 系统消息 -->
        <view
          v-if="message.contentType === KeFuMessageContentTypeEnum.SYSTEM"
          class="system-message"
        >
          {{ message.content }}
        </view>
        <!-- 日期 - 移到消息内容上方显示 -->
        <view
          v-if="
            message.contentType !== KeFuMessageContentTypeEnum.SYSTEM &&
            showTime(message, messageIndex)
          "
          class="date-message"
        >
          {{ formatDate(message.createTime) }}
        </view>
      </view>

      <!-- 消息体渲染管理员消息和用户消息并左右展示  -->
      <view
        v-if="message.contentType !== KeFuMessageContentTypeEnum.SYSTEM"
        class="ss-flex ss-col-top message-row"
        :class="[
          message.senderType === UserTypeEnum.ADMIN
            ? `ss-row-left`
            : message.senderType === UserTypeEnum.MEMBER
            ? `ss-row-right`
            : '',
          {
            'message-row-admin': message.senderType === UserTypeEnum.ADMIN,
            'message-row-member': message.senderType === UserTypeEnum.MEMBER,
          },
        ]"
      >
        <!-- 客服头像 -->
        <image
          v-if="message.senderType === UserTypeEnum.ADMIN && message.senderAvatar"
          class="chat-avatar ss-m-r-24"
          :src="sheep.$url.cdn(message.senderAvatar) || sheep.$url.static('')"
          mode="aspectFill"
          lazy-load
        />
        <view
          v-else-if="message.senderType === UserTypeEnum.ADMIN"
          class="chat-avatar-fallback ss-m-r-24"
        >
          {{ message.agentName ? message.agentName.slice(0, 1) : '客' }}
        </view>
        <!-- 内容 -->
        <template v-if="message.contentType === KeFuMessageContentTypeEnum.TEXT">
          <view
            class="message-content-column"
            :class="{ member: message.senderType === UserTypeEnum.MEMBER }"
          >
            <view class="message-box" :class="{ admin: message.senderType === UserTypeEnum.ADMIN }">
              <mp-html
                v-if="hasRichContent"
                :content="processedContent"
                :domain="sheep.$url.cdn('')"
                lazy-load
              />
              <text v-else class="message-text">{{ plainTextContent }}</text>
            </view>
            <view
              v-if="
                message.senderType === UserTypeEnum.ADMIN &&
                getMessageContent(message).quickReplies?.length
              "
              class="quick-replies"
            >
              <button
                v-for="reply in getMessageContent(message).quickReplies"
                :key="reply"
                class="quick-reply"
                @click.stop="onQuickReply(reply)"
              >
                {{ reply }}
                <uni-icons type="right" size="15" color="#ef4140" />
              </button>
            </view>
          </view>
        </template>
        <template v-if="message.contentType === KeFuMessageContentTypeEnum.IMAGE">
          <view
            class="message-box message-attachment"
            :class="{ admin: message.senderType === UserTypeEnum.ADMIN }"
            :style="{ width: '200rpx' }"
          >
            <su-image
              class="message-img"
              isPreview
              :previewList="[resolveMediaUrl(getMessageContent(message))]"
              :current="0"
              :src="resolveMediaUrl(getMessageContent(message))"
              :height="200"
              :width="200"
              mode="aspectFill"
            />
          </view>
        </template>
        <template v-if="message.contentType === KeFuMessageContentTypeEnum.PRODUCT">
          <view class="message-attachment ss-m-b-10">
            <GoodsItem
              :goodsData="getMessageContent(message)"
              @click="openProduct(getMessageContent(message))"
            />
          </view>
        </template>
        <template v-if="message.contentType === KeFuMessageContentTypeEnum.ORDER">
          <view class="message-attachment">
            <OrderItem
              :orderData="getMessageContent(message)"
              @click="openOrder(getMessageContent(message))"
            />
          </view>
        </template>
        <!-- user头像 -->
        <image
          v-if="message.senderType === UserTypeEnum.MEMBER && userInfo.avatar"
          class="chat-avatar ss-m-l-24"
          :src="
            sheep.$url.cdn(userInfo.avatar) ||
            sheep.$url.static('/static/img/shop/chat/default.png')
          "
          mode="aspectFill"
        >
        </image>
        <view
          v-else-if="message.senderType === UserTypeEnum.MEMBER"
          class="chat-avatar-fallback member-avatar ss-m-l-24"
        >
          我
        </view>
      </view>
    </view>
  </view>
</template>

<script setup>
  import { computed, unref } from 'vue';
  import dayjs from 'dayjs';
  import { KeFuMessageContentTypeEnum, UserTypeEnum } from '@/pages/chat/util/constants';
  import { emojiList } from '@/pages/chat/util/emoji';
  import sheep from '@/sheep';
  import { formatDate, jsonParse } from '@/sheep/helper/utils';
  import GoodsItem from '@/pages/chat/components/goods.vue';
  import OrderItem from '@/pages/chat/components/order.vue';

  const props = defineProps({
    // 消息
    message: {
      type: Object,
      default: () => ({}),
    },
    // 消息索引
    messageIndex: {
      type: Number,
      default: 0,
    },
    // 消息列表
    messageList: {
      type: Array,
      default: () => [],
    },
  });
  const emits = defineEmits(['quick-reply']);

  const getMessageContent = computed(() => (item) => jsonParse(item.content)); // 解析消息内容
  const userInfo = computed(() => sheep.$store('user').userInfo);

  //======================= 工具 =======================

  const showTime = computed(() => (item, index) => {
    const messages = unref(props.messageList);
    if (index === 0) return true;
    const previousMessage = messages[index - 1];
    if (!previousMessage) return true;
    return (
      dayjs(previousMessage.createTime).format('YYYY-MM-DD') !==
      dayjs(unref(item).createTime).format('YYYY-MM-DD')
    );
  });

  // 缓存表情映射
  const emojiMap = computed(() => {
    const map = new Map();
    emojiList.forEach((emoji) => {
      map.set(emoji.name, emoji.file);
    });
    return map;
  });

  // 处理表情 - 进行缓存优化
  function replaceEmoji(data) {
    let newData = data;
    if (typeof newData !== 'object') {
      let reg = /\[(.+?)]/g; // [] 中括号
      let zhEmojiName = newData.match(reg);
      if (zhEmojiName) {
        zhEmojiName.forEach((item) => {
          const emojiFile = emojiMap.value.get(item) || '';
          if (emojiFile) {
            newData = newData.replace(
              item,
              `<img class="chat-img" style="width: 24px;height: 24px;margin: 0 3px;vertical-align: middle;" src="${sheep.$url.cdn(
                '/static/img/chat/emoji/' + emojiFile,
              )}"/>`,
            );
          }
        });
      }
    }
    return newData;
  }

  // 预处理内容，避免重复计算
  const plainTextContent = computed(() => {
    if (props.message.contentType !== KeFuMessageContentTypeEnum.TEXT) return '';
    const content = getMessageContent.value(props.message);
    if (typeof content === 'string') return content;
    if (typeof content?.text === 'string') return content.text;
    return typeof props.message.content === 'string' ? props.message.content : '';
  });
  const processedContent = computed(() => replaceEmoji(plainTextContent.value));
  const hasRichContent = computed(() => /<img\b/i.test(processedContent.value));

  function resolveMediaUrl(content) {
    const url = content?.picUrl || content?.url || content?.fileUrl || props.message.content;
    if (content?.local || /^(https?:|wxfile:|blob:|data:|file:)/.test(url)) return url;
    return sheep.$url.cdn(url);
  }

  function openProduct(product) {
    const id = product?.id || product?.spuId;
    if (id) sheep.$router.go('/pages/goods/index', { id });
  }

  function openOrder(order) {
    const id = order?.id || order?.no;
    if (id) sheep.$router.go('/pages/order/detail', { id });
  }

  function onQuickReply(reply) {
    emits('quick-reply', reply);
  }
</script>

<style scoped lang="scss">
  .message-item {
    margin-bottom: 10rpx;
  }

  .date-message,
  .system-message {
    width: fit-content;
    border-radius: 12rpx;
    padding: 8rpx 16rpx;
    margin-bottom: 16rpx;
    background-color: var(--ui-BG-3);
    color: #999;
    font-size: 24rpx;
  }

  .chat-avatar {
    width: 70rpx;
    height: 70rpx;
    border-radius: 50%;
  }

  .chat-avatar-fallback {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 70rpx;
    height: 70rpx;
    flex: 0 0 70rpx;
    border: 2rpx solid #ef4140;
    border-radius: 50%;
    color: #ef4140;
    background: #fff;
    font-size: 24rpx;
  }

  .member-avatar {
    border-color: #d7d9de;
    color: #7f838b;
  }

  .send-status {
    color: #333;
    height: 80rpx;
    margin-right: 8rpx;
    display: flex;
    align-items: center;

    .loading {
      width: 32rpx;
      height: 32rpx;
      -webkit-animation: rotating 2s linear infinite;
      animation: rotating 2s linear infinite;

      @-webkit-keyframes rotating {
        0% {
          transform: rotateZ(0);
        }

        100% {
          transform: rotateZ(360deg);
        }
      }

      @keyframes rotating {
        0% {
          transform: rotateZ(0);
        }

        100% {
          transform: rotateZ(360deg);
        }
      }
    }

    .warning {
      width: 32rpx;
      height: 32rpx;
      color: #ff3000;
    }
  }

  .message-box {
    display: inline-flex;
    width: auto;
    min-width: 64rpx;
    max-width: 100%;
    box-sizing: border-box;
    font-size: 16px;
    white-space: normal;
    word-break: break-all;
    word-wrap: break-word;
    padding: 20rpx;
    color: #fff;
    background: linear-gradient(90deg, var(--ui-BG-Main), var(--ui-BG-Main-gradient));
    margin-top: 3px;
    margin-bottom: 9px;
    border-top-left-radius: 10px;
    border-bottom-right-radius: 10px;
    border-bottom-left-radius: 10px;
    &.admin {
      background: #fff;
      color: #333;
      margin-top: 3px;
      margin-bottom: 9px;
      border-radius: 0 10px 10px 10px;
    }

    :deep() {
      .imgred {
        width: 100%;
      }

      .imgred,
      img {
        width: 100%;
      }
    }
  }

  .message-content-column {
    display: flex;
    width: 72%;
    max-width: 72%;
    flex-direction: column;
    flex: 0 1 auto;
    min-width: 0;
  }

  // 用户消息的头像在右侧，消息内容也需要在内容列右对齐，避免短消息贴到客服一侧。
  .message-content-column.member {
    align-items: flex-end;
  }

  .message-row-member {
    .message-attachment {
      margin-left: auto;
    }
  }

  .message-content-column .message-box {
    width: auto;
    max-width: 100%;
  }

  .message-content-column:not(.member) .message-box {
    align-self: flex-start;
  }

  .message-content-column.member .message-box {
    align-self: flex-end;
  }

  .message-text {
    display: block;
    max-width: 100%;
    color: inherit;
    line-height: 1.5;
    white-space: pre-wrap;
    word-break: break-all;
  }

  .quick-replies {
    width: 100%;
    margin-top: -2px;
  }

  .quick-reply {
    display: flex;
    align-items: center;
    justify-content: space-between;
    width: 100%;
    min-height: 60rpx;
    margin: 12rpx 0 0;
    padding: 0 18rpx;
    border: 2rpx solid #ef4140;
    border-radius: 32rpx;
    color: #ef4140;
    background: #fff;
    font-size: 23rpx;
    line-height: 1.2;
    text-align: left;
  }

  :deep() {
    .goods,
    .order {
      max-width: 500rpx;
    }
  }

  .message-img {
    width: 100px;
    height: 100px;
    border-radius: 6rpx;
  }

  .error-img {
    width: 400rpx;
    height: 400rpx;
  }
</style>
