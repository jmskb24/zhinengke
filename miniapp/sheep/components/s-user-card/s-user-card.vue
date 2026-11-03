<!-- 装修用户组件：用户卡片 -->
<template>
  <view class="ss-user-info-wrap ss-p-t-50" :style="[bgStyle, { marginLeft: `${data.space}px` }]">
    <view class="user-main-row ss-flex ss-col-center ss-row-between ss-m-b-20">
      <view class="left-box ss-flex ss-col-center ss-m-l-36" @tap="onProfileTap">
        <view class="avatar-box ss-m-r-24">
          <image class="avatar-img" :src="
              isLogin && userInfo.avatar
                ? sheep.$url.cdn(userInfo.avatar)
                : sheep.$url.static('/static/img/shop/default_avatar.png')"
                 mode="aspectFill" @tap.stop="onProfileTap">
          </image>
        </view>
          <view>
            <view class="nickname-box ss-flex ss-col-center">
              <view class="nick-name">{{ userInfo?.nickname || nickname }}</view>
              <button
                v-if="!isLogin"
                class="ss-reset-button login-entry"
                @tap.stop="onLoginTap"
              >
                登录/注册
              </button>
            </view>
          </view>
      </view>
      <view class="right-box ss-m-r-52" :style="rightBoxStyle">
        <button class="ss-reset-button" @tap="showShareModal">
          <text class="sicon-qrcode"></text>
        </button>
      </view>
    </view>

    <!-- 提示绑定手机号 先隐藏 yudao 需要再修改 -->
    <view
      class="bind-mobile-box ss-flex ss-row-between ss-col-center"
      v-if="isLogin && !userInfo.mobile"
    >
      <view class="ss-flex">
        <text class="cicon-mobile-o" />
        <view class="mobile-title ss-m-l-20"> 点击绑定手机号确保账户安全</view>
      </view>
      <button class="ss-reset-button bind-btn" @tap="onBind">去绑定</button>
    </view>

    <!-- 登录后提供明确的退出入口。保留在用户卡片内，不改变原有订单/资产布局。 -->
    <view v-if="isLogin" class="logout-box">
      <button class="ss-reset-button logout-btn" :disabled="loggingOut" @tap.stop="onLogout">
        {{ loggingOut ? '退出中…' : '退出登录' }}
      </button>
    </view>
  </view>
</template>

