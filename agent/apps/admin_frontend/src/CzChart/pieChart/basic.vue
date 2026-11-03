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
const PieChartConfig=defineProps({
    style: {
        type: String,
        default: 'width: 800px; height: 400px'
    },
    data: {
        type: Object,
        default: () => (
            {
            id: 'pie',
            //值可以设置成type，name，value这三个属性名。
            values: [
                {  categoryField: '1930', valueField: 129 },
                {  categoryField: '1940', valueField: 133 },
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
            type: "pie",
            data: PieChartConfig.data,
            categoryField: 'categoryField',
            valueField: 'valueField',
            legends: {
                visible: true,
                orient: 'bottom',
                position: 'middle',
            },
            padding:"0px",
            autoFit: true,
            outerRadius:0.9,
            color:PieChartConfig.color?PieChartConfig.color:null,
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
  <div :style="PieChartConfig.style">
    <div
      ref="groupChart"
      class="group-chart"
      style="width: 100%; height: 100%"></div>
  </div>
</template>
<style lang="scss" scoped></style>
