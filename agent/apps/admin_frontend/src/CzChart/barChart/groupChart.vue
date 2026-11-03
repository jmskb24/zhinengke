<script lang="js" setup>
import {ref,reactive,computed, onMounted,onUnmounted,onBeforeUnmount} from "vue"
import Vchart from "@visactor/vchart"
const groupChart = ref(null);
let instance = null;

const data = reactive({
    list:[
        {
            channelId: "1",// 通道号（1~96）
            dmxa: "123",// DMXA
            dmxb: "456",// DMXB
            art: "789",// ART
            temperature: "25℃", // 温度（如 25℃）
            current: "3A",// 电流（如 3A）
            voltage: "220V",// 电压（如 220V）
            power: "1kW",// 功率（如 1kW）
            brightness: "100%"// 亮度（如 100%）
            //少了亮度
        },
        {
            channelId: "2",// 通道号（1~96）
            dmxa: "123",// DMXA
            dmxb: "456",// DMXB
            art: "789",// ART
            temperature: "25℃", // 温度（如 25℃）
            current: "3A",// 电流（如 3A）
            voltage: "220V",// 电压（如 220V）
            power: "1kW",// 功率（如 1kW）
            brightness: "100%"// 亮度（如 100%）
            //少了亮度
        }
        //...
    ],
})
const BarChartConfig=defineProps({
    style: {
        type: String,
        default: 'width: 800px; height: 400px'
    },
    data: {
        type: Object,
        default: () => (
            {
            id: 'barData',
            //值可以设置成type，name，value这三个属性名。
            values: [
                { type: 'Autocracies', xField: '1930', yField: 129 },
                { type: 'Autocracies', xField: '1940', yField: 133 },
                { type: 'Autocracies', xField: '1950', yField: 130 },
                { type: 'Autocracies', xField: '1960', yField: 126 },
                { type: 'Autocracies', xField: '1970', yField: 117 },
                { type: 'Autocracies', xField: '1980', yField: 114 },
                { type: 'Autocracies', xField: '1990', yField: 111 },
                { type: 'Autocracies', xField: '2000', yField: 89 },
                { type: 'Autocracies', xField: '2010', yField: 80 },
                { type: 'Autocracies', xField: '2018', yField: 80 },
                { type: 'Democracies', xField: '1930', yField: 22 },
                { type: 'Democracies', xField: '1940', yField: 13 },
                { type: 'Democracies', xField: '1950', yField: 25 },
                { type: 'Democracies', xField: '1960', yField: 29 },
                { type: 'Democracies', xField: '1970', yField: 38 },
                { type: 'Democracies', xField: '1980', yField: 41 },
                { type: 'Democracies', xField: '1990', yField: 57 },
                { type: 'Democracies', xField: '2000', yField: 87 },
                { type: 'Democracies', xField: '2010', yField: 98 },
                { type: 'Democracies', xField: '2018', yField: 99 }
            ]
        }
        ),
    },
    color: {
        type: Array,
        default:null,
    }
})
const func = {
    parseSpec(){
        return {
            type: "bar",
            data: BarChartConfig.data,
            xField: ["xField", "type"],
            yField: 'yField',
            seriesField: ["type" ],
            legends: {
                visible: true,
                orient: 'top',
                position: 'middle',
            },
            barWidth:20,
            autoFit: true,
            color: BarChartConfig.color ? BarChartConfig.color : null,
            axes: [
                {
                orient: 'bottom',
                type: 'band',
                minBandSize: 80
                },
                {
                orient: 'left', // 这是 Y 轴的配置
                type: 'linear',
                // visible: false // 关键：添加该属性隐藏整个 Y 轴
                // 可选：如果需要局部隐藏（比如只隐藏标签，保留轴线），可使用以下配置：
                label: { visible: false }, // 隐藏 Y 轴标签
                // tick: { visible: false }, // 隐藏 Y 轴刻度
                // line: { visible: false }, // 隐藏 Y 轴轴线
                // grid: { visible: false }, // 隐藏 Y 轴网格线
                }

            ],
            scrollBar: [
                {
                orient: 'bottom',
                start: 0,
                filterMode: 'axis',
                axisIndex: 0,
                auto: true
                }
            ],
        }
    },
    createOrUpdateChart(){
        if (!instance && groupChart.value) {
            instance = new Vchart(func.parseSpec(), { dom:groupChart.value });
            instance.renderSync();
            return true
        } else if (instance) {
            instance.updateSpec(func.parseSpec());
            instance.renderSync();
            return true
        }
        return false
    }
}

onMounted(() => {
    func.createOrUpdateChart();
})
onUpdated(() => {
    func.createOrUpdateChart();
})
onBeforeUnmount(() => {
    if (instance) {
        instance.release();
    }
})
</script>
<template>
  <div :style="BarChartConfig.style">
    <div
      ref="groupChart"
      class="group-chart"
      style="width: 100%; height: 100%"></div>
  </div>
</template>
<style lang="scss" scoped></style>