<script setup>
  /**
   * 用户卡片
   *
   * @property {Number} leftSpace                  - 容器左间距
   * @property {Number} rightSpace                  - 容器右间距
   *
   * @property {String} avatar          - 头像
   * @property {String} nickname          - 昵称
   * @property {String} vip              - 等级
   * @property {String} collectNum        - 收藏数
   * @property {String} likeNum          - 点赞数
   *
   *
   */
  import { computed, ref } from 'vue';
  import sheep from '@/sheep';
  import AuthUtil from '@/sheep/api/member/auth';
  import {
    showShareModal,
    showAuthModal,
  } from '@/sheep/hooks/useModal';

  // 用户信息
  const userInfo = computed(() => sheep.$store('user').userInfo);

  // 是否登录
  const isLogin = computed(() => sheep.$store('user').isLogin);
  const loggingOut = ref(false);

  // 微信/支付宝小程序的原生胶囊位于右上角，给用户卡片右侧操作按钮预留真实像素空间，
  // 避免胶囊覆盖二维码/分享按钮；H5、App 等没有原生胶囊时保持原版间距。
  const rightBoxStyle = computed(() => {
    const platformName = sheep.$platform.name || '';
    const isMiniProgram = /MiniProgram/i.test(platformName);
    const capsule = sheep.$platform.capsule || {};
    const windowWidth = Number(sheep.$platform.device?.windowWidth || 0);
    const capsuleLeft = Number(capsule.left || 0);
    if (!isMiniProgram || !windowWidth || !capsuleLeft) {
      return {};
    }
    // 让按钮右边缘停在胶囊左侧约 12px 处，同时不小于原来的 52rpx（约 26px）。
    return {
      marginRight: `${Math.max(26, windowWidth - capsuleLeft + 12)}px`,
    };
  });
  // 接收参数
  const props = defineProps({
    // 装修数据
    data: {
      type: Object,
      default: () => ({}),
    },
    // 装修样式
    styles: {
      type: Object,
      default: () => ({}),
    },
    // 头像
    avatar: {
      type: String,
      default: '',
    },
    nickname: {
      type: String,
      default: '请先登录',
    },
    vip: {
      type: [String, Number],
      default: '1',
    },
    collectNum: {
      type: [String, Number],
      default: '1',
    },
    likeNum: {
      type: [String, Number],
      default: '1',
    },
  });

  // 设置背景样式
  const bgStyle = computed(() => {
    // 直接从 props.styles 解构
    const { bgType, bgImg, bgColor } = props.styles;

    // 根据 bgType 返回相应的样式
    return {
      background: bgType === 'img'
        ? `url(${bgImg}) no-repeat top center / 100% 100%`
        : bgColor,
    };
  });

  // 绑定手机号
  function onProfileTap() {
    if (!isLogin.value) {
      onLoginTap();
      return;
    }
    sheep.$router.go('/pages/user/info');
  }

  // 未登录时的明确入口，头像、昵称和“登录/注册”按钮共用同一个授权弹窗。
  function onLoginTap() {
    showAuthModal();
  }

  function onBind() {
    showAuthModal('changeMobile');
  }

  // 退出登录：服务端登出失败时仍清理本地令牌，避免用户被卡在已登录状态。
  function onLogout() {
    if (loggingOut.value) return;
    uni.showModal({
      title: '退出登录',
      content: '确定退出当前账号吗？',
      success: async (result) => {
        if (!result.confirm || loggingOut.value) return;
        loggingOut.value = true;
        try {
          await AuthUtil.logout();
        } catch (error) {
          // 网络异常不影响本地退出，避免出现“点击后无法退出”。
          console.warn('[miniapp] logout request failed', error);
        } finally {
          await sheep.$store('user').logout();
          loggingOut.value = false;
          uni.showToast({ title: '已退出登录', icon: 'none' });
        }
      },
    });
  }
</script>

<style lang="scss" scoped>
  .ss-user-info-wrap {
    box-sizing: border-box;

    .user-main-row {
      min-width: 0;
    }

    .left-box {
      min-width: 0;
      flex: 1;
    }

    .nickname-box {
      min-width: 0;
      max-width: 100%;
    }

    .avatar-box {
      width: 100rpx;
      height: 100rpx;
      border-radius: 50%;
      overflow: hidden;

      .avatar-img {
        width: 100%;
        height: 100%;
      }
    }

    .nick-name {
      font-size: 34rpx;
      font-weight: 400;
      color: #333333;
      line-height: normal;
      max-width: 260rpx;
      flex: 0 1 auto;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .vip-img {
      width: 30rpx;
      height: 30rpx;
    }

    .sicon-qrcode {
      font-size: 40rpx;
    }

    .login-entry {
      flex: 0 0 auto;
      height: 48rpx;
      margin-left: 12rpx;
      padding: 0 14rpx;
      border: 2rpx solid var(--ui-BG-Main);
      border-radius: 24rpx;
      color: var(--ui-BG-Main);
      background: #fff;
      font-size: 24rpx;
      line-height: 44rpx;
    }
  }

  .bind-mobile-box {
    width: 100%;
    height: 84rpx;
    padding: 0 34rpx 0 44rpx;
    box-sizing: border-box;
    background: #ffffff;
    box-shadow: 0px -8rpx 9rpx 0px rgba(#e0e0e0, 0.3);

    .cicon-mobile-o {
      font-size: 30rpx;
      color: #ff690d;
    }

    .mobile-title {
      font-size: 24rpx;
      font-weight: 500;
      color: #ff690d;
    }

    .bind-btn {
      width: 100rpx;
      height: 50rpx;
      background: #ff6100;
      border-radius: 25rpx;
      font-size: 24rpx;
      font-weight: 500;
      color: #ffffff;
    }
  }

  .logout-box {
    padding: 0 32rpx 24rpx;
    box-sizing: border-box;
  }

  .logout-btn {
    width: 100%;
    height: 72rpx;
    border: 2rpx solid var(--ui-BG-Main);
    border-radius: 36rpx;
    color: var(--ui-BG-Main);
    background: #fff;
    font-size: 28rpx;
  }
</style>
