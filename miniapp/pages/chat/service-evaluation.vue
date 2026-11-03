<!-- 客服服务评价。评分、标签和意见均为可选，用户可以直接返回跳过。 -->
<template>
  <s-layout
    title="服务评价"
    navbar="inner"
    :inner-navbar-options="{ forceLight: true, opacity: false, bg: 'bg-white' }"
  >
    <view class="evaluation-page">
      <view class="evaluation-card satisfaction-card">
        <text class="question-title">本次服务满意吗？</text>
        <text class="question-subtitle">您的评价对我们非常重要</text>

        <view class="stars-row">
          <view v-for="star in 5" :key="star" class="star-button" @click="setRating(star)">
            <uni-icons
              :type="star <= state.rating ? 'star-filled' : 'star'"
              size="36"
              :color="star <= state.rating ? '#f9bd00' : '#cbd0d8'"
            />
          </view>
        </view>
        <text class="rating-label">{{ ratingLabel }}</text>
      </view>

      <view class="evaluation-card tags-card">
        <text class="section-title">服务标签 <text class="section-hint">（可多选）</text></text>
        <view class="tag-list">
          <view
            v-for="tag in tags"
            :key="tag"
            class="service-tag"
            :class="{ 'service-tag-active': state.tags.includes(tag) }"
            @click="toggleTag(tag)"
          >
            {{ tag }}
          </view>
        </view>
      </view>

      <view class="evaluation-card feedback-card">
        <text class="section-title">意见反馈 <text class="section-hint">（选填）</text></text>
        <textarea
          v-model="state.content"
          class="feedback-input"
          maxlength="300"
          placeholder="请输入您的宝贵意见，帮助我们改进服务"
          placeholder-class="feedback-placeholder"
        />
        <text class="word-count">{{ state.content.length }}/300</text>
      </view>

      <button class="submit-button" :disabled="state.submitting" @click="submitEvaluation"
        >提交评价</button
      >
      <text class="skip-link" @click="skipEvaluation">暂不评价</text>
      <text class="privacy-tip">评价提交后不可修改，感谢您的反馈</text>
    </view>
  </s-layout>
</template>

<script setup>
  import { computed, reactive } from 'vue';
  import { onLoad } from '@dcloudio/uni-app';
  import sheep from '@/sheep';
  import KeFuApi from '@/sheep/api/promotion/kefu';
  import { saveServiceEvaluationResult } from './service-evaluation-data';

  const isMock = import.meta.env.SHOPRO_MOCK_DATA === '1';
  const tags = ['回复及时', '解答专业', '处理迅速', '态度友好', '问题解决', '耐心细致'];
  const ratingLabels = ['很不满意', '不满意', '一般', '满意', '非常满意'];
  const state = reactive({
    conversationId: '',
    orderId: '',
    agentType: 'online',
    reason: 'ended',
    rating: 3,
    tags: [],
    content: '',
    submitting: false,
  });

  const ratingLabel = computed(() => `${state.rating}星 · ${ratingLabels[state.rating - 1]}`);

  function setRating(value) {
    state.rating = value;
  }

  function toggleTag(tag) {
    const index = state.tags.indexOf(tag);
    if (index >= 0) {
      state.tags.splice(index, 1);
      return;
    }
    state.tags.push(tag);
  }

  async function submitEvaluation() {
    if (state.submitting) return;
    state.submitting = true;
    const payload = {
      conversationId: state.conversationId,
      orderId: state.orderId || undefined,
      agentType: state.agentType,
      trigger: state.reason,
      rating: state.rating,
      tags: [...state.tags],
      content: state.content.trim(),
    };

    try {
      if (isMock) {
        saveServiceEvaluationResult(payload);
      } else {
        // 接口预留：服务端可按 conversationId 关联客服会话和订单。
        const result = await KeFuApi.createServiceEvaluation(payload);
        if (result?.code !== 0) return;
        saveServiceEvaluationResult({
          ...payload,
          ...(result.data || {}),
          tags: result.data?.tags || payload.tags,
          content:
            result.data && result.data.content !== undefined && result.data.content !== null
              ? result.data.content
              : payload.content,
          rating: result.data?.rating || payload.rating,
        });
      }
      uni.showToast({ title: '感谢您的评价', icon: 'success' });
      setTimeout(() => sheep.$router.back(), 360);
    } finally {
      state.submitting = false;
    }
  }

  function skipEvaluation() {
    sheep.$router.back();
  }

  onLoad((options) => {
    state.conversationId = options?.conversationId || options?.orderId || `session-${Date.now()}`;
    state.orderId = options?.orderId || '';
    state.agentType = options?.agentType || 'online';
    state.reason = options?.reason || 'ended';
  });
