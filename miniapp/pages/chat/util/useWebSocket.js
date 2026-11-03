import { onBeforeUnmount, reactive, ref } from 'vue';
import { baseUrl, websocketPath } from '@/sheep/config';
import { copyValueToTarget } from '@/sheep/helper/utils';
import { getRefreshToken } from '@/sheep/request';

/**
 * WebSocket 创建 hook
 * @param opt 连接配置
 * @return {{options: *}}
 */
export function useWebSocket(opt) {
  const options = reactive({
    url: (baseUrl + websocketPath).replace('http', 'ws') + '?token=' + getRefreshToken(),
    isReconnecting: false,
    reconnectInterval: 3000,
    heartBeatInterval: 5000,
    pingTimeoutDuration: 1000,
    heartBeatTimer: null,
    destroy: false,
    enabled: true,
    pingTimeout: null,
    reconnectTimeout: null,
    onConnected: () => {},
    onClosed: () => {},
    onMessage: (data) => {},
  });
  const SocketTask = ref(null);

  const initEventListeners = () => {
    SocketTask.value.onOpen(() => {
      console.log('WebSocket 连接成功');
      options.onConnected();
      startHeartBeat();
    });
    SocketTask.value.onMessage((res) => {
      try {
        if (res.data === 'pong') {
          resetPingTimeout();
        } else {
          options.onMessage(JSON.parse(res.data));
        }
      } catch (error) {
        console.error(error);
      }
    });
    SocketTask.value.onClose(() => {
      if (options.destroy) {
        options.onClosed();
      } else {
        stopHeartBeat();
        reconnect();
      }
    });
  };

  const sendMessage = (message) => {
    if (SocketTask.value && !options.destroy) {
      SocketTask.value.send({ data: message });
    }
  };

  const startHeartBeat = () => {
    options.heartBeatTimer = setInterval(() => {
      sendMessage('ping');
      options.pingTimeout = setTimeout(() => {
        reconnect();
      }, options.pingTimeoutDuration);
    }, options.heartBeatInterval);
  };

  const stopHeartBeat = () => {
    clearInterval(options.heartBeatTimer);
    resetPingTimeout();
  };

  const reconnect = () => {
    if (options.destroy || !SocketTask.value) {
      return;
    }
    options.isReconnecting = true;
    if (options.reconnectTimeout) {
      clearTimeout(options.reconnectTimeout);
    }
    options.reconnectTimeout = setTimeout(() => {
      if (!options.destroy) {
        options.isReconnecting = false;
        initSocket();
      }
    }, options.reconnectInterval);
  };

  const resetPingTimeout = () => {
    if (options.pingTimeout) {
      clearTimeout(options.pingTimeout);
      options.pingTimeout = null;
    }
  };

  const close = () => {
    options.destroy = true;
    stopHeartBeat();
    if (options.reconnectTimeout) {
      clearTimeout(options.reconnectTimeout);
    }
    if (SocketTask.value) {
      SocketTask.value.close();
      SocketTask.value = null;
    }
  };

  if (opt?.enabled === false) {
    options.enabled = false;
    return { options };
  }

  const initSocket = () => {
    options.destroy = false;
    copyValueToTarget(options, opt);
    SocketTask.value = uni.connectSocket({
      url: options.url,
      complete: () => {},
      success: () => {},
    });
    initEventListeners();
  };

  initSocket();

  onBeforeUnmount(() => {
    close();
  });
  return { options };
}
