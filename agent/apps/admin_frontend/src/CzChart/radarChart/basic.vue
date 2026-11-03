<script lang="js" setup>
import { ref, onMounted, onUpdated, onBeforeUnmount } from "vue";
import Vchart from "@visactor/vchart";

const chartDom = ref(null);
let instance = null;

const props = defineProps({
  style: {
    type: String,
    default: "width: 400px; height: 300px",
  },
  data: {
    type: Object,
    default: () => ({
      id: "radar",
      values: [
        { key: "功率", type: "L1", value: 0.5 },
        { key: "电压", type: "L1", value: 220 },
        { key: "电流", type: "L1", value: 3 },
        { key: "频率", type: "L1", value: 50 },
        { key: "功率因数", type: "L1", value: 0.95 },
        { key: "功率", type: "L2", value: 0.6 },
        { key: "电压", type: "L2", value: 218 },
        { key: "电流", type: "L2", value: 3.2 },
        { key: "频率", type: "L2", value: 50 },
        { key: "功率因数", type: "L2", value: 0.92 },
        { key: "功率", type: "L3", value: 0.4 },
        { key: "电压", type: "L3", value: 221 },
        { key: "电流", type: "L3", value: 2.8 },
        { key: "频率", type: "L3", value: 50 },
        { key: "功率因数", type: "L3", value: 0.98 },
      ],
    }),
  },
});

const func = {
  parseSpec() {
    return {
      type: "radar",
      data: props.data,
      categoryField: "key",
      valueField: "value",
      seriesField: "type",
      legends: {
        visible: true,
        orient: "bottom",
        position: "middle",
      },
      axes: [
        {
          orient: "radius",
          visible: true,
          label: { visible: true },
        },
        {
          orient: "angle",
          visible: true,
          domainLine: { visible: true },
          label: { visible: true },
          grid: { visible: true, style: { lineDash: [] } },
        },
      ],
      area: {
        visible: true,
        style: { fillOpacity: 0.2 },
      },
      point: {
        visible: true,
        style: { size: 4 },
      },
      autoFit: true,
    };
  },
  createOrUpdateChart() {
    if (!instance && chartDom.value) {
      instance = new Vchart(func.parseSpec(), { dom: chartDom.value });
      instance.renderSync();
    } else if (instance) {
      instance.updateSpec(func.parseSpec());
      instance.renderSync();
    }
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
    instance = null;
  }
});
</script>

<template>
  <div :style="props.style">
    <div ref="chartDom" style="width: 100%; height: 100%"></div>
  </div>
</template>

<style lang="scss" scoped></style>
