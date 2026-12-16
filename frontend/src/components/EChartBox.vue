<template>
  <div ref="chartEl" :style="{ width: '100%', height: height }"></div>
</template>

<script setup>
import { onMounted, onBeforeUnmount, ref, watch } from 'vue'
import * as echarts from 'echarts'

const props = defineProps({
  option: { type: Object, required: true },
  height: { type: String, default: '300px' }
})

const chartEl = ref(null)
let instance = null

function renderChart() {
  if (!chartEl.value) return
  if (!instance) {
    instance = echarts.init(chartEl.value)
  }
  instance.setOption(props.option, true)
}

function handleResize() {
  instance?.resize()
}

onMounted(() => {
  renderChart()
  window.addEventListener('resize', handleResize)
})

watch(() => props.option, renderChart, { deep: true })

onBeforeUnmount(() => {
  window.removeEventListener('resize', handleResize)
  instance?.dispose()
})
</script>
