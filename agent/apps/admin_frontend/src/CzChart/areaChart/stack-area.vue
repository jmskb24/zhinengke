<script lang="js" setup>
import { ref, computed, watch, onMounted, onBeforeUnmount } from "vue"
import VChart from "@visactor/vchart"

const groupChart = ref(null);
let instance = null;

const props = defineProps({
  style: { type: String, default: 'width:100%; height:337px' },
  title: { type: String, default: '各设备参数' },
  /** paramTrends 数组，每项: { deviceId, deviceName, data: [{ time, frequency, power, voltage, current, powerFactor }] } */
  paramTrends: { type: Array, default: () => [] },
})

const PARAM_OPTIONS = [
  { label: '频率',    value: 'frequency'    },
  { label: '功率',    value: 'power'        },
  { label: '电压',    value: 'voltage'      },
  { label: '电流',    value: 'current'      },
  { label: '功率因数', value: 'powerFactor' },
]
const selectedParam = ref('frequency')

/** 去除单位，提取数值 */
function parseNumeric(str) {
  if (str == null) return 0
  return parseFloat(String(str)) || 0
}

/** 将 paramTrends 转为 VChart 所需扁平数组 */
const chartData = computed(() => {
  const values = []
  const deviceNames = props.paramTrends.map(d => d.deviceName)
  props.paramTrends.forEach(device => {
    ;(device.data || []).forEach(point => {
      values.push({
        xField: point.time,
        type: device.deviceName,
        yField: parseNumeric(point[selectedParam.value]),
      })
    })
  })
  return {
    id: 'areaData',
    fields: { type: { domain: deviceNames, sortIndex: 0 } },
    values,
  }
})

/** 从图表数据中取 7 个均匀时间点（两端留出余量，避免被边缘遮挡） */
function getVisibleLabels(values) {
  const allTimes = []
  const seen = new Set()
  for (const v of values) {
    if (!seen.has(v.xField)) { seen.add(v.xField); allTimes.push(v.xField) }
  }
  const total = allTimes.length
  if (total <= 7) return new Set(allTimes)
  const margin = Math.max(1, Math.floor(total * 0.03))
  const start = margin
  const end = total - 1 - margin
  const step = (end - start) / 6
  const labels = new Set()
  for (let i = 0; i < 7; i++) labels.add(allTimes[Math.round(start + i * step)])
  return labels
}

const func = {
  parseSpec() {
    const visibleLabelsSet = getVisibleLabels(chartData.value.values)
    return {
      type: 'area',
      data: [chartData.value],
      xField: 'xField',
      yField: 'yField',
      seriesField: 'type',
      stack: false,
      curveType: 'monotone',
      area: { style: { fillOpacity: 0.25 } },
      line: { style: { lineWidth: 2 } },
      point: {
        visible: true,
        style: {
          fill: '#fff',
          stroke: (datum) => {
            const idx = (chartData.value.fields?.type?.domain || []).indexOf(datum.type)
            return ['#4e6ef2', '#f06292', '#4dd0e1'][idx] || '#4e6ef2'
          },
          lineWidth: 3,
          size: 10,
          opacity: (datum) => visibleLabelsSet.has(datum.xField) ? 1 : 0,
        },
      },
      color: ['#4e6ef2', '#f06292', '#4dd0e1'],
      legends: [{ visible: true, position: 'middle', orient: 'top' }],
      axes: [
        {
          orient: 'bottom',
          type: 'band',
          tick: { visible: false },
          sampling: false,
          label: {
            autoHide: false,
            autoLimit: false,
            autoRotate: false,
            style: { fontSize: 12, fill: '#666' },
            formatMethod: (() => {
              const labels = getVisibleLabels(chartData.value.values)
              return (value) => labels.has(value) ? String(value).slice(-5) : ''
            })(),
          },
        },
        {
          orient: 'left',
          type: 'linear',
          grid: { style: { lineDash: [4, 4], stroke: '#e0e0e0' } },
          label: { style: { fontSize: 12, fill: '#666' } },
        },
      ],
      tooltip: {
        dimension: {
          content: [
            {
              key: (datum) => datum.type,
              value: (datum) => {
                const opt = PARAM_OPTIONS.find(o => o.value === selectedParam.value)
                return `${datum.yField}${opt ? getUnit(opt.value) : ''}`
              },
            },
          ],
        },
      },
    }
  },
  createOrUpdateChart() {
    if (!groupChart.value) return
    if (instance) { instance.release(); instance = null }
    instance = new VChart(func.parseSpec(), { dom: groupChart.value })
    instance.renderSync()
  },
}

function getUnit(paramValue) {
  const units = { frequency: 'Hz', power: 'kW', voltage: 'V', current: 'A', powerFactor: '' }
  return units[paramValue] ?? ''
}

watch(chartData, () => { func.createOrUpdateChart() }, { deep: true })

onMounted(() => { func.createOrUpdateChart() })
onBeforeUnmount(() => { if (instance) instance.release() })
</script>

<template>
  <div :style="props.style" class="stack-area-chart">
    <div class="chart-header">
      <span class="chart-title">{{ props.title }}</span>
      <el-select v-model="selectedParam" class="param-select" size="small">
        <el-option
          v-for="opt in PARAM_OPTIONS"
          :key="opt.value"
          :label="opt.label"
          :value="opt.value" />
      </el-select>
    </div>
    <div ref="groupChart" class="chart-body"></div>
  </div>
</template>

<style lang="scss" scoped>
.stack-area-chart {
  display: flex;
  flex-direction: column;
  padding: 12px 15px 8px;
  box-sizing: border-box;
}
.chart-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 2px;
  flex-shrink: 0;
}
.chart-title {
  font-size: 14px;
  font-weight: 600;
  color: #232427;
}
.param-select {
  width: 90px;
}
.chart-body {
  flex: 1;
  min-height: 0;
  width: 100%;
}
</style>
