<!-- 首页：通过装修页面渲染，默认 pageId=6 -->
<template>
  <view v-if="state.components.length">
    <s-layout
      :title="state.name || '首页'"
      navbar="custom"
      tabbar="/pages/index/index"
      :bgStyle="state.page"
      :navbarStyle="state.navigationBar"
      onShareAppMessage
    >
      <s-block
        v-for="(item, index) in state.components"
        :key="index"
        :styles="item.property.style"
      >
        <s-block-item :type="item.id" :data="item.property" :styles="item.property.style" />
      </s-block>
    </s-layout>
  </view>
</template>

<script setup>
  import { reactive } from 'vue';
  import { onLoad, onShow, onPageScroll, onPullDownRefresh } from '@dcloudio/uni-app';
  import sheep from '@/sheep';
  import $share from '@/sheep/platform/share';
  import DiyApi from '@/sheep/api/promotion/diy';

  const DEFAULT_HOME_PAGE_ID = 6;

  uni.hideTabBar({
    fail: () => {},
  });

  const state = reactive({
    pageId: DEFAULT_HOME_PAGE_ID,
    name: '',
    components: [],
    navigationBar: {},
    page: {},
  });

  const loadHomePage = async (pageId = state.pageId) => {
    const { code, data } = await DiyApi.getDiyPage(pageId);
    if (code === 0 && data) {
      state.name = data.name;
      state.components = data.property?.components || [];
      state.navigationBar = data.property?.navigationBar || {};
      state.page = data.property?.page || {};
    }
  };

  onLoad(async (options) => {
    // #ifdef MP
    if (options.scene) {
      const sceneParams = decodeURIComponent(options.scene).split('=');
      options[sceneParams[0]] = sceneParams[1];
    }
    // #endif

    if (options.id) {
      state.pageId = options.id;
    }

    if (options.templateId) {
      await sheep.$store('app').init(options.templateId);
    }

    await loadHomePage(state.pageId);

    if (options.spm) {
      $share.decryptSpm(options.spm);
    }

    if (options.page) {
      sheep.$router.go(decodeURIComponent(options.page));
    }
  });

  onShow(async () => {
    // #ifdef APP-PLUS
    if (sheep.$platform.os === 'ios') {
      if (await sheep.$platform.checkNetwork()) {
        await sheep.$store('app').init();
        await loadHomePage();
      }
    }
    // #endif
  });

  onPullDownRefresh(async () => {
    await sheep.$store('app').init();
    await loadHomePage();
    setTimeout(function () {
      uni.stopPullDownRefresh();
    }, 800);
  });

  onPageScroll(() => {});
</script>

<style></style>
