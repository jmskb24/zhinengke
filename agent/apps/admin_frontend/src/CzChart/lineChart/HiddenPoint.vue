<script setup>
import {
  ref,
  reactive,
  computed,
  onMounted,
  onUnmounted,
  onBeforeUnmount,
} from "vue";
import Vchart from "@visactor/vchart";
const groupChart = ref(null);
let instance = null;

const data = reactive({
  list: [
    {
      channelId: "1", // 通道号（1~96）
      dmxa: "123", // DMXA
      dmxb: "456", // DMXB
      art: "789", // ART
      temperature: "25℃", // 温度（如 25℃）
      current: "3A", // 电流（如 3A）
      voltage: "220V", // 电压（如 220V）
      power: "1kW", // 功率（如 1kW）
      brightness: "100%", // 亮度（如 100%）
      //少了亮度
    },
    {
      channelId: "2", // 通道号（1~96）
      dmxa: "123", // DMXA
      dmxb: "456", // DMXB
      art: "789", // ART
      temperature: "25℃", // 温度（如 25℃）
      current: "3A", // 电流（如 3A）
      voltage: "220V", // 电压（如 220V）
      power: "1kW", // 功率（如 1kW）
      brightness: "100%", // 亮度（如 100%）
      //少了亮度
    },
    //...
  ],
});
const LineChartConfig = defineProps({
  style: {
    type: String,
    default: "width: 800px; height: 400px",
  },
  data: {
    type: Object,
    default: () => ({
      id: "barData",
      //值可以设置成type，name，value这三个属性名。
      values: [
        { type: "Autocracies", xField: "1930", yField: 129, heightLight: true },
        { type: "Autocracies", xField: "1940", yField: 133, heightLight: true },
        { type: "Autocracies", xField: "1950", yField: 130, heightLight: true },
        { type: "Autocracies", xField: "1960", yField: 126, heightLight: true },
        { type: "Autocracies", xField: "1970", yField: 117, heightLight: true },
        { type: "Autocracies", xField: "1980", yField: 114, heightLight: true },
        { type: "Autocracies", xField: "1990", yField: 111, heightLight: true },
        { type: "Autocracies", xField: "2000", yField: 89, heightLight: true },
        { type: "Autocracies", xField: "2010", yField: 80, heightLight: true },
        { type: "Autocracies", xField: "2018", yField: 80, heightLight: true },
        { type: "Democracies", xField: "1930", yField: 22, heightLight: true },
        { type: "Democracies", xField: "1940", yField: 13, heightLight: true },
        { type: "Democracies", xField: "1950", yField: 25, heightLight: true },
        { type: "Democracies", xField: "1960", yField: 29, heightLight: true },
        { type: "Democracies", xField: "1970", yField: 38, heightLight: true },
        { type: "Democracies", xField: "1980", yField: 41, heightLight: true },
        { type: "Democracies", xField: "1990", yField: 57, heightLight: true },
        { type: "Democracies", xField: "2000", yField: 87, heightLight: true },
        { type: "Democracies", xField: "2010", yField: 98, heightLight: true },
        { type: "Democracies", xField: "2018", yField: 99, heightLight: true },
      ],
    }),
  },
  color: {
    type: Array,
    default: null,
  },
});
/** 从数据中均匀取 7 个时间点（两端留余量） */
function getVisibleLabels(dataObj) {
  const allTimes = []
  const seen = new Set()
  for (const v of (dataObj?.values || [])) {
    if (!seen.has(v.xField)) { seen.add(v.xField); allTimes.push(v.xField) }
  }
  const total = allTimes.length
  if (total <= 7) return new Set(allTimes)
  const step = Math.floor(total / 7)
  const offset = Math.floor((total - step * 6) / 2)
  const labels = new Set()
  for (let i = 0; i < 7; i++) labels.add(allTimes[offset + i * step])
  return labels
}

const func = {
  parseSpec() {
    const visibleLabelsSet = getVisibleLabels(LineChartConfig.data)
    return {
      type: "line",
      data: LineChartConfig.data,
      xField: "xField",
      yField: "yField",
      seriesField: "type",
      curveType: 'linear',
      autoFit: true,
      legends: [
        {
          visible: true,
          position: "middle",
          orient: "bottom",
          interactive: true,
          maxRow: 2,
          pager: { visible: true },
          defaultSelected: ['1'],
        },
      ],
      axes: [
        {
          orient: "bottom",
          type: "band",
          tick: { visible: false },
          sampling: false,
          label: {
            autoHide: false,
            autoLimit: false,
            autoRotate: false,
            formatMethod: (() => {
              const labels = visibleLabelsSet
              return (val) => {
                if (!labels.has(val)) return ''
                if (val && val.length >= 16) return val.substring(11, 16)
                return val
              }
            })(),
          },
        },
        {
          orient: "left",
          type: "linear",
          min: 0,
          max: 60,
          tick: { tickValues: [0, 20, 30, 40, 50, 60] },
          title: { visible: false },
        },
      ],
      tooltip: {
        mark: {
          content: [
            {
              key: (datum) => `通道 ${datum.type}`,
              value: (datum) => `${datum.yField}℃`,
            },
          ],
        },
        dimension: {
          content: [
            {
              key: (datum) => `通道 ${datum.type}`,
              value: (datum) => `${datum.yField}℃`,
            },
          ],
        },
      },
      scrollBar: [],
      crosshair: {
        xField: { visible: true, line: { type: "line" }, label: { visible: false } },
        yField: { visible: false },
      },
      point: {
        visible: true,
        style: {
          size: 10,
          fill: '#fff',
          lineWidth: 3,
          stroke: (datum) => (datum.yField >= 45 ? "#FF4D4F" : "#406ceb"),
          opacity: (datum) => visibleLabelsSet.has(datum.xField) ? 1 : 0,
        },
      },
      line: {
        style: {
          lineWidth: (datum) => 1.5,
          stroke: (datum) => (datum.yField >= 45 ? "#FF4D4F" : "#406ceb"),
          lineDash: (datum) => [],
        },
      },
    };
  },
  createOrUpdateChart() {
    if (!groupChart.value) return
    if (instance) { instance.release(); instance = null }
    instance = new Vchart(func.parseSpec(), { dom: groupChart.value });
    instance.renderSync();
  },
};
onMounted(() => {
  func.createOrUpdateChart();
});
onUpdated(() => {
  func.createOrUpdateChart();
});
onBeforeUnmount(() => {
  if (instance) {
    instance.release();
  }
});
</script>
<template>
  <div :style="LineChartConfig.style" style="position: relative;">
    <span style="position:absolute;top:0px;left:17px;font-size:12px;color:#666;z-index:1;pointer-events:none;">温度℃</span>
    <div
      ref="groupChart"
      class="group-chart"
      style="width: 100%; height: 100%"></div>
  </div>
</template>
<style lang="scss" scoped></style>
