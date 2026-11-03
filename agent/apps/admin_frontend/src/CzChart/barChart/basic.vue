<script lang="js" setup>
import { ref, onMounted, onUpdated, onBeforeUnmount } from "vue"
import Vchart from "@visactor/vchart"

const groupChart = ref(null);
let instance = null;

const props = defineProps({
  /** 外层容器尺寸，透传给 style */
  style: { type: String, default: 'width: 630px; height: 350px' },
  /** 图表标题文字 */
  title: { type: String, default: '各设备预警次数对比' },
  /** 是否显示标题右侧预警小图标 */
  showAlarmIcon: { type: Boolean, default: true },
  /**
   * 图表数据：{ id, values: [{ xField, yField }] }
   * xField → 横轴（设备名称），yField → 纵轴（预警次数）
   */
  data: {
    type: Object,
    default: () => ({
      id: 'barData',
      values: [
        { xField: '设备1', yField: 175 },
        { xField: '设备2', yField: 100 },
        { xField: '设备3', yField: 35 },
        { xField: '设备4', yField: 60 },
        { xField: '设备5', yField: 120 },
      ],
    }),
  },
  /** 纵轴标题 */
  yAxisTitle: { type: String, default: '预警次数' },
  /** 柱子颜色 */
  barColor: { type: String, default: '#5B62F4' },
})

const func = {
  parseSpec() {
    return {
      type: 'bar',
      data: [props.data],
      xField: 'xField',
      yField: 'yField',
      barWidth: 20,
      bar: {
        style: { fill: props.barColor, cornerRadius: [3, 3, 0, 0] },
      },
      axes: [
        {
          orient: 'bottom',
          type: 'band',
          label: { style: { fontSize: 12, fill: '#666' } },
        },
        {
          orient: 'left',
          type: 'linear',
          min: 0,
          title: { visible: false },
          grid: {
            style: { lineDash: [4, 4], stroke: '#e0e0e0' },
          },
          label: { style: { fontSize: 12, fill: '#666' } },
        },
      ],
      tooltip: {
        mark: {
          content: [
            {
              key: (datum) => datum.xField,
              value: (datum) => `${datum.yField} 次`,
            },
          ],
        },
      },
    };
  },
  createOrUpdateChart() {
    if (!instance && groupChart.value) {
      instance = new Vchart(func.parseSpec(), { dom: groupChart.value });
      instance.renderSync();
    } else if (instance) {
      instance.updateSpec(func.parseSpec());
      instance.renderSync();
    }
  },
}

onMounted(() => { func.createOrUpdateChart(); })
onUpdated(() => { func.createOrUpdateChart(); })
onBeforeUnmount(() => { if (instance) instance.release(); })
</script>

<template>
  <div :style="props.style" class="basic-bar-chart">
    <!-- 标题栏 -->
    <div class="chart-header">
      <span class="chart-title">{{ props.title }}</span>
      <svg v-if="props.showAlarmIcon" class="alarm-icon" viewBox="0 0 24 24" fill="none"
        xmlns="http://www.w3.org/2000/svg">
        <path d="M12 2C10.343 2 9 3.343 9 5v.268A7 7 0 0 0 5 12v4l-1.707 1.707A1 1 0 0 0 4 19h16a1 1 0 0 0 .707-1.707L19 16v-4a7 7 0 0 0-4-6.732V5c0-1.657-1.343-3-3-3Z"
          fill="#E30016" />
        <path d="M10 19a2 2 0 1 0 4 0" fill="#E30016" />
        <circle cx="18" cy="5" r="4" fill="#E30016" />
        <text x="18" y="8" text-anchor="middle" font-size="6" fill="#fff" font-weight="bold">!</text>
      </svg>
    </div>
    <!-- 图表区域（relative 定位，用于放置纵轴标题） -->
    <div class="chart-area">
      <span class="y-axis-title">{{ props.yAxisTitle }}</span>
      <div ref="groupChart" class="chart-body"></div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.basic-bar-chart {
  display: flex;
  flex-direction: column;
  padding: 12px 15px 8px;
  box-sizing: border-box;
}
.chart-header {
  display: flex;
  align-items: center;
  gap: 6px;
  margin-bottom: 4px;
}
.chart-title {
  font-size: 14px;
  font-weight: 600;
  color: #232427;
}
.alarm-icon {
  width: 18px;
  height: 18px;
  flex-shrink: 0;
}
.chart-area {
  position: relative;
  flex: 1;
  min-height: 0;
}
.y-axis-title {
  position: absolute;
  top: 0;
  left: 4px;
  font-size: 12px;
  color: #666;
  line-height: 1;
  z-index: 1;
  pointer-events: none;
}
.chart-body {
  width: 100%;
  height: 100%;
}
</style>
