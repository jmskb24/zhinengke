<!-- 个人中心：支持装修 -->
<template>
  <s-layout
    title="我的"
    tabbar="/pages/index/user"
    navbar="custom"
    :bgStyle="template.page"
    :navbarStyle="template.navigationBar"
    onShareAppMessage
  >
    <view :style="userComponentsStyle">
      <s-block
        v-for="(item, index) in template.components"
        :key="index"
        :styles="item.property.style"
      >
        <s-block-item :type="item.id" :data="item.property" :styles="item.property.style" />
      </s-block>
    </view>
  </s-layout>
</template>

<script setup>
  import { computed } from 'vue';
  import { onShow, onPageScroll, onPullDownRefresh } from '@dcloudio/uni-app';
  import sheep from '@/sheep';

  // 隐藏原生tabBar
  uni.hideTabBar({
    fail: () => {},
  });

  const template = computed(() => sheep.$store('app').template.user);

  // 自定义沉浸式导航不会占据页面流，微信胶囊可能覆盖第一组用户组件。
  // 仅在小程序端补齐“胶囊底部 + 8px”到用户卡片原有顶部间距的差值，
  // H5、App 及普通导航保持原页面布局不变。
  const userComponentsStyle = computed(() => {
    if (!/MiniProgram/i.test(sheep.$platform.name || '')) {
      return {};
    }
    const navigationBar = template.value?.navigationBar || {};
    if (navigationBar.styleType === 'normal') {
      return {};
    }
    const windowWidth = Number(sheep.$platform.device?.windowWidth || 375);
    const capsuleBottom = Number(sheep.$platform.capsule?.bottom || 56);
    // UserCard 自带 ss-p-t-50，换算为当前设备上的 CSS 像素后只补差值。
    const userCardTopPadding = (50 * windowWidth) / 750;
    const offset = Math.max(0, capsuleBottom + 8 - userCardTopPadding);
    return { paddingTop: `${offset}px` };
  });

  onShow(() => {
    sheep.$store('user').updateUserData();
  });

  onPullDownRefresh(() => {
    sheep.$store('user').updateUserData();
    setTimeout(function () {
      uni.stopPullDownRefresh();
    }, 800);
  });

  onPageScroll(() => {});
</script>

<style></style>