</script>

<style lang="scss" scoped>
  :global(page) {
    min-height: 100%;
    background: #f5f6f8;
  }

  .evaluation-page {
    min-height: calc(100vh - 90rpx);
    padding: 18rpx 28rpx 50rpx;
    box-sizing: border-box;
    background: #f5f6f8;
  }

  .evaluation-card {
    margin-bottom: 16rpx;
    padding: 28rpx 26rpx;
    border-radius: 18rpx;
    background: #fff;
    box-sizing: border-box;
  }

  .satisfaction-card {
    display: flex;
    align-items: center;
    flex-direction: column;
    min-height: 324rpx;
    padding-top: 40rpx;
  }

  .question-title {
    color: #24262b;
    font-size: 30rpx;
    font-weight: 700;
  }

  .question-subtitle {
    margin-top: 14rpx;
    color: #a3a6ac;
    font-size: 21rpx;
  }

  .stars-row {
    display: flex;
    align-items: center;
    justify-content: center;
    margin-top: 38rpx;
    gap: 20rpx;
  }

  .star-button {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 54rpx;
    height: 54rpx;
  }

  .rating-label {
    margin-top: 22rpx;
    color: #70747b;
    font-size: 23rpx;
  }

  .section-title {
    color: #2d3036;
    font-size: 27rpx;
    font-weight: 700;
  }

  .section-hint {
    color: #31343a;
    font-size: 23rpx;
    font-weight: 600;
  }

  .tag-list {
    display: flex;
    flex-wrap: wrap;
    margin-top: 22rpx;
    gap: 16rpx 18rpx;
  }

  .service-tag {
    min-width: 150rpx;
    padding: 13rpx 20rpx;
    border: 1rpx solid #e7e8eb;
    border-radius: 30rpx;
    color: #7f838a;
    background: #fafafa;
    font-size: 22rpx;
    text-align: center;
    box-sizing: border-box;
  }

  .service-tag-active {
    border-color: #ffcf45;
    color: #a36f00;
    background: #fff8de;
  }

  .feedback-card {
    position: relative;
    padding-bottom: 24rpx;
  }

  .feedback-input {
    width: 100%;
    min-height: 156rpx;
    margin-top: 22rpx;
    padding: 22rpx;
    border-radius: 12rpx;
    color: #44474d;
    background: #f7f7f8;
    font-size: 23rpx;
    line-height: 1.55;
    box-sizing: border-box;
  }

  .feedback-placeholder {
    color: #b5b8be;
  }

  .word-count {
    display: block;
    margin-top: 8rpx;
    color: #b0b3b9;
    font-size: 19rpx;
    text-align: right;
  }

  .submit-button {
    width: 100%;
    height: 76rpx;
    margin: 24rpx 0 18rpx;
    padding: 0;
    border: 0;
    border-radius: 40rpx;
    color: #fff;
    background: #f00016;
    font-size: 28rpx;
    font-weight: 700;
    line-height: 76rpx;
  }

  .skip-link {
    display: block;
    color: #8a8e95;
    font-size: 23rpx;
    text-align: center;
  }

  .privacy-tip {
    display: block;
    margin-top: 18rpx;
    color: #aaaeb4;
    font-size: 19rpx;
    text-align: center;
  }
</style>
